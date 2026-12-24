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
/// Adds a reference range for an analyte, scoped by sex and by age window.
/// </summary>
/// <remarks>
/// <para>
/// Legacy evidence: the range table carries 852 rows over 304 analytes, each scoped by sex, by an age window and by an age unit.
/// </para>
/// <para>
/// A range may also be qualified by a physiological condition. The reference
/// system resolves the range of an analyte with a cascade whose first steps
/// filter on <c>normalrange.pregsmok</c>, so a condition-qualified band
/// outranks the age-scoped band and the sex-scoped band. The condition marker
/// is the legacy <c>REFRANGE</c> code — <c>'1'</c> and <c>'3'</c> mark a
/// condition-qualified band — and the condition itself is a code chosen by the
/// laboratory.
/// </para>
/// </remarks>
public sealed record CreateReferenceRangeCommand(int TestCode, string TestSimpleName, int SubGroupCode, SexScope SexScope, AgeUnit? AgeUnit, decimal? AgeFrom = null, decimal? AgeTo = null, decimal? LowLimit = null, decimal? HighLimit = null, string? LowExceptionText = null, string? HighExceptionText = null, string? RangeText = null, string? Unit = null, string? ReferenceRangeType = null, string? ConditionCode = null) : IRequest<ReferenceRangeDto>, IRequirePermission

{
    /// <inheritdoc />
    public Permission Permission => Permission.ManageReferenceRanges;
}

/// <summary>
/// Handles the CreateReferenceRange use case.
/// </summary>
public sealed class CreateReferenceRangeHandler : IRequestHandler<CreateReferenceRangeCommand, ReferenceRangeDto>
{
    private readonly IAppDbContext _db;
    private readonly IUnitOfWork _unitOfWork;

    /// <summary>Initialises a new handler.</summary>
    public CreateReferenceRangeHandler(
        IAppDbContext db,
        IUnitOfWork unitOfWork)
    {
        _db = db;
        _unitOfWork = unitOfWork;
    }
    /// <inheritdoc />
    public async Task<ReferenceRangeDto> Handle(CreateReferenceRangeCommand request, CancellationToken cancellationToken)
    {
        // The allocation is expressed in a form every provider can
        // translate: the maximum of a nullable projection is null for an
        // empty table, and the default-if-empty form of LINQ is not
        // translatable by Entity Framework Core.
        var nextId = (_db.Set<ReferenceRange>()
            .Select(range => (int?)range.Id)
            .Max() ?? 0) + 1;

        var range = ReferenceRange.Create(
            nextId,
            request.TestCode,
            request.TestSimpleName,
            request.SubGroupCode,
            request.SexScope,
            AgeBand.Create(request.AgeFrom, request.AgeTo, request.AgeUnit),
            ReferenceInterval.Create(
                lowLimit: request.LowLimit,
                highLimit: request.HighLimit,
                lowExceptionText: request.LowExceptionText,
                highExceptionText: request.HighExceptionText,
                rangeText: request.RangeText,
                unit: request.Unit),
            request.ReferenceRangeType,
            conditionCode: request.ConditionCode);

        _unitOfWork.Add(range);

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return ReferenceRangeDto.FromDomain(range);
    }
}
