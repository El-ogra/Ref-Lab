using System.Globalization;
using RefLab.Infrastructure.Configuration;
using RefLab.Infrastructure.Deployment;
using RefLab.Infrastructure.Deployment.Server;
using RefLab.Infrastructure.Discovery;

namespace RefLab.Installer;

/// <summary>
/// The installer of the laboratory.
/// </summary>
/// <remarks>
/// <para>
/// The laboratory is installed on more than one machine, and the installer
/// asks once which role the machine plays. The answer is written to an
/// installation record beside the application, and the machine can be given
/// the other role later without reinstalling the application.
/// </para>
/// <para>
/// <b>The server role</b> turns a clean Windows machine into the laboratory
/// server: it installs SQL Server Express 2022 silently, configures the
/// instance named REFLAB, opens the two ports of the laboratory to the
/// network of the laboratory alone, creates the database, writes the
/// connection profile, applies the schema, seeds the clinical catalogue,
/// establishes the protected administrator account and checks that the
/// laboratory is ready. Every one of those steps is re-runnable.
/// </para>
/// <para>
/// <b>The client role</b> finds the laboratory server by itself: it asks the
/// network for the instances of SQL Server it holds, through the browser of
/// the product, and writes what it found into the connection profile. The
/// operator types no address, no instance name and no credential.
/// </para>
/// <para>
/// The environment variable REFLAB_CONNECTION_STRING still overrides the
/// profile of the workstation, and nothing leaves the laboratory network.
/// </para>
/// </remarks>
public static class Program
{
    /// <summary>
    /// Runs the installer.
    /// </summary>
    /// <param name="args">The arguments of the run.</param>
    /// <returns>The exit code of the run.</returns>
    public static int Main(string[] args)
    {
        var options = Options.Parse(args);

        if (options is null)
        {
            WriteUsage();

            return 2;
        }

        if (options.ShowHelp)
        {
            WriteUsage();

            return 0;
        }

        var installDirectory = options.InstallDirectory ?? AppContext.BaseDirectory;
        var logPath = options.LogPath ?? Path.Combine(installDirectory, "reflab-install.log");

        using var log = new InstallationLog(logPath);

        try
        {
            // The package of the laboratory is verified before anything is
            // written to the machine: a package whose files were altered is
            // not the package that was built, and the operator has to know
            // that before the installer touches the machine.
            if (!VerifyPackage(installDirectory, log))
            {
                return 5;
            }

            if (options.Uninstall)
            {
                return RunUninstaller(options, installDirectory, log);
            }

            if (options.Upgrade)
            {
                return RunUpgrade(options, installDirectory, log);
            }

            var role = options.Role ?? AskForRole(options.Interactive);

            log.Step("role", "the machine is the " + InstallationRoleParser.Describe(role));

            return role == InstallationRole.Server
                ? RunServerRole(options, installDirectory, log)
                : RunClientRole(options, installDirectory, log);
        }
        catch (Exception exception)
        {
            log.Failure("installation", exception.Message);

            Console.Error.WriteLine("The installation failed: " + exception.Message);

            return 3;
        }
    }

    /// <summary>
    /// The build that is being installed.
    /// </summary>
    /// <returns>The version of the product.</returns>
    public static string ProductVersion() =>
        typeof(Program).Assembly.GetName().Version?.ToString() ?? "0.0.0";

