using RefLab.Application.Features.Catalogue;
using RefLab.Application.Tests.Fakes;

namespace RefLab.Application.Tests.Features.Catalogue;

/// <summary>
/// The catalogue of clinical rules reports the status of each rule. These
/// tests assert what the catalogue reports; they do not exercise the Westgard
/// rule, which is not implemented and has no test of its own behaviour.
/// </summary>
public class ClinicalRuleDefinitionTests
{
    [Fact]
    public async Task The_westgard_rule_is_reported_as_defined_and_not_implemented()
    {
        using var host = new ApplicationTestHost();

        var result = await host.Sender.Send(
            new GetClinicalRuleDefinitionsQuery(),
            CancellationToken.None);

        var westgard = result.Single(definition => definition.Identifier == "2CVJW");

        Assert.Equal("Defined", westgard.Status);
        Assert.False(westgard.IsImplemented);
        Assert.Equal("V1-BR-040", westgard.LegacyRequirement);
    }

    [Fact]
    public async Task Every_rule_the_catalogue_lists_carries_its_status_and_its_evidence()
    {
        using var host = new ApplicationTestHost();

        var result = await host.Sender.Send(
            new GetClinicalRuleDefinitionsQuery(),
            CancellationToken.None);

        Assert.NotEmpty(result);
        Assert.All(result, definition =>
        {
            Assert.Contains(definition.Status, new[] { "Defined", "Implemented" });
            Assert.False(string.IsNullOrWhiteSpace(definition.LegacyRequirement));
            Assert.False(string.IsNullOrWhiteSpace(definition.Evidence));
        });
    }
}
