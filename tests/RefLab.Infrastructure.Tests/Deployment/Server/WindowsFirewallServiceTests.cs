using RefLab.Infrastructure.Deployment.Server;

namespace RefLab.Infrastructure.Tests.Deployment.Server;

/// <summary>
/// The firewall of the laboratory server.
/// </summary>
/// <remarks>
/// <para>
/// The role of the laboratory opens the two ports of the server to the
/// network of the laboratory alone.
/// </para>
/// <para>
/// A rule that carries the name of the laboratory and opens its port to
/// every network is not the rule of the laboratory, and the machine is not
/// left with it.
/// </para>
/// </remarks>
public sealed class WindowsFirewallServiceTests
{
    [Fact]
    public void The_rule_of_the_laboratory_is_not_written_again()
    {
        var commands = new RecordingRunner
        {
            RuleOutput = "Rule Name: RefLab TCP 1433\nProtocol: TCP\nLocalPort: 1433\nRemoteIP: 192.168.10.0/24\n",
        };

        var firewall = new WindowsFirewallService(commands);

        var created = firewall.EnsureInboundRule("RefLab TCP 1433", "TCP", 1433, "192.168.10.0/24");

        Assert.False(created);
        Assert.DoesNotContain(
            commands.Commands,
            command => command.Arguments.Contains("add rule", StringComparison.Ordinal));
    }

    [Fact]
    public void A_rule_that_is_open_to_every_network_is_written_again()
    {
        var commands = new RecordingRunner
        {
            RuleOutput = "Rule Name: RefLab TCP 1433\nProtocol: TCP\nLocalPort: 1433\nRemoteIP: Any\n",
        };

        var firewall = new WindowsFirewallService(commands);

        var created = firewall.EnsureInboundRule("RefLab TCP 1433", "TCP", 1433, "192.168.10.0/24");

        Assert.True(created);

        Assert.Contains(
            commands.Commands,
            command => command.Arguments.Contains("delete rule", StringComparison.Ordinal));

        Assert.Contains(
            commands.Commands,
            command => command.Arguments.Contains("add rule", StringComparison.Ordinal));
    }

    [Fact]
    public void A_rule_that_opens_another_port_is_written_again()
    {
        var commands = new RecordingRunner
        {
            RuleOutput = "Rule Name: RefLab TCP 1433\nProtocol: TCP\nLocalPort: 1434\nRemoteIP: 192.168.10.0/24\n",
        };

        var firewall = new WindowsFirewallService(commands);

        var created = firewall.EnsureInboundRule("RefLab TCP 1433", "TCP", 1433, "192.168.10.0/24");

        Assert.True(created);
    }

    /// <summary>
    /// A runner that answers with the report of a rule.
    /// </summary>
    private sealed class RecordingRunner : IWindowsCommandRunner
    {
        public List<(string FileName, string Arguments)> Commands { get; } = new();

        public string RuleOutput { get; set; } = string.Empty;

        public WindowsCommandResult Run(string fileName, string arguments, TimeSpan timeout)
        {
            Commands.Add((fileName, arguments));

            if (arguments.Contains("show rule", StringComparison.Ordinal))
            {
                return new WindowsCommandResult(0, RuleOutput, string.Empty);
            }

            return new WindowsCommandResult(0, string.Empty, string.Empty);
        }
    }
}
