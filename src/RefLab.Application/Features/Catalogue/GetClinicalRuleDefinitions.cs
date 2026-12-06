using MediatR;
using RefLab.Application.Abstractions;
using RefLab.Domain.ClinicalKnowledge;
using RefLab.Domain.Enums;

namespace RefLab.Application.Features.Catalogue;

/// <summary>
/// A clinical rule as the laboratory system records it.
/// </summary>
/// <param name="Identifier">The identifier the rule is known by.</param>
/// <param name="DisplayName">The human-readable name of the rule.</param>
/// <param name="Status">The status of the rule: defined or implemented.</param>
/// <param name="IsImplemented">Whether the system evaluates the rule.</param>
/// <param name="LegacyConstantGroup">The legacy constant group the identifier lives in.</param>
/// <param name="LegacyConstantSlot">The legacy constant slot the identifier lives in.</param>
/// <param name="LegacyRequirement">The legacy requirement the rule belongs to.</param>
/// <param name="Evidence">The evidence the definition rests on.</param>
public sealed record ClinicalRuleDefinitionDto(
    string Identifier,
    string DisplayName,
    string Status,
    bool IsImplemented,
    string? LegacyConstantGroup,
    int? LegacyConstantSlot,
    string LegacyRequirement,
    string Evidence);

/// <summary>
/// Lists the clinical rules the laboratory system knows about, with the
/// status of each.
/// </summary>
/// <remarks>
/// This use case reports which rules are defined and which are implemented.
/// It evaluates nothing: the Westgard <c>2 CV</c> rule appears in its answer
/// as defined and not implemented, which is exactly what the catalogue
/// records.
/// </remarks>
public sealed record GetClinicalRuleDefinitionsQuery : IRequest<IReadOnlyList<ClinicalRuleDefinitionDto>>;

/// <summary>
/// Handles the listing of the clinical rule definitions.
/// </summary>
public sealed class GetClinicalRuleDefinitionsHandler
    : IRequestHandler<GetClinicalRuleDefinitionsQuery, IReadOnlyList<ClinicalRuleDefinitionDto>>
{
    /// <inheritdoc />
    public Task<IReadOnlyList<ClinicalRuleDefinitionDto>> Handle(
        GetClinicalRuleDefinitionsQuery request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        IReadOnlyList<ClinicalRuleDefinitionDto> definitions = ClinicalRuleCatalog.Definitions
            .Select(definition => new ClinicalRuleDefinitionDto(
                definition.Identifier,
                definition.DisplayName,
                definition.Status.ToString(),
                definition.IsImplemented,
                definition.LegacyConstantGroup,
                definition.LegacyConstantSlot,
                definition.LegacyRequirement,
                definition.Evidence))
            .ToArray();

        return Task.FromResult(definitions);
    }
}
