using RefLab.Infrastructure.Configuration;

namespace RefLab.Infrastructure.Deployment.Server;

/// <summary>
/// What the upgrade of an installation needs to know.
/// </summary>
public sealed record LaboratoryUpgradeOptions
{
    /// <summary>The folder the application was installed into.</summary>
    public string InstallDirectory { get; init; } = string.Empty;

    /// <summary>The name of the laboratory database.</summary>
    public string DatabaseName { get; init; } = WorkstationConfiguration.DefaultLaboratoryDatabase;

    /// <summary>The folder the backup of the laboratory is written to.</summary>
    public string BackupFolder { get; init; } = string.Empty;

    /// <summary>
    /// The folder the reconciliation reports of the laboratory live in.
    /// </summary>
    public string ReconciliationFolder { get; init; } = string.Empty;

    /// <summary>The folder the reports of the upgrade are written to.</summary>
    public string ReportFolder { get; init; } = string.Empty;
}

/// <summary>
/// The outcome of one step of the upgrade.
/// </summary>
/// <param name="Step">The key of the step.</param>
/// <param name="Title">What the step was.</param>
/// <param name="Outcome">What the step did.</param>
/// <param name="Detail">What the step did, in plain words.</param>
public sealed record LaboratoryUpgradeStepResult(
    string Step,
    string Title,
    ServerInstallationOutcome Outcome,
    string Detail);

/// <summary>
/// The report of an upgrade.
/// </summary>
/// <param name="Steps">The steps of the upgrade.</param>
public sealed record LaboratoryUpgradeReport(IReadOnlyList<LaboratoryUpgradeStepResult> Steps)
{
    /// <summary>Whether every step of the upgrade succeeded.</summary>
    public bool IsSuccessful => Steps.All(step => step.Outcome != ServerInstallationOutcome.Failed);
}

/// <summary>
/// The steps of the upgrade of an installation.
/// </summary>
public static class LaboratoryUpgradeSteps
{
    /// <summary>The installation is recognised.</summary>
    public const string DetectInstallation = "detect-installation";

    /// <summary>The laboratory database is backed up.</summary>
    public const string Backup = "backup";

    /// <summary>The backup is verified.</summary>
    public const string VerifyBackup = "verify-backup";

    /// <summary>The reconciliation reports of the laboratory are run.</summary>
    public const string Reconciliation = "reconciliation";

    /// <summary>The pending migrations of the schema are applied.</summary>
    public const string ApplySchema = "apply-schema";

    /// <summary>The clinical catalogue is seeded, when it is empty.</summary>
    public const string SeedCatalogue = "seed-catalogue";

    /// <summary>The report of the upgrade is written.</summary>
    public const string Report = "report";

    /// <summary>The steps of the upgrade, in the order they are carried out.</summary>
    public static IReadOnlyList<string> All { get; } = new[]
    {
        DetectInstallation,
        Backup,
        VerifyBackup,
        Reconciliation,
        ApplySchema,
        SeedCatalogue,
        Report,
    };

    /// <summary>The title of a step, as the report carries it.</summary>
    /// <param name="step">The key of the step.</param>
    /// <returns>The title of the step.</returns>
    public static string TitleOf(string step) => step switch
    {
        DetectInstallation => "The installation was recognised",
        Backup => "The laboratory database was backed up",
        VerifyBackup => "The backup was verified",
        Reconciliation => "The reconciliation reports of the laboratory were run",
        ApplySchema => "The pending migrations were applied",
        SeedCatalogue => "The clinical catalogue was seeded",
        Report => "The report of the upgrade was written",
        _ => step,
    };
}

