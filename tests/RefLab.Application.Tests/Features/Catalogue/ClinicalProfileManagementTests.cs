using RefLab.Application.Common;
using RefLab.Application.Features.Catalogue;
using RefLab.Application.Tests.Fakes;
using RefLab.Domain.ClinicalKnowledge;
using RefLab.Domain.Enums;

namespace RefLab.Application.Tests.Features.Catalogue;

/// <summary>
/// The clinical-knowledge catalogues create and amend their records.
/// </summary>
/// <remarks>
/// The in-memory store of this test project cannot reproduce the defect that
/// hid in the profile handlers: it appends an entity that is marked as
/// modified and that it has never stored, where the real Entity Framework
/// Core context issues an update against a row that was never inserted. The
/// proof that the defect is gone therefore lives in the integration suite,
/// which writes through the real context.
/// </remarks>
public class ClinicalProfileManagementTests
{
    [Fact]
    public async Task A_haematocrit_configuration_is_created()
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
        Assert.Equal(CatalogueReviewState.Unreviewed, profile.ReviewState);

        Assert.Single(host.Db.Items<HaematocritProfile>());
    }

    [Fact]
    public async Task An_existing_haematocrit_configuration_is_updated()
    {
        using var host = new ApplicationTestHost();

        await host.Sender.Send(
            new ManageHaematocritProfilesCommand(
                Name: "Derived from the haemoglobin",
                Method: HaematocritMethodKind.DerivedFromHaemoglobin,
                HaemoglobinMultiplier: 3.3m),
            CancellationToken.None);

        var result = await host.Sender.Send(
            new ManageHaematocritProfilesCommand(
                ProfileId: 1,
                Approve: true,
                ApprovedBy: "lab.tech"),
            CancellationToken.None);

        var profile = Assert.Single(result.Profiles);

        Assert.Equal(CatalogueReviewState.Approved, profile.ReviewState);

        // The configuration is amended, never added a second time.
        Assert.Single(host.Db.Items<HaematocritProfile>());
    }

    [Fact]
    public async Task A_coagulation_configuration_is_created_and_updated()
    {
        using var host = new ApplicationTestHost();

        var created = await host.Sender.Send(
            new ManageCoagulationProfilesCommand(
                Name: "Thromboplastin lot 42",
                ReagentLotNumber: "LOT-42",
                InternationalSensitivityIndex: 1.25m,
                MeanNormalProthrombinTime: 12.5m,
                MeanNormalProthrombinTimeUnit: "seconds"),
            CancellationToken.None);

        Assert.Equal("Thromboplastin lot 42", Assert.Single(created.Profiles).Name);

        var updated = await host.Sender.Send(
            new ManageCoagulationProfilesCommand(
                ProfileId: 1,
                Approve: true,
                ApprovedBy: "lab.tech"),
            CancellationToken.None);

        Assert.Equal(CatalogueReviewState.Approved, Assert.Single(updated.Profiles).ReviewState);
        Assert.Single(host.Db.Items<CoagulationProfile>());
    }

    [Fact]
    public async Task A_haematocrit_configuration_without_a_name_is_refused()
    {
        using var host = new ApplicationTestHost();

        await Assert.ThrowsAsync<RequestValidationException>(() =>
            host.Sender.Send(
                new ManageHaematocritProfilesCommand(Method: HaematocritMethodKind.DerivedFromHaemoglobin),
                CancellationToken.None));

        Assert.Empty(host.Db.Items<HaematocritProfile>());
    }

    [Fact]
    public async Task A_haematocrit_configuration_without_a_method_is_refused()
    {
        using var host = new ApplicationTestHost();

        await Assert.ThrowsAsync<RequestValidationException>(() =>
            host.Sender.Send(
                new ManageHaematocritProfilesCommand(Name: "Without a method"),
                CancellationToken.None));

        Assert.Empty(host.Db.Items<HaematocritProfile>());
    }

    [Fact]
    public async Task A_coagulation_configuration_without_a_name_is_refused()
    {
        using var host = new ApplicationTestHost();

        await Assert.ThrowsAsync<RequestValidationException>(() =>
            host.Sender.Send(
                new ManageCoagulationProfilesCommand(ReagentLotNumber: "LOT-42"),
                CancellationToken.None));

        Assert.Empty(host.Db.Items<CoagulationProfile>());
    }

    [Fact]
    public async Task An_outcome_without_a_wording_is_refused()
    {
        using var host = new ApplicationTestHost();

        await Assert.ThrowsAsync<RequestValidationException>(() =>
            host.Sender.Send(
                new ManageTestOutcomesCommand(56),
                CancellationToken.None));

        Assert.Empty(host.Db.Items<TestOutcome>());
    }

    [Fact]
    public async Task An_outcome_of_an_unknown_test_code_is_refused()
    {
        using var host = new ApplicationTestHost();

        await Assert.ThrowsAsync<RequestValidationException>(() =>
            host.Sender.Send(
                new ManageTestOutcomesCommand(0, OutcomeText: "Positive"),
                CancellationToken.None));

        Assert.Empty(host.Db.Items<TestOutcome>());
    }

    [Fact]
    public async Task An_approval_without_the_name_of_the_approver_is_refused()
    {
        using var host = new ApplicationTestHost();

        await host.Sender.Send(
            new ManageHaematocritProfilesCommand(
                Name: "Derived from the haemoglobin",
                Method: HaematocritMethodKind.DerivedFromHaemoglobin,
                HaemoglobinMultiplier: 3.3m),
            CancellationToken.None);

        await Assert.ThrowsAsync<RequestValidationException>(() =>
            host.Sender.Send(
                new ManageHaematocritProfilesCommand(ProfileId: 1, Approve: true),
                CancellationToken.None));
    }
}
