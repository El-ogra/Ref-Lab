using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;

namespace RefLab.Presentation.Common;

/// <summary>
/// The support information of a workstation.
/// </summary>
/// <remarks>
/// <para>
/// A customer can be told which build is installed and what it is attached
/// to, and a support engineer can establish the build, the database and the
/// location of the diagnostic log in one action. The file carries exactly
/// those facts and nothing else: no patient identifier, no credential, and
/// no clinical data.
/// </para>
/// </remarks>
public static class SupportInformation
{
    /// <summary>
    /// The version of the build that is installed.
    /// </summary>
    /// <returns>The informational version of the assembly.</returns>
    public static string VersionOf() =>
        typeof(SupportInformation).Assembly
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()
            ?.InformationalVersion
        ?? typeof(SupportInformation).Assembly.GetName().Version?.ToString()
        ?? "0.0.0";

    /// <summary>
    /// The moment the build was produced.
    /// </summary>
    /// <returns>
    /// The timestamp of the program file that was deployed, in the
    /// invariant form. It is empty when the deployment carries no file of
    /// its own, which is the case of a single-file publication.
    /// </returns>
    public static string BuildDateOf()
    {
        var location = typeof(SupportInformation).Assembly.Location;

        if (string.IsNullOrWhiteSpace(location) || !File.Exists(location))
        {
            return string.Empty;
        }

        return File.GetLastWriteTimeUtc(location)
            .ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// Builds the text of the support information.
    /// </summary>
    /// <param name="database">The laboratory database the workstation is attached to.</param>
    /// <param name="server">The server the laboratory database is held on.</param>
    /// <param name="logPath">The file the diagnostic log is written to.</param>
    /// <param name="configurationPath">The configuration file of the workstation.</param>
    /// <returns>The text of the support information.</returns>
    public static string Build(
        string database,
        string server,
        string logPath,
        string configurationPath)
    {
        var text = new StringBuilder();

        text.AppendLine("Ref Lab — support information");
        text.AppendLine();
        text.AppendLine("Version        : " + VersionOf());
        text.AppendLine("Build          : " + BuildDateOf());
        text.AppendLine("Runtime        : " + Environment.Version);
        text.AppendLine("Operating system: " + Environment.OSVersion);
        text.AppendLine("64-bit process : " + Environment.Is64BitProcess);
        text.AppendLine("Culture        : " + CultureInfo.CurrentCulture.Name);
        text.AppendLine("Database       : " + database);
        text.AppendLine("Server         : " + server);
        text.AppendLine("Diagnostic log : " + logPath);
        text.AppendLine("Configuration  : " + configurationPath);
        text.AppendLine("Written        : " + DateTimeOffset.Now.ToString("yyyy-MM-dd HH:mm:ss zzz", CultureInfo.InvariantCulture));

        return text.ToString();
    }

    /// <summary>
    /// Writes the support information to a file.
    /// </summary>
    /// <param name="path">The file the information is written to.</param>
    /// <param name="content">The text of the support information.</param>
    /// <returns>The path of the file that was written.</returns>
    public static string Write(string path, string content)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        ArgumentNullException.ThrowIfNull(content);

        var directory = Path.GetDirectoryName(path);

        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }

        File.WriteAllText(path, content, Encoding.UTF8);

        return path;
    }
}
