using RefLab.Application.Abstractions;
using RefLab.Domain.ClinicalKnowledge;
using RefLab.Domain.Identity;

namespace RefLab.Infrastructure.Deployment;

/// <summary>
/// What the laboratory holds, counted.
/// </summary>
/// <param name="Tests">The tests of the catalogue.</param>
/// <param name="ReferenceRanges">The reference ranges of the catalogue.</param>
/// <param name="Units">The units of measurement.</param>
/// <param name="Conversions">The conversion factors.</param>
/// <param name="Abbreviations">The abbreviations.</param>
/// <param name="Constants">The groups of clinical constants.</param>
/// <param name="Outcomes">The qualitative outcomes.</param>
public sealed record CatalogueCounts(
    int Tests,
    int ReferenceRanges,
    int Units,
    int Conversions,
    int Abbreviations,
    int Constants,
    int Outcomes);

/// <summary>
/// What an installation holds, and whether it is ready to be used.
/// </summary>
/// <param name="AppliedMigrations">The migrations the laboratory holds.</param>
/// <param name="PendingMigrations">The migrations the laboratory still needs.</param>
/// <param name="Catalogue">What the laboratory holds of the catalogue.</param>
/// <param name="HasProtectedAdministrator">
/// Whether the laboratory holds the protected administrator account.
/// </param>
/// <param name="Reasons">
/// Why the installation is not ready, in plain words. An empty list means
/// that the installation is ready.
/// </param>
public sealed record LaboratoryReadiness(
    IReadOnlyList<string> AppliedMigrations,
    IReadOnlyList<string> PendingMigrations,
    CatalogueCounts Catalogue,
    bool HasProtectedAdministrator,
    IReadOnlyList<string> Reasons)
{
    /// <summary>Whether the installation is ready to be used.</summary>
    public bool IsReady => Reasons.Count == 0;
}

/// <summary>
/// Reads what an installation holds and says whether it is ready.
/// </summary>
/// <remarks>
/// <para>
/// The check is the evidence of a rehearsal: it reads the migration history
/// of the laboratory, counts what the catalogue holds, and says whether the
/// laboratory can be signed into. It reads and writes nothing, so it can be
/// run at any time and against any installation.
/// </para>
/// <para>
/// The migrations are given to the check rather than read by it, because the
/// migration history of a laboratory is read by the entity framework of the
/// provider the laboratory runs on, and the check itself has to be testable
/// against any database.
/// </para>
/// </remarks>
public static class LaboratoryReadinessCheck
{
    /// <summary>
    /// Reads what the laboratory holds.
    /// </summary>
    /// <param name="db">The laboratory database.</param>
    /// <param name="appliedMigrations">The migrations the laboratory holds.</param>
    /// <param name="pendingMigrations">The migrations the laboratory still needs.</param>
    /// <returns>The readiness of the installation.</returns>
    public static LaboratoryReadiness Check(
        IAppDbContext db,
        IReadOnlyList<string> appliedMigrations,
        IReadOnlyList<string> pendingMigrations)
    {
        ArgumentNullException.ThrowIfNull(db);
        ArgumentNullException.ThrowIfNull(appliedMigrations);
        ArgumentNullException.ThrowIfNull(pendingMigrations);

        var catalogue = new CatalogueCounts(
            db.Set<TestDefinition>().Count(),
            db.Set<ReferenceRange>().Count(),
            db.Set<TestUnit>().Count(),
            db.Set<ConversionFactor>().Count(),
            db.Set<Abbreviation>().Count(),
            db.Set<ClinicalConstant>().Count(),
            db.Set<TestOutcome>().Count());

        // The name of the operator is read from the database and the rule is
        // applied to it here: the rule of the protected account is a rule of
        // the domain and not one the database can be asked to evaluate.
        var hasAdministrator = db.Set<Operator>()
            .Select(@operator => @operator.Name)
            .ToArray()
            .Any(ProtectedAccountPolicy.IsProtectedName);

        var reasons = new List<string>();

        if (pendingMigrations.Count > 0)
        {
            reasons.Add(
                pendingMigrations.Count + " migration(s) are pending: " +
                string.Join(", ", pendingMigrations) +
                ". The schema of the laboratory is not the schema of this build.");
        }

        if (catalogue.Tests == 0)
        {
            reasons.Add(
                "The clinical catalogue has not been seeded: the laboratory holds no test, and nothing can be ordered.");
        }

        if (!hasAdministrator)
        {
            reasons.Add(
                "The laboratory holds no protected administrator account, and nobody can sign in to it.");
        }

        return new LaboratoryReadiness(
            appliedMigrations,
            pendingMigrations,
            catalogue,
            hasAdministrator,
            reasons);
    }
}
