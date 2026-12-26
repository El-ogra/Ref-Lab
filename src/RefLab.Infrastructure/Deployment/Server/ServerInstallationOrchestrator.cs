using RefLab.Infrastructure.Configuration;
using RefLab.Infrastructure.Logging;
using RefLab.Infrastructure.Persistence.Seeding;

namespace RefLab.Infrastructure.Deployment.Server;

/// <summary>
/// The server role of the installer: it turns a clean Windows machine into
/// the laboratory server.
/// </summary>
/// <remarks>
/// <para>
/// The role is a sequence of fourteen steps, and every one of them is
/// re-runnable on its own: a step that finds its work already done reports
/// that it changed nothing, so that the installer can be run again on a
/// machine that is already installed without losing anything.
/// </para>
/// <para>
/// The orchestration lives here, in the Infrastructure layer, and every
/// change it makes to the machine is behind a seam: the commands of the
/// machine, the firewall, the instance, the database, the console and the
/// generator of the credential. The role can therefore be exercised on a
/// build agent that is not Windows, against fakes that record what the role
/// asked the machine to do.
/// </para>
/// <para>
/// <b>Nothing the role does carries a credential.</b> The unattended
/// installation of the engine carries no password, the credential of the SQL
/// administration login is generated and shown once, and the credential of
/// the protected administrator is asked for at the moment of the run. Neither
/// of them is written to the installation log, to the installation record, to
/// the connection profile or to the report of the run.
/// </para>
/// </remarks>
public sealed class ServerInstallationOrchestrator
{
    private readonly ServerInstallationOptions _options;
    private readonly IWindowsCommandRunner _commands;
    private readonly IFirewallService _firewall;
    private readonly ISqlInstanceControl _instances;
    private readonly ILaboratoryDatabase _database;
    private readonly ISqlCredentialGenerator _credentials;
    private readonly ISqlCredentialPresenter _credentialPresenter;
    private readonly IOperatorConsole _console;
    private readonly IMachineEnvironment _machine;
    private readonly InstallationLog? _log;

    /// <summary>Initialises a new orchestrator.</summary>
    /// <param name="options">What the role needs to know.</param>
    /// <param name="commands">The commands of the machine.</param>
    /// <param name="firewall">The firewall of the machine.</param>
    /// <param name="instances">The instance of SQL Server on the machine.</param>
    /// <param name="database">The laboratory database.</param>
    /// <param name="credentials">The generator of the SQL credential.</param>
    /// <param name="credentialPresenter">The place the SQL credential is shown at.</param>
    /// <param name="console">The console of the operator.</param>
    /// <param name="machine">The machine the role runs on.</param>
    /// <param name="log">The log of the installation, when there is one.</param>
    public ServerInstallationOrchestrator(
        ServerInstallationOptions options,
        IWindowsCommandRunner commands,
        IFirewallService firewall,
        ISqlInstanceControl instances,
        ILaboratoryDatabase database,
        ISqlCredentialGenerator credentials,
        ISqlCredentialPresenter credentialPresenter,
        IOperatorConsole console,
        IMachineEnvironment machine,
        InstallationLog? log = null)
    {
        _options = options ?? throw new ArgumentNullException(nameof(options));
        _commands = commands ?? throw new ArgumentNullException(nameof(commands));
        _firewall = firewall ?? throw new ArgumentNullException(nameof(firewall));
        _instances = instances ?? throw new ArgumentNullException(nameof(instances));
        _database = database ?? throw new ArgumentNullException(nameof(database));
        _credentials = credentials ?? throw new ArgumentNullException(nameof(credentials));
        _credentialPresenter = credentialPresenter ?? throw new ArgumentNullException(nameof(credentialPresenter));
        _console = console ?? throw new ArgumentNullException(nameof(console));
        _machine = machine ?? throw new ArgumentNullException(nameof(machine));
        _log = log;
    }

