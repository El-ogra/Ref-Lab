using System.Text.RegularExpressions;

namespace RefLab.Infrastructure.Deployment.Server;

/// <summary>
/// The instance of SQL Server on the machine, through the registry and the
/// service control of Windows.
/// </summary>
/// <remarks>
/// <para>
/// The registry of the instance carries the protocols it listens on and the
/// authentication mode it accepts, and the service control carries its start
/// type. Both are reached through the commands of the machine — <c>reg</c>
/// and <c>sc</c> — so that this type needs no Windows-only package and so
/// that the role can be exercised against a fake runner on a build agent
/// that is not Windows.
/// </para>
/// <para>
/// The key of the instance is not assumed. It is read from the
/// <c>Instance Names\SQL</c> key of the registry, which maps the name of the
/// instance to the key of that version of the product, so the role works with
/// the instance of any version of the engine.
/// </para>
/// </remarks>
public sealed class WindowsSqlInstanceControl : ISqlInstanceControl
{
    /// <summary>The name of the service of the SQL Server Browser.</summary>
    public const string BrowserServiceName = "SQLBrowser";

    private const string InstanceNamesKey = @"HKLM\SOFTWARE\Microsoft\Microsoft SQL Server\Instance Names\SQL";

    private const string ProductRoot = @"HKLM\SOFTWARE\Microsoft\Microsoft SQL Server";

    private readonly IWindowsCommandRunner _commands;

    /// <summary>Initialises a new control.</summary>
    /// <param name="commands">The runner of the commands of the machine.</param>
    public WindowsSqlInstanceControl(IWindowsCommandRunner commands)
    {
        _commands = commands ?? throw new ArgumentNullException(nameof(commands));
    }

    /// <inheritdoc />
    public bool InstanceExists(string instanceName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(instanceName);

        return InstanceKeyOf(instanceName) is not null;
    }

    /// <inheritdoc />
    public string? ServiceNameOf(string instanceName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(instanceName);

        return InstanceExists(instanceName) ? "MSSQL$" + instanceName : null;
    }

    /// <inheritdoc />
    public string? ServiceAccountOf(string instanceName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(instanceName);

        var serviceName = ServiceNameOf(instanceName);

        if (serviceName is null)
        {
            return null;
        }

        var result = _commands.Run("sc", $@"qc ""{serviceName}""", TimeSpan.FromMinutes(1));

        if (!result.Succeeded)
        {
            return null;
        }

        var match = Regex.Match(result.StandardOutput, @"SERVICE_START_NAME\s*:\s*(?<name>.+)", RegexOptions.IgnoreCase);

        return match.Success ? match.Groups["name"].Value.Trim() : null;
    }

    /// <inheritdoc />
    public bool IsProtocolEnabled(string instanceName, string protocol)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(instanceName);
        ArgumentException.ThrowIfNullOrWhiteSpace(protocol);

        var key = InstanceKeyOf(instanceName);

        if (key is null)
        {
            return false;
        }

        var result = _commands.Run(
            "reg",
            $@"query ""{key}\MSSQLServer\SuperSocketNetLib\{protocol}"" /v Enabled",
            TimeSpan.FromMinutes(1));

        if (!result.Succeeded)
        {
            return false;
        }

        var match = Regex.Match(result.StandardOutput, @"Enabled\s+REG_DWORD\s+0x(?<value>[0-9a-fA-F]+)");

        if (!match.Success)
        {
            return false;
        }

