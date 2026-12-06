using MediatR;
using RefLab.Application.Abstractions;
using RefLab.Application.Behaviors;
using RefLab.Application.Common;
using RefLab.Domain.ClinicalKnowledge;
using RefLab.Domain.Identity;

namespace RefLab.Application.Features.Configuration;

/// <summary>
/// Amends a physiological condition of the laboratory's catalogue.
/// </summary>
/// <remarks>
/// The code is deliberately not amendable: reference ranges and patients refer
/// to a condition by its code, so changing the code would silently detach
/// them from it. A condition is retired by clearing its active flag, which
/// keeps its row and therefore its meaning for the records that already name
/// it.
/// </remarks>
public sealed record UpdatePhysiologicalConditionCommand(
    int Id,
    string? DisplayName = null,
    bool? IsActive = null,
    int? SortOrder = null) : IRequest<PhysiologicalConditionDto>, IRequirePermission
{
    /// <inheritdoc />
    public Permission Permission => Permission.ManageSettings;
}

/// <summary>
/// Handles the amendment of a physiological condition.
/// </summary>
public sealed class UpdatePhysiologicalConditionHandler
    : IRequestHandler<UpdatePhysiologicalConditionCommand, PhysiologicalConditionDto>
{
    private readonly IAppDbContext _db;
    private readonly IUnitOfWork _unitOfWork;

    /// <summary>Initialises a new handler.</summary>
    public UpdatePhysiologicalConditionHandler(
        IAppDbContext db,
        IUnitOfWork unitOfWork)
    {
        _db = db;
        _unitOfWork = unitOfWork;
    }

    /// <inheritdoc />
    public async Task<PhysiologicalConditionDto> Handle(
        UpdatePhysiologicalConditionCommand request,
        CancellationToken cancellationToken)
    {
        var condition = _db.Set<PhysiologicalCondition>()
            .FirstOrDefault(candidate => candidate.Id == request.Id)
            ?? throw new NotFoundException(nameof(PhysiologicalCondition), request.Id);

        if (request.DisplayName is not null)
        {
            condition.Rename(request.DisplayName);
        }

        if (request.IsActive.HasValue)
        {
            condition.SetActive(request.IsActive.Value);
        }

        if (request.SortOrder.HasValue)
        {
            condition.SetSortOrder(request.SortOrder.Value);
        }

        _unitOfWork.Update(condition);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return PhysiologicalConditionDto.FromDomain(condition);
    }
}