    /// <summary>
    /// Carries the role out.
    /// </summary>
    /// <param name="cancellationToken">The token of the operation.</param>
    /// <returns>The report of the run.</returns>
    public async Task<ServerInstallationReport> RunAsync(CancellationToken cancellationToken = default)
    {
        var results = new List<ServerInstallationStepResult>();

        foreach (var step in ServerInstallationSteps.All)
        {
            var result = await RunStepAsync(step, cancellationToken).ConfigureAwait(false);

            results.Add(result);

            Log(result);

            if (result.Outcome != ServerInstallationOutcome.Failed)
            {
                continue;
            }

            // The steps that follow the failure are not applicable: the role
            // does not carry on past a step it could not do.
            foreach (var remaining in ServerInstallationSteps.All.Skip(results.Count))
            {
                results.Add(new ServerInstallationStepResult(
                    remaining,
                    ServerInstallationSteps.TitleOf(remaining),
                    ServerInstallationOutcome.Skipped,
                    "The role stopped at the step that failed."));
            }

            break;
        }

        return new ServerInstallationReport(results);
    }

    /// <summary>
    /// Carries one step out.
    /// </summary>
    private async Task<ServerInstallationStepResult> RunStepAsync(
        string step,
        CancellationToken cancellationToken)
    {
        try
        {
            return step switch
            {
                ServerInstallationSteps.Prerequisites => Prerequisites(),
                ServerInstallationSteps.InstallSqlServer => InstallSqlServer(),
                ServerInstallationSteps.ConfigureInstance => ConfigureInstance(),
                ServerInstallationSteps.ConfigureServiceAccount => ConfigureServiceAccount(),
                ServerInstallationSteps.ConfigureProtocols => ConfigureProtocols(),
                ServerInstallationSteps.ConfigureBrowser => ConfigureBrowser(),
                ServerInstallationSteps.OpenSqlPort => OpenPort("TCP", _options.SqlPort),
                ServerInstallationSteps.OpenBrowserPort => OpenPort("UDP", _options.BrowserPort),
                ServerInstallationSteps.CreateDatabase => CreateDatabase(),
                ServerInstallationSteps.WriteProfile => WriteProfile(),
                ServerInstallationSteps.ApplySchema => await ApplySchemaAsync(cancellationToken).ConfigureAwait(false),
                ServerInstallationSteps.SeedCatalogue => await SeedCatalogueAsync(cancellationToken).ConfigureAwait(false),
                ServerInstallationSteps.ProvisionAdministrator =>
                    await ProvisionAdministratorAsync(cancellationToken).ConfigureAwait(false),
                ServerInstallationSteps.Finalise => await FinaliseAsync(cancellationToken).ConfigureAwait(false),
                _ => new ServerInstallationStepResult(
                    step,
                    ServerInstallationSteps.TitleOf(step),
                    ServerInstallationOutcome.Failed,
                    "The step is not a step of the server role."),
            };
        }
        catch (Exception exception)
        {
            return new ServerInstallationStepResult(
                step,
                ServerInstallationSteps.TitleOf(step),
                ServerInstallationOutcome.Failed,
                exception.Message);
        }
    }

    /// <summary>
    /// The machine is checked before anything is changed on it.
    /// </summary>
    private ServerInstallationStepResult Prerequisites()
    {
        if (!_machine.IsWindows)
        {
            throw new InvalidOperationException(
                "The server role of the installer runs on Windows. This machine is " +
                _machine.Describe + ".");
        }

        if (!_machine.IsElevated)
        {
            throw new InvalidOperationException(
                "The server role of the installer changes the machine, so it has to run as an administrator. "
                + "Run the installer again from an elevated prompt.");
        }

        if (!_instances.InstanceExists(_options.Instance))
        {
            var setup = SqlExpressSetup.SetupProgramOf(_options.SqlSetupMediaPath);

            if (string.IsNullOrWhiteSpace(_options.SqlSetupMediaPath) || !File.Exists(setup))
            {
                throw new InvalidOperationException(
                    "The media of SQL Server Express 2022 was not found at '" + setup + "', and the instance '" +
                    _options.Instance + "' is not installed on this machine. The media is carried in the package of " +
                    "the laboratory; unpack it and run the installer again.");
            }
        }

        if (string.IsNullOrWhiteSpace(_options.LaboratoryNetwork))
        {
            throw new InvalidOperationException(
                "The network of the laboratory was not named, so the machine was not changed. The firewall rules " +
                "of the laboratory server are scoped to that network alone, and the role opens no port to any " +
                "other network. Run the installer again with the network of the laboratory.");
        }

        if (!System.Net.IPNetwork.TryParse(_options.LaboratoryNetwork, out _))
        {
            throw new InvalidOperationException(
                "The network of the laboratory '" + _options.LaboratoryNetwork + "' is not a network the firewall " +
                "understands. Name it as it is written in the laboratory, for example 192.168.10.0/24.");
        }

        return Completed(
            ServerInstallationSteps.Prerequisites,
            "The machine is " + _machine.Describe +
            " and the session is elevated. Nothing was changed.");
    }

