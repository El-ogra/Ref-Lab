namespace RefLab.Infrastructure.Discovery;

/// <summary>
/// Asks the laboratory network for the instances of SQL Server it holds.
/// </summary>
/// <remarks>
/// <para>
/// The seam is the socket of the discovery. Everything above it — the order
/// of the mechanisms, the choice between several answers, the profile that
/// records what was found — is ordinary code that can be exercised on a
/// build agent that is not Windows, and the seam itself can be exercised
/// against a local responder on any platform.
/// </para>
/// <para>
/// The discovery never leaves the laboratory network: it is a broadcast on
/// the local segment, and nothing else.
/// </para>
/// </remarks>
public interface ISqlBrowserClient
{
    /// <summary>
    /// Asks the addresses for the instances they hold.
    /// </summary>
    /// <param name="addresses">The addresses to ask.</param>
    /// <param name="port">The UDP port of the browser.</param>
    /// <param name="timeout">How long the discovery waits for the answers.</param>
    /// <returns>The instances that answered.</returns>
    IReadOnlyList<DiscoveredInstance> Discover(
        IReadOnlyList<string> addresses,
        int port,
        TimeSpan timeout);
}
