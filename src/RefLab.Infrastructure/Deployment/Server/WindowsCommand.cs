namespace RefLab.Infrastructure.Deployment.Server;

/// <summary>
/// The result of a command that was run on the machine.
/// </summary>
/// <param name="ExitCode">The exit code of the command.</param>
/// <param name="StandardOutput">What the command wrote to its output.</param>
/// <param name="StandardError">What the command wrote to its error output.</param>
public sealed record WindowsCommandResult(int ExitCode, string StandardOutput, string StandardError)
{
    /// <summary>Whether the command succeeded.</summary>
    public bool Succeeded => ExitCode == 0;

    /// <summary>
    /// The two outputs together, for a message that quotes what the command
    /// said.
    /// </summary>
    public string Output =>
        string.Join(
            Environment.NewLine,
            new[] { StandardOutput, StandardError }
                .Where(text => !string.IsNullOrWhiteSpace(text)));
}

/// <summary>
/// Runs a command on the machine.
/// </summary>
/// <remarks>
/// <para>
/// The server role changes the machine: it installs the database engine, it
/// configures the instance, it opens the firewall. Every one of those changes
/// is a command, and every one of them is behind this seam, so that the
/// orchestration of the role can be exercised on a build agent that is not
/// Windows.
/// </para>
/// <para>
/// The seam is deliberately narrow: a file, its arguments, and what came
/// back. Nothing else about the machine is reached through it.
/// </para>
/// </remarks>
public interface IWindowsCommandRunner
{
    /// <summary>
    /// Runs a command and waits for it.
    /// </summary>
    /// <param name="fileName">The program to run.</param>
    /// <param name="arguments">Its arguments.</param>
    /// <param name="timeout">How long it is given.</param>
    /// <returns>What the command did.</returns>
    WindowsCommandResult Run(string fileName, string arguments, TimeSpan timeout);
}