    /// <summary>
    /// SQL Server Express 2022 is installed silently.
    /// </summary>
    private ServerInstallationStepResult InstallSqlServer()
    {
        if (_instances.InstanceExists(_options.Instance))
        {
            return AlreadySatisfied(
                ServerInstallationSteps.InstallSqlServer,
                "The instance '" + _options.Instance + "' is already installed on this machine. Nothing was changed.");
        }

        var setup = SqlExpressSetup.SetupProgramOf(_options.SqlSetupMediaPath);

        if (!File.Exists(setup))
        {
            throw new InvalidOperationException(
                "The setup program of SQL Server Express was not found at '" + setup + "'.");
        }

        var arguments = SqlExpressSetup.UnattendedArguments(_options);

        var result = _commands.Run(setup, arguments, TimeSpan.FromHours(1));

        if (!result.SucceededOrRebootRequired)
        {
            throw new InvalidOperationException(
                "The unattended installation of SQL Server Express failed with the code " +
                result.ExitCode + ": " + result.Output + SetupLog());
        }

        if (!_instances.InstanceExists(_options.Instance))
        {
            throw new InvalidOperationException(
                "The unattended installation of SQL Server Express reported success, but the instance '" +
                _options.Instance + "' was not found afterwards.");
        }

        return Completed(
            ServerInstallationSteps.InstallSqlServer,
            "SQL Server Express 2022 was installed with the instance '" + _options.Instance + "'.");
    }

    /// <summary>
    /// The instance is named REFLAB and accepts SQL authentication.
    /// </summary>
    /// <remarks>
    /// The instance was installed in Windows authentication mode, because an
    /// unattended command line that carried a password would put the
    /// credential of the laboratory where every process on the machine could
    /// read it. The instance is therefore switched to mixed mode here, and the
    /// change is followed by a restart of the service, because the engine
    /// reads the mode when it starts.
    /// </remarks>
    private ServerInstallationStepResult ConfigureInstance()
    {
        if (!_instances.InstanceExists(_options.Instance))
        {
            throw new InvalidOperationException(
                "The instance '" + _options.Instance + "' is not installed on this machine.");
        }

        if (_instances.IsMixedAuthenticationMode(_options.Instance))
        {
            return AlreadySatisfied(
                ServerInstallationSteps.ConfigureInstance,
                "The instance '" + _options.Instance +
                "' already accepts SQL authentication. Nothing was changed.");
        }

        _instances.SetMixedAuthenticationMode(_options.Instance);

        var serviceName = _instances.ServiceNameOf(_options.Instance);

        if (serviceName is not null)
        {
            _instances.RestartService(serviceName);
        }

        return Completed(
            ServerInstallationSteps.ConfigureInstance,
            "The instance '" + _options.Instance +
            "' was set to accept SQL authentication as well as Windows authentication.");
    }

    /// <summary>
    /// The service of the instance runs under the documented account.
    /// </summary>
    private ServerInstallationStepResult ConfigureServiceAccount()
    {
        var serviceName = _instances.ServiceNameOf(_options.Instance)
                          ?? throw new InvalidOperationException(
                              "The instance '" + _options.Instance + "' is not installed on this machine.");

        var current = _instances.ServiceAccountOf(_options.Instance);

        if (string.Equals(current, _options.ServiceAccount, StringComparison.OrdinalIgnoreCase))
        {
            return AlreadySatisfied(
                ServerInstallationSteps.ConfigureServiceAccount,
                "The service '" + serviceName + "' already runs under '" + _options.ServiceAccount +
                "'. Nothing was changed.");
        }

        _instances.SetServiceAccount(serviceName, _options.ServiceAccount);

        return Completed(
            ServerInstallationSteps.ConfigureServiceAccount,
            "The service '" + serviceName + "' was moved to the account '" + _options.ServiceAccount + "'.");
    }

