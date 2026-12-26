namespace RefLab.Infrastructure.Configuration;

/// <summary>
/// Where the connection profile of a workstation lives.
/// </summary>
/// <remarks>
/// <para>
/// The profile is read from the folder of the application. That folder is
/// writable by the administrator of the machine alone, and a workstation
/// installed under Program Files — which is where a laboratory installs it —
/// cannot write into it.
/// </para>
/// <para>
/// The profile is therefore <b>written</b> to the folder of the application
/// when that folder can be written, and to the per-user application data
/// folder of the operator when it cannot. It is <b>read</b> from the folder
/// of the application when it holds one, and from the per-user folder when
/// it does not.
/// </para>
/// <para>
/// The consequence is the one the laboratory needs: a client workstation
/// that was installed under Program Files starts, finds the laboratory
/// server and keeps the address it found, and the laboratory is not
/// unreachable because of a file it may not write.
/// </para>
/// </remarks>
public static class WorkstationProfilePaths
{
    /// <summary>
    /// The profile next to the application.
    /// </summary>
    public static string Primary =>
        Path.Combine(AppContext.BaseDirectory, WorkstationConfiguration.FileName);

    /// <summary>
    /// The profile in the per-user application data folder of the operator.
    /// </summary>
    public static string Fallback
    {
        get
        {
            var root = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);

            if (string.IsNullOrWhiteSpace(root))
            {
                root = AppContext.BaseDirectory;
            }

            return Path.Combine(root, "RefLab", WorkstationConfiguration.FileName);
        }
    }

    /// <summary>
    /// The profile the workstation writes to.
    /// </summary>
    /// <returns>
    /// The profile next to the application when that folder can be written,
    /// and the profile of the per-user application data folder otherwise.
    /// </returns>
    public static string Preferred() =>
        PathFor(IsWritableDirectory(Path.GetDirectoryName(Primary)));

    /// <summary>
    /// The profile the workstation writes to, for a known folder.
    /// </summary>
    /// <param name="primaryIsWritable">Whether the folder of the application can be written.</param>
    /// <returns>
    /// The profile next to the application when the folder can be written,
    /// and the profile of the per-user application data folder otherwise.
    /// </returns>
    public static string PathFor(bool primaryIsWritable) =>
        primaryIsWritable ? Primary : Fallback;

    /// <summary>
    /// The profile the workstation reads from.
    /// </summary>
    /// <returns>
    /// The profile next to the application when it exists, the profile of
    /// the per-user application data folder when that one exists, and
    /// <see langword="null"/> when the workstation carries none.
    /// </returns>
    public static string? ReadPath()
    {
        if (File.Exists(Primary))
        {
            return Primary;
        }

        return File.Exists(Fallback) ? Fallback : null;
    }

    /// <summary>
    /// Whether a folder can be written by the operator.
    /// </summary>
    /// <param name="directory">The folder.</param>
    /// <returns>
    /// <see langword="true"/> when a file can be created in the folder;
    /// <see langword="false"/> otherwise.
    /// </returns>
    /// <remarks>
    /// The answer is measured, not assumed: a file is created and removed
    /// again. A folder that does not exist is created first, and a folder
    /// that cannot be created is not writable.
    /// </remarks>
    public static bool IsWritableDirectory(string? directory)
    {
        if (string.IsNullOrWhiteSpace(directory))
        {
            return false;
        }

        try
        {
            if (!Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
            }

            var probe = Path.Combine(
                directory,
                ".reflab-write-probe-" + Guid.NewGuid().ToString("N"));

            using (var stream = new FileStream(
                       probe,
                       FileMode.CreateNew,
                       FileAccess.Write,
                       FileShare.None,
                       1,
                       FileOptions.DeleteOnClose))
            {
                stream.WriteByte(0);
            }

            return true;
        }
        catch (UnauthorizedAccessException)
        {
            return false;
        }
        catch (IOException)
        {
            return false;
        }
    }
}