    /// <summary>
    /// Turns this machine into the laboratory server.
    /// </summary>
    private static int RunServerRole(Options options, string installDirectory, InstallationLog log)
    {
        var serverOptions = new ServerInstallationOptions
        {
            DatabaseName = options.DatabaseName ?? WorkstationConfiguration.DefaultLaboratoryDatabase,
            LaboratoryNetwork = options.Network ?? string.Empty,
            ServerAddress = options.ServerAddress ?? string.Empty,
            SqlSetupMediaPath = options.SqlMediaPath ?? string.Empty,
            InstallDirectory = installDirectory,
            LogFolder = options.LogFolder ?? Path.Combine(installDirectory, "logs"),
            ReportFolder = options.ReportFolder ?? Path.Combine(installDirectory, "deployment"),
            LaboratoryName = options.LaboratoryName ?? string.Empty,
        };

        var commands = new WindowsCommandRunner();

        var database = new SqlLaboratoryDatabase(
            serverOptions.AdministrationConnectionString,
            serverOptions.LaboratoryConnectionString("."));

        var orchestrator = new ServerInstallationOrchestrator(
            serverOptions,
            commands,
            new WindowsFirewallService(commands),
            new WindowsSqlInstanceControl(commands),
            database,
            new SqlServerCredentialGenerator(),
            new ConsoleSqlCredentialPresenter(),
            new OperatorConsole(),
            new MachineEnvironment(commands),
            log);

        var report = orchestrator.RunAsync().GetAwaiter().GetResult();

        var text = report.Describe();

        Console.WriteLine(text);

        Directory.CreateDirectory(serverOptions.ReportFolder);

        var reportPath = Path.Combine(serverOptions.ReportFolder, "server-installation-report.txt");

        File.WriteAllText(reportPath, text, new System.Text.UTF8Encoding(false));

        Console.WriteLine("The report of the installation is at '" + reportPath + "'.");

        return report.IsSuccessful ? 0 : 4;
    }

    /// <summary>
    /// Finds the laboratory server and writes the connection profile.
    /// </summary>
    private static int RunClientRole(Options options, string installDirectory, InstallationLog log)
    {
        var profilePath = Path.Combine(installDirectory, WorkstationConfiguration.FileName);

        var profile = WorkstationConfiguration.Read(profilePath);

        var server = options.ServerAddress ?? string.Empty;
        var database = options.DatabaseName
                       ?? (string.IsNullOrWhiteSpace(profile.DatabaseName)
                           ? WorkstationConfiguration.DefaultLaboratoryDatabase
                           : profile.DatabaseName);

        var found = false;

        if (string.IsNullOrWhiteSpace(server))
        {
            // The primary mechanism of the discovery: the browser of SQL
            // Server. The fallback is the profile of the workstation, which
            // is what a previous discovery wrote.
            var discovery = new LaboratoryServerDiscovery(new SqlBrowserClient());

            var result = discovery.Discover(
                pinnedInstanceName: profile.InstanceName,
                timeout: options.DiscoveryTimeout);

            switch (result.Outcome)
            {
                case LaboratoryServerDiscoveryOutcome.Found:
                    server = result.Selected!.ServerName;
                    found = true;

                    Console.WriteLine(
                        "The laboratory server was found on the network: " + result.Selected!.Describe() +
                        " (version " + result.Selected!.Version + ").");

                    log.Step("discovery", "the laboratory server was found at " + server);

                    break;

                case LaboratoryServerDiscoveryOutcome.SeveralCandidates:
                    var chosen = AskWhichServer(result.Candidates);

                    if (chosen is not null)
                    {
                        server = chosen.ServerName;
                        found = true;
                    }

                    break;

                default:
                    Console.WriteLine(
                        "No laboratory server answered on the network of the laboratory.");

                    break;
            }

            if (!found && !string.IsNullOrWhiteSpace(profile.ServerName))
            {
                server = profile.ServerName;
                database = string.IsNullOrWhiteSpace(options.DatabaseName)
                    ? (string.IsNullOrWhiteSpace(profile.DatabaseName)
                        ? WorkstationConfiguration.DefaultLaboratoryDatabase
                        : profile.DatabaseName)
                    : database;

                Console.WriteLine(
                    "The laboratory server of the connection profile was used instead: " + server + ".");

                log.Step("discovery", "the laboratory server was read from the connection profile");
            }
        }

        if (string.IsNullOrWhiteSpace(server))
        {
            Console.Error.WriteLine();
            Console.Error.WriteLine(
                "The laboratory server could not be found. The laboratory is reached either by the SQL Server "
                + "Server Browser — which answers on the network with the name of the laboratory server — or by "
                + "the connection profile '" + WorkstationConfiguration.FileName + "' next to the application, "
                + "which names its address.");
            Console.Error.WriteLine(
                "Run the installer again with --server <address> to name the laboratory server yourself.");

            log.Failure("discovery", "no laboratory server was found");

            return 4;
        }

        WorkstationProfileWriter.Write(
            WorkstationProfileWriter.ForInstance(
                server,
                WorkstationConfiguration.LaboratoryInstance,
                database,
                options.LaboratoryName),
            profilePath);

        log.Step("profile", "the connection profile was written at " + profilePath);

        var record = InstallationRecordStore.Read(InstallationRecordStore.PathOf(installDirectory))
                     ?? InstallationRecord.Create(
                         InstallationRole.Client,
                         ProductVersion(),
                         installDirectory,
                         DateTimeOffset.UtcNow);

        record = record with
        {
            Role = InstallationRole.Client,
            ServerAddress = server,
            DatabaseName = database,
            UpdatedOn = DateTimeOffset.UtcNow,
        };

        InstallationRecordStore.Write(record, InstallationRecordStore.PathOf(installDirectory));

        Console.WriteLine();
        Console.WriteLine("The laboratory was installed on this machine as a client of " + server + ".");
        Console.WriteLine("The connection profile is at " + profilePath + ".");
        Console.WriteLine();
        Console.WriteLine(
            "The workstation is now attached to the laboratory database '" + database +
            "' on the instance '" + WorkstationConfiguration.LaboratoryInstance + "'.");
        Console.WriteLine(
            "The environment variable " + WorkstationConfiguration.ConnectionStringVariable +
            " still overrides the profile.");

        return 0;
    }

