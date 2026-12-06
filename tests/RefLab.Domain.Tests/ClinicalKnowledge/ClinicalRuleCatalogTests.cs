using RefLab.Domain.ClinicalKnowledge;
using RefLab.Domain.Enums;
using RefLab.Domain.Exceptions;

namespace RefLab.Domain.Tests.ClinicalKnowledge;

/// <summary>
/// The registry of the clinical rules records which rules the laboratory has
/// defined and which of them the system actually evaluates.
/// </summary>
/// <remarks>
/// These tests assert the <em>registration</em> of the rules and their
/// status. They do not exercise the Westgard rule, because the Westgard rule
/// is not implemented and must not be given the appearance of being tested.
/// </remarks>
public class ClinicalRuleCatalogTests
{
    [Fact]
    public void The_westgard_two_cv_rule_is_registered_as_defined_and_not_implemented()
    {
        var rule = ClinicalRuleCatalog.Find(ClinicalRuleCatalog.WestgardTwoCvIdentifier);

        Assert.NotNull(rule);
        Assert.Equal(ClinicalRuleStatus.Defined, rule!.Status);
        Assert.False(rule.IsImplemented);
    }

    [Fact]
    public void The_westgard_rule_cites_the_legacy_requirement_and_the_constant_slot_it_lives_in()
    {
        var rule = ClinicalRuleCatalog.Find(ClinicalRuleCatalog.WestgardTwoCvIdentifier);

        Assert.NotNull(rule);
        Assert.Equal("V1-BR-040", rule!.LegacyRequirement);
        Assert.Equal("PTCONS", rule.LegacyConstantGroup);
        Assert.Equal(4, rule.LegacyConstantSlot);
        Assert.False(string.IsNullOrWhiteSpace(rule.Evidence));
    }

    [Fact]
    public void The_rules_the_domain_evaluates_are_registered_as_implemented()
    {
        var implemented = ClinicalRuleCatalog.Definitions
            .Where(definition => definition.Status == ClinicalRuleStatus.Implemented)
            .ToArray();

        Assert.NotEmpty(implemented);
        Assert.All(implemented, definition => Assert.True(definition.IsImplemented));
        Assert.DoesNotContain(
            ClinicalRuleCatalog.Definitions,
            definition => definition.Identifier == ClinicalRuleCatalog.WestgardTwoCvIdentifier
                && definition.IsImplemented);
    }

    [Fact]
    public void The_registry_holds_no_rule_that_is_only_defined_and_also_implemented()
    {
        Assert.Equal(
            ClinicalRuleCatalog.Definitions.Count,
            ClinicalRuleCatalog.Definitions.Select(definition => definition.Identifier).Distinct(StringComparer.OrdinalIgnoreCase).Count());
    }

    [Fact]
    public void An_identifier_that_is_not_registered_is_not_found()
    {
        Assert.Null(ClinicalRuleCatalog.Find("NO-SUCH-RULE"));
        Assert.Null(ClinicalRuleCatalog.Find("  "));
    }

    [Fact]
    public void A_definition_without_an_identifier_or_an_evidence_is_rejected()
    {
        Assert.Throws<InvalidClinicalRuleDefinitionException>(() =>
            ClinicalRuleDefinition.Create(" ", "Name", ClinicalRuleStatus.Defined, "V1-BR-040", "Evidence"));

        Assert.Throws<InvalidClinicalRuleDefinitionException>(() =>
            ClinicalRuleDefinition.Create("2CVJW", "Name", ClinicalRuleStatus.Defined, "V1-BR-040", " "));
    }
}
