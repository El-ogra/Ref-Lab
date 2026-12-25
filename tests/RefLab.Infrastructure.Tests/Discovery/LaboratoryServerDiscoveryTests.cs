using RefLab.Infrastructure.Discovery;

namespace RefLab.Infrastructure.Tests.Discovery;

/// <summary>
/// The discovery of the laboratory server.
/// </summary>
/// <remarks>
/// The discovery has to find the laboratory without the operator typing
/// anything, and it must never guess between several answers: an operator
/// that works against the wrong instance writes to the wrong laboratory.
/// </remarks>
public sealed class LaboratoryServerDiscoveryTests
{
    [Fact]
    public void One_answer_is_the_laboratory_server()
    {
        var discovery = new LaboratoryServerDiscovery(new StubBrowser(
            new DiscoveredInstance("LABSERVER", "REFLAB", "16.0.1000", 1433)));

        var result = discovery.Discover(new[] { "10.0.0.255" });

        Assert.Equal(LaboratoryServerDiscoveryOutcome.Found, result.Outcome);
        Assert.True(result.IsFound);
        Assert.Equal("LABSERVER", result.Selected!.ServerName);
    }

    [Fact]
    public void Nothing_that_answers_is_a_failure_and_not_a_guess()
    {
        var discovery = new LaboratoryServerDiscovery(new StubBrowser());

        var result = discovery.Discover(new[] { "10.0.0.255" });

        Assert.Equal(LaboratoryServerDiscoveryOutcome.NotFound, result.Outcome);
        Assert.False(result.IsFound);
        Assert.Null(result.Selected);
        Assert.Empty(result.Candidates);
    }

    [Fact]
    public void Several_answers_are_handed_over_and_never_guessed()
    {
        var discovery = new LaboratoryServerDiscovery(new StubBrowser(
            new DiscoveredInstance("LABSERVER", "REFLAB", "16.0.1000", 1433),
            new DiscoveredInstance("OTHER", "SQLEXPRESS", "15.0.2000", 1434)));

        var result = discovery.Discover(new[] { "10.0.0.255" });

        Assert.Equal(LaboratoryServerDiscoveryOutcome.SeveralCandidates, result.Outcome);
        Assert.False(result.IsFound);
        Assert.Null(result.Selected);
        Assert.Equal(2, result.Candidates.Count);
    }

    [Fact]
    public void The_instance_the_profile_pins_wins_among_several_answers()
    {
        var discovery = new LaboratoryServerDiscovery(new StubBrowser(
            new DiscoveredInstance("LABSERVER", "REFLAB", "16.0.1000", 1433),
            new DiscoveredInstance("OTHER", "SQLEXPRESS", "15.0.2000", 1434)));

        var result = discovery.Discover(new[] { "10.0.0.255" }, pinnedInstanceName: "REFLAB");

        Assert.Equal(LaboratoryServerDiscoveryOutcome.Found, result.Outcome);
        Assert.Equal("LABSERVER", result.Selected!.ServerName);
    }

    [Fact]
    public void A_pinned_instance_that_did_not_answer_never_guesses()
    {
        var discovery = new LaboratoryServerDiscovery(new StubBrowser(
            new DiscoveredInstance("OTHER", "SQLEXPRESS", "15.0.2000", 1434)));

        var result = discovery.Discover(new[] { "10.0.0.255" }, pinnedInstanceName: "REFLAB");

        Assert.Equal(LaboratoryServerDiscoveryOutcome.SeveralCandidates, result.Outcome);
        Assert.Null(result.Selected);
    }

    /// <summary>
    /// A browser that answers with a fixed list.
    /// </summary>
    private sealed class StubBrowser : ISqlBrowserClient
    {
        private readonly IReadOnlyList<DiscoveredInstance> _instances;

        public StubBrowser(params DiscoveredInstance[] instances)
        {
            _instances = instances;
        }

        public IReadOnlyList<DiscoveredInstance> Discover(
            IReadOnlyList<string> addresses,
            int port,
            TimeSpan timeout) => _instances;
    }
}
