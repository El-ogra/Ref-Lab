namespace RefLab.Infrastructure.Deployment.Server;

/// <summary>
/// The firewall of the machine, through the firewall of Windows.
/// </summary>
/// <remarks>
/// <para>
/// The rules are the ones of the deployment runbook: an inbound rule for the
/// TCP port of the database and an inbound rule for the UDP port of the
/// browser, each of them scoped to the network of the laboratory with
/// <c>remoteip</c>. The role never writes a rule without a network, so the
/// machine is never opened to every network it is attached to.
/// </para>
/// <para>
/// The name of a rule carries the instance and the port, so that a repeated
/// run finds the rule it wrote before and changes nothing.
/// </para>
/// </remarks>
public sealed class WindowsFirewallService : IFirewallService
{
    private readonly IWindowsCommandRunner _commands;

    /// <summary>Initialises a new firewall service.</summary>
    /// <param name="commands">The runner of the commands of the machine.</param>
    public WindowsFirewallService(IWindowsCommandRunner commands)
    {
        _commands = commands ?? throw new ArgumentNullException(nameof(commands));
    }

    /// <summary>
    /// The name of the rule of a port of the laboratory server.
    /// </summary>
    /// <param name="port">The port the rule opens.</param>
    /// <param name="protocol">The protocol of the rule.</param>
    /// <returns>The name of the rule.</returns>
    public static string RuleNameOf(int port, string protocol) =>
        $"RefLab {protocol} {port}";

    /// <inheritdoc />
    public bool RuleExists(string ruleName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(ruleName);

        var result = _commands.Run(
            "netsh",
            $"advfirewall firewall show rule name=\"{ruleName}\"",
            TimeSpan.FromMinutes(1));

        return result.Succeeded;
    }

    /// <inheritdoc />
    public bool EnsureInboundRule(string ruleName, string protocol, int localPort, string remoteNetwork)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(ruleName);
        ArgumentException.ThrowIfNullOrWhiteSpace(protocol);
        ArgumentException.ThrowIfNullOrWhiteSpace(remoteNetwork);

        if (RuleExists(ruleName))
        {
            if (RuleMatches(ruleName, protocol, localPort, remoteNetwork))
            {
                return false;
            }

            // The rule is there, and it is not the rule of the laboratory: it
            // is removed and written again, so that the port of the
            // laboratory is never left open to a network the laboratory did
            // not name.
            RemoveRule(ruleName);
        }

        var result = _commands.Run(
            "netsh",
            "advfirewall firewall add rule "
            + $"name=\"{ruleName}\" "
            + "dir=in "
            + "action=allow "
            + $"protocol={protocol} "
            + $"localport={localPort} "
            + $"remoteip={remoteNetwork}",
            TimeSpan.FromMinutes(1));

        if (!result.Succeeded)
        {
            throw new InvalidOperationException(
                "The firewall rule '" + ruleName + "' could not be created: " + result.Output);
        }

        return true;
    }

    /// <summary>
    /// Whether the rule of the machine is the rule the laboratory needs.
    /// </summary>
    /// <param name="ruleName">The name of the rule.</param>
    /// <param name="protocol">The protocol the rule has to open.</param>
    /// <param name="localPort">The port the rule has to open.</param>
    /// <param name="remoteNetwork">The network the rule has to be scoped to.</param>
    /// <returns><see langword="true"/> when the rule is the rule of the laboratory.</returns>
    /// <remarks>
    /// A rule that carries the name of the laboratory but opens the port to
    /// every network is not the rule of the laboratory, and the machine is
    /// not left with it.
    /// </remarks>
    private bool RuleMatches(string ruleName, string protocol, int localPort, string remoteNetwork)
    {
        var result = _commands.Run(
            "netsh",
            $"advfirewall firewall show rule name=\"{ruleName}\" verbose",
            TimeSpan.FromMinutes(1));

        if (!result.Succeeded)
        {
            return false;
        }

        var output = result.StandardOutput;

        return string.Equals(ValueOf(output, "Protocol:"), protocol, StringComparison.OrdinalIgnoreCase) &&
               string.Equals(ValueOf(output, "LocalPort:"), localPort.ToString(), StringComparison.OrdinalIgnoreCase) &&
               (ValueOf(output, "RemoteIP:") ?? string.Empty)
                   .Contains(remoteNetwork, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// The value of a line of the report of the firewall.
    /// </summary>
    /// <param name="output">What the firewall wrote.</param>
    /// <param name="label">The label of the value.</param>
    /// <returns>The value, or <see langword="null"/> when the firewall did not write it.</returns>
    private static string? ValueOf(string output, string label)
    {
        foreach (var line in output.Split('\n'))
        {
            var trimmed = line.Trim();

            if (!trimmed.StartsWith(label, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            return trimmed[label.Length..].Trim();
        }

        return null;
    }

    /// <inheritdoc />
    public bool RemoveRule(string ruleName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(ruleName);

        if (!RuleExists(ruleName))
        {
            return false;
        }

        var result = _commands.Run(
            "netsh",
            $"advfirewall firewall delete rule name=\"{ruleName}\"",
            TimeSpan.FromMinutes(1));

        return result.Succeeded;
    }
}
