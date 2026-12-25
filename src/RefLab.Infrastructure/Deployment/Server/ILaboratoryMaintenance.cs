namespace RefLab.Infrastructure.Deployment.Server;

/// <summary>
/// The maintenance of the laboratory database that an upgrade needs.
/// </summary>
/// <remarks>
/// <para>
/// An upgrade takes a backup of the laboratory database, proves that the
/// backup can be read, and runs the reconciliation reports of the laboratory
/// before it applies the migrations that create the unique indexes. All of
/// that is behind this seam, so that the order of the upgrade and its
/// refusals can be exercised on a build agent that has no SQL Server.
/// </para>
/// </remarks>
public interface ILaboratoryMaintenance
{
    /// <summary>
    /// Takes a backup of the laboratory database.
    /// </summary>
    /// <param name="database">The name of the database.</param>
    /// <param name="path">The path of the backup file.</param>
    /// <returns><see langword="true"/> when the backup was taken.</returns>
    bool Backup(string database, string path);

    /// <summary>
    /// Proves that a backup can be read.
    /// </summary>
    /// <param name="path">The path of the backup file.</param>
    /// <returns><see langword="true"/> when the backup is valid.</returns>
    bool VerifyBackup(string path);

    /// <summary>
    /// Runs the reconciliation reports of the laboratory.
    /// </summary>
    /// <param name="folder">The folder the reports live in.</param>
    /// <returns>What every report found.</returns>
    IReadOnlyList<ReconciliationFinding> RunReconciliationReports(string folder);
}

/// <summary>
/// What one reconciliation report found.
/// </summary>
/// <param name="Report">The name of the report.</param>
/// <param name="Rows">The rows the report returned.</param>
/// <param name="Detail">What the report says, in plain words.</param>
public sealed record ReconciliationFinding(string Report, int Rows, string Detail)
{
    /// <summary>Whether the report found rows that would stop an index.</summary>
    public bool FoundDuplicates => Rows > 0;
}
