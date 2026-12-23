using System.Text;
using Microsoft.Extensions.Logging;

namespace RefLab.Infrastructure.Logging;

/// <summary>
/// A logging provider that writes the diagnostic log of the workstation to a
/// file.
/// </summary>
/// <remarks>
/// <para>
/// The application is launched from a shortcut and has no console to write
/// to, so the default providers of the host leave the operator with no
/// evidence at all when something goes wrong. The provider writes the log to
/// a file under the application data directory of the workstation, where a
/// support engineer can collect it.
/// </para>
/// <para>
/// The file is kept small: when it reaches its limit it is rolled over and
/// the older rolls are removed, so that the log of a workstation that has
/// been running for a year does not fill the disk.
/// </para>
/// <para>
/// The log carries the name of the request, its duration and its failure.
/// It carries no patient identifier: the behaviour logs the name of the
/// request and not its payload, and the **message of a failure is not written
/// either** — a domain exception carries the identifier of the record it is
/// about, and the durable file must not become a second copy of the
/// laboratory's data. The type of the failure and the stack it came from are
/// written instead.
/// </para>
/// </remarks>
public sealed class FileLoggerProvider : ILoggerProvider
{
    /// <summary>The size a log file may reach before it is rolled over.</summary>
    public const long DefaultMaximumFileSize = 2 * 1024 * 1024;

    /// <summary>The number of rolled-over files that are kept.</summary>
    public const int DefaultRetainedFiles = 3;

    private readonly long _maximumFileSize;
    private readonly int _retainedFiles;
    private readonly object _gate = new();

    /// <summary>Initialises a new provider.</summary>
    /// <param name="path">The file the log is written to.</param>
    /// <param name="maximumFileSize">The size the file may reach before it is rolled over.</param>
    /// <param name="retainedFiles">The number of rolled-over files that are kept.</param>
    public FileLoggerProvider(
        string path,
        long maximumFileSize = DefaultMaximumFileSize,
        int retainedFiles = DefaultRetainedFiles)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        Path = path;
        _maximumFileSize = maximumFileSize;
        _retainedFiles = retainedFiles;
    }

    /// <summary>The file the log is written to.</summary>
    public string Path { get; }

    /// <summary>
    /// The log file of the workstation, under the application data directory.
    /// </summary>
    /// <param name="fileName">The name of the log file.</param>
    /// <returns>The full path of the log file.</returns>
    public static string DefaultPath(string fileName = "reflab.log")
    {
        var root = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);

        if (string.IsNullOrWhiteSpace(root))
        {
            root = AppContext.BaseDirectory;
        }

        return System.IO.Path.Combine(root, "RefLab", "logs", fileName);
    }

    /// <inheritdoc />
    public ILogger CreateLogger(string categoryName) => new FileLogger(this, categoryName);

    /// <inheritdoc />
    public void Dispose()
    {
    }

    /// <summary>
    /// Writes one line of the log.
    /// </summary>
    /// <param name="category">The category of the record.</param>
    /// <param name="level">The level of the record.</param>
    /// <param name="message">The message of the record.</param>
    /// <param name="exception">The cause of the record, when it carries one.</param>
    internal void Write(string category, LogLevel level, string message, Exception? exception)
    {
        var line = new StringBuilder();

        line.Append(DateTimeOffset.UtcNow.ToString("yyyy-MM-dd HH:mm:ss.fffZ"));
        line.Append(' ');
        line.Append(level.ToString().ToUpperInvariant());
        line.Append(' ');
        line.Append(category);
        line.Append(" | ");
        line.Append(message);

        if (exception is not null)
        {
            // The type of the failure and where it happened are written; the
            // message of the failure is not. A domain exception carries the
            // identifier of the record it is about — "Patient '3f2b...' was
            // not found" — and a durable file that holds patient identifiers
            // is a second copy of the laboratory's data. The type and the
            // stack tell a support engineer what went wrong and where, and
            // they carry no clinical or personal data.
            line.Append(" | ");
            line.Append(exception.GetType().Name);
            line.Append(Environment.NewLine);

            var trace = exception.StackTrace;

            if (!string.IsNullOrWhiteSpace(trace))
            {
                line.Append("  ");
                line.Append(trace.Replace(Environment.NewLine, Environment.NewLine + "  "));
            }
        }

        line.Append(Environment.NewLine);

        lock (_gate)
        {
            try
            {
                var directory = System.IO.Path.GetDirectoryName(Path);

                if (!string.IsNullOrWhiteSpace(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                RollIfNeeded(line.Length);

                File.AppendAllText(Path, line.ToString(), Encoding.UTF8);

                RestrictPermissions();
            }
            catch (IOException)
            {
                // The log is evidence, not the work itself: a log that cannot
                // be written must not stop the laboratory from working.
            }
            catch (UnauthorizedAccessException)
            {
                // The log is evidence, not the work itself.
            }
        }
    }

    /// <summary>
    /// Restricts the permissions of the log file to the operator who owns it.
    /// </summary>
    /// <remarks>
    /// The log of the workstation holds the name of every request the
    /// laboratory made and the failure of the ones that failed. It does not
    /// hold a patient identifier, but it is still the trace of the work of
    /// the laboratory, and the file is therefore readable by its owner alone
    /// wherever the operating system says so. On Windows the permissions of
    /// the folder of the laboratory decide, and the deployment runbook says
    /// so.
    /// </remarks>
    private void RestrictPermissions()
    {
        if (OperatingSystem.IsWindows())
        {
            return;
        }

        try
        {
            File.SetUnixFileMode(Path, UnixFileMode.UserRead | UnixFileMode.UserWrite);
        }
        catch (UnauthorizedAccessException)
        {
            // The file keeps the permissions it was created with.
        }
        catch (IOException)
        {
            // The file keeps the permissions it was created with.
        }
    }

    /// <summary>
    /// Rolls the log over when it has reached its limit.
    /// </summary>
    /// <param name="incomingLength">The length of the line that is about to be written.</param>
    private void RollIfNeeded(int incomingLength)
    {
        var file = new FileInfo(Path);

        if (!file.Exists || file.Length + incomingLength <= _maximumFileSize)
        {
            return;
        }

        // The oldest roll is removed, and the others move up by one, so that
        // the log of the workstation never grows without bound.
        var oldest = Path + "." + _retainedFiles.ToString(System.Globalization.CultureInfo.InvariantCulture);

        if (File.Exists(oldest))
        {
            File.Delete(oldest);
        }

        for (var index = _retainedFiles - 1; index >= 1; index--)
        {
            var from = Path + "." + index.ToString(System.Globalization.CultureInfo.InvariantCulture);
            var to = Path + "." + (index + 1).ToString(System.Globalization.CultureInfo.InvariantCulture);

            if (File.Exists(from))
            {
                File.Move(from, to, overwrite: true);
            }
        }

        var first = Path + ".1";

        if (File.Exists(first))
        {
            File.Delete(first);
        }

        File.Move(Path, first);
    }
}
