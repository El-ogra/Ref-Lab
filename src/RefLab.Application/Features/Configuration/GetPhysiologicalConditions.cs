using MediatR;
using RefLab.Application.Abstractions;
using RefLab.Domain.ClinicalKnowledge;

namespace RefLab.Application.Features.Configuration;

/// <summary>
/// Lists the physiological conditions of the laboratory's catalogue.
/// </summary>
/// <remarks>
/// The retired conditions are hidden by default, because they are no longer
/// offered for new assignments; a caller that needs the whole catalogue asks
/// for it explicitly.
/// </remarks>
public sealed record GetPhysiologicalConditionsQuery(
    bool IncludeRetired = false) : IRequest<IReadOnlyList<PhysiologicalConditionDto>>;

/// <summary>
/// Handles the listing of the physiological conditions.
/// </summary>
public sealed class GetPhysiologicalConditionsHandler
    : IRequestHandler<GetPhysiologicalConditionsQuery, IReadOnlyList<PhysiologicalConditionDto>>
{
    private readonly IAppDbContext _db;

    /// <summary>Initialises a new handler.</summary>
    public GetPhysiologicalConditionsHandler(IAppDbContext db)
    {
        _db = db;
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<PhysiologicalConditionDto>> Handle(
        GetPhysiologicalConditionsQuery request,
        CancellationToken cancellationToken)
    {
        var conditions = _db.Set<PhysiologicalCondition>()
            .Where(condition => request.IncludeRetired || condition.IsActive)
            .OrderBy(condition => condition.SortOrder)
            .ThenBy(condition => condition.Code)
            .Select(condition => PhysiologicalConditionDto.FromDomain(condition))
            .ToArray();

        return Task.FromResult<IReadOnlyList<PhysiologicalConditionDto>>(conditions);
    }
}
