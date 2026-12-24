using System.Globalization;
using RefLab.Infrastructure.Configuration;
using RefLab.Infrastructure.Deployment;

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
/// This tranche of the deployment delivers the shell of the installer: the
/// role choice, the installation record, the connection profile and the log
/// of the installation. The body of the server role — the silent installation
/// of SQL Server Express, the database, the schema, the catalogue and the
/// first administrator — and the body of the client role — the discovery of
/// the server — are the tranches that follow, and the installer says so
/// plainly rather than pretending to have done them.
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
            var role = options.Role ?? AskForRole(options.Interactive);

            log.Step("role", "the machine is the " + InstallationRoleParser.Describe(role));

            var record = InstallationRecord.Create(
                role,
                ProductVersion(),
                installDirectory,
                DateTimeOffset.UtcNow);

            if (options.ServerAddress is not null)
            {
                record = record with { ServerAddress = options.ServerAddress };
            }

            if (options.DatabaseName is not null)
            {
                record = record with { DatabaseName = options.DatabaseName };
            }

            var recordPath = InstallationRecordStore.PathOf(installDirectory);

            InstallationRecordStore.Write(record, recordPath);

            log.Step("record", "the installation was recorded at " + recordPath);

            var profilePath = Path.Combine(installDirectory, WorkstationConfiguration.FileName);

            if (options.ServerAddress is not null && options.DatabaseName is not null)
            {
                WorkstationProfileWriter.Write(
                    WorkstationProfileWriter.ForServer(
                        options.ServerAddress,
                        options.DatabaseName,
                        options.LaboratoryName),
                    profilePath);

                log.Step("profile", "the connection profile was written at " + profilePath);
            }
            else
            {
                log.Step(
                    "profile",
                    "no server and no database were given, so the connection profile was not written");
            }

            Console.WriteLine();
            Console.WriteLine("The laboratory was installed on this machine as the " + InstallationRoleParser.Describe(role) + ".");
            Console.WriteLine("The installation record is at " + recordPath + ".");
            Console.WriteLine();

            WriteWhatFollows(role);

            return 0;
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

    private static void WriteWhatFollows(InstallationRole role)
    {
        if (role == InstallationRole.Server)
        {
            Console.WriteLine(
                "The server role is not part of this build yet: the silent installation of SQL Server Express, " +
                "the creation of the database, the application of the schema, the seeding of the clinical catalogue " +
                "and the establishment of the first administrator are the next tranche of the deployment.");
            Console.WriteLine(
                "Until then, the owner-run provisioning tool carries them out: " +
                "tools\\RefLab.Provisioning --migrate, --seed-dry-run, --seed and --apply.");
        }
        else
        {
            Console.WriteLine(
                "The client role is not part of this build yet: the discovery of the laboratory server on the network " +
                "is the next tranche of the deployment.");
            Console.WriteLine(
                "Until then, the server address and the database name are written to the connection profile by hand " +
                "or by the arguments of this run, and the environment variable REFLAB_CONNECTION_STRING still " +
                "overrides the profile.");
        }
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
        Console.WriteLine("  --install-directory <path>   the folder the application was installed into");
        Console.WriteLine("  --log <path>                 the path of the log of the installation");
        Console.WriteLine("  --non-interactive             never ask; the role has to be given");
        Console.WriteLine("  --help                        this text");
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
