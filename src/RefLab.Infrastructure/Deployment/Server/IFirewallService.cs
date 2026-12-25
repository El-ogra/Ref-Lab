namespace RefLab.Infrastructure.Deployment.Server;

/// <summary>
/// The firewall rules of the laboratory.
/// </summary>
/// <remarks>
/// <para>
/// The rules of the laboratory server are scoped to the laboratory network and
/// to nothing else. The seam states that as a requirement of its own
/// signature: a rule is described by the network it opens to, and there is no
/// way to describe a rule that opens to every network.
/// </para>
/// </remarks>
public interface IFirewallService
{
    /// <summary>
    /// Whether a rule of that name exists.
    /// </summary>
    /// <param name="ruleName">The name of the rule.</param>
    /// <returns><see langword="true"/> when the rule exists.</returns>
    bool RuleExists(string ruleName);

    /// <summary>
    /// Makes sure that an inbound rule exists.
    /// </summary>
    /// <param name="ruleName">The name of the rule.</param>
    /// <param name="protocol">The protocol of the rule: <c>TCP</c> or <c>UDP</c>.</param>
    /// <param name="localPort">The port the rule opens.</param>
    /// <param name="remoteNetwork">
    /// The network the rule opens to, for example <c>192.168.10.0/24</c>.
    /// </param>
    /// <returns><see langword="true"/> when the rule was created.</returns>
    bool EnsureInboundRule(string ruleName, string protocol, int localPort, string remoteNetwork);

    /// <summary>
    /// Removes a rule.
    /// </summary>
    /// <param name="ruleName">The name of the rule.</param>
    /// <returns><see langword="true"/> when a rule was removed.</returns>
    bool RemoveRule(string ruleName);
}
