namespace RefLab.Infrastructure.Discovery;

/// <summary>
/// An instance of SQL Server that answered on the laboratory network.
/// </summary>
/// <param name="ServerName">The name of the machine the instance runs on.</param>
/// <param name="InstanceName">The name of the instance.</param>
/// <param name="Version">The version of the engine, as the browser reported it.</param>
/// <param name="TcpPort">The TCP port of the instance, when the browser reported it.</param>
public sealed record DiscoveredInstance(
    string ServerName,
    string InstanceName,
    string Version,
    int? TcpPort)
{
    /// <summary>
    /// The instance, as the operator reads it.
    /// </summary>
    /// <returns>The name of the machine and the name of the instance.</returns>
    public string Describe() =>
        string.IsNullOrWhiteSpace(ServerName) ? InstanceName : ServerName + "\\" + InstanceName;
}
