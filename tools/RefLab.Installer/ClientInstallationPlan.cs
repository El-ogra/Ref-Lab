using RefLab.Infrastructure.Configuration;
using RefLab.Infrastructure.Deployment;

namespace RefLab.Installer;

/// <summary>
/// What the client role of the installer has to write, and whether it can.
/// </summary>
/// <remarks>
/// <para>
/// A client installation writes two files: the connection profile of the
/// workstation, and the installation record that remembers the role of the
/// machine. The profile belongs to the operator, and the record belongs to
/// the installation.
/// </para>
/// <para>
/// The folder of the installation is writable by the administrators of the
/// machine alone. A laboratory installs the product under Program Files, so
/// a client installation that runs from an ordinary prompt cannot write
/// into it — and the failure of an ordinary file write is an unhandled
/// exception, not a message the operator can act on.
/// </para>
/// <para>
/// The plan therefore decides two things: where the profile is written, and
/// whether the installation may proceed at all. When the installation
/// folder cannot be written and the session is not elevated, the plan
/// refuses the installation and names the folder and the way out.
/// </para>
/// </remarks>
public sealed record ClientInstallationPlan(
    string ProfilePath,
    string RecordPath,
    bool CanProceed,
    string? Refusal)
{
    /// <summary>
    /// Decides what the client role writes, and whether it may write it.
    /// </summary>
    /// <param name="installDirectory">The folder the laboratory is installed in.</param>
    /// <param name="isElevated">Whether the session the installer runs in is elevated.</param>
    /// <param name="installDirectoryIsWritable">
    /// Whether the folder of the installation can be written. When it is
    /// absent the answer is measured.
    /// </param>
    /// <returns>The plan of the installation.</returns>
    public static ClientInstallationPlan Decide(
        string installDirectory,
        bool isElevated,
        bool? installDirectoryIsWritable = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(installDirectory);

        var recordPath = InstallationRecordStore.PathOf(installDirectory);

        var writable = installDirectoryIsWritable ??
                       WorkstationProfilePaths.IsWritableDirectory(installDirectory);

        // The connection profile belongs to the operator: it is written
        // beside the application when that folder can be written, and into
        // the application data folder of the operator when it cannot. The
        // application reads the profile of the application folder first, and
        // the one of the operator second, so the workstation finds it either
        // way.
        var profilePath = writable
            ? Path.Combine(installDirectory, WorkstationConfiguration.FileName)
            : WorkstationProfilePaths.Fallback;

        if (!writable && !isElevated)
        {
            return new ClientInstallationPlan(
                profilePath,
                recordPath,
                false,
                "The installation folder '" + installDirectory + "' cannot be written by this account. " +
                "Run the installer again from a command prompt that is elevated, or install the laboratory " +
                "into a folder this account can write.");
        }

        return new ClientInstallationPlan(profilePath, recordPath, true, null);
    }
}
