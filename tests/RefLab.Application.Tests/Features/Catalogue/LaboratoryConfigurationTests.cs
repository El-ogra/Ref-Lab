using RefLab.Application.Common;
using RefLab.Application.Features.Catalogue;
using RefLab.Application.Features.Results;
using RefLab.Application.Tests.Fakes;
using RefLab.Domain.ClinicalKnowledge;
using RefLab.Domain.Enums;

namespace RefLab.Application.Tests.Features.Catalogue;

/// <summary>
/// The configuration a laboratory maintains for itself.
/// </summary>
/// <remarks>
/// <para>
/// The outcome vocabulary of a qualitative test, the way the laboratory obtains
/// a haematocrit and the calibration of its coagulation reagents are settings
/// of the laboratory and not of the product. These tests pin that they are
/// configured, approved and released by the laboratory, and that nothing is
/// released from a configuration the laboratory did not approve.
/// </para>
/// </remarks>
public sealed class CatalogueOutcomeAdministrationTests
{
    [Fact]
    public async Task An_outcome_is_added_to_the_vocabulary_of_its_test_with_the_interpretation_the_laboratory_configured()
    {
        using var host = new ApplicationTestHost();

        host.Db.Seed(
            TestData.CreateTestDefinition(code: 56, name: "Hepatitis B surface antigen"),
            TestData.CreateTestDefinition(code: 57, name: "Pregnancy test"));

        var marker = await host.Sender.Send(
            new ManageTestOutcomesCommand(56, OutcomeText: "Positive", Classification: OutcomeClassification.Abnormal, DisplayOrder: 1),
            CancellationToken.None);

        Assert.Equal(56, marker.TestCode);

        var markerOutcome = Assert.Single(marker.Outcomes);

        Assert.Equal("Positive", markerOutcome.OutcomeText);
        Assert.Equal(OutcomeClassification.Abnormal, markerOutcome.Classification);

        // The same wording on another test carries the interpretation that
        // test was given, not the one the other test was given.
        var pregnancy = await host.Sender.Send(
            new ManageTestOutcomesCommand(57, OutcomeText: "Positive", Classification: OutcomeClassification.Normal, DisplayOrder: 1),
            CancellationToken.None);

        var pregnancyOutcome = Assert.Single(pregnancy.Outcomes);

        Assert.Equal("Positive", pregnancyOutcome.OutcomeText);
        Assert.Equal(OutcomeClassification.Normal, pregnancyOutcome.Classification);

        Assert.Equal(2, host.Db.Items<TestOutcome>().Count);
    }

    [Fact]
    public async Task An_outcome_starts_unclassified_and_unreviewed()
    {
        using var host = new ApplicationTestHost();
        host.Db.Seed(TestData.CreateTestDefinition(code: 56));

        var vocabulary = await host.Sender.Send(
            new ManageTestOutcomesCommand(56, OutcomeText: "Reactive"),
            CancellationToken.None);

        var outcome = Assert.Single(vocabulary.Outcomes);

        Assert.Equal(OutcomeClassification.Unclassified, outcome.Classification);
        Assert.Equal(CatalogueReviewState.Unreviewed, outcome.ReviewState);
        Assert.Equal(CatalogueDataOrigin.Configured, outcome.Origin);
    }

    [Fact]
    public async Task A_textual_result_carries_the_configured_interpretation_and_an_unconfigured_wording_is_unclassified()
    {
        using var host = new ApplicationTestHost();
        var patient = TestData.CreatePatient();
        var order = TestData.CreateOrder(patient);

        host.Db.Seed(
            patient,
            order,
            TestData.CreateTestDefinition(code: 56, name: "Hepatitis B surface antigen"),
            TestData.CreateTestDefinition(code: 57, name: "Pregnancy test"));

        await host.Sender.Send(
            new ManageTestOutcomesCommand(56, OutcomeText: "Positive", Classification: OutcomeClassification.Abnormal),
            CancellationToken.None);

        await host.Sender.Send(
            new ManageTestOutcomesCommand(57, OutcomeText: "Positive", Classification: OutcomeClassification.Normal),
            CancellationToken.None);

        var markerTest = TestData.CreateOrderTest(order, testCode: 56, simpleName: "HBsAg", subGroupCode: 11);
        var pregnancyTest = TestData.CreateOrderTest(order, testCode: 57, simpleName: "PREG", subGroupCode: 12);
        var unspokenTest = TestData.CreateOrderTest(order, testCode: 56, simpleName: "HBsAg", subGroupCode: 11);

        host.Db.Seed(markerTest, pregnancyTest, unspokenTest);

        var marker = await host.Sender.Send(
            new EnterResultCommand(markerTest.Id, "Positive"),
            CancellationToken.None);

        var pregnancy = await host.Sender.Send(
            new EnterResultCommand(pregnancyTest.Id, "Positive"),
            CancellationToken.None);

        var unspoken = await host.Sender.Send(
            new EnterResultCommand(unspokenTest.Id, "Inconclusive"),
            CancellationToken.None);

        Assert.Equal("Abnormal", marker.Classification);
        Assert.Equal("Normal", pregnancy.Classification);

        // A wording the laboratory never configured is not interpreted.
        Assert.Equal("Unclassified", unspoken.Classification);
    }
}

