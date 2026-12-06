using RefLab.Domain.Enums;

namespace RefLab.Domain.ClinicalKnowledge;

/// <summary>
/// The registry of the clinical rules the laboratory system knows about.
/// </summary>
/// <remarks>
/// <para>
/// The registry is a read-only catalogue. Nothing in the Domain layer
/// consults it while a result is classified, a range is selected or a
/// derivation is computed, and nothing in it evaluates a rule. Its only
/// purpose is to state, in one place and in machine-readable form, which
/// clinical rules the laboratory has defined and which of them the system
/// actually implements.
/// </para>
/// <para>
/// The Westgard <c>2 CV</c> rejection rule is registered here as
/// <see cref="ClinicalRuleStatus.Defined"/>. It is not evaluated by any code
/// path and it has no test. That distinction is the reason the status exists
/// at all, and it must not be blurred: the rule is known to the system, and
/// the system does not apply it.
/// </para>
/// </remarks>
public static class ClinicalRuleCatalog
{
    /// <summary>The identifier the Westgard two-CV rejection rule is stored under.</summary>
    public const string WestgardTwoCvIdentifier = "2CVJW";

    private static readonly IReadOnlyList<ClinicalRuleDefinition> Registered = new[]
    {
        ClinicalRuleDefinition.Create(
            WestgardTwoCvIdentifier,
            "Westgard 2 CV rejection rule for coagulation control values",
            ClinicalRuleStatus.Defined,
            "V1-BR-040",
            "The reference system stores the rule identifier in slot 4 of the PTCONS constant group, and the vendor guide names it as the Westgard two-CV rejection rule. Ref Lab registers the rule and reports its status only: no code path evaluates it, and no test asserts its behaviour.",
            ClinicalConstant.PtGroupName,
            4),

        ClinicalRuleDefinition.Create(
            "3.3",
            "Haematocrit is haemoglobin multiplied by 3.3",
            ClinicalRuleStatus.Implemented,
            "V1-BR-037",
            "The factor is stored in slot 1 of the CBCCONS constant group and is evaluated by ClinicalDerivationPolicy.DeriveHaematocrit.",
            ClinicalConstant.CbcGroupName,
            1),

        ClinicalRuleDefinition.Create(
            "6.25/6.75/7.5/8.25",
            "Haemoglobin percentage factors by age and sex",
            ClinicalRuleStatus.Implemented,
            "V1-BR-038",
            "The four factors are stored in slots 2 to 5 of the CBCCONS constant group and are evaluated by ClinicalDerivationPolicy.DeriveHaemoglobinPercentage.",
            ClinicalConstant.CbcGroupName,
            2),

        ClinicalRuleDefinition.Create(
            "1.33",
            "International sensitivity index of the prothrombin control",
            ClinicalRuleStatus.Implemented,
            "V1-BR-039",
            "The factor is stored in slot 3 of the PTCONS constant group and is evaluated by ClinicalDerivationPolicy.DeriveInternationalSensitivityIndex.",
            ClinicalConstant.PtGroupName,
            3),
    };

    /// <summary>Every rule the system knows about, with its status.</summary>
    public static IReadOnlyList<ClinicalRuleDefinition> Definitions => Registered;

    /// <summary>Finds a rule by its identifier.</summary>
    /// <param name="identifier">The identifier the rule is known by.</param>
    /// <returns>The rule, or <see langword="null"/> when it is not registered.</returns>
    public static ClinicalRuleDefinition? Find(string identifier)
    {
        if (string.IsNullOrWhiteSpace(identifier))
        {
            return null;
        }

        var normalized = identifier.Trim();

        return Registered.FirstOrDefault(definition =>
            string.Equals(definition.Identifier, normalized, StringComparison.OrdinalIgnoreCase));
    }
}
