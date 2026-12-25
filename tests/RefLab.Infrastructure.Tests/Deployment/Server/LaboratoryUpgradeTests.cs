using RefLab.Infrastructure.Deployment;
using RefLab.Infrastructure.Deployment.Server;
using RefLab.Infrastructure.Persistence.Seeding;
using RefLab.Infrastructure.Provisioning;

namespace RefLab.Infrastructure.Tests.Deployment.Server;

/// <summary>
/// The upgrade of an installation that already exists.
/// </summary>
/// <remarks>
/// The upgrade has to leave the laboratory exactly as it is, apart from the
/// migrations it applies: it backs the laboratory up and proves that the
/// backup can be read before it changes anything, and it stops before a
/// migration that would break a laboratory that holds duplicates.
/// </remarks>
public sealed class LaboratoryUpgradeTests : IDisposable
{
    private readonly string _root = Path.Combine(
        Path.GetTempPath(),
        "reflab-upgrade-" + Guid.NewGuid().ToString("N"));

    [Fact]
    public async Task An_installation_that_does_not_exist_is_not_upgraded()
    {
        var world = new World(_root);

        var report = await world.RunAsync();

        Assert.False(report.IsSuccessful);

        var failure = report.Steps.First(step => step.Outcome == ServerInstallationOutcome.Failed);

        Assert.Equal(LaboratoryUpgradeSteps.DetectInstallation, failure.Step);
        Assert.Empty(world.Database.AppliedMigrations);
    }

    [Fact]
    public async Task The_laboratory_is_backed_up_and_the_backup_is_verified_before_anything_is_applied()
    {
        var world = new World(_root);

        world.Installed();

        var report = await world.RunAsync();

        Assert.True(report.IsSuccessful, string.Join(" | ", report.Steps.Select(step => step.Detail)));

        Assert.Single(world.Maintenance.Backups);
        Assert.Single(world.Maintenance.Verifications);

        // The backup comes before the migrations.
        Assert.Equal(
            LaboratoryUpgradeSteps.Backup,
            report.Steps.Single(step => step.Step == LaboratoryUpgradeSteps.Backup).Step);
    }

    [Fact]
    public async Task A_backup_that_cannot_be_taken_stops_the_upgrade()
    {
        var world = new World(_root);

        world.Installed();
        world.Maintenance.BackupSucceeds = false;

        var report = await world.RunAsync();

        Assert.False(report.IsSuccessful);

        var failure = report.Steps.First(step => step.Outcome == ServerInstallationOutcome.Failed);

        Assert.Equal(LaboratoryUpgradeSteps.Backup, failure.Step);
        Assert.Empty(world.Database.AppliedMigrations);
    }

    [Fact]
    public async Task A_backup_that_cannot_be_read_stops_the_upgrade()
    {
        var world = new World(_root);

        world.Installed();
        world.Maintenance.VerificationSucceeds = false;

        var report = await world.RunAsync();

        Assert.False(report.IsSuccessful);

        var failure = report.Steps.First(step => step.Outcome == ServerInstallationOutcome.Failed);

        Assert.Equal(LaboratoryUpgradeSteps.VerifyBackup, failure.Step);
        Assert.Empty(world.Database.AppliedMigrations);
    }

    [Fact]
    public async Task A_laboratory_that_holds_duplicates_is_stopped_before_the_migrations()
    {
        var world = new World(_root);

        world.Installed();
        world.Maintenance.Findings.Add(new ReconciliationFinding("R04", 3, "the laboratory holds 3 row(s)"));

        var report = await world.RunAsync();

        Assert.False(report.IsSuccessful);

        var failure = report.Steps.First(step => step.Outcome == ServerInstallationOutcome.Failed);

        Assert.Equal(LaboratoryUpgradeSteps.Reconciliation, failure.Step);
        Assert.Contains("R04", failure.Detail, StringComparison.Ordinal);
        Assert.Empty(world.Database.AppliedMigrations);
    }

    [Fact]
    public async Task Only_the_pending_migrations_are_applied()
    {
        var world = new World(_root);

        world.Installed();
        world.Database.Pending = new[] { "20261217212909_AddPatientAgeRecordingDateAndTestUnit" };

        var report = await world.RunAsync();

        Assert.True(report.IsSuccessful, string.Join(" | ", report.Steps.Select(step => step.Detail)));

        Assert.Single(world.Database.AppliedMigrations);
        Assert.Equal("20261217212909_AddPatientAgeRecordingDateAndTestUnit", world.Database.AppliedMigrations[0]);
    }

