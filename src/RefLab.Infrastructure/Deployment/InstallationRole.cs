namespace RefLab.Infrastructure.Deployment;

/// <summary>
/// The role a machine plays in the laboratory.
/// </summary>
/// <remarks>
/// <para>
/// The laboratory is installed on more than one machine: one of them holds
/// the laboratory database, and the others reach it. The installer asks
/// once which of the two the machine is, and the answer is written to the
/// installation record, so that the role can be changed later without
/// reinstalling the application.
/// </para>
/// </remarks>
public enum InstallationRole
{
    /// <summary>
    /// The machine holds the laboratory database: SQL Server, the database,
    /// the schema, the catalogue and the first administrator.
    /// </summary>
    Server = 1,

    /// <summary>
    /// The machine reaches the laboratory database of another machine.
    /// </summary>
    Client = 2,
}

/// <summary>
/// Reads the role of a machine from what the operator typed.
/// </summary>
public static class InstallationRoleParser
{
    /// <summary>
    /// Reads a role from its name.
    /// </summary>
    /// <param name="value">
    /// What the operator typed: <c>server</c> or <c>client</c>, without regard
    /// to case.
    /// </param>
    /// <param name="role">The role, when the value names one.</param>
    /// <returns>
    /// <see langword="true"/> when the value names a role.
    /// </returns>
    public static bool TryParse(string? value, out InstallationRole role)
    {
        switch (value?.Trim().ToLowerInvariant())
        {
            case "server":
            case "lab server":
            case "laboratory server":
                role = InstallationRole.Server;
                return true;

            case "client":
            case "workstation":
                role = InstallationRole.Client;
                return true;

            default:
                role = InstallationRole.Server;
                return false;
        }
    }

    /// <summary>
    /// The name of a role, as the installer prints it.
    /// </summary>
    /// <param name="role">The role.</param>
    /// <returns>The name of the role.</returns>
    public static string Describe(InstallationRole role) => role switch
    {
        InstallationRole.Server => "server",
        InstallationRole.Client => "client",
        _ => "unknown",
    };
}
