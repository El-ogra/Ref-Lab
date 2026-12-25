namespace RefLab.Infrastructure.Deployment.Server;

/// <summary>
/// The state of the instance of SQL Server on the machine.
/// </summary>
/// <remarks>
/// <para>
/// The role has to know three things about the machine before it can change
/// them: whether the instance exists, which protocols it listens on, and
/// whether the SQL Server Browser — the service that lets a client find the
/// instance without being told its address — is running and starts on its own.
/// </para>
/// <para>
/// Everything the seam needs is reached through the commands of the machine,
/// so that the role can be exercised on a build agent that is not Windows.
/// </para>
/// </remarks>
public interface ISqlInstanceControl
{
    /// <summary>
    /// Whether the instance exists on the machine.
    /// </summary>
    /// <param name="instanceName">The name of the instance.</param>
    /// <returns><see langword="true"/> when the instance is installed.</returns>
    bool InstanceExists(string instanceName);

    /// <summary>
    /// Puts the registry of the machine back the way the laboratory found
    /// it.
    /// </summary>
    /// <param name="instanceName">The name of the instance.</param>
    /// <param name="serviceName">The name of the Windows service of the instance.</param>
    void RestoreLaboratoryRegistry(string instanceName, string serviceName);

    /// <summary>
    /// The name of the Windows service of the instance.
    /// </summary>
    /// <param name="instanceName">The name of the instance.</param>
    /// <returns>The name of the service, or <see langword="null"/> when the instance is not installed.</returns>
    string? ServiceNameOf(string instanceName);

    /// <summary>
    /// The account the service of the instance runs under.
    /// </summary>
    /// <param name="instanceName">The name of the instance.</param>
    /// <returns>The account, or <see langword="null"/> when it cannot be read.</returns>
    string? ServiceAccountOf(string instanceName);

    /// <summary>
    /// Whether a protocol of the instance is enabled.
    /// </summary>
    /// <param name="instanceName">The name of the instance.</param>
    /// <param name="protocol">The protocol: <c>Tcp</c> or <c>NamedPipes</c>.</param>
    /// <returns><see langword="true"/> when the protocol is enabled.</returns>
    bool IsProtocolEnabled(string instanceName, string protocol);

    /// <summary>
    /// Enables a protocol of the instance.
    /// </summary>
    /// <param name="instanceName">The name of the instance.</param>
    /// <param name="protocol">The protocol: <c>Tcp</c> or <c>NamedPipes</c>.</param>
    void EnableProtocol(string instanceName, string protocol);

    /// <summary>
    /// Whether a Windows service starts by itself.
    /// </summary>
    /// <param name="serviceName">The name of the service.</param>
    /// <returns><see langword="true"/> when the service starts automatically.</returns>
    bool IsServiceAutomatic(string serviceName);

    /// <summary>
    /// Makes a Windows service start by itself.
    /// </summary>
    /// <param name="serviceName">The name of the service.</param>
    void SetServiceAutomatic(string serviceName);

    /// <summary>
    /// Whether a Windows service is running.
    /// </summary>
    /// <param name="serviceName">The name of the service.</param>
    /// <returns><see langword="true"/> when the service is running.</returns>
    bool IsServiceRunning(string serviceName);

    /// <summary>
    /// Starts a Windows service.
    /// </summary>
    /// <param name="serviceName">The name of the service.</param>
    void StartService(string serviceName);

    /// <summary>
    /// Restarts a Windows service.
    /// </summary>
    /// <param name="serviceName">The name of the service.</param>
    void RestartService(string serviceName);

    /// <summary>
    /// Sets the account a Windows service runs under.
    /// </summary>
    /// <param name="serviceName">The name of the service.</param>
    /// <param name="account">The account, for example <c>NT Service\MSSQL$REFLAB</c>.</param>
    void SetServiceAccount(string serviceName, string account);

    /// <summary>
    /// Whether the instance accepts SQL authentication as well as Windows
    /// authentication.
    /// </summary>
    /// <param name="instanceName">The name of the instance.</param>
    /// <returns><see langword="true"/> when the instance is in mixed mode.</returns>
    bool IsMixedAuthenticationMode(string instanceName);

    /// <summary>
    /// Makes the instance accept SQL authentication as well as Windows
    /// authentication.
    /// </summary>
    /// <param name="instanceName">The name of the instance.</param>
    /// <remarks>
    /// The authentication mode of an installed instance is held by the
    /// registry of the instance, and the engine reads it when the service
    /// starts. The change is therefore followed by a restart of the service.
    /// </remarks>
    void SetMixedAuthenticationMode(string instanceName);
}
