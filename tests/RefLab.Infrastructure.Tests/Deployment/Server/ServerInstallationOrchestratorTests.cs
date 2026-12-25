using RefLab.Infrastructure.Deployment;
using RefLab.Infrastructure.Deployment.Server;
using RefLab.Infrastructure.Persistence.Seeding;
using RefLab.Infrastructure.Provisioning;

namespace RefLab.Infrastructure.Tests.Deployment.Server;

/// <summary>
/// The server role of the installer.
/// </summary>
/// <remarks>
/// <para>
/// The role turns a clean Windows machine into the laboratory server. Every
/// change it makes to the machine is behind a seam, so the role itself is
/// exercised here on a build agent that is not Windows: the checks below are
/// the evidence that the fourteen steps are carried out, that every one of
/// them is re-runnable, that the firewall of the laboratory is scoped to the
/// network of the laboratory, and that no credential of the laboratory is
/// written anywhere.
/// </para>
/// <para>
/// The silent installation of the engine, the behaviour of the firewall of
/// Windows and the behaviour of SQL Server itself cannot be exercised here;
/// they are rehearsed by the owner on a clean machine (P10-08).
/// </para>
/// </remarks>
public sealed class ServerInstallationOrchestratorTests : IDisposable
{
    private readonly string _root = Path.Combine(
        Path.GetTempPath(),
        "reflab-server-role-" + Guid.NewGuid().ToString("N"));

    [Fact]
    public async Task The_role_carries_out_its_fourteen_steps()
    {
        using var world = new World(_root);

        var report = await world.RunAsync();

        Assert.Equal(14, report.Steps.Count);
        Assert.True(report.IsSuccessful, report.Describe());
        Assert.Equal(14, ServerInstallationSteps.All.Count);
    }

    /// <summary>
    /// A repeated run changes nothing.
    /// </summary>
    [Fact]
    public async Task A_repeated_run_changes_nothing()
    {
        using var world = new World(_root);

        await world.RunAsync();

        var migrationsAfterTheFirstRun = world.Database.AppliedMigrations.Count;
        var seedsAfterTheFirstRun = world.Database.SeedRuns.Count(s => !s);
        var provisioningsAfterTheFirstRun = world.Database.Provisionings.Count;

        var second = await world.RunAsync();

        Assert.True(second.IsSuccessful, second.Describe());

        // The step that checks the machine always runs, and the step that
        // writes the installation record and the reports always writes
        // them: both change nothing, and both are excluded from the check
        // of the steps that were already satisfied.
        Assert.All(
            second.Steps.Where(step =>
                step.Step != ServerInstallationSteps.Prerequisites &&
                step.Step != ServerInstallationSteps.Finalise),
            step => Assert.Equal(ServerInstallationOutcome.AlreadySatisfied, step.Outcome));

        Assert.Equal(migrationsAfterTheFirstRun, world.Database.AppliedMigrations.Count);

        // The dry run of the catalogue always runs, because it writes
        // nothing and it is the report the owner reads; the catalogue
        // itself is written once.
        Assert.Equal(seedsAfterTheFirstRun, world.Database.SeedRuns.Count(s => !s));
        Assert.Equal(provisioningsAfterTheFirstRun, world.Database.Provisionings.Count);
    }

    /// <summary>
    /// The firewall of the laboratory is scoped to the network of the
    /// laboratory.
    /// </summary>
    [Fact]
    public async Task The_firewall_is_opened_to_the_laboratory_network_alone()
    {
        using var world = new World(_root);

        await world.RunAsync();

        Assert.Equal(2, world.Firewall.Rules.Count);

        Assert.Contains(world.Firewall.Rules, rule =>
            rule.Protocol == "TCP" && rule.LocalPort == 1433 && rule.RemoteNetwork == "192.168.10.0/24");

        Assert.Contains(world.Firewall.Rules, rule =>
            rule.Protocol == "UDP" && rule.LocalPort == 1434 && rule.RemoteNetwork == "192.168.10.0/24");

        // The rule is never opened to every network.
        Assert.DoesNotContain(world.Firewall.Rules, rule => rule.RemoteNetwork == "any");
    }