    /// <summary>
    /// TCP/IP and Named Pipes are enabled.
    /// </summary>
    private ServerInstallationStepResult ConfigureProtocols()
    {
        var changed = new List<string>();

        foreach (var protocol in new[] { "Tcp", "NamedPipes" })
        {
            if (_instances.IsProtocolEnabled(_options.Instance, protocol))
            {
                continue;
            }

            _instances.EnableProtocol(_options.Instance, protocol);

            changed.Add(protocol);
        }

        var serviceName = _instances.ServiceNameOf(_options.Instance);

        if (changed.Count > 0 && serviceName is not null)
        {
            _instances.RestartService(serviceName);
        }

        if (changed.Count == 0)
        {
            return AlreadySatisfied(
                ServerInstallationSteps.ConfigureProtocols,
                "TCP/IP and Named Pipes are already enabled. Nothing was changed.");
        }

        return Completed(
            ServerInstallationSteps.ConfigureProtocols,
            "The protocols " + string.Join(" and ", changed) + " were enabled and the service was restarted.");
    }

    /// <summary>
    /// The SQL Server Browser is enabled.
    /// </summary>
    /// <remarks>
    /// The browser is the service that lets a client of the laboratory find
    /// the instance without being told its address. It is the primary
    /// mechanism of the discovery, and it has to start on its own for the
    /// discovery to work when the server is restarted.
    /// </remarks>
    private ServerInstallationStepResult ConfigureBrowser()
    {
        var serviceName = WindowsSqlInstanceControl.BrowserServiceName;

        var changed = false;

        if (!_instances.IsServiceAutomatic(serviceName))
        {
            _instances.SetServiceAutomatic(serviceName);

            changed = true;
        }

        if (!_instances.IsServiceRunning(serviceName))
        {
            _instances.StartService(serviceName);

            changed = true;
        }

        if (!changed)
        {
            return AlreadySatisfied(
                ServerInstallationSteps.ConfigureBrowser,
                "The SQL Server Browser already starts automatically and is running. Nothing was changed.");
        }

        return Completed(
            ServerInstallationSteps.ConfigureBrowser,
            "The SQL Server Browser now starts automatically and is running.");
    }

    /// <summary>
    /// A port is opened to the laboratory network, and to nothing else.
    /// </summary>
    private ServerInstallationStepResult OpenPort(string protocol, int port)
    {
        if (string.IsNullOrWhiteSpace(_options.LaboratoryNetwork))
        {
            throw new InvalidOperationException(
                "The network of the laboratory was not named, so the " + protocol + " port " + port +
                " was not opened. A rule of the laboratory server is scoped to the laboratory network, "
                + "and it is never opened to every network. Name the network — for example "
                + "192.168.10.0/24 — and run the installer again.");
        }

        var ruleName = WindowsFirewallService.RuleNameOf(port, protocol);

        var created = _firewall.EnsureInboundRule(ruleName, protocol, port, _options.LaboratoryNetwork);

        if (!created)
        {
            return AlreadySatisfied(
                protocol == "TCP"
                    ? ServerInstallationSteps.OpenSqlPort
                    : ServerInstallationSteps.OpenBrowserPort,
                "The rule '" + ruleName + "' already exists. Nothing was changed.");
        }

        return Completed(
            protocol == "TCP"
                ? ServerInstallationSteps.OpenSqlPort
                : ServerInstallationSteps.OpenBrowserPort,
            "The rule '" + ruleName + "' was created for the network " + _options.LaboratoryNetwork + ".");
    }

    /// <summary>
    /// The laboratory database is created.
    /// </summary>
    private ServerInstallationStepResult CreateDatabase()
    {
        if (_database.DatabaseExists(_options.DatabaseName))
        {
            return AlreadySatisfied(
                ServerInstallationSteps.CreateDatabase,
                "The database '" + _options.DatabaseName + "' already exists. Nothing was changed.");
        }

        _database.CreateDatabase(_options.DatabaseName);

        return Completed(
            ServerInstallationSteps.CreateDatabase,
            "The database '" + _options.DatabaseName + "' was created.");
    }

