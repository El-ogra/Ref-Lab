using System.Diagnostics;
using System.Text;

namespace RefLab.Infrastructure.Deployment.Server;

/// <summary>
/// Runs a command on the machine with the process runner of the framework.
/// </summary>
/// <remarks>
/// <para>
/// The arguments are passed to the program exactly as they are given, which
/// is what the unattended installation of SQL Server Express and the firewall
/// rules of the role need. Nothing is quoted and nothing is escaped, because
/// the caller is the one that knows the syntax of the program it names.
/// </para>
/// <para>
/// <b>Nothing of the command is written to the log of the installation.</b>
/// The caller decides what is written, and the caller never writes a
/// credential: the unattended installation of the role carries no password at
/// all.
/// </para>
/// </remarks>
public sealed class WindowsCommandRunner : IWindowsCommandRunner
{
    /// <summary>The time a command is given when the caller names none.</summary>
    public static readonly TimeSpan DefaultTimeout = TimeSpan.FromMinutes(30);

    /// <inheritdoc />
    public WindowsCommandResult Run(string fileName, string arguments, TimeSpan timeout)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fileName);

        var start = new ProcessStartInfo
        {
            FileName = fileName,
            Arguments = arguments ?? string.Empty,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
        };

        using var process = new Process { StartInfo = start };

        var output = new StringBuilder();
        var error = new StringBuilder();

        process.OutputDataReceived += (_, args) =>
        {
            if (args.Data is not null)
            {
                output.AppendLine(args.Data);
            }
        };

        process.ErrorDataReceived += (_, args) =>
        {
            if (args.Data is not null)
            {
                error.AppendLine(args.Data);
            }
        };

        process.Start();

        process.BeginOutputReadLine();
        process.BeginErrorReadLine();

        if (!process.WaitForExit((int)timeout.TotalMilliseconds))
        {
            try
            {
                process.Kill(entireProcessTree: true);
            }
            catch (InvalidOperationException)
            {
                // The process ended between the wait and the kill.
            }

            return new WindowsCommandResult(
                -1,
                output.ToString(),
                error + "The command did not finish within " + timeout + ".");
        }

        process.WaitForExit();

        return new WindowsCommandResult(process.ExitCode, output.ToString(), error.ToString());
    }
}
