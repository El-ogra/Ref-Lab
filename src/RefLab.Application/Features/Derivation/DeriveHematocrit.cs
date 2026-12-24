using MediatR;
using RefLab.Application.Abstractions;
using RefLab.Application.Common;
using RefLab.Application.Features.Results;
using RefLab.Domain.ClinicalKnowledge;
using RefLab.Domain.Rules;

namespace RefLab.Application.Features.Derivation;

/// <summary>
/// Derives the haematocrit from the measured haemoglobin: <c>Hct = Hgb x factor</c>.
/// </summary>
/// <remarks>
/// <para>
/// Legacy evidence: the constant group <c>CBCCONS</c> holds the factor in
/// slot 1, and the shipped manual states <c>Hct = Hgb x 3.3</c>. The factor
/// is read from the configured constants, never hard-coded.
/// </para>
/// <para>
/// The factor ships <b>unset</b>. The relationship the manual states is not
/// the one the haematology literature states — the rule of three makes the
/// haematocrit three times the haemoglobin in grams per decilitre, and a
/// factor of 3.3 implies a mean corpuscular haemoglobin concentration below
/// the reference interval of that index — and the reference laboratory's own
/// constant table held the slot empty. The derivation therefore waits for the
/// laboratory to configure the factor its own method justifies. When the
/// laboratory has configured it, the derivation runs and the value is
/// reported; when it has not, no value is produced and the reason says what
/// is missing.
/// </para>
/// </remarks>
public sealed record DeriveHematocritQuery(decimal Hemoglobin) : IRequest<DerivationResultDto>;


/// <summary>
/// Handles the DeriveHematocrit use case.
/// </summary>
public sealed class DeriveHematocritHandler : IRequestHandler<DeriveHematocritQuery, DerivationResultDto>
{
    private readonly IAppDbContext _db;

    /// <summary>Initialises a new handler.</summary>
    public DeriveHematocritHandler(
        IAppDbContext db)
    {
        _db = db;
    }
    /// <inheritdoc />
    public Task<DerivationResultDto> Handle(DeriveHematocritQuery request, CancellationToken cancellationToken)
    {
        var constants = _db.Set<ClinicalConstant>().ToArray();

        var group = ClinicalConstantResolver.Resolve(constants, ClinicalConstant.CbcGroupName);

        // The derivation needs a factor the laboratory approved. While the
        // slot holds nothing — or holds something that is not a positive
        // number — no value is produced, and the reason names what has to be
        // configured.
        if (group is null || !group.HoldsPositiveNumber(ClinicalDerivationPolicy.HctFactorSlot))
        {
            return Task.FromResult<DerivationResultDto>(
                new DerivationResultDto(
                    "Hct",
                    null,
                    "%",
                    ClinicalDerivationPolicy.HaematocritFactorNotConfiguredReason));
        }

        var value = ClinicalDerivationPolicy.DeriveHematocrit(request.Hemoglobin, group);

        return Task.FromResult<DerivationResultDto>(new DerivationResultDto("Hct", value, "%"));
    }
}
