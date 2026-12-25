namespace RefLab.Infrastructure.Discovery;

/// <summary>What the discovery of the laboratory server found.</summary>
public enum LaboratoryServerDiscoveryOutcome
{
    /// <summary>One laboratory server was found.</summary>
    Found,

    /// <summary>
    /// More than one instance answered, and none of them was chosen.
    /// </summary>
    /// <remarks>
    /// The client never guesses: an operator that works against the wrong
    /// instance writes to the wrong laboratory.
    /// </remarks>
    SeveralCandidates,

    /// <summary>Nothing answered.</summary>
    NotFound,
}

/// <summary>
/// What the discovery of the laboratory server found.
/// </summary>
/// <param name="Outcome">What the discovery found.</param>
/// <param name="Candidates">The instances that answered.</param>
/// <param name="Selected">
/// The instance that was chosen, when one was chosen.
/// </param>
public sealed record LaboratoryServerDiscoveryResult(
    LaboratoryServerDiscoveryOutcome Outcome,
    IReadOnlyList<DiscoveredInstance> Candidates,
    DiscoveredInstance? Selected)
{
    /// <summary>Whether the discovery found the laboratory server.</summary>
    public bool IsFound => Outcome == LaboratoryServerDiscoveryOutcome.Found && Selected is not null;
}

/// <summary>
/// Finds the laboratory server on the network of the laboratory.
/// </summary>
/// <remarks>
/// <para>
/// The mechanism is the browser of SQL Server (decision 21.16): the client
/// asks the local segment for the instances it holds, and the browser of the
/// laboratory server answers with the names of them. The client therefore
/// needs no address, no instance name and no credential from the operator.
/// </para>
/// <para>
/// The manual profile of the workstation is the fallback: it is the file
/// the installer wrote, and it is what a discovery wrote, so that a
/// workstation whose network blocks the broadcast still knows where the
/// laboratory is. The client does not guess between several answers: it
/// either uses the instance the profile pins, or it hands the answers to the
/// operator.
/// </para>
/// <para>
/// Nothing leaves the laboratory network: the discovery is a broadcast on
/// the local segment, and no telemetry and no external service is involved
/// (EX-4).
/// </para>
/// </remarks>
public sealed class LaboratoryServerDiscovery
{
    /// <summary>How long the discovery waits for the answers, when it is not told.</summary>
    public static readonly TimeSpan DefaultTimeout = TimeSpan.FromSeconds(3);

    private readonly ISqlBrowserClient _browser;

    /// <summary>Initialises a new discovery.</summary>
    /// <param name="browser">The client that asks the network.</param>
    public LaboratoryServerDiscovery(ISqlBrowserClient browser)
    {
        _browser = browser ?? throw new ArgumentNullException(nameof(browser));
    }

    /// <summary>
    /// Finds the laboratory server.
    /// </summary>
    /// <param name="addresses">
    /// The addresses to ask. The broadcast addresses of the local segments are
    /// used when it is empty.
    /// </param>
    /// <param name="pinnedInstanceName">
    /// The instance the profile of the workstation pins, when it pins one.
    /// </param>
    /// <param name="timeout">How long the discovery waits for the answers.</param>
    /// <returns>What the discovery found.</returns>
    public LaboratoryServerDiscoveryResult Discover(
        IReadOnlyList<string>? addresses = null,
        string? pinnedInstanceName = null,
        TimeSpan? timeout = null)
    {
        var targets = addresses is { Count: > 0 } ? addresses : LocalNetwork.BroadcastAddresses();

        var found = _browser.Discover(targets, SqlBrowserProtocol.Port, timeout ?? DefaultTimeout);

        if (found.Count == 0)
        {
            return new LaboratoryServerDiscoveryResult(
                LaboratoryServerDiscoveryOutcome.NotFound,
                Array.Empty<DiscoveredInstance>(),
                null);
        }

        // The instance the profile pins wins, because the profile is what
        // a previous discovery wrote. When the pinned instance did not
        // answer, no other instance is used: the profile is the record of
        // the laboratory, and another instance of the network is not.
        if (!string.IsNullOrWhiteSpace(pinnedInstanceName))
        {
            var pinned = found.FirstOrDefault(instance =>
                string.Equals(instance.InstanceName, pinnedInstanceName, StringComparison.OrdinalIgnoreCase));

            return pinned is null
                ? new LaboratoryServerDiscoveryResult(
                    LaboratoryServerDiscoveryOutcome.SeveralCandidates,
                    found,
                    null)
                : new LaboratoryServerDiscoveryResult(
                    LaboratoryServerDiscoveryOutcome.Found,
                    found,
                    pinned);
        }

        if (found.Count == 1)
        {
            return new LaboratoryServerDiscoveryResult(
                LaboratoryServerDiscoveryOutcome.Found,
                found,
                found[0]);
        }

        // More than one instance answered and nothing pins one of them: the
        // answers are handed to the operator, who chooses.
        return new LaboratoryServerDiscoveryResult(
            LaboratoryServerDiscoveryOutcome.SeveralCandidates,
            found,
            null);
    }
}
