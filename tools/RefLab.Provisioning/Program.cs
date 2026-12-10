using System.Text;
using Microsoft.EntityFrameworkCore;
using RefLab.Domain.Exceptions;
using RefLab.Infrastructure.Persistence;
using RefLab.Infrastructure.Provisioning;
using RefLab.Infrastructure.Security;

namespace RefLab.Provisioning;

/// <summary>
/// The owner-run provisioning of the operator accounts of the laboratory.
/// </summary>
/// <remarks>
/// <para>
/// The laboratory is shipped without an account, because the baseline has no
/// path that creates one: the sign-in needs an operator row and the only
/// creation path sits behind the sign-in screen. This tool is that path. The
/// owner runs it once, against the laboratory database, and it:
/// </para>
/// <list type="bullet">
/// <item><description>reports every operator account and what it would change (<c>--inspect</c>, the default);</description></item>
/// <item><description>establishes the protected administrator account <c>developer</c> (<c>--apply</c>);</description></item>
/// <item><description>reduces every other account to a normal user.</description></item>
/// </list>
/// <para>
/// The credential of the protected account is asked for at execution time,
/// is never taken from a file or from the command line, and is stored through
/// the existing PBKDF2 hasher. It appears in no argument, no environment
/// variable, no log and no report.
/// </para>
/// <para>
/// The tool never applies a migration and never creates a schema. It reports
/// that the schema is missing and stops.
/// </para>
/// </remarks>
public static class Program
{
    /// <summary>The entry point.</summary>
    /// <param name="args">The command-line arguments.</param>
    /// <returns>The exit code of the run.</returns>
    public static async Task<int> Main(string[] args)
    {
        var apply = args.Any(argument =>
            string.Equals(argument, "--apply", StringComparison.OrdinalIgnoreCase));

        foreach (var argument in args)
        {
            if (!string.Equals(argument, "--apply", StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(argument, "--inspect", StringComparison.OrdinalIgnoreCase))
            {
                Console.Error.WriteLine($"Unknown argument '{argument}'.");
                WriteUsage();

                return 2;
            }
        }

        var connectionString = Environment.GetEnvironmentVariable(
            RefLabDbContextFactory.ConnectionStringVariable);

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            Console.Error.WriteLine(
                $"The connection string is missing. Set the {RefLabDbContextFactory.ConnectionStringVariable} " +
                "environment variable to the connection string of the laboratory database.");

            return 2;
        }

        var options = new DbContextOptionsBuilder<RefLabDbContext>()
            .UseSqlServer(
                connectionString,
                sql => sql.MigrationsAssembly(typeof(RefLabDbContext).Assembly.FullName))
            .Options;

        await using var context = new RefLabDbContext(options);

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

        var service = new OperatorProvisioningService(context, context, new Pbkdf2PasswordHasher());

        try
        {
            if (!apply)
            {
                var report = await service.InspectAsync().ConfigureAwait(false);

                Console.WriteLine(report.ToDisplayText());
                Console.WriteLine("Nothing was changed. Run again with --apply to write the changes.");

                return 0;
            }

            // The protected administrator account of the laboratory is
            // never modified by this tool. Its credential is asked for only
            // when the laboratory does not hold the account at all and the
            // account has to be created.
            var protectedAccountExists = await service.ProtectedAccountExistsAsync().ConfigureAwait(false);

            string password = string.Empty;

            if (protectedAccountExists)
            {
                Console.WriteLine(
                    "The laboratory already holds the protected administrator account. " +
                    "It is left exactly as it is, and its credential is not asked for.");
            }
            else
            {
                Console.WriteLine(
                    "The laboratory has no protected administrator account, so one is created. " +
                    "Its credential is asked for now; it is not written to any file and it is not shown.");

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

            return 0;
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
            Console.Error.WriteLine("The provisioning failed: " + exception.Message);

            return 3;
        }
        finally
        {
            GC.KeepAlive(context);
        }
    }

    private static void WriteUsage()
    {
        Console.WriteLine();
        Console.WriteLine("RefLab operator provisioning");
        Console.WriteLine();
        Console.WriteLine("  --inspect   report the operator accounts and what would change (default)");
        Console.WriteLine("  --apply     establish the protected administrator account and reduce the others");
        Console.WriteLine();
        Console.WriteLine(
            $"The connection string is read from the {RefLabDbContextFactory.ConnectionStringVariable} environment variable.");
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
}