    /// <summary>
    /// A run that does not name the network of the laboratory opens no port.
    /// </summary>
    [Fact]
    public async Task A_run_that_does_not_name_the_network_of_the_laboratory_opens_no_port()
    {
        using var world = new World(_root, network: string.Empty);

        var report = await world.RunAsync();

        Assert.False(report.IsSuccessful);
        Assert.Empty(world.Firewall.Rules);

        var failure = report.Failures.Single();

        // The network of the laboratory is required before anything is
        // changed on the machine, so the run is refused at the first step.
        Assert.Equal(ServerInstallationSteps.Prerequisites, failure.Step);
        Assert.Contains("network of the laboratory", failure.Detail, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// The credential of the SQL administration login is shown once and is
    /// written nowhere.
    /// </summary>
    [Fact]
    public async Task The_credential_of_the_sql_login_is_shown_once_and_written_nowhere()
    {
        using var world = new World(_root);

        await world.RunAsync();
        world.Log.Dispose();

        // It is shown exactly once.
        Assert.Single(world.Credentials.Presented);

        var password = world.Credentials.Presented[0].Password;

        // It is written to no file of the installation.
        var written = Directory
            .EnumerateFiles(_root, "*", SearchOption.AllDirectories)
            .Where(path => path.Contains("obj", StringComparison.OrdinalIgnoreCase) == false)
            .Select(path => File.ReadAllText(path))
            .ToArray();

        foreach (var content in written)
        {
            Assert.DoesNotContain(password, content, StringComparison.Ordinal);
        }
    }

    /// <summary>
    /// The instance of the laboratory is named REFLAB everywhere.
    /// </summary>
    [Fact]
    public async Task The_instance_of_the_laboratory_is_named_reflab_everywhere()
    {
        using var world = new World(_root);

        await world.RunAsync();

        Assert.Contains(world.Commands.Commands, command =>
            command.FileName.EndsWith("setup.exe", StringComparison.OrdinalIgnoreCase) &&
            command.Arguments.Contains("INSTANCENAME=REFLAB", StringComparison.Ordinal));

        // The named instance is part of the data source of the connection
        // string. There is no 'Instance' keyword in the connection string of
        // SQL Server: a profile that carried one was a profile the
        // application could not read.
        var profile = File.ReadAllText(Path.Combine(_root, "reflab.workstation.json"));

        Assert.Contains("\\\\REFLAB", profile, StringComparison.Ordinal);
        Assert.DoesNotContain("Instance=", profile, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// The catalogue is seeded after a dry run, and both reports are kept.
    /// </summary>
    [Fact]
    public async Task The_catalogue_is_seeded_after_a_dry_run_and_both_reports_are_kept()
    {
        using var world = new World(_root);

        await world.RunAsync();

        Assert.Equal(new[] { true, false }, world.Database.SeedRuns);

        var folder = Path.Combine(_root, "deployment");

        Assert.True(File.Exists(Path.Combine(folder, "seed-dry-run-report.txt")));
        Assert.True(File.Exists(Path.Combine(folder, "seed-report.txt")));
        Assert.True(File.Exists(Path.Combine(folder, "laboratory-readiness-report.txt")));
    }

    /// <summary>
    /// The protected administrator account is established with the credential
    /// the operator supplies at the moment of the run.
    /// </summary>
    [Fact]
    public async Task The_protected_administrator_is_established_with_the_credential_of_the_operator()
    {
        using var world = new World(_root);

        await world.RunAsync();

        Assert.Single(world.Database.Provisionings);
        Assert.Equal("the-operator-credential", world.Database.Provisionings[0]);
    }

    public void Dispose()
    {
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, recursive: true);
        }

        GC.SuppressFinalize(this);
    }

    /// <summary>
    /// The world the role is exercised in.
    /// </summary>
    /// <summary>
    /// A laboratory that is not ready to sign in is a failure of the role.
    /// </summary>
    /// <remarks>
    /// The role leaves the laboratory ready to sign in. A laboratory that is
    /// not ready is a failure of the run, and the run says so instead of
    /// reporting a success.
    /// </remarks>
    [Fact]
    public async Task A_laboratory_that_is_not_ready_fails_the_role()
    {
        using var world = new World(_root);

        world.Database.ReadinessReasons.Add("the laboratory holds no protected administrator account");

        var report = await world.RunAsync();

        Assert.False(report.IsSuccessful, report.Describe());

        Assert.Contains(
            report.Steps,
            step => step.Step == ServerInstallationSteps.Finalise &&
                    step.Outcome == ServerInstallationOutcome.Failed);
    }

    /// <summary>
    /// A run that does not name the network of the laboratory changes
    /// nothing at all.
    /// </summary>
    [Fact]
    public async Task A_run_that_does_not_name_the_network_changes_nothing()
    {
        using var world = new World(_root, network: string.Empty);

        var report = await world.RunAsync();

        Assert.False(report.IsSuccessful, report.Describe());

        Assert.Contains(
            report.Steps,
            step => step.Step == ServerInstallationSteps.Prerequisites &&
                    step.Outcome == ServerInstallationOutcome.Failed);

        Assert.DoesNotContain(
            report.Steps,
            step => step.Step == ServerInstallationSteps.InstallSqlServer &&
                    step.Outcome == ServerInstallationOutcome.Completed);
    }

    /// <summary>
    /// A run whose media of SQL Server Express is not there changes nothing
    /// at all.
    /// </summary>
    [Fact]
    public async Task A_run_without_the_media_of_the_engine_changes_nothing()
    {
        using var world = new World(_root);

        File.Delete(Path.Combine(world.Media, "setup.exe"));

        var report = await world.RunAsync();

        Assert.False(report.IsSuccessful, report.Describe());

        Assert.Contains(
            report.Steps,
            step => step.Step == ServerInstallationSteps.Prerequisites &&
                    step.Outcome == ServerInstallationOutcome.Failed);
    }

    private sealed class World : IDisposable
    {
        public World(string root, string network = "192.168.10.0/24")
        {
            Root = root;

            Directory.CreateDirectory(root);

            Media = Path.Combine(root, "media");

            Directory.CreateDirectory(Media);

            File.WriteAllText(Path.Combine(Media, "setup.exe"), string.Empty);

            Options = new ServerInstallationOptions
            {
                LaboratoryNetwork = network,
                SqlSetupMediaPath = Media,
                InstallDirectory = root,
                LogFolder = Path.Combine(root, "logs"),
                ReportFolder = Path.Combine(root, "deployment"),
                DatabaseName = "RefLabDb",
            };

            Log = new InstallationLog(Path.Combine(root, "reflab-install.log"));

            // The engine is not installed yet: the first step of the role
            // installs it, and the instance exists only afterwards.
            Instances.Exists = false;

            Commands.OnCommand = (fileName, _) =>
            {
                if (fileName.EndsWith("setup.exe", StringComparison.OrdinalIgnoreCase))
                {
                    Instances.Exists = true;
                }
            };
        }

        public string Root { get; }

        public string Media { get; }

        public ServerInstallationOptions Options { get; }

        public InstallationLog Log { get; }

        public void Dispose()
        {
            Log.Dispose();
        }

        public RecordingCommandRunner Commands { get; } = new();

        public RecordingFirewall Firewall { get; } = new();

        public FakeInstanceControl Instances { get; } = new();

        public FakeLaboratoryDatabase Database { get; } = new();

        public RecordingCredentials Credentials { get; } = new();

        public RecordingConsole Console { get; } = new();

        public FakeMachine Machine { get; } = new();

        public async Task<ServerInstallationReport> RunAsync()
        {
            var orchestrator = new ServerInstallationOrchestrator(
                Options,
                Commands,
                Firewall,
                Instances,
                Database,
                Credentials,
                Credentials,
                Console,
                Machine,
                Log);

            return await orchestrator.RunAsync();
        }
    }

    /// <summary>A runner that records the commands instead of running them.</summary>
    private sealed class RecordingCommandRunner : IWindowsCommandRunner
    {
        public List<(string FileName, string Arguments)> Commands { get; } = new();

        public Action<string, string>? OnCommand { get; set; }

        public WindowsCommandResult Run(string fileName, string arguments, TimeSpan timeout)
        {
            Commands.Add((fileName, arguments));

            OnCommand?.Invoke(fileName, arguments);

            return new WindowsCommandResult(0, string.Empty, string.Empty);
        }
    }

    /// <summary>A firewall that records the rules instead of writing them.</summary>
    private sealed class RecordingFirewall : IFirewallService
    {
        public List<(string RuleName, string Protocol, int LocalPort, string RemoteNetwork)> Rules { get; } = new();

        public bool RuleExists(string ruleName) =>
            Rules.Any(rule => string.Equals(rule.RuleName, ruleName, StringComparison.Ordinal));

        public bool EnsureInboundRule(string ruleName, string protocol, int localPort, string remoteNetwork)
        {
            if (RuleExists(ruleName))
            {
                return false;
            }

            Rules.Add((ruleName, protocol, localPort, remoteNetwork));

            return true;
        }

        public bool RemoveRule(string ruleName)
        {
            var existing = Rules.FirstOrDefault(rule => string.Equals(rule.RuleName, ruleName, StringComparison.Ordinal));

            if (existing.RuleName is null)
            {
                return false;
            }

            Rules.Remove(existing);

            return true;
        }
    }

    /// <summary>The state of the instance of SQL Server on the machine.</summary>
    private sealed class FakeInstanceControl : ISqlInstanceControl
    {
        public bool Exists { get; set; } = true;

        public bool Mixed { get; set; }

        public HashSet<string> EnabledProtocols { get; } = new(StringComparer.Ordinal);

        public HashSet<string> AutomaticServices { get; } = new(StringComparer.Ordinal);

        public HashSet<string> RunningServices { get; } = new(StringComparer.Ordinal);

        public string Account { get; set; } = @"NT Service\MSSQL$REFLAB";

        public bool InstanceExists(string instanceName) => Exists;

        public string? ServiceNameOf(string instanceName) => Exists ? "MSSQL$" + instanceName : null;

        public string? ServiceAccountOf(string instanceName) => Account;

        public bool IsProtocolEnabled(string instanceName, string protocol) => EnabledProtocols.Contains(protocol);

        public void EnableProtocol(string instanceName, string protocol) => EnabledProtocols.Add(protocol);

        public bool IsServiceAutomatic(string serviceName) => AutomaticServices.Contains(serviceName);

        public void SetServiceAutomatic(string serviceName) => AutomaticServices.Add(serviceName);

        public bool IsServiceRunning(string serviceName) => RunningServices.Contains(serviceName);

        public void StartService(string serviceName) => RunningServices.Add(serviceName);

        public void RestartService(string serviceName) => RunningServices.Add(serviceName);

        public void SetServiceAccount(string serviceName, string account) => Account = account;

        public bool RegistryRestored { get; set; }

        public void RestoreLaboratoryRegistry(string instanceName, string serviceName) => RegistryRestored = true;

        public bool IsMixedAuthenticationMode(string instanceName) => Mixed;

        public void SetMixedAuthenticationMode(string instanceName) => Mixed = true;
    }

    /// <summary>The laboratory database, as a scratch installation holds it.</summary>
    private sealed class FakeLaboratoryDatabase : ILaboratoryDatabase
    {
        public bool DatabasePresent { get; set; }

        public bool LoginPresent { get; set; }

        public bool AdministratorPresent { get; set; }

        public List<string> AppliedMigrations { get; } = new() { "20261110103458_InitialCreate" };

        public List<bool> SeedRuns { get; } = new();

        public bool CataloguePresent { get; set; }

        public List<string> Provisionings { get; } = new();

        public bool DatabaseExists(string database) => DatabasePresent;

        public void CreateDatabase(string database) => DatabasePresent = true;

        public bool LoginExists(string login) => LoginPresent;

        public void CreateLoginWithMandatoryPasswordChange(string login, string password) => LoginPresent = true;

        public Task<IReadOnlyList<string>> AppliedMigrationsAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<string>>(AppliedMigrations.ToArray());

        public Task<IReadOnlyList<string>> PendingMigrationsAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<string>>(Array.Empty<string>());

        public Task<int> ApplyPendingMigrationsAsync(CancellationToken cancellationToken = default) => Task.FromResult(0);

        public Task<ClinicalCatalogueSeedReport> SeedCatalogueAsync(bool dryRun, CancellationToken cancellationToken = default)
        {
            SeedRuns.Add(dryRun);

            var report = Report();

            if (!dryRun)
            {
                CataloguePresent = true;
            }

            return Task.FromResult(report);
        }

        public Task<bool> ProtectedAdministratorExistsAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(AdministratorPresent);

        public Task<OperatorProvisioningReport> ProvisionProtectedAdministratorAsync(
            Func<string> credential,
            CancellationToken cancellationToken = default)
        {
            var password = credential();

            Provisionings.Add(password);

            AdministratorPresent = true;

            return Task.FromResult(new OperatorProvisioningReport(
                Applied: true,
                ProtectedAccountName: "developer",
                Entries: Array.Empty<OperatorProvisioningEntry>(),
                Action: OperatorProvisioningAction.Apply));
        }

        public List<string> ReadinessReasons { get; } = new();

        public Task<LaboratoryReadiness> ReadinessAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(new LaboratoryReadiness(
                AppliedMigrations,
                Array.Empty<string>(),
                new CatalogueCounts(503, 1147, 70, 167, 650, 2, 0),
                true,
                ReadinessReasons));

        private ClinicalCatalogueSeedReport Report()
        {
            var counts = CataloguePresent
                ? new ClinicalCatalogueCounts(503, 503, 0, 503, 0)
                : new ClinicalCatalogueCounts(503, 503, 503, 0, 0);

            return new ClinicalCatalogueSeedReport(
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
                Array.Empty<string>());
        }
    }

    /// <summary>The generator and the presenter of the SQL credential.</summary>
    private sealed class RecordingCredentials : ISqlCredentialGenerator, ISqlCredentialPresenter
    {
        public List<SqlServerCredential> Presented { get; } = new();

        public SqlServerCredential Generate(string loginName) =>
            new(loginName, "Generated-" + Guid.NewGuid().ToString("N"));

        public void Present(SqlServerCredential credential) => Presented.Add(credential);
    }

    /// <summary>The console of the operator.</summary>
    private sealed class RecordingConsole : IOperatorConsole
    {
        public List<string> Written { get; } = new();

        public void Write(string message) => Written.Add(message);

        public string ReadSecret(string prompt) => "the-operator-credential";
    }

    /// <summary>The machine the role runs on.</summary>
    private sealed class FakeMachine : IMachineEnvironment
    {
        public bool IsWindows { get; set; } = true;

        public bool IsElevated { get; set; } = true;

        public string Describe => "the test machine";

        public string CurrentAccount => "LAB\\operator";
    }
}
