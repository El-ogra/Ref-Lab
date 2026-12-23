namespace RefLab.Presentation.Bootstrap;

/// <summary>
/// The paths of the workstation that a support engineer has to be told
/// about.
/// </summary>
/// <remarks>
/// The diagnostic log of the workstation and the configuration file of the
/// workstation are the two paths a support engineer asks for first: the log
/// carries the evidence of what went wrong, and the configuration file says
/// which laboratory the workstation was attached to.
/// </remarks>
public sealed class WorkstationPaths
{
    /// <summary>Initialises a new instance.</summary>
    /// <param name="logPath">The file the diagnostic log is written to.</param>
    /// <param name="configurationPath">The configuration file of the workstation.</param>
    public WorkstationPaths(string logPath, string configurationPath)
    {
        LogPath = logPath;
        ConfigurationPath = configurationPath;
    }

    /// <summary>The file the diagnostic log is written to.</summary>
    public string LogPath { get; }

    /// <summary>The configuration file of the workstation.</summary>
    public string ConfigurationPath { get; }
}
