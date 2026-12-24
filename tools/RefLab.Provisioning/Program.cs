using System.Globalization;
using System.Text;
using Microsoft.EntityFrameworkCore;
using RefLab.Domain.Exceptions;
using RefLab.Infrastructure.Configuration;
using RefLab.Infrastructure.Deployment;
using RefLab.Infrastructure.Persistence;
using RefLab.Infrastructure.Persistence.Seeding;
using RefLab.Infrastructure.Provisioning;
using RefLab.Infrastructure.Security;

namespace RefLab.Provisioning;

/// <summary>
/// The owner-run deployment of the laboratory.
/// </summary>
/// <remarks>
/// <para>
/// The laboratory is shipped without a schema, without a clinical catalogue
/// and without an account, because the baseline has no path that creates
/// any of them: applying a migration and seeding the catalogue are
/// owner-gated operations, and the sign-in needs an operator row that nothing
/// creates. This tool is that path. The owner runs it, against the
/// laboratory database, and it:
/// </para>
/// <list type="bullet">
/// <item><description>applies the pending migrations of the schema (<c>--migrate</c>);</description></item>
/// <item><description>reports what the catalogue seeding would do, and writes the report to a file (<c>--seed-dry-run</c>);</description></item>
/// <item><description>writes the clinical catalogue (<c>--seed</c>);</description></item>
/// <item><description>reports every operator account and what it would change (<c>--inspect</c>, the default);</description></item>
/// <item><description>establishes the protected administrator account <c>developer</c> (<c>--apply</c>).</description></item>
/// </list>
/// <para>
/// The credential of the protected account is asked for at execution time,
/// is never taken from a file or from the command line, and is stored through
/// the existing PBKDF2 hasher. It appears in no argument, no environment
/// variable, no log and no report.
/// </para>
/// <para>
/// The tool is never invoked by the application. The composition root of the
/// shell deliberately never resolves the database initialiser, and a
/// guard test holds that.
/// </para>
/// </remarks>
public static class Program
{
    /// <summary>The name of the report file of a dry run.</summary>
    public const string DefaultReportFileName = "seed-dry-run-report.txt";

    /// <summary>
    /// The word the owner types to confirm the demotion of every account
    /// that is not the protected administrator account.
    /// </summary>
    public const string DemotionConfirmationWord = "DEMOTE";

    /// <summary>The entry point.</summary>
    /// <param name="args">The command-line arguments.</param>
    /// <returns>The exit code of the run.</returns>
    public static async Task<int> Main(string[] args)
    {
        var options = Options.Parse(args);

        if (options is null)
        {
            WriteUsage();

            return 2;
        }

        var configuration = WorkstationConfiguration.Read();

        var connectionString = configuration.ResolveConnectionString(
            Environment.GetEnvironmentVariable(WorkstationConfiguration.ConnectionStringVariable));

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            Console.Error.WriteLine(
                $"The connection string is missing. Set the {WorkstationConfiguration.ConnectionStringVariable} "
                + $"environment variable, or put the connection string into the "
                + $"'{WorkstationConfiguration.FileName}' file next to the application.");

            return 2;
        }

        var options_ = new DbContextOptionsBuilder<RefLabDbContext>()
            .UseSqlServer(
                connectionString,
                sql => sql.MigrationsAssembly(typeof(RefLabDbContext).Assembly.FullName))
            .Options;

        await using var context = new RefLabDbContext(options_);

        try
        {
            if (!await context.Database.CanConnectAsync().ConfigureAwait(false))
            {
                Console.Error.WriteLine(
                    "The laboratory database could not be reached. The schema must be in place before the accounts are provisioned.");

                return 3;
            }
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine("The laboratory database could not be reached: " + exception.Message);

            return 3;
        }

