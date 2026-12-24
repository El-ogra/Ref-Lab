using System.Globalization;
using System.Text.RegularExpressions;

namespace RefLab.Infrastructure.Deployment;

/// <summary>
/// The log of an installation: one line per step, so that a failure can be
/// diagnosed without the developer who ran it.
/// </summary>
/// <remarks>
/// <para>
/// The log is written next to the other files of the laboratory and is kept
/// with the same retention as the diagnostic log of the workstation.
/// </para>
/// <para>
/// <b>The log carries no credential.</b> A step may have to mention a
/// parameter — the unattended command line of an installer, for instance —
/// and a parameter that names a secret is masked before the line is written.
/// The masking is applied to every line, so that no step can leak a password
/// by forgetting to mask it.
/// </para>
/// </remarks>
public sealed class InstallationLog : IDisposable
{
    private static readonly Regex Credential = new(
        @"(?<name>password|pwd|secret|credential|token)\s*[=:]\s*(?<value>[^\s""']+)",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private readonly StreamWriter _writer;

    /// <summary>
    /// Opens the log of an installation.
    /// </summary>
    /// <param name="path">The path of the log file.</param>
    public InstallationLog(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        var folder = Path.GetDirectoryName(Path.GetFullPath(path));

        if (!string.IsNullOrEmpty(folder))
        {
            Directory.CreateDirectory(folder);
        }

        _writer = new StreamWriter(path, append: true) { AutoFlush = true };
    }

    /// <summary>
    /// Writes the outcome of a step.
    /// </summary>
    /// <param name="step">What the step was.</param>
    /// <param name="outcome">What the step did.</param>
    public void Step(string step, string outcome) => Write("step", step, outcome);

    /// <summary>
    /// Writes the failure of a step.
    /// </summary>
    /// <param name="step">What the step was.</param>
    /// <param name="reason">Why it failed.</param>
    public void Failure(string step, string reason) => Write("failure", step, reason);

    /// <summary>
    /// The line as it is written, with every credential masked.
    /// </summary>
    /// <param name="kind">The kind of the entry.</param>
    /// <param name="step">What the step was.</param>
    /// <param name="detail">What the step did.</param>
    /// <returns>The line.</returns>
    public static string Mask(string kind, string step, string detail) =>
        Credential.Replace(
            string.Format(CultureInfo.InvariantCulture, "{0} | {1} | {2}", kind, step, detail),
            match => match.Groups["name"].Value + "=***");

    /// <inheritdoc />
    public void Dispose() => _writer.Dispose();

    private void Write(string kind, string step, string detail)
    {
        _writer.WriteLine(Mask(kind, step, detail));
    }
}
