using RefLab.Domain.ClinicalKnowledge;
using RefLab.Domain.Identity;
using RefLab.Infrastructure.Deployment;
using RefLab.Infrastructure.Persistence;
using RefLab.Infrastructure.Tests.Persistence;

namespace RefLab.Infrastructure.Tests.Deployment;

/// <summary>
/// The readiness of an installation: what it holds and whether it can be
/// used.
/// </summary>
public sealed class LaboratoryReadinessTests
{
    [Fact]
    public async Task An_installation_that_holds_everything_is_ready()
    {
        using var database = new SqliteTestDatabase();
        using var context = database.CreateContext();

        await SeedAsync(context, withCatalogue: true, withAdministrator: true);

        var readiness = LaboratoryReadinessCheck.Check(
            context,
            new[] { "20261110103458_InitialCreate" },
            Array.Empty<string>());

        Assert.True(readiness.IsReady);
        Assert.Empty(readiness.Reasons);
        Assert.Equal(1, readiness.Catalogue.Tests);
        Assert.True(readiness.HasProtectedAdministrator);
    }

    [Fact]
    public async Task An_installation_with_a_pending_migration_is_not_ready()
    {
        using var database = new SqliteTestDatabase();
        using var context = database.CreateContext();

        await SeedAsync(context, withCatalogue: true, withAdministrator: true);

        var readiness = LaboratoryReadinessCheck.Check(
            context,
            new[] { "20261110103458_InitialCreate" },
            new[] { "20261217212909_AddPatientAgeRecordingDateAndTestUnit" });

        Assert.False(readiness.IsReady);
        Assert.Contains(
            readiness.Reasons,
            reason => reason.Contains("20261217212909_AddPatientAgeRecordingDateAndTestUnit", StringComparison.Ordinal));
    }

    [Fact]
    public async Task An_installation_without_the_catalogue_is_not_ready()
    {
        using var database = new SqliteTestDatabase();
        using var context = database.CreateContext();

        await SeedAsync(context, withCatalogue: false, withAdministrator: true);

        var readiness = LaboratoryReadinessCheck.Check(
            context,
            Array.Empty<string>(),
            Array.Empty<string>());

        Assert.False(readiness.IsReady);
        Assert.Contains(
            readiness.Reasons,
            reason => reason.Contains("catalogue", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task An_installation_without_an_administrator_is_not_ready()
    {
        using var database = new SqliteTestDatabase();
        using var context = database.CreateContext();

        await SeedAsync(context, withCatalogue: true, withAdministrator: false);

        var readiness = LaboratoryReadinessCheck.Check(
            context,
            Array.Empty<string>(),
            Array.Empty<string>());

        Assert.False(readiness.IsReady);
        Assert.Contains(
            readiness.Reasons,
            reason => reason.Contains("administrator", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task The_report_states_what_the_laboratory_holds_and_what_it_needs()
    {
        using var database = new SqliteTestDatabase();
        using var context = database.CreateContext();

        await SeedAsync(context, withCatalogue: true, withAdministrator: false);

        var readiness = LaboratoryReadinessCheck.Check(
            context,
            new[] { "20261110103458_InitialCreate" },
            new[] { "20261217212909_AddPatientAgeRecordingDateAndTestUnit" });

        var report = LaboratoryReadinessReport.Describe(readiness);

        Assert.Contains("Ref Lab", report, StringComparison.Ordinal);
        Assert.Contains("Migrations applied : 1", report, StringComparison.Ordinal);
        Assert.Contains("Migrations pending : 1", report, StringComparison.Ordinal);
        Assert.Contains("Tests           : 1", report, StringComparison.Ordinal);
        Assert.Contains("Protected administrator account : absent", report, StringComparison.Ordinal);
        Assert.Contains("not ready", report, StringComparison.Ordinal);
    }

    private static async Task SeedAsync(
        RefLabDbContext context,
        bool withCatalogue,
        bool withAdministrator)
    {
        if (withCatalogue)
        {
            context.TestDefinitions.Add(
                TestDefinition.Create(1, "Glucose", "GLU", 1, 1));
        }

        if (withAdministrator)
        {
            context.Operators.Add(
                Operator.Create(
                    1,
                    ProtectedAccountPolicy.ProtectedOperatorName,
                    "a-stored-password-hash"));
        }

        await context.SaveChangesAsync();
    }
}