    /// <summary>
    /// Asks the operator which of the answers is the laboratory server.
    /// </summary>
    private static DiscoveredInstance? AskWhichServer(IReadOnlyList<DiscoveredInstance> candidates)
    {
        Console.WriteLine();
        Console.WriteLine("Several instances of SQL Server answered on the network:");
        Console.WriteLine();

        for (var index = 0; index < candidates.Count; index++)
        {
            Console.WriteLine(
                "  " + (index + 1) + ") " + candidates[index].Describe() +
                " (version " + candidates[index].Version + ")");
        }

        Console.WriteLine();

        var answer = Console.ReadLine();

        if (int.TryParse(answer, out var choice) && choice >= 1 && choice <= candidates.Count)
        {
            return candidates[choice - 1];
        }

        Console.Error.WriteLine("No instance was chosen.");

        return null;
    }


    /// <summary>
    /// Verifies the package of the laboratory, when it carries a manifest.
    /// </summary>
    private static bool VerifyPackage(string installDirectory, InstallationLog log)
    {
        var manifestPath = Path.Combine(installDirectory, PackageManifest.FileName);

        if (!File.Exists(manifestPath))
        {
            return true;
        }

        var verification = PackageManifest.Verify(installDirectory, manifestPath);

        if (verification.IsIntact)
        {
            log.Step("package", "the package was verified: " + verification.Verified + " file(s) matched their digest");

            return true;
        }

        foreach (var problem in verification.Problems)
        {
            Console.Error.WriteLine("The package of the laboratory is not intact: " + problem + ".");
        }

        log.Failure("package", "the package of the laboratory is not intact");

        return false;
    }

