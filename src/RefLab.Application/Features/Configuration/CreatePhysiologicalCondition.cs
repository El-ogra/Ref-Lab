using MediatR;
using RefLab.Application.Abstractions;
using RefLab.Application.Behaviors;
using RefLab.Application.Common;
using RefLab.Domain.ClinicalKnowledge;
using RefLab.Domain.Identity;

namespace RefLab.Application.Features.Configuration;

/// <summary>
/// Adds a physiological condition to the laboratory's catalogue.
/// </summary>
/// <remarks>
/// <para>
/// The condition is the vocabulary the laboratory uses to qualify the
/// reference ranges of a patient. The catalogue is administrable: the
/// laboratory decides which conditions exist, and the code stays free text at
/// the point of use, so that a condition can be added without a software
/// change.
/// </para>
/// <para>
/// The code is the key that reference ranges and patients refer to, so it is
/// fixed at creation and cannot be changed afterwards.
/// </para>
/// </remarks>
public sealed record CreatePhysiologicalConditionCommand(
    string Code,
    string DisplayName,
    bool IsActive = true,
    int SortOrder = 0) : IRequest<PhysiologicalConditionDto>, IRequirePermission
{
    /// <inheritdoc />
    public Permission Permission => Permission.ManageSettings;
}

/// <summary>
/// Handles the creation of a physiological condition.
/// </summary>
public sealed class CreatePhysiologicalConditionHandler
    : IRequestHandler<CreatePhysiologicalConditionCommand, PhysiologicalConditionDto>
{
    private readonly IAppDbContext _db;
    private readonly IUnitOfWork _unitOfWork;

    /// <summary>Initialises a new handler.</summary>
    public CreatePhysiologicalConditionHandler(
        IAppDbContext db,
        IUnitOfWork unitOfWork)
    {
        _db = db;
        _unitOfWork = unitOfWork;
    }

    /// <inheritdoc />
    public async Task<PhysiologicalConditionDto> Handle(
        CreatePhysiologicalConditionCommand request,
        CancellationToken cancellationToken)
    {
        var code = request.Code.Trim();

        var alreadyUsed = _db.Set<PhysiologicalCondition>()
            .Any(condition => string.Equals(condition.Code, code, StringComparison.OrdinalIgnoreCase));

        if (alreadyUsed)
        {
            throw new ConflictException(
                $"A physiological condition with the code '{code}' already exists.");
        }

        var nextId = _db.Set<PhysiologicalCondition>()
            .Select(condition => condition.Id)
            .DefaultIfEmpty(0)
            .Max() + 1;

        var condition = PhysiologicalCondition.Create(
            nextId,
            code,
            request.DisplayName,
            request.IsActive,
            request.SortOrder);

        _unitOfWork.Add(condition);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return PhysiologicalConditionDto.FromDomain(condition);
    }
}
