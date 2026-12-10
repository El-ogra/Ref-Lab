using RefLab.Application.Features.Catalogue;
using RefLab.Domain.ClinicalKnowledge;
using RefLab.Domain.Enums;
using RefLab.Integration.Tests.Integration;

namespace RefLab.Integration.Tests.ClinicalSafety;

/// <summary>
/// The clinical-knowledge catalogues create and amend their rows through the
/// real Entity Framework Core context.
/// </summary>
/// <remarks>
/// <para>
/// The profile handlers used to add a new configuration and then mark it as
/// modified, which turns the insert into an update against a row that was
/// never written. The in-memory store of the application test project cannot
/// reproduce that, because it appends an entity it has never stored instead
/// of issuing an update. The defect is therefore proven here, against the
/// real context and the real schema.
/// </para>
/// <para>
/// Every value used here is synthetic.
/// </para>
/// </remarks>
public sealed class ClinicalProfileCreationTests : IClassFixture<IntegrationTestHostFixture>
{
    private readonly IntegrationTestHostFixture _fixture;

    /// <summary>Initialises a new test class.</summary>
    /// <param name="fixture">The fixture that stands up the application.</param>
    public ClinicalProfileCreationTests(IntegrationTestHostFixture fixture)
    {
        _fixture = fixture;
    }

    /// <summary>The host under test.</summary>
    private IntegrationTestHost Host => _fixture.Host;

    /// <summary>
    /// A haematocrit configuration is created and the row is written.
    /// </summary>
    [Fact]
    public async Task A_haematocrit_configuration_is_created_through_the_real_context()
    {
        Host.EstablishSession(_fixture.OperatorId);

        var name = $"SYNTHETIC haematocrit {SyntheticData.Unique()}";

        var result = await Host.Mediator.Send(new ManageHaematocritProfilesCommand(
            Name: name,
            Method: HaematocritMethodKind.DerivedFromHaemoglobin,
            HaemoglobinMultiplier: 3.3m,
            MultiplierUnit: "ratio",
            SourceDocument: "synthetic method sheet"));

        // The class shares one database, so the configuration is picked out
        // of the catalogue by its own name.
        var profile = result.Profiles.Single(candidate => candidate.Name == name);

        Assert.Equal(HaematocritMethodKind.DerivedFromHaemoglobin, profile.Method);

        // The row is in the database, and it is one row.
        var stored = Host.ReadOne<HaematocritProfile>(candidate => candidate.Id == profile.Id);

        Assert.NotNull(stored);
        Assert.Equal(name, stored!.Name);
        Assert.Equal(3.3m, stored.HaemoglobinMultiplier);
        Assert.Equal(CatalogueReviewState.Unreviewed, stored.ReviewState);
    }

    /// <summary>
    /// A coagulation configuration is created and the row is written.
    /// </summary>
    [Fact]
    public async Task A_coagulation_configuration_is_created_through_the_real_context()
    {
        Host.EstablishSession(_fixture.OperatorId);

        var name = $"SYNTHETIC coagulation {SyntheticData.Unique()}";

        var result = await Host.Mediator.Send(new ManageCoagulationProfilesCommand(
            Name: name,
            ReagentLotNumber: $"LOT-{SyntheticData.Unique()}",
            InternationalSensitivityIndex: 1.25m,
            MeanNormalProthrombinTime: 12.5m,
            MeanNormalProthrombinTimeUnit: "seconds"));

        var profile = result.Profiles.Single(candidate => candidate.Name == name);

        var stored = Host.ReadOne<CoagulationProfile>(candidate => candidate.Id == profile.Id);

        Assert.NotNull(stored);
        Assert.Equal(name, stored!.Name);
        Assert.Equal(1.25m, stored.InternationalSensitivityIndex);
    }

    /// <summary>
    /// An existing configuration is amended through the real context.
    /// </summary>
    [Fact]
    public async Task An_existing_configuration_is_updated_through_the_real_context()
    {
        Host.EstablishSession(_fixture.OperatorId);

        var name = $"SYNTHETIC haematocrit {SyntheticData.Unique()}";

        var created = await Host.Mediator.Send(new ManageHaematocritProfilesCommand(
            Name: name,
            Method: HaematocritMethodKind.DerivedFromHaemoglobin,
            HaemoglobinMultiplier: 3.3m));

        var profile = created.Profiles.Single(candidate => candidate.Name == name);

        var approved = await Host.Mediator.Send(new ManageHaematocritProfilesCommand(
            ProfileId: profile.Id,
            Approve: true,
            ApprovedBy: "synthetic.operator"));

        Assert.Equal(
            CatalogueReviewState.Approved,
            approved.Profiles.Single(candidate => candidate.Id == profile.Id).ReviewState);

        var stored = Host.ReadOne<HaematocritProfile>(candidate => candidate.Id == profile.Id);

        Assert.NotNull(stored);
        Assert.Equal(CatalogueReviewState.Approved, stored!.ReviewState);
        Assert.Equal("synthetic.operator", stored.ApprovedBy);

        // The amendment did not create a second row.
        Assert.Single(Host.ReadAll<HaematocritProfile>(), candidate => candidate.Id == profile.Id);
    }

    /// <summary>
    /// The outcome vocabulary is created through the real context.
    /// </summary>
    [Fact]
    public async Task An_outcome_is_created_through_the_real_context()
    {
        Host.EstablishSession(_fixture.OperatorId);

        var testCode = 7000 + Random.Shared.Next(1000);

        var result = await Host.Mediator.Send(new ManageTestOutcomesCommand(
            testCode,
            OutcomeText: "SYNTHETIC Reactive",
            Classification: OutcomeClassification.Abnormal,
            DisplayOrder: 1));

        var outcome = result.Outcomes.Single(candidate => candidate.OutcomeText == "SYNTHETIC Reactive");

        Assert.Equal(OutcomeClassification.Abnormal, outcome.Classification);

        var stored = Host.ReadOne<TestOutcome>(candidate => candidate.Id == outcome.Id);

        Assert.NotNull(stored);
        Assert.Equal("SYNTHETIC Reactive", stored!.OutcomeText);
    }
}
