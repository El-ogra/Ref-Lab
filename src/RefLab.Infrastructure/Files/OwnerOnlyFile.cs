namespace RefLab.Infrastructure.Files;

/// <summary>
/// Restricts a file of the workstation to the operator who owns it.
/// </summary>
/// <remarks>
/// <para>
/// Two files of the workstation are written with the permissions of the
/// operator and not with the inherited ones: the connection profile of the
/// workstation — the one file of the laboratory that <em>can</em> carry a
/// credential, because an operator may type one into it — and the support
/// information file.
/// </para>
/// <para>
/// On Unix the mode of the file is set to 600. On Windows the permission of
/// the file is the permission of the folder that holds it, and the folder
/// the profile is written into is the per-user application data folder of
/// the operator, which Windows already protects; a deployment that demands
/// an explicit access control list applies it with the recipe of the
/// deployment runbook.
/// </para>
/// </remarks>
public static class OwnerOnlyFile
{
    /// <summary>
    /// Restricts a file to its owner.
    /// </summary>
    /// <param name="path">The path of the file.</param>
    /// <remarks>
    /// A file whose permissions cannot be changed keeps the permissions it
    /// was created with: the restriction is a hardening, and it must never
    /// stop the laboratory from working.
    /// </remarks>
    public static void Restrict(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return;
        }

        if (!OperatingSystem.IsWindows())
        {
            try
            {
                File.SetUnixFileMode(path, UnixFileMode.UserRead | UnixFileMode.UserWrite);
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
    }
}
