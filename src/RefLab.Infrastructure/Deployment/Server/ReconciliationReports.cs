namespace RefLab.Infrastructure.Deployment.Server;

/// <summary>
/// The reconciliation reports of the laboratory.
/// </summary>
/// <remarks>
/// <para>
/// Every unique index of the schema is gated by its own report: the report
/// lists the rows that would stop the index from being created, and the
/// upgrade is stopped before the migration that creates it.
/// </para>
/// <para>
/// The set below is the set the laboratory carries. A report that is missing
/// gates nothing, so a missing report stops the upgrade instead of being
/// passed over.
/// </para>
/// </remarks>
public static class ReconciliationReports
{
    /// <summary>The keys of the reports of the laboratory, in order.</summary>
    public static IReadOnlyList<string> Expected { get; } = new[]
    {
        "R01",
        "R02",
        "R03",
        "R04",
        "R05",
    };
}
