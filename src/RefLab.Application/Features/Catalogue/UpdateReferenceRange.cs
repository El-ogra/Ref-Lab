using MediatR;
using RefLab.Application.Abstractions;
using RefLab.Application.Common;
using RefLab.Application.Behaviors;
using RefLab.Domain.Identity;
using RefLab.Domain.ClinicalKnowledge;
using RefLab.Domain.Enums;
using RefLab.Domain.ValueObjects;

namespace RefLab.Application.Features.Catalogue;

/// <summary>
/// The age window a laboratory is putting in place of the one a reference
/// range carries.
/// </summary>
/// <param name="From">The lower bound of the window, or <see langword="null"/> when it has none.</param>
/// <param name="To">The upper bound of the window, or <see langword="null"/> when it has none.</param>
/// <param name="Unit">The unit the window is expressed in, or <see langword="null"/> when the laboratory has not established one.</param>
/// <remarks>
/// <para>
/// The window is replaced as a whole. A window with no unit matches no
/// patient, because the age of a patient is compared with a band in the unit
/// of the band, and no conversion between days, months and years has been
/// approved. A window with no bounds and a unit applies to every patient
/// whose age is expressed in that unit.
/// </para>
/// </remarks>
public sealed record AgeBandUpdate(decimal? From, decimal? To, AgeUnit? Unit);

/// <summary>
/// Amends the limits and the texts of a reference range.
/// </summary>
/// <remarks>
/// Legacy evidence: the vendor guide documents the capability of adding or amending the normal reference values of a test.
/// </remarks>
public sealed record UpdateReferenceRangeCommand(int Id, decimal? LowLimit = null, decimal? HighLimit = null, string? LowExceptionText = null, string? HighExceptionText = null, string? RangeText = null, string? ReferenceRangeType = null, string? ConditionCode = null, SexScope? SexScope = null, AgeBandUpdate? AgeBand = null) : IRequest<ReferenceRangeDto>, IRequirePermission

{
    /// <inheritdoc />
    public Permission Permission => Permission.ManageReferenceRanges;
}

/// <summary>
/// Handles the UpdateReferenceRange use case.
/// </summary>
public sealed class UpdateReferenceRangeHandler : IRequestHandler<UpdateReferenceRangeCommand, ReferenceRangeDto>
{
    private readonly IAppDbContext _db;
    private readonly IUnitOfWork _unitOfWork;

    /// <summary>Initialises a new handler.</summary>
    public UpdateReferenceRangeHandler(
        IAppDbContext db,
        IUnitOfWork unitOfWork)
    {
        _db = db;
        _unitOfWork = unitOfWork;
    }
    /// <inheritdoc />
    public async Task<ReferenceRangeDto> Handle(UpdateReferenceRangeCommand request, CancellationToken cancellationToken)
    {
        var range = _db.Set<ReferenceRange>()
            .FirstOrDefault(candidate => candidate.Id == request.Id)
            ?? throw new NotFoundException(nameof(ReferenceRange), request.Id);

        range.UpdateLimits(
            request.LowLimit,
            request.HighLimit,
            request.LowExceptionText,
            request.HighExceptionText,
            request.RangeText);

        // The condition marker and the condition itself decide how the band
        // takes part in the selection, so they are amended with the limits.
        if (request.ReferenceRangeType is not null)
        {
            range.SetReferenceRangeType(request.ReferenceRangeType);
        }

        if (request.ConditionCode is not null)
        {
            range.SetCondition(request.ConditionCode);
        }

        // The sexes the band applies to are amended with the limits, because
        // a band scoped to one sex is more specific than a band scoped to
        // both.
        if (request.SexScope is { } sexScope)
        {
            range.SetSexScope(sexScope);
        }

        // The age window is amended as a whole, and only when the laboratory
        // supplied one. A window the laboratory did not supply leaves the
        // window of the range as it was.
        if (request.AgeBand is { } ageBand)
        {
            range.SetAgeBand(AgeBand.Create(ageBand.From, ageBand.To, ageBand.Unit));
        }

        _unitOfWork.Update(range);

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return ReferenceRangeDto.FromDomain(range);
    }
}