/// <summary>
/// The configurations the laboratory enters by hand: the haematocrit method
/// and the coagulation configuration.
/// </summary>
public sealed class CatalogueProfileAdministrationTests
{
    [Fact]
    public async Task A_haematocrit_method_is_created_with_the_multiplier_the_laboratory_approved()
    {
        using var host = new ApplicationTestHost();

        var result = await host.Sender.Send(
            new ManageHaematocritProfilesCommand(
                Name: "Derived from the haemoglobin",
                Method: HaematocritMethodKind.DerivedFromHaemoglobin,
                HaemoglobinMultiplier: 3.3m,
                MultiplierUnit: "ratio",
                SourceDocument: "method sheet 4"),
            CancellationToken.None);

        var profile = Assert.Single(result.Profiles);

        Assert.Equal("Derived from the haemoglobin", profile.Name);
        Assert.Equal(HaematocritMethodKind.DerivedFromHaemoglobin, profile.Method);
        Assert.Equal(3.3m, profile.HaemoglobinMultiplier);
        Assert.Equal("ratio", profile.MultiplierUnit);
    }

    [Fact]
    public async Task A_haematocrit_method_that_uses_the_haemoglobin_without_a_multiplier_is_refused()
    {
        using var host = new ApplicationTestHost();

        await Assert.ThrowsAsync<ConflictException>(() =>
            host.Sender.Send(
                new ManageHaematocritProfilesCommand(
                    Name: "Derived without a multiplier",
                    Method: HaematocritMethodKind.DerivedFromHaemoglobin),
                CancellationToken.None));

        Assert.Empty(host.Db.Items<HaematocritProfile>());
    }

    [Fact]
    public async Task A_coagulation_configuration_is_created_with_its_sensitivity_index_and_its_mean()
    {
        using var host = new ApplicationTestHost();

        var result = await host.Sender.Send(
            new ManageCoagulationProfilesCommand(
                Name: "Thromboplastin lot 42",
                InstrumentManufacturer: "Sysmex",
                InstrumentModel: "CS-5100",
                ReagentManufacturer: "Dade Behring",
                ReagentProduct: "Thrombin",
                ReagentLotNumber: "LOT-42",
                InternationalSensitivityIndex: 1.25m,
                MeanNormalProthrombinTime: 12.5m,
                MeanNormalProthrombinTimeUnit: "seconds",
                MeasurementMethod: "Photometric",
                SourceDocument: "thromboplastin certificate"),
            CancellationToken.None);

        var profile = Assert.Single(result.Profiles);

        Assert.Equal("Thromboplastin lot 42", profile.Name);
        Assert.Equal(1.25m, profile.InternationalSensitivityIndex);
        Assert.Equal(12.5m, profile.MeanNormalProthrombinTime);
        Assert.Equal("seconds", profile.MeanNormalProthrombinTimeUnit);
        Assert.Equal("LOT-42", profile.ReagentLotNumber);
        Assert.Equal("Sysmex", profile.InstrumentManufacturer);
    }

    [Fact]
    public async Task A_ratio_is_released_only_from_an_approved_coagulation_configuration()
    {
        using var host = new ApplicationTestHost();

        await host.Sender.Send(
            new ManageCoagulationProfilesCommand(
                Name: "Thromboplastin lot 42",
                ReagentLotNumber: "LOT-42",
                InternationalSensitivityIndex: 1.25m,
                MeanNormalProthrombinTime: 12.5m,
                MeanNormalProthrombinTimeUnit: "seconds"),
            CancellationToken.None);

        var unapproved = await host.Sender.Send(
            new CalculateInternationalNormalisedRatioQuery(15m, TestData.Now, ReagentLotNumber: "LOT-42"),
            CancellationToken.None);

        Assert.Null(unapproved.Value);
        Assert.NotNull(unapproved.Problem);

        await host.Sender.Send(
            new ManageCoagulationProfilesCommand(ProfileId: 1, Approve: true, ApprovedBy: "lab.tech"),
            CancellationToken.None);

        var approved = await host.Sender.Send(
            new CalculateInternationalNormalisedRatioQuery(15m, TestData.Now, ReagentLotNumber: "LOT-42"),
            CancellationToken.None);

        Assert.Equal(1.26m, approved.Value);
        Assert.Equal(1, approved.ProfileId);
        Assert.Equal("Thromboplastin lot 42", approved.ProfileName);
        Assert.Null(approved.Problem);
    }
}