        try
        {
            switch (options.Command)
            {
                case DeploymentCommand.Migrate:
                    return await MigrateAsync(context).ConfigureAwait(false);

                case DeploymentCommand.SeedDryRun:
                    return await SeedAsync(context, dryRun: true, options.ReportPath).ConfigureAwait(false);

                case DeploymentCommand.Seed:
                    return await SeedAsync(context, dryRun: false, options.ReportPath).ConfigureAwait(false);

                case DeploymentCommand.Verify:
                    return await VerifyAsync(context, options.ReportPath).ConfigureAwait(false);

                default:
                    return await ProvisionOperatorsAsync(context, options.Command).ConfigureAwait(false);
            }
        }
        catch (WeakPasswordException exception)
        {
            Console.Error.WriteLine(exception.Message);

            return 2;
        }
        catch (InvalidOperationException exception)
        {
            Console.Error.WriteLine(exception.Message);

            return 2;
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine("The deployment failed: " + exception.Message);

            return 3;
        }
        finally
        {
            GC.KeepAlive(context);
        }
    }

    /// <summary>
    /// Applies the pending migrations of the schema.
    /// </summary>
    private static async Task<int> MigrateAsync(RefLabDbContext context)
    {
        var initializer = new DatabaseInitializer(context);

        var applied = await initializer.MigrateAsync().ConfigureAwait(false);

        Console.WriteLine(
            applied == 0
                ? "The schema of the laboratory database is already up to date. Nothing was applied."
                : $"The schema of the laboratory database was brought up to date: {applied} migration(s) applied.");

        return 0;
    }

    /// <summary>
    /// Reports what the laboratory holds and whether it is ready to be used.
    /// </summary>
    /// <remarks>
    /// The check reads the migration history of the laboratory, counts what
    /// the catalogue holds and says whether the administrator can sign in. It
    /// writes nothing to the laboratory, and it is therefore the evidence of a
    /// rehearsal.
    /// </remarks>
    private static async Task<int> VerifyAsync(RefLabDbContext context, string? reportPath)
    {
        var applied = (await context.Database
            .GetAppliedMigrationsAsync()
            .ConfigureAwait(false)).ToArray();

        var pending = (await context.Database
            .GetPendingMigrationsAsync()
            .ConfigureAwait(false)).ToArray();

        var readiness = LaboratoryReadinessCheck.Check(context, applied, pending);

        var report = LaboratoryReadinessReport.Describe(readiness);

        var file = reportPath ?? Path.Combine(AppContext.BaseDirectory, "laboratory-readiness-report.txt");

        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(file))!);

        File.WriteAllText(file, report, new UTF8Encoding(false));

        Console.WriteLine(report);
        Console.WriteLine();
        Console.WriteLine("The readiness report is at '" + file + "'.");

        // A laboratory that is not ready is reported as a failure of the run,
        // so that the rehearsal script stops and the owner reads the report.
        return readiness.IsReady ? 0 : 4;
    }

    /// <summary>
    /// Writes the clinical catalogue, or reports what it would write.
    /// </summary>
    private static async Task<int> SeedAsync(RefLabDbContext context, bool dryRun, string? reportPath)
    {
        var seeder = new ClinicalCatalogueSeeder(context);

        var report = await seeder.SeedAsync(ClinicalCatalogueSeed.Load(), dryRun).ConfigureAwait(false);

        var file = reportPath ?? Path.Combine(AppContext.BaseDirectory, DefaultReportFileName);

        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(file))!);

        File.WriteAllText(file, Describe(report), new UTF8Encoding(false));

        Console.WriteLine(Describe(report));
        Console.WriteLine();
        Console.WriteLine(
            dryRun
                ? $"Nothing was written. The report of the dry run is at '{file}'."
                : $"The clinical catalogue was written. The report of the run is at '{file}'.");

        // A run that refused records is reported as a failure of the run, so
        // that the deployment script stops and the owner reads the report.
        return report.Rejections.Count == 0 ? 0 : 4;
    }

    /// <summary>
    /// The text of the report of a catalogue run.
    /// </summary>
    private static string Describe(ClinicalCatalogueSeedReport report)
    {
        var text = new StringBuilder();

        text.AppendLine("Ref Lab — clinical catalogue seeding report");
        text.AppendLine();
        text.AppendLine("Catalogue      received  eligible  seeded  present  rejected");
        text.AppendLine();

        AppendCounts(text, "Sub-groups", report.SubGroups);
        AppendCounts(text, "Tests", report.Tests);
        AppendCounts(text, "Reference ranges", report.ReferenceRanges);
        AppendCounts(text, "Units", report.Units);
        AppendCounts(text, "Conversions", report.Conversions);
        AppendCounts(text, "Abbreviations", report.Abbreviations);
        AppendCounts(text, "Constants", report.Constants);
        AppendCounts(text, "Outcomes", report.Outcomes);

        text.AppendLine();
        text.AppendLine("Conflicts (" + report.Conflicts.Count + ")");

        foreach (var conflict in report.Conflicts)
        {
            text.AppendLine("  " + conflict.Catalogue + " / " + conflict.Key + ": " + conflict.Difference);

            if (conflict.Fields.Count > 0)
            {
                text.AppendLine("    fields: " + string.Join(", ", conflict.Fields));
            }
        }

        text.AppendLine();
        text.AppendLine("Rejections (" + report.Rejections.Count + ")");

        foreach (var rejection in report.Rejections)
        {
            text.AppendLine("  " + rejection.Catalogue + " / " + rejection.Key + ": " + rejection.Reason);
        }

        text.AppendLine();
        text.AppendLine("Warnings (" + report.Warnings.Count + ")");

        foreach (var warning in report.Warnings)
        {
            text.AppendLine("  " + warning);
        }

        // The information is what the run states about the catalogue that is
        // not an action, and it is kept apart from the warnings so that the
        // reader of the report can tell the two apart.
        text.AppendLine();
        text.AppendLine("Information (" + report.Information.Count + ")");

        foreach (var statement in report.Information)
        {
            text.AppendLine("  " + statement);
        }

        return text.ToString();
    }

    private static void AppendCounts(StringBuilder text, string name, ClinicalCatalogueCounts counts)
    {
        text.AppendLine(
            name.PadRight(15)
            + counts.Received.ToString(CultureInfo.InvariantCulture).PadLeft(9)
            + counts.Eligible.ToString(CultureInfo.InvariantCulture).PadLeft(10)
            + counts.Seeded.ToString(CultureInfo.InvariantCulture).PadLeft(8)
            + counts.AlreadyPresent.ToString(CultureInfo.InvariantCulture).PadLeft(9)
            + counts.Rejected.ToString(CultureInfo.InvariantCulture).PadLeft(10));
    }

    /// <summary>
    /// Reports the operator accounts of the laboratory and establishes the
    /// protected administrator account.
    /// </summary>
    private static async Task<int> ProvisionOperatorsAsync(
        RefLabDbContext context,
        DeploymentCommand command)
    {
        var service = new OperatorProvisioningService(context, context, new Pbkdf2PasswordHasher());

        if (command == DeploymentCommand.Inspect)
        {
            var report = await service.InspectAsync().ConfigureAwait(false);

            Console.WriteLine(report.ToDisplayText());
            Console.WriteLine(
                "Nothing was changed. Run again with --apply to establish the protected administrator "
                + "account, or with --demote-others to reduce every other account to a normal user.");

            return 0;
        }

        if (command == DeploymentCommand.DemoteOthers)
        {
            Console.WriteLine(
                "This run reduces every account that is not the protected administrator account to a "
                + "normal user: the administrator flag is cleared and the permission that administers "
                + "the operators is removed. The functional grants of every account are kept.");

            Console.WriteLine();

            var confirmation = ReadConfirmation(
                "Type DEMOTE to confirm: ");

            if (!string.Equals(confirmation, DemotionConfirmationWord, StringComparison.Ordinal))
            {
                Console.Error.WriteLine("The demotion was not confirmed. Nothing was changed.");

                return 2;
            }

            var demoted = await service.DemoteOthersAsync().ConfigureAwait(false);

            Console.WriteLine(demoted.ToDisplayText());
            Console.WriteLine();
            Console.WriteLine(
                "Every account that is not the protected administrator account has been reduced to a "
                + "normal user: the administrator flag was cleared and the permission that administers "
                + "the operators was removed. Give the accounts of the laboratory their permissions "
                + "again on the operator administration screen.");

            return 0;
        }

        // The protected administrator account of the laboratory is never
        // modified by this tool. Its credential is asked for only when the
        // laboratory does not hold the account at all and the account has to
        // be created.
        var protectedAccountExists = await service.ProtectedAccountExistsAsync().ConfigureAwait(false);

        var password = string.Empty;

        if (protectedAccountExists)
        {
            Console.WriteLine(
                "The laboratory already holds the protected administrator account. "
                + "It is left exactly as it is, and its credential is not asked for.");
        }
        else
        {
            Console.WriteLine(
                "The laboratory has no protected administrator account, so one is created. "
                + "Its credential is asked for now; it is not written to any file and it is not shown.");

            password = ReadSecret("Credential of the protected administrator account: ");

            if (string.IsNullOrEmpty(password))
            {
                Console.Error.WriteLine("The credential is required. Nothing was changed.");

                return 2;
            }

            var confirmation = ReadSecret("Repeat the credential: ");

            if (!string.Equals(password, confirmation, StringComparison.Ordinal))
            {
                Console.Error.WriteLine("The two entries do not match. Nothing was changed.");

                return 2;
            }
        }

        var applied = await service.ApplyAsync(() => password).ConfigureAwait(false);

        Console.WriteLine(applied.ToDisplayText());

        Console.WriteLine();
        Console.WriteLine(
            "No other account was changed: this run establishes the protected administrator account "
            + "and leaves every other account of the laboratory exactly as it was. To reduce the "
            + "other accounts to normal users, run the tool again with --demote-others.");

        return 0;
    }

    private static void WriteUsage()
    {
        Console.WriteLine();
        Console.WriteLine("Ref Lab — the deployment of the laboratory");
        Console.WriteLine();
        Console.WriteLine("  --migrate              apply the pending migrations of the schema");
        Console.WriteLine("  --verify               report what the laboratory holds and whether it is ready");
        Console.WriteLine("  --seed-dry-run         report what the catalogue seeding would do, and write nothing");
        Console.WriteLine("  --seed                 write the clinical catalogue");
        Console.WriteLine("  --inspect              report the operator accounts and what would change (default)");
        Console.WriteLine("  --apply                establish the protected administrator account; no other account is changed");
        Console.WriteLine("  --demote-others        reduce every account except the protected one to a normal user (asks for a confirmation)");
        Console.WriteLine("  --report <file>        the file the report of a catalogue run is written to");
        Console.WriteLine();
        Console.WriteLine(
            "The connection string is read from the "
            + $"{WorkstationConfiguration.ConnectionStringVariable} environment variable, "
            + $"and from the '{WorkstationConfiguration.FileName}' file of the workstation.");
    }

    /// <summary>
    /// Reads a confirmation word.
    /// </summary>
    /// <param name="prompt">The prompt shown to the owner.</param>
    /// <returns>The word that was typed, without the spaces around it.</returns>
    /// <remarks>
    /// The word is not a credential, so it is shown as it is typed: the owner
    /// has to see what the tool received.
    /// </remarks>
    private static string ReadConfirmation(string prompt)
    {
        Console.Write(prompt);

        var line = Console.ReadLine() ?? string.Empty;

        Console.WriteLine();

        return line.Trim();
    }

    private static string ReadSecret(string prompt)
    {
        Console.Write(prompt);

        var builder = new StringBuilder();

        while (true)
        {
            var key = Console.ReadKey(intercept: true);

            if (key.Key == ConsoleKey.Enter)
            {
                break;
            }

            if (key.Key == ConsoleKey.Backspace)
            {
                if (builder.Length > 0)
                {
                    builder.Remove(builder.Length - 1, 1);
                    Console.Write("\b \b");
                }

                continue;
            }

            if (!char.IsControl(key.KeyChar))
            {
                builder.Append(key.KeyChar);
                Console.Write('*');
            }
        }

        Console.WriteLine();

        return builder.ToString();
    }

    /// <summary>The command the tool was asked to carry out.</summary>
    private enum DeploymentCommand
    {
        /// <summary>Report the operator accounts of the laboratory.</summary>
        Inspect,

        /// <summary>Establish the protected administrator account.</summary>
        Apply,

        /// <summary>
        /// Reduce every account that is not the protected administrator
        /// account to a normal user.
        /// </summary>
        DemoteOthers,

        /// <summary>Apply the pending migrations of the schema.</summary>
        Migrate,

        /// <summary>Report what the catalogue seeding would do.</summary>
        SeedDryRun,

        /// <summary>
        /// Reports what the laboratory holds and whether it is ready.
        /// </summary>
        Verify,

        /// <summary>Write the clinical catalogue.</summary>
        Seed,
    }

    /// <summary>The options the tool was called with.</summary>
    private sealed record Options(DeploymentCommand Command, string? ReportPath)
    {
        /// <summary>
        /// Reads the command-line arguments.
        /// </summary>
        /// <param name="args">The command-line arguments.</param>
        /// <returns>The options, or <see langword="null"/> when the arguments are not understood.</returns>
        public static Options? Parse(string[] args)
        {
            var command = DeploymentCommand.Inspect;
            var reportPath = (string?)null;
            var seen = false;

            for (var index = 0; index < args.Length; index++)
            {
                var argument = args[index];

                switch (argument.ToLowerInvariant())
                {
                    case "--inspect":
                        command = DeploymentCommand.Inspect;
                        seen = true;
                        break;

                    case "--apply":
                        command = DeploymentCommand.Apply;
                        seen = true;
                        break;

                    case "--demote-others":
                        command = DeploymentCommand.DemoteOthers;
                        seen = true;
                        break;

                    case "--migrate":
                        command = DeploymentCommand.Migrate;
                        seen = true;
                        break;

                    case "--verify":
                        command = DeploymentCommand.Verify;
                        seen = true;
                        break;

                    case "--seed-dry-run":
                        command = DeploymentCommand.SeedDryRun;
                        seen = true;
                        break;

                    case "--seed":
                        command = DeploymentCommand.Seed;
                        seen = true;
                        break;

                    case "--report":
                        if (index + 1 >= args.Length)
                        {
                            Console.Error.WriteLine("The --report argument needs the path of the report file.");

                            return null;
                        }

                        reportPath = args[index + 1];
                        index++;
                        break;

                    default:
                        Console.Error.WriteLine($"Unknown argument '{argument}'.");

                        return null;
                }
            }

            _ = seen;

            return new Options(command, reportPath);
        }
    }
}