    /// <summary>
    /// Removes the installation of the laboratory.
    /// </summary>
    private static int RunUninstaller(Options options, string installDirectory, InstallationLog log)
    {
        var uninstallerOptions = new UninstallerOptions
        {
            InstallDirectory = installDirectory,
            ShortcutDirectory = options.ShortcutDirectory ?? string.Empty,
            DatabaseName = options.DatabaseName ?? WorkstationConfiguration.DefaultLaboratoryDatabase,
            ConfirmedDatabaseName = options.ConfirmedDatabaseName ?? string.Empty,
            RemoveDatabase = options.RemoveDatabase,
            RemoveConfiguration = options.RemoveConfiguration,
            RemoveLog = options.RemoveLog,
            RemoveSharedRuntime = options.RemoveSharedRuntime,
        };

        ILaboratoryDatabaseRemoval? removal = null;

        if (Uninstaller.RemovesDatabase(uninstallerOptions))
        {
            var serverOptions = new ServerInstallationOptions
            {
                DatabaseName = uninstallerOptions.DatabaseName,
                InstallDirectory = installDirectory,
            };

            removal = new SqlLaboratoryDatabaseRemoval(serverOptions.AdministrationConnectionString);
        }

        var plan = Uninstaller.Execute(uninstallerOptions, removal);

        log.Step("uninstall", plan.RemovedFiles.Count + " file(s) were removed");

        Console.WriteLine();

        foreach (var removed in plan.RemovedFiles)
        {
            Console.WriteLine("  removed : " + removed);
        }

        Console.WriteLine();

        foreach (var kept in plan.KeptPaths)
        {
            Console.WriteLine("  kept    : " + kept);
        }

        Console.WriteLine();

        if (plan.DatabaseKept)
        {
            Console.WriteLine(
                "The laboratory was not removed: the database was kept. Run the installer again with "
                + "--remove-database and --confirm-database <name> to remove it as well.");
        }

        return 0;
    }

    /// <summary>
    /// Upgrades the installation of the laboratory.
    /// </summary>
    private static int RunUpgrade(Options options, string installDirectory, InstallationLog log)
    {
        var upgradeOptions = new LaboratoryUpgradeOptions
        {
            InstallDirectory = installDirectory,
            DatabaseName = options.DatabaseName ?? WorkstationConfiguration.DefaultLaboratoryDatabase,
            BackupFolder = options.BackupFolder ?? string.Empty,
            ReconciliationFolder = options.ReconciliationFolder ?? string.Empty,
            ReportFolder = options.ReportFolder ?? Path.Combine(installDirectory, "deployment"),
        };

        var serverOptions = new ServerInstallationOptions
        {
            DatabaseName = upgradeOptions.DatabaseName,
            InstallDirectory = installDirectory,
        };

        var database = new SqlLaboratoryDatabase(
            serverOptions.AdministrationConnectionString,
            serverOptions.LaboratoryConnectionString("."));

        var orchestrator = new LaboratoryUpgradeOrchestrator(
            upgradeOptions,
            database,
            new SqlLaboratoryMaintenance(serverOptions.AdministrationConnectionString),
            log);

        var report = orchestrator.RunAsync().GetAwaiter().GetResult();

        Console.WriteLine();

        foreach (var step in report.Steps)
        {
            Console.WriteLine("  " + step.Title + ": " + step.Detail);
        }

        Console.WriteLine();

        return report.IsSuccessful ? 0 : 4;
    }
    private static InstallationRole AskForRole(bool interactive)
    {
        if (!interactive)
        {
            throw new InvalidOperationException(
                "The role of the machine was not given, and the run was not interactive. " +
                "Run the installer again with --role server or --role client.");
        }

        Console.WriteLine();
        Console.WriteLine("Is this machine the laboratory server — the one that holds the laboratory database?");
        Console.WriteLine("  server : the machine holds the database of the laboratory.");
        Console.WriteLine("  client : the machine reaches the database of another machine.");
        Console.Write("Type server or client: ");

        var answer = Console.ReadLine();

        if (!InstallationRoleParser.TryParse(answer, out var role))
        {
            throw new InvalidOperationException(
                "'" + (answer ?? string.Empty) + "' names no role. Type server or client.");
        }

        return role;
    }