/// <summary>
/// Upgrades an installation that already exists.
/// </summary>
/// <remarks>
/// <para>
/// The upgrade leaves everything else exactly as it is. It recognises the
/// installation, backs the laboratory database up and proves that the backup
/// can be read <b>before</b> it changes anything, runs the reconciliation
/// reports of the laboratory before the migrations that create the unique
/// indexes, applies only the migrations the database itself reports as
/// pending, and seeds the clinical catalogue only when the laboratory holds
/// none.
/// </para>
/// <para>
/// A step that cannot be carried out stops the upgrade: an upgrade that
/// cannot be backed up, or a laboratory that holds duplicates, is a
/// laboratory the owner has to look at, not one to carry on with.
/// </para>
/// </remarks>
public sealed class LaboratoryUpgradeOrchestrator
{
    private readonly LaboratoryUpgradeOptions _options;
    private readonly ILaboratoryDatabase _database;
    private readonly ILaboratoryMaintenance _maintenance;
    private readonly InstallationLog? _log;

    /// <summary>Initialises a new orchestrator.</summary>
    /// <param name="options">What the upgrade needs to know.</param>
    /// <param name="database">The laboratory database.</param>
    /// <param name="maintenance">The backup and the reconciliation reports.</param>
    /// <param name="log">The log of the installation, when there is one.</param>
    public LaboratoryUpgradeOrchestrator(
        LaboratoryUpgradeOptions options,
        ILaboratoryDatabase database,
        ILaboratoryMaintenance maintenance,
        InstallationLog? log = null)
    {
        _options = options ?? throw new ArgumentNullException(nameof(options));
        _database = database ?? throw new ArgumentNullException(nameof(database));
        _maintenance = maintenance ?? throw new ArgumentNullException(nameof(maintenance));
        _log = log;
    }

    /// <summary>
    /// Carries the upgrade out.
    /// </summary>
    /// <param name="cancellationToken">The token of the operation.</param>
    /// <returns>The report of the upgrade.</returns>
    public async Task<LaboratoryUpgradeReport> RunAsync(CancellationToken cancellationToken = default)
    {
        var results = new List<LaboratoryUpgradeStepResult>();

        foreach (var step in LaboratoryUpgradeSteps.All)
        {
            var result = await RunStepAsync(step, cancellationToken).ConfigureAwait(false);

            results.Add(result);

            Log(result);

            if (result.Outcome != ServerInstallationOutcome.Failed)
            {
                continue;
            }

            foreach (var remaining in LaboratoryUpgradeSteps.All.Skip(results.Count))
            {
                results.Add(new LaboratoryUpgradeStepResult(
                    remaining,
                    LaboratoryUpgradeSteps.TitleOf(remaining),
                    ServerInstallationOutcome.Skipped,
                    "The upgrade stopped at the step that failed."));
            }

            break;
        }

        return new LaboratoryUpgradeReport(results);
    }

    /// <summary>
    /// Carries one step out.
    /// </summary>
    private async Task<LaboratoryUpgradeStepResult> RunStepAsync(
        string step,
        CancellationToken cancellationToken)
    {
        try
        {
            return step switch
            {
                LaboratoryUpgradeSteps.DetectInstallation => DetectInstallation(),
                LaboratoryUpgradeSteps.Backup => Backup(),
                LaboratoryUpgradeSteps.VerifyBackup => VerifyBackup(),
                LaboratoryUpgradeSteps.Reconciliation => Reconciliation(),
                LaboratoryUpgradeSteps.ApplySchema => await ApplySchemaAsync(cancellationToken).ConfigureAwait(false),
                LaboratoryUpgradeSteps.SeedCatalogue => await SeedCatalogueAsync(cancellationToken).ConfigureAwait(false),
                LaboratoryUpgradeSteps.Report => await ReportAsync(cancellationToken).ConfigureAwait(false),
                _ => new LaboratoryUpgradeStepResult(
                    step,
                    LaboratoryUpgradeSteps.TitleOf(step),
                    ServerInstallationOutcome.Failed,
                    "The step is not a step of the upgrade."),
            };
        }
        catch (Exception exception)
        {
            return new LaboratoryUpgradeStepResult(
                step,
                LaboratoryUpgradeSteps.TitleOf(step),
                ServerInstallationOutcome.Failed,
                exception.Message);
        }
    }