    /// <summary>
    /// The connection profile of the workstation is written.
    /// </summary>
    private ServerInstallationStepResult WriteProfile()
    {
        var path = Path.Combine(_options.InstallDirectory, WorkstationConfiguration.FileName);

        var server = string.IsNullOrWhiteSpace(_options.ServerAddress) ? "." : _options.ServerAddress;

        // The profile names the file the diagnostic log of the workstation
        // is written to. The application writes its log to the application
        // data folder of the operator, and the folder that holds it is the
        // folder whose permissions the installation sets — a folder the
        // laboratory does not name is a folder nobody can harden.
        var profile = WorkstationProfileWriter.ForInstance(
            server,
            _options.Instance,
            _options.DatabaseName,
            _options.LaboratoryName,
            logPath: FileLoggerProvider.DefaultPath());

        var existing = WorkstationConfiguration.Read(path);

        if (string.Equals(existing.ConnectionString, profile.ConnectionString, StringComparison.Ordinal))
        {
            return AlreadySatisfied(
                ServerInstallationSteps.WriteProfile,
                "The connection profile at '" + path + "' already names the laboratory. Nothing was changed.");
        }

        WorkstationProfileWriter.Write(profile, path);

        return Completed(
            ServerInstallationSteps.WriteProfile,
            "The connection profile was written at '" + path + "'. It carries no credential.");
    }