    private static void WriteUsage()
    {
        Console.WriteLine();
        Console.WriteLine("Ref Lab — the installer of the laboratory");
        Console.WriteLine();
        Console.WriteLine("  --role <server|client>      the role of this machine; asked for when it is not given");
        Console.WriteLine("  --server <address>           the server the laboratory database is reached at");
        Console.WriteLine("  --database <name>            the name of the laboratory database");
        Console.WriteLine("  --laboratory <name>          the name of the laboratory, as it is printed");
        Console.WriteLine("  --network <cidr>             the network of the laboratory, for example 192.168.10.0/24");
        Console.WriteLine("  --sql-media <path>           the folder the SQL Server Express 2022 media was unpacked into");
        Console.WriteLine("  --log-folder <path>          the folder the diagnostic log of the workstation is written to");
        Console.WriteLine("  --report-folder <path>       the folder the reports of the installation are written to");
        Console.WriteLine("  --discover-timeout <seconds> how long the client waits for the answers of the network");
        Console.WriteLine("  --install-directory <path>   the folder the application was installed into");
        Console.WriteLine("  --log <path>                 the path of the log of the installation");
        Console.WriteLine("  --backup-folder <path>        the folder the backup of the laboratory is written to");
        Console.WriteLine("  --reconciliation-folder <path> the folder the reconciliation reports of the laboratory live in");
        Console.WriteLine("  --uninstall                   remove the installation of the laboratory");
        Console.WriteLine("  --remove-database              remove the laboratory database as well (with --confirm-database)");
        Console.WriteLine("  --confirm-database <name>      the name of the database, typed to confirm its removal");
        Console.WriteLine("  --remove-configuration         remove the connection profile of the workstation as well");
        Console.WriteLine("  --remove-log                   remove the diagnostic log of the workstation as well");
        Console.WriteLine("  --upgrade                     upgrade the installation that already exists");
        Console.WriteLine("  --non-interactive             never ask; the role has to be given");
        Console.WriteLine("  --help                        this text");
        Console.WriteLine();
        Console.WriteLine(
            "The instance of the laboratory is named " + WorkstationConfiguration.LaboratoryInstance +
            ", and the firewall of the server is opened to the network of the laboratory alone.");
        Console.WriteLine();
    }

    /// <summary>
    /// The arguments of a run of the installer.
    /// </summary>
    private sealed record Options
    {
        public InstallationRole? Role { get; init; }

        public string? ServerAddress { get; init; }

        public string? DatabaseName { get; init; }

        public string? LaboratoryName { get; init; }

        public string? Network { get; init; }

        public string? SqlMediaPath { get; init; }

        public string? LogFolder { get; init; }

        public string? ReportFolder { get; init; }

        public string? BackupFolder { get; init; }

        public string? ReconciliationFolder { get; init; }

        public string? ShortcutDirectory { get; init; }

        public string? ConfirmedDatabaseName { get; init; }

        public bool RemoveDatabase { get; init; }

        public bool RemoveConfiguration { get; init; }

        public bool RemoveLog { get; init; }

        public bool RemoveSharedRuntime { get; init; }

        public bool Uninstall { get; init; }

        public bool Upgrade { get; init; }

        public TimeSpan DiscoveryTimeout { get; init; } = TimeSpan.FromSeconds(3);

        public string? InstallDirectory { get; init; }

        public string? LogPath { get; init; }

        public bool Interactive { get; init; } = true;

        public bool ShowHelp { get; init; }

