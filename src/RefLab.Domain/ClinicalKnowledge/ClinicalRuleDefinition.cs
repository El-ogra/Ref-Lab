using RefLab.Domain.Enums;

namespace RefLab.Domain.ClinicalKnowledge;

/// <summary>
/// The definition of a clinical rule as the laboratory system records it.
/// </summary>
/// <remarks>
/// <para>
/// A definition carries the identifier the rule is known by, the legacy
/// requirement it belongs to, the evidence it rests on and — decisively —
/// whether the rule is <em>defined</em> or <em>implemented</em>. The status
/// is part of the definition itself, so that every consumer of the catalogue
/// reports the same thing about the rule.
/// </para>
/// <para>
/// This type holds no evaluation logic of any kind. It records what a rule
/// is; it never decides whether the rule passes.
/// </para>
/// </remarks>
public sealed class ClinicalRuleDefinition
{
    private ClinicalRuleDefinition()
    {
    }

    /// <summary>The identifier the rule is known by.</summary>
    public string Identifier { get; private set; } = string.Empty;

    /// <summary>The human-readable name of the rule.</summary>
    public string DisplayName { get; private set; } = string.Empty;

    /// <summary>Whether the rule is only defined, or actually implemented.</summary>
    public ClinicalRuleStatus Status { get; private set; }

    /// <summary>
    /// The legacy constant group the identifier is stored in, when the rule is
    /// carried as data rather than as code.
    /// </summary>
    public string? LegacyConstantGroup { get; private set; }

    /// <summary>
    /// The legacy constant slot the identifier is stored in, when the rule is
    /// carried as data rather than as code.
    /// </summary>
    public int? LegacyConstantSlot { get; private set; }

    /// <summary>The legacy requirement identifier the rule belongs to.</summary>
    public string LegacyRequirement { get; private set; } = string.Empty;

    /// <summary>The evidence the definition rests on.</summary>
    public string Evidence { get; private set; } = string.Empty;

    /// <summary>Whether the rule is evaluated by the system.</summary>
    public bool IsImplemented => Status == ClinicalRuleStatus.Implemented;

    /// <summary>Creates a rule definition.</summary>
    /// <exception cref="Exceptions.InvalidClinicalRuleDefinitionException">
    /// The identifier, the name, the legacy requirement or the evidence is
    /// empty.
    /// </exception>
    public static ClinicalRuleDefinition Create(
        string identifier,
        string displayName,
        ClinicalRuleStatus status,
        string legacyRequirement,
        string evidence,
        string? legacyConstantGroup = null,
        int? legacyConstantSlot = null)
    {
        if (string.IsNullOrWhiteSpace(identifier))
        {
            throw new Exceptions.InvalidClinicalRuleDefinitionException(
                "A clinical rule definition must carry an identifier.");
        }

        if (string.IsNullOrWhiteSpace(displayName))
        {
            throw new Exceptions.InvalidClinicalRuleDefinitionException(
                "A clinical rule definition must carry a name.");
        }

        if (string.IsNullOrWhiteSpace(legacyRequirement))
        {
            throw new Exceptions.InvalidClinicalRuleDefinitionException(
                "A clinical rule definition must cite the legacy requirement it belongs to.");
        }

        if (string.IsNullOrWhiteSpace(evidence))
        {
            throw new Exceptions.InvalidClinicalRuleDefinitionException(
                "A clinical rule definition must cite the evidence it rests on.");
        }

        if (legacyConstantSlot is <= 0)
        {
            throw new Exceptions.InvalidClinicalRuleDefinitionException(
                "A legacy constant slot must be a positive integer.");
        }

        return new ClinicalRuleDefinition
        {
            Identifier = identifier.Trim(),
            DisplayName = displayName.Trim(),
            Status = status,
            LegacyConstantGroup = string.IsNullOrWhiteSpace(legacyConstantGroup)
                ? null
                : legacyConstantGroup.Trim(),
            LegacyConstantSlot = legacyConstantSlot,
            LegacyRequirement = legacyRequirement.Trim(),
            Evidence = evidence.Trim(),
        };
    }
}