    /// <summary>
    /// The installation is recognised.
    /// </summary>
    private LaboratoryUpgradeStepResult DetectInstallation()
    {
        var record = InstallationRecordStore.Read(InstallationRecordStore.PathOf(_options.InstallDirectory));

        if (record is null)
        {
            throw new InvalidOperationException(
                "There is no installation of the laboratory on this machine, so there is nothing to upgrade. "
                + "Run the installer with --role server first.");
        }

        return Completed(
            LaboratoryUpgradeSteps.DetectInstallation,
            "The installation was found: the machine is the " +
            InstallationRoleParser.Describe(record.Role) + " of the laboratory.");
    }

    /// <summary>
    /// The laboratory database is backed up.
    /// </summary>
    private LaboratoryUpgradeStepResult Backup()
    {
        if (string.IsNullOrWhiteSpace(_options.BackupFolder))
        {
            throw new InvalidOperationException(
                "The folder of the backup was not named, so the laboratory was not changed. "
                + "Name the folder the backup is written to and run the upgrade again.");
        }

        var path = Path.Combine(
            _options.BackupFolder,
            _options.DatabaseName + "_" + DateTimeOffset.Now.ToString("yyyyMMdd_HHmm") + ".bak");

        if (!_maintenance.Backup(_options.DatabaseName, path))
        {
            throw new InvalidOperationException(
                "The backup of the laboratory database failed. Nothing was changed.");
        }

        return Completed(
            LaboratoryUpgradeSteps.Backup,
            "The laboratory database was backed up to '" + path + "'.");
    }

    /// <summary>
    /// The backup is verified.
    /// </summary>
    private LaboratoryUpgradeStepResult VerifyBackup()
    {
        var path = LatestBackupOf(_options.BackupFolder);

        if (path is null)
        {
            throw new InvalidOperationException(
                "No backup of the laboratory database was found, so the laboratory was not changed.");
        }

        if (!_maintenance.VerifyBackup(path))
        {
            throw new InvalidOperationException(
                "The backup of the laboratory database could not be read, so the laboratory was not changed. "
                + "The backup is a file, not yet a backup.");
        }

        return Completed(
            LaboratoryUpgradeSteps.VerifyBackup,
            "The backup '" + path + "' was verified and can be read.");
    }

    /// <summary>
    /// The reconciliation reports of the laboratory are run.
    /// </summary>
    /// <remarks>
    /// The reports are the gate of the upgrade: a laboratory that holds
    /// duplicates is stopped before the migration that creates the unique
    /// index breaks it, and the report names the rows.
    /// </remarks>
    private LaboratoryUpgradeStepResult Reconciliation()
    {
        var findings = _maintenance.RunReconciliationReports(_options.ReconciliationFolder);

        var run = findings.Select(finding => finding.Report).ToArray();

        var missing = ReconciliationReports.Expected
            .Where(expected => !run.Contains(expected, StringComparer.Ordinal))
            .ToArray();

        if (missing.Length > 0)
        {
            throw new InvalidOperationException(
                "The reconciliation report(s) " + string.Join(", ", missing) + " were not found in '" +
                _options.ReconciliationFolder + "', so the laboratory was not changed. Every unique index is "
                + "gated by its own report, and a report that is missing cannot gate anything.");
        }

        var duplicates = findings.Where(finding => finding.FoundDuplicates).ToArray();

        if (duplicates.Length > 0)
        {
            throw new InvalidOperationException(
                "The laboratory holds rows that would stop a unique index from being created: " +
                string.Join("; ", duplicates.Select(finding => finding.Report + " — " + finding.Detail)) +
                ". Nothing was changed.");
        }

        return Completed(
            LaboratoryUpgradeSteps.Reconciliation,
            "The reconciliation reports were run and none of them found a duplicate: " +
            string.Join("; ", findings.Select(finding => finding.Report)));
    }

