namespace RefLab.Infrastructure.Deployment.Server;

/// <summary>
/// The machine the role is running on.
/// </summary>
/// <remarks>
/// The role changes the machine: it installs the database engine, it changes
/// the configuration of a service, it writes the firewall. Both of those
/// need a machine that runs Windows and a session that is elevated, and the
/// role refuses to start when either is missing rather than failing later
/// with a message the operator cannot act on.
/// </remarks>
public interface IMachineEnvironment
{
    /// <summary>Whether the machine runs Windows.</summary>
    bool IsWindows { get; }

    /// <summary>Whether the session is elevated.</summary>
    bool IsElevated { get; }

    /// <summary>What the machine is.</summary>
    string Describe { get; }

    /// <summary>The account the installer runs under.</summary>
    string CurrentAccount { get; }
}

/// <summary>
/// The machine the role is running on, as it is.
/// </summary>
public sealed class MachineEnvironment : IMachineEnvironment
{
    /// <summary>
    /// The identifier of the high integrity level of a session.
    /// </summary>
    /// <remarks>
    /// A session that is elevated holds this group with the high mandatory
    /// label. It is read from the groups of the session itself, so that the
    /// check needs no Windows-only package.
    /// </remarks>
    private const string HighIntegritySid = "S-1-16-12288";

    private readonly IWindowsCommandRunner _commands;

    /// <summary>Initialises a new environment.</summary>
    /// <param name="commands">The runner of the commands of the machine.</param>
    public MachineEnvironment(IWindowsCommandRunner commands)
    {
        _commands = commands ?? throw new ArgumentNullException(nameof(commands));
    }

    /// <inheritdoc />
    public bool IsWindows => Environment.OSVersion.Platform == PlatformID.Win32NT;

    /// <inheritdoc />
    public bool IsElevated
    {
        get
        {
            var result = _commands.Run("whoami", "/groups", TimeSpan.FromMinutes(1));

            return result.Succeeded &&
                   result.StandardOutput.Contains(HighIntegritySid, StringComparison.OrdinalIgnoreCase);
        }
    }

    /// <inheritdoc />
    public string Describe => Environment.OSVersion.VersionString;

    /// <inheritdoc />
    public string CurrentAccount
    {
        get
        {
            var result = _commands.Run("whoami", string.Empty, TimeSpan.FromMinutes(1));

            return result.Succeeded ? result.StandardOutput.Trim() : "BUILTIN\\Administrators";
        }
    }
}