    /// <summary>
    /// The folders that hold the diagnostic trail of the laboratory.
    /// </summary>
    /// <returns>
    /// The folder of the installation and the folder the application writes
    /// its diagnostic log to.
    /// </returns>
    private IEnumerable<string> LogFoldersToProtect()
    {
        var folders = new List<string>();

        if (!string.IsNullOrWhiteSpace(_options.LogFolder))
        {
            folders.Add(_options.LogFolder);
        }

        var applicationLog = Path.GetDirectoryName(FileLoggerProvider.DefaultPath());

        if (!string.IsNullOrWhiteSpace(applicationLog))
        {
            folders.Add(applicationLog!);
        }

        return folders.Distinct(StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>
    /// The pending migrations of the schema are applied.
    /// </summary>
    private async Task<ServerInstallationStepResult> ApplySchemaAsync(CancellationToken cancellationToken)
    {
        var pending = await _database.PendingMigrationsAsync(cancellationToken).ConfigureAwait(false);

        if (pending.Count == 0)
        {
            return AlreadySatisfied(
                ServerInstallationSteps.ApplySchema,
                "The schema of the laboratory is already the schema of this build. Nothing was applied.");
        }

        var applied = await _database.ApplyPendingMigrationsAsync(cancellationToken).ConfigureAwait(false);

        return Completed(
            ServerInstallationSteps.ApplySchema,
            applied + " migration(s) were applied: " + string.Join(", ", pending) + ".");
    }

    /// <summary>
    /// The clinical catalogue is seeded, after a dry run.
    /// </summary>
    private async Task<ServerInstallationStepResult> SeedCatalogueAsync(CancellationToken cancellationToken)
    {
        var dryRun = await _database.SeedCatalogueAsync(dryRun: true, cancellationToken).ConfigureAwait(false);

        WriteReport("seed-dry-run-report.txt", ClinicalCatalogueSeedReportText.Describe(dryRun));

        if (dryRun.Rejections.Count > 0)
        {
            throw new InvalidOperationException(
                "The dry run of the catalogue refused " + dryRun.Rejections.Count +
                " record(s). Nothing was written. The report of the dry run is in the report folder.");
        }

        if (WouldWriteNothing(dryRun))
        {
            // The laboratory already holds the catalogue, so the catalogue is
            // not written a second time. The report of the run is kept, and
            // it says that nothing was written.
            WriteReport("seed-report.txt", ClinicalCatalogueSeedReportText.Describe(dryRun));

            return AlreadySatisfied(
                ServerInstallationSteps.SeedCatalogue,
                "The clinical catalogue is already seeded. Nothing was written.");
        }

        var applied = await _database.SeedCatalogueAsync(dryRun: false, cancellationToken).ConfigureAwait(false);

        WriteReport("seed-report.txt", ClinicalCatalogueSeedReportText.Describe(applied));

        return Completed(
            ServerInstallationSteps.SeedCatalogue,
            "The catalogue was written after a dry run. " +
            applied.Tests.Seeded + " test(s) and " + applied.ReferenceRanges.Seeded +
            " reference range(s) were written; the report of the dry run and the report of the run were kept.");
    }

    /// <summary>
    /// The protected administrator account and the SQL administration login are
    /// established.
    /// </summary>
    private async Task<ServerInstallationStepResult> ProvisionAdministratorAsync(CancellationToken cancellationToken)
    {
        var details = new List<string>();

        var changed = false;

        if (await _database.ProtectedAdministratorExistsAsync(cancellationToken).ConfigureAwait(false))
        {
            details.Add(
                "The laboratory already holds the protected administrator account; it was left exactly as it is.");
        }
        else
        {
            _console.Write(
                "The laboratory has no protected administrator account, so one is created. "
                + "Its credential is asked for now; it is not written to any file and it is not shown.");

            var credential = _console.ReadSecret("Credential of the protected administrator account: ");
            var confirmation = _console.ReadSecret("Repeat the credential: ");

            if (!string.Equals(credential, confirmation, StringComparison.Ordinal))
            {
                throw new InvalidOperationException(
                    "The two entries of the credential do not match. Nothing was changed.");
            }

            if (string.IsNullOrWhiteSpace(credential))
            {
                throw new InvalidOperationException(
                    "The credential of the protected administrator account is required. Nothing was changed.");
            }

            await _database.ProvisionProtectedAdministratorAsync(() => credential, cancellationToken)
                .ConfigureAwait(false);

            changed = true;

            details.Add("The protected administrator account was established.");
        }

        var login = _options.SqlAdministrationLogin;

        if (_database.LoginExists(login))
        {
            details.Add("The SQL administration login already exists; it was left exactly as it is.");
        }
        else
        {
            var credential = _credentials.Generate(login);

            _database.CreateLoginWithMandatoryPasswordChange(credential.LoginName, credential.Password);

            // The credential is shown once, here, and it is written nowhere.
            _credentialPresenter.Present(credential);

            changed = true;

            details.Add("The SQL administration login was created and its credential was shown once.");
        }

        return changed
            ? Completed(ServerInstallationSteps.ProvisionAdministrator, string.Join(" ", details))
            : AlreadySatisfied(ServerInstallationSteps.ProvisionAdministrator, string.Join(" ", details));
    }

    /// <summary>
    /// The server identity is written to the installation record, the log
    /// folder is created with its permissions, and the readiness of the
    /// laboratory is checked.
    /// </summary>
    private async Task<ServerInstallationStepResult> FinaliseAsync(CancellationToken cancellationToken)
    {
        var details = new List<string>();

        var recordPath = InstallationRecordStore.PathOf(_options.InstallDirectory);

        var record = InstallationRecordStore.Read(recordPath)
                     ?? InstallationRecord.Create(
                         InstallationRole.Server,
                         ProductVersion(),
                         _options.InstallDirectory,
                         DateTimeOffset.UtcNow);

        record = record with
        {
            Role = InstallationRole.Server,
            ServerAddress = string.IsNullOrWhiteSpace(_options.ServerAddress) ? "." : _options.ServerAddress,
            DatabaseName = _options.DatabaseName,
            UpdatedOn = DateTimeOffset.UtcNow,
        };

        InstallationRecordStore.Write(record, recordPath);

        details.Add("The installation record was written at '" + recordPath + "'.");

        // The folders that hold the diagnostic trail of the laboratory.
        // The installation hardened the folder of the installation, and the
        // log of the laboratory is not written there: the application writes
        // it to the application data folder of the operator. Both folders
        // are therefore created and hardened here, so that the folder the
        // log is actually written to is the one whose permissions are set.
        foreach (var folder in LogFoldersToProtect())
        {
            Directory.CreateDirectory(folder);

            var acl = _commands.Run(
                "icacls",
                "\"" + folder + "\" /inheritance:r /grant:r "
                + "\"" + _machine.CurrentAccount + "\":(OI)(CI)F \"*S-1-5-32-544:(OI)(CI)F\" \"*S-1-5-18:(OI)(CI)F\"",
                TimeSpan.FromMinutes(2));

            if (!acl.Succeeded)
            {
                throw new InvalidOperationException(
                    "The permissions of the log folder '" + folder + "' could not be set: " + acl.Output);
            }

            details.Add("The log folder '" + folder + "' was created and its permissions were set.");
        }

        var readiness = await _database.ReadinessAsync(cancellationToken).ConfigureAwait(false);

        WriteReport("laboratory-readiness-report.txt", LaboratoryReadinessReport.Describe(readiness));

        details.Add(readiness.IsReady
            ? "The laboratory is ready."
            : "The laboratory is not ready: " + string.Join(" ", readiness.Reasons));

        if (!readiness.IsReady)
        {
            // The result of the readiness check is reviewed: a laboratory
            // that is not ready to sign in is a failure of the role, and the
            // run says so instead of reporting a success.
            return new ServerInstallationStepResult(
                ServerInstallationSteps.Finalise,
                ServerInstallationSteps.TitleOf(ServerInstallationSteps.Finalise),
                ServerInstallationOutcome.Failed,
                string.Join(" ", details));
        }

        return Completed(ServerInstallationSteps.Finalise, string.Join(" ", details));
    }

    /// <summary>
    /// The last lines of the log of the setup of the engine, when it wrote
    /// one.
    /// </summary>
    /// <returns>
    /// The log, or an empty string when there is none to read.
    /// </returns>
    private string SetupLog()
    {
        try
        {
            var root = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
                "Microsoft SQL Server");

            if (!Directory.Exists(root))
            {
                return string.Empty;
            }

            var log = Directory.EnumerateFiles(root, "Summary.txt", SearchOption.AllDirectories)
                .OrderByDescending(path => path, StringComparer.OrdinalIgnoreCase)
                .FirstOrDefault();

            if (log is null)
            {
                return string.Empty;
            }

            return " The log of the setup is at '" + log + "': " +
                   string.Join(" ", File.ReadAllLines(log).TakeLast(5));
        }
        catch (IOException)
        {
            return string.Empty;
        }
        catch (UnauthorizedAccessException)
        {
            return string.Empty;
        }
    }

    /// <summary>
    /// Writes a report of the installation into the report folder.
    /// </summary>
    private void WriteReport(string fileName, string content)
    {
        if (string.IsNullOrWhiteSpace(_options.ReportFolder))
        {
            return;
        }

        Directory.CreateDirectory(_options.ReportFolder);

        File.WriteAllText(
            Path.Combine(_options.ReportFolder, fileName),
            content,
            new System.Text.UTF8Encoding(false));
    }

    /// <summary>
    /// The build that is being installed.
    /// </summary>
    private static string ProductVersion() =>
        typeof(ServerInstallationOrchestrator).Assembly.GetName().Version?.ToString() ?? "0.0.0";

    private ServerInstallationStepResult Completed(string step, string detail) =>
        new(step, ServerInstallationSteps.TitleOf(step), ServerInstallationOutcome.Completed, detail);

    private ServerInstallationStepResult AlreadySatisfied(string step, string detail) =>
        new(step, ServerInstallationSteps.TitleOf(step), ServerInstallationOutcome.AlreadySatisfied, detail);


    /// <summary>
    /// Whether the catalogue of the laboratory is already there.
    /// </summary>
    /// <param name="report">The report of the dry run.</param>
    /// <returns><see langword="true"/> when the run would write nothing.</returns>
    private static bool WouldWriteNothing(ClinicalCatalogueSeedReport report) =>
        report.SubGroups.Seeded == 0 &&
        report.Tests.Seeded == 0 &&
        report.ReferenceRanges.Seeded == 0 &&
        report.Units.Seeded == 0 &&
        report.Conversions.Seeded == 0 &&
        report.Abbreviations.Seeded == 0 &&
        report.Constants.Seeded == 0 &&
        report.Outcomes.Seeded == 0;

    private void Log(ServerInstallationStepResult result)
    {
        if (result.Outcome == ServerInstallationOutcome.Failed)
        {
            _log?.Failure(result.Step, result.Detail);

            return;
        }

        _log?.Step(result.Step, result.Detail);
    }
}