    [Fact]
    public async Task The_catalogue_is_not_seeded_again_when_the_laboratory_holds_one()
    {
        var world = new World(_root);

        world.Installed();
        world.Database.TestsHeld = 503;

        var report = await world.RunAsync();

        Assert.True(report.IsSuccessful);

        Assert.Empty(world.Database.SeedRuns);

        var step = report.Steps.Single(s => s.Step == LaboratoryUpgradeSteps.SeedCatalogue);

        Assert.Equal(ServerInstallationOutcome.AlreadySatisfied, step.Outcome);
    }

    [Fact]
    public async Task The_catalogue_is_seeded_when_the_laboratory_holds_none()
    {
        var world = new World(_root);

        world.Installed();
        world.Database.TestsHeld = 0;

        var report = await world.RunAsync();

        Assert.True(report.IsSuccessful);

        Assert.Single(world.Database.SeedRuns);
    }

    public void Dispose()
    {
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, recursive: true);
        }

        GC.SuppressFinalize(this);
    }

    /// <summary>The world the upgrade is exercised in.</summary>
    private sealed class World
    {
        public World(string root)
        {
            Root = root;

            Directory.CreateDirectory(root);

            Options = new LaboratoryUpgradeOptions
            {
                InstallDirectory = root,
                DatabaseName = "RefLabDb",
                BackupFolder = Path.Combine(root, "backups"),
                ReconciliationFolder = Path.Combine(root, "reconciliation"),
                ReportFolder = Path.Combine(root, "deployment"),
            };
        }

        public string Root { get; }

        public LaboratoryUpgradeOptions Options { get; }

        public FakeMaintenance Maintenance { get; } = new();

        public FakeDatabase Database { get; } = new();

        public void Installed()
        {
            File.WriteAllText(
                InstallationRecordStore.PathOf(Root),
                System.Text.Json.JsonSerializer.Serialize(
                    InstallationRecord.Create(
                        InstallationRole.Server,
                        "0.2.0",
                        Root,
                        DateTimeOffset.UtcNow)));
        }

        public Task<LaboratoryUpgradeReport> RunAsync()
        {
            var orchestrator = new LaboratoryUpgradeOrchestrator(Options, Database, Maintenance);

            return orchestrator.RunAsync();
        }
    }

    /// <summary>The backup and the reconciliation reports of a scratch laboratory.</summary>
    /// <summary>
    /// A reconciliation folder that is not there stops the upgrade.
    /// </summary>
    /// <remarks>
    /// The reports are the gate of the upgrade: they are run before the
    /// migrations that create the unique indexes. A gate that is not there
    /// gates nothing, so the upgrade is stopped before the laboratory is
    /// changed.
    /// </remarks>
    [Fact]
    public async Task A_reconciliation_folder_that_does_not_exist_stops_the_upgrade()
    {
        var world = new World(_root);

        world.Installed();

        world.Maintenance.FolderExists = false;

        var report = await world.RunAsync();

        Assert.False(report.IsSuccessful, Describe(report));

        Assert.Contains(
            report.Steps,
            step => step.Step == LaboratoryUpgradeSteps.Reconciliation &&
                    step.Outcome == ServerInstallationOutcome.Failed);

        Assert.Empty(world.Database.AppliedMigrations);
    }

    /// <summary>
    /// A reconciliation report that is missing stops the upgrade.
    /// </summary>
    [Fact]
    public async Task A_reconciliation_report_that_is_missing_stops_the_upgrade()
    {
        var world = new World(_root);

        world.Installed();

        world.Maintenance.Findings.Clear();
        world.Maintenance.Findings.Add(new ReconciliationFinding("R01", 0, "no duplicate"));
        world.Maintenance.Findings.Add(new ReconciliationFinding("R02", 0, "no duplicate"));

        var report = await world.RunAsync();

        Assert.False(report.IsSuccessful, Describe(report));

        Assert.Contains(
            report.Steps,
            step => step.Step == LaboratoryUpgradeSteps.Reconciliation &&
                    step.Outcome == ServerInstallationOutcome.Failed &&
                    step.Detail.Contains("R03", StringComparison.Ordinal));

        Assert.Empty(world.Database.AppliedMigrations);
    }

    /// <summary>
    /// A laboratory that is not ready after the upgrade fails the upgrade.
    /// </summary>
    [Fact]
    public async Task A_laboratory_that_is_not_ready_fails_the_upgrade()
    {
        var world = new World(_root);

        world.Installed();

        world.Database.ReadinessReasons.Add("the laboratory holds no protected administrator account");

        var report = await world.RunAsync();

        Assert.False(report.IsSuccessful, Describe(report));

        Assert.Contains(
            report.Steps,
            step => step.Step == LaboratoryUpgradeSteps.Report &&
                    step.Outcome == ServerInstallationOutcome.Failed);
    }

    /// <summary>
    /// What the upgrade did, in one line.
    /// </summary>
    /// <param name="report">The report of the upgrade.</param>
    /// <returns>The text of every step of the upgrade.</returns>
    private static string Describe(LaboratoryUpgradeReport report) =>
        string.Join("; ", report.Steps.Select(step => step.Step + ": " + step.Detail));

    private sealed class FakeMaintenance : ILaboratoryMaintenance
    {
        public List<string> Backups { get; } = new();

        public List<string> Verifications { get; } = new();

        public List<ReconciliationFinding> Findings { get; } = new()
        {
            new ReconciliationFinding("R01", 0, "the laboratory holds no duplicate of this kind"),
            new ReconciliationFinding("R02", 0, "the laboratory holds no duplicate of this kind"),
            new ReconciliationFinding("R03", 0, "the laboratory holds no duplicate of this kind"),
            new ReconciliationFinding("R04", 0, "the laboratory holds no duplicate of this kind"),
            new ReconciliationFinding("R05", 0, "the laboratory holds no duplicate of this kind"),
        };

        public bool BackupSucceeds { get; set; } = true;

        public bool VerificationSucceeds { get; set; } = true;

        public bool Backup(string database, string path)
        {
            Backups.Add(path);

            if (!BackupSucceeds)
            {
                return false;
            }

            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);

            File.WriteAllText(path, "backup");

            return true;
        }

        public bool VerifyBackup(string path)
        {
            Verifications.Add(path);

            return VerificationSucceeds;
        }

        public bool FolderExists { get; set; } = true;

        public IReadOnlyList<ReconciliationFinding> RunReconciliationReports(string folder)
        {
            if (!FolderExists)
            {
                throw new InvalidOperationException(
                    "The folder of the reconciliation reports '" + folder + "' does not exist.");
            }

            return Findings;
        }
    }

    /// <summary>The laboratory database of a scratch installation.</summary>
    private sealed class FakeDatabase : ILaboratoryDatabase
    {
        public List<string> AppliedMigrations { get; } = new();

        public IReadOnlyList<string> Pending { get; set; } = Array.Empty<string>();

        public List<bool> SeedRuns { get; } = new();

        public int TestsHeld { get; set; } = 503;

        public bool DatabaseExists(string database) => true;

        public void CreateDatabase(string database)
        {
        }

        public bool LoginExists(string login) => true;

        public void CreateLoginWithMandatoryPasswordChange(string login, string password)
        {
        }

        public Task<IReadOnlyList<string>> AppliedMigrationsAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<string>>(AppliedMigrations.ToArray());

        public Task<IReadOnlyList<string>> PendingMigrationsAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(Pending);

        public Task<int> ApplyPendingMigrationsAsync(CancellationToken cancellationToken = default)
        {
            AppliedMigrations.AddRange(Pending);

            Pending = Array.Empty<string>();

            return Task.FromResult(AppliedMigrations.Count);
        }

        public Task<ClinicalCatalogueSeedReport> SeedCatalogueAsync(bool dryRun, CancellationToken cancellationToken = default)
        {
            SeedRuns.Add(dryRun);

            var counts = new ClinicalCatalogueCounts(503, 503, 503, 0, 0);

            return Task.FromResult(new ClinicalCatalogueSeedReport(
                counts,
                counts,
                counts,
                counts,
                counts,
                counts,
                counts,
                counts,
                Array.Empty<ClinicalSeedConflict>(),
                Array.Empty<ClinicalSeedRejection>(),
                Array.Empty<string>()));
        }

        public Task<bool> ProtectedAdministratorExistsAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(true);

        public Task<OperatorProvisioningReport> ProvisionProtectedAdministratorAsync(
            Func<string> credential,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(new OperatorProvisioningReport(true, "developer", Array.Empty<OperatorProvisioningEntry>()));

        public List<string> ReadinessReasons { get; } = new();

        public Task<LaboratoryReadiness> ReadinessAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(new LaboratoryReadiness(
                AppliedMigrations,
                Pending,
                new CatalogueCounts(TestsHeld, 1147, 70, 167, 650, 2, 0),
                true,
                ReadinessReasons));
    }
}