        return match.Groups["value"].Value.Equals("1", StringComparison.OrdinalIgnoreCase);
    }

    /// <inheritdoc />
    public void EnableProtocol(string instanceName, string protocol)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(instanceName);
        ArgumentException.ThrowIfNullOrWhiteSpace(protocol);

        var key = InstanceKeyOf(instanceName)
                  ?? throw new InvalidOperationException(
                      "The instance '" + instanceName + "' is not installed on this machine.");

        var result = _commands.Run(
            "reg",
            $@"add ""{key}\MSSQLServer\SuperSocketNetLib\{protocol}"" /v Enabled /t REG_DWORD /d 1 /f",
            TimeSpan.FromMinutes(1));

        if (!result.Succeeded)
        {
            throw new InvalidOperationException(
                "The protocol '" + protocol + "' of the instance '" + instanceName +
                "' could not be enabled: " + result.Output);
        }
    }

    /// <inheritdoc />
    public bool IsServiceAutomatic(string serviceName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(serviceName);

        var result = _commands.Run("sc", $@"qc ""{serviceName}""", TimeSpan.FromMinutes(1));

        if (!result.Succeeded)
        {
            return false;
        }

        var match = Regex.Match(result.StandardOutput, @"START_TYPE\s*:\s*(?<type>\S+)", RegexOptions.IgnoreCase);

        return match.Success &&
               match.Groups["type"].Value.Equals("AUTO_START", StringComparison.OrdinalIgnoreCase);
    }

    /// <inheritdoc />
    public void SetServiceAutomatic(string serviceName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(serviceName);

        var result = _commands.Run("sc", $@"config ""{serviceName}"" start= auto", TimeSpan.FromMinutes(1));

        if (!result.Succeeded)
        {
            throw new InvalidOperationException(
                "The service '" + serviceName + "' could not be set to start automatically: " + result.Output);
        }
    }

    /// <inheritdoc />
    public bool IsServiceRunning(string serviceName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(serviceName);

        var result = _commands.Run("sc", $@"query ""{serviceName}""", TimeSpan.FromMinutes(1));

        return result.Succeeded &&
               result.StandardOutput.Contains("RUNNING", StringComparison.OrdinalIgnoreCase);
    }

    /// <inheritdoc />
    public void StartService(string serviceName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(serviceName);

        var result = _commands.Run("sc", $@"start ""{serviceName}""", TimeSpan.FromMinutes(2));

        // 1056 is the answer of the service control manager when the service
        // is already running, which is the state a restart ends in.
        if (!result.Succeeded && result.ExitCode != 1056)
        {
            throw new InvalidOperationException(
                "The service '" + serviceName + "' could not be started: " + result.Output);
        }
    }

    /// <inheritdoc />
    public void RestartService(string serviceName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(serviceName);

        var stopped = _commands.Run("sc", $@"stop ""{serviceName}""", TimeSpan.FromMinutes(5));

        // 1062 is the answer of the service control manager when the service
        // was not running, which is a state a restart starts from. Every
        // other answer means the service is still running with its old
        // settings, and the settings the role has just written would never
        // be read.
        if (!stopped.Succeeded && stopped.ExitCode != 1062)
        {
            throw new InvalidOperationException(
                "The service '" + serviceName + "' could not be stopped: " + stopped.Output);
        }

        StartService(serviceName);
    }

    /// <inheritdoc />
    public void SetServiceAccount(string serviceName, string account)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(serviceName);
        ArgumentException.ThrowIfNullOrWhiteSpace(account);

        // The account of the service of the instance is a virtual account of
        // the product, so it carries no password of its own.
        var result = _commands.Run("sc", $@"config ""{serviceName}"" obj= ""{account}""", TimeSpan.FromMinutes(1));

        if (!result.Succeeded)
        {
            throw new InvalidOperationException(
                "The service '" + serviceName + "' could not be moved to the account '" + account + "': " + result.Output);
        }
    }

    /// <inheritdoc />
    public bool IsMixedAuthenticationMode(string instanceName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(instanceName);

        var key = InstanceKeyOf(instanceName);

        if (key is null)
        {
            return false;
        }

        var result = _commands.Run("reg", $@"query ""{key}\MSSQLServer"" /v LoginMode", TimeSpan.FromMinutes(1));

        if (!result.Succeeded)
        {
            return false;
        }

        var match = Regex.Match(result.StandardOutput, @"LoginMode\s+REG_DWORD\s+0x(?<value>[0-9a-fA-F]+)");

        if (!match.Success)
        {
            return false;
        }

        // LoginMode 0 is the mixed mode: the instance accepts SQL
        // authentication as well as Windows authentication. 1 and 2 are the
        // Windows-only modes.
        return match.Groups["value"].Value.Equals("0", StringComparison.OrdinalIgnoreCase);
    }

    /// <inheritdoc />
    public void SetMixedAuthenticationMode(string instanceName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(instanceName);

        var key = InstanceKeyOf(instanceName)
                  ?? throw new InvalidOperationException(
                      "The instance '" + instanceName + "' is not installed on this machine.");

        var result = _commands.Run("reg", $@"add ""{key}\MSSQLServer"" /v LoginMode /t REG_DWORD /d 0 /f", TimeSpan.FromMinutes(1));

        if (!result.Succeeded)
        {
            throw new InvalidOperationException(
                "The authentication mode of the instance '" + instanceName +
                "' could not be changed: " + result.Output);
        }
    }

    /// <inheritdoc />
    public void RestoreLaboratoryRegistry(string instanceName, string serviceName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(instanceName);
        ArgumentException.ThrowIfNullOrWhiteSpace(serviceName);

        // The browser goes back to the start type it had before the
        // laboratory was installed, the service of the instance goes back to
        // the local system, and the authentication mode and the protocols of
        // the instance are switched off. What the laboratory wrote on the
        // machine is undone; what the engine itself wrote is left alone.
        _commands.Run("sc", $@"config ""{BrowserServiceName}"" start= demand", TimeSpan.FromMinutes(1));

        _commands.Run("sc", $@"config ""{serviceName}"" obj= ""LocalSystem""", TimeSpan.FromMinutes(1));

        var key = InstanceKeyOf(instanceName);

        if (key is null)
        {
            return;
        }

        _commands.Run("reg", $@"add ""{key}\MSSQLServer"" /v LoginMode /t REG_DWORD /d 1 /f", TimeSpan.FromMinutes(1));

        foreach (var protocol in new[] { "Tcp", "NamedPipes" })
        {
            _commands.Run(
                "reg",
                $@"add ""{key}\MSSQLServer\SuperSocketNetLib\{protocol}"" /v Enabled /t REG_DWORD /d 0 /f",
                TimeSpan.FromMinutes(1));
        }
    }

    /// <summary>
    /// The registry key of the instance.
    /// </summary>
    /// <param name="instanceName">The name of the instance.</param>
    /// <returns>The key, or <see langword="null"/> when the instance is not installed.</returns>
    private string? InstanceKeyOf(string instanceName)
    {
        var result = _commands.Run(
            "reg",
            $@"query ""{InstanceNamesKey}"" /v {instanceName}",
            TimeSpan.FromMinutes(1));

        if (!result.Succeeded)
        {
            return null;
        }

        var match = Regex.Match(result.StandardOutput, @"REG_SZ\s+(?<key>[A-Za-z0-9_.]+)");

        return match.Success ? ProductRoot + "\\" + match.Groups["key"].Value : null;
    }
}