        /// <summary>
        /// Reads the arguments of a run.
        /// </summary>
        /// <param name="args">The arguments.</param>
        /// <returns>The options, or <see langword="null"/> when an argument is not understood.</returns>
        public static Options? Parse(string[] args)
        {
            var role = (InstallationRole?)null;
            string? server = null;
            string? database = null;
            string? laboratory = null;
            string? network = null;
            string? sqlMedia = null;
            string? logFolder = null;
            string? reportFolder = null;
            string? backupFolder = null;
            string? reconciliationFolder = null;
            string? shortcutDirectory = null;
            string? confirmedDatabaseName = null;
            var removeDatabase = false;
            var removeConfiguration = false;
            var removeLog = false;
            var removeSharedRuntime = false;
            var uninstall = false;
            var upgrade = false;
            var discoveryTimeout = TimeSpan.FromSeconds(3);
            string? installDirectory = null;
            string? logPath = null;
            var interactive = true;
            var help = false;

            for (var index = 0; index < args.Length; index++)
            {
                var argument = args[index];

                switch (argument.ToLowerInvariant())
                {
                    case "--role":
                        if (!Next(args, ref index, out var roleValue) ||
                            !InstallationRoleParser.TryParse(roleValue, out var parsed))
                        {
                            return null;
                        }

                        role = parsed;
                        break;

                    case "--server":
                        if (!Next(args, ref index, out server))
                        {
                            return null;
                        }

                        break;

                    case "--database":
                        if (!Next(args, ref index, out database))
                        {
                            return null;
                        }

                        break;

                    case "--laboratory":
                        if (!Next(args, ref index, out laboratory))
                        {
                            return null;
                        }

                        break;

                    case "--network":
                        if (!Next(args, ref index, out network))
                        {
                            return null;
                        }

                        break;

                    case "--sql-media":
                        if (!Next(args, ref index, out sqlMedia))
                        {
                            return null;
                        }

                        break;

                    case "--log-folder":
                        if (!Next(args, ref index, out logFolder))
                        {
                            return null;
                        }

                        break;

                    case "--report-folder":
                        if (!Next(args, ref index, out reportFolder))
                        {
                            return null;
                        }

                        break;

                    case "--discover-timeout":
                        if (!Next(args, ref index, out var seconds) ||
                            !int.TryParse(seconds, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value) ||
                            value <= 0)
                        {
                            return null;
                        }

                        discoveryTimeout = TimeSpan.FromSeconds(value);
                        break;

                    case "--install-directory":
                        if (!Next(args, ref index, out installDirectory))
                        {
                            return null;
                        }

                        break;

                    case "--log":
                        if (!Next(args, ref index, out logPath))
                        {
                            return null;
                        }

                        break;

                    case "--backup-folder":
                        if (!Next(args, ref index, out backupFolder))
                        {
                            return null;
                        }

                        break;

                    case "--reconciliation-folder":
                        if (!Next(args, ref index, out reconciliationFolder))
                        {
                            return null;
                        }

                        break;

                    case "--shortcut-folder":
                        if (!Next(args, ref index, out shortcutDirectory))
                        {
                            return null;
                        }

                        break;

                    case "--confirm-database":
                        if (!Next(args, ref index, out confirmedDatabaseName))
                        {
                            return null;
                        }

                        break;

                    case "--remove-database":
                        removeDatabase = true;
                        break;

                    case "--remove-configuration":
                        removeConfiguration = true;
                        break;

                    case "--remove-log":
                        removeLog = true;
                        break;

                    case "--remove-shared-runtime":
                        removeSharedRuntime = true;
                        break;

                    case "--uninstall":
                        uninstall = true;
                        break;

                    case "--upgrade":
                        upgrade = true;
                        break;

                    case "--non-interactive":
                        interactive = false;
                        break;

                    case "--help":
                    case "-h":
                        help = true;
                        break;

                    default:
                        return null;
                }
            }

            return new Options
            {
                Role = role,
                ServerAddress = server,
                DatabaseName = database,
                LaboratoryName = laboratory,
                Network = network,
                SqlMediaPath = sqlMedia,
                LogFolder = logFolder,
                ReportFolder = reportFolder,
                BackupFolder = backupFolder,
                ReconciliationFolder = reconciliationFolder,
                ShortcutDirectory = shortcutDirectory,
                ConfirmedDatabaseName = confirmedDatabaseName,
                RemoveDatabase = removeDatabase,
                RemoveConfiguration = removeConfiguration,
                RemoveLog = removeLog,
                RemoveSharedRuntime = removeSharedRuntime,
                Uninstall = uninstall,
                Upgrade = upgrade,
                DiscoveryTimeout = discoveryTimeout,
                InstallDirectory = installDirectory,
                LogPath = logPath,
                Interactive = interactive,
                ShowHelp = help,
            };
        }

        private static bool Next(string[] args, ref int index, out string? value)
        {
            if (index + 1 >= args.Length)
            {
                value = null;

                return false;
            }

            index++;

            value = args[index];

            return true;
        }
    }
}