    /// <summary>
    /// The pending migrations of the schema are applied.
    /// </summary>
    private async Task<LaboratoryUpgradeStepResult> ApplySchemaAsync(CancellationToken cancellationToken)
    {
        var pending = await _database.PendingMigrationsAsync(cancellationToken).ConfigureAwait(false);

        if (pending.Count == 0)
        {
            return AlreadySatisfied(
                LaboratoryUpgradeSteps.ApplySchema,
                "The schema of the laboratory is already the schema of this build. Nothing was applied.");
        }

        var applied = await _database.ApplyPendingMigrationsAsync(cancellationToken).ConfigureAwait(false);

        return Completed(
            LaboratoryUpgradeSteps.ApplySchema,
            applied + " migration(s) were applied: " + string.Join(", ", pending) + ".");
    }

    /// <summary>
    /// The clinical catalogue is seeded, when the laboratory holds none.
    /// </summary>
    private async Task<LaboratoryUpgradeStepResult> SeedCatalogueAsync(CancellationToken cancellationToken)
    {
        var readiness = await _database.ReadinessAsync(cancellationToken).ConfigureAwait(false);

        if (readiness.Catalogue.Tests > 0)
        {
            return AlreadySatisfied(
                LaboratoryUpgradeSteps.SeedCatalogue,
                "The laboratory already holds the clinical catalogue (" + readiness.Catalogue.Tests +
                " tests). It was not seeded again.");
        }

        var applied = await _database.SeedCatalogueAsync(dryRun: false, cancellationToken).ConfigureAwait(false);

        return Completed(
            LaboratoryUpgradeSteps.SeedCatalogue,
            "The clinical catalogue was written: " + applied.Tests.Seeded + " test(s) and " +
            applied.ReferenceRanges.Seeded + " reference range(s).");
    }

    /// <summary>
    /// The report of the upgrade is written.
    /// </summary>
    private async Task<LaboratoryUpgradeStepResult> ReportAsync(CancellationToken cancellationToken)
    {
        var readiness = await _database.ReadinessAsync(cancellationToken).ConfigureAwait(false);

        if (!string.IsNullOrWhiteSpace(_options.ReportFolder))
        {
            Directory.CreateDirectory(_options.ReportFolder);

            File.WriteAllText(
                Path.Combine(_options.ReportFolder, "upgrade-report.txt"),
                LaboratoryReadinessReport.Describe(readiness),
                new System.Text.UTF8Encoding(false));
        }

        var detail = readiness.IsReady
            ? "The laboratory is ready after the upgrade."
            : "The laboratory is not ready after the upgrade: " + string.Join(" ", readiness.Reasons);

        if (!readiness.IsReady)
        {
            // The result of the readiness check is reviewed: a laboratory
            // that is not ready is a failure of the upgrade, and the run
            // says so instead of reporting a success.
            return new LaboratoryUpgradeStepResult(
                LaboratoryUpgradeSteps.Report,
                LaboratoryUpgradeSteps.TitleOf(LaboratoryUpgradeSteps.Report),
                ServerInstallationOutcome.Failed,
                detail);
        }

        return Completed(LaboratoryUpgradeSteps.Report, detail);
    }

    /// <summary>
    /// The most recent backup of the laboratory.
    /// </summary>
    private string? LatestBackupOf(string folder)
    {
        if (string.IsNullOrWhiteSpace(folder) || !Directory.Exists(folder))
        {
            return null;
        }

        return Directory
            .EnumerateFiles(folder, _options.DatabaseName + "_*.bak", SearchOption.TopDirectoryOnly)
            .OrderByDescending(path => path, StringComparer.Ordinal)
            .FirstOrDefault();
    }

    private LaboratoryUpgradeStepResult Completed(string step, string detail) =>
        new(step, LaboratoryUpgradeSteps.TitleOf(step), ServerInstallationOutcome.Completed, detail);

    private LaboratoryUpgradeStepResult AlreadySatisfied(string step, string detail) =>
        new(step, LaboratoryUpgradeSteps.TitleOf(step), ServerInstallationOutcome.AlreadySatisfied, detail);

    private void Log(LaboratoryUpgradeStepResult result)
    {
        if (result.Outcome == ServerInstallationOutcome.Failed)
        {
            _log?.Failure(result.Step, result.Detail);

            return;
        }

        _log?.Step(result.Step, result.Detail);
    }
}
