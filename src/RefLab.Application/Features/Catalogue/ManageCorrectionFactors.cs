using MediatR;
using RefLab.Application.Abstractions;
using RefLab.Application.Behaviors;
using RefLab.Application.Common;
using RefLab.Domain.ClinicalKnowledge;
using RefLab.Domain.Identity;

namespace RefLab.Application.Features.Catalogue;

/// <summary>
/// A correction factor the laboratory applies to a result.
/// </summary>
public sealed record CorrectionFactorDto(int Id, int TestCode, string Name, string Expression, bool IsActive);

/// <summary>
/// Registers a correction factor, or amends the expression of one.
/// </summary>
public sealed record ManageCorrectionFactorsCommand(int Id, int TestCode, string Name, string Expression)
    : IRequest<CorrectionFactorDto>, IRequirePermission
{
    /// <inheritdoc />
    public Permission Permission => Permission.ManageTestCatalogue;
}

/// <summary>
/// Returns the correction factors of an analyte.
/// </summary>
public sealed record GetCorrectionFactorsQuery(int TestCode) : IRequest<IReadOnlyList<CorrectionFactorDto>>;

/// <summary>
/// Handles the ManageCorrectionFactors use case.
/// </summary>
public sealed class ManageCorrectionFactorsHandler
    : IRequestHandler<ManageCorrectionFactorsCommand, CorrectionFactorDto>
{
    private readonly IAppDbContext _db;
    private readonly IUnitOfWork _unitOfWork;

    /// <summary>Initialises a new handler.</summary>
    public ManageCorrectionFactorsHandler(IAppDbContext db, IUnitOfWork unitOfWork)
    {
        _db = db;
        _unitOfWork = unitOfWork;
    }

    /// <inheritdoc />
    public async Task<CorrectionFactorDto> Handle(
        ManageCorrectionFactorsCommand request,
        CancellationToken cancellationToken)
    {
        var factor = _db.Set<CorrectionFactor>()
            .FirstOrDefault(candidate => candidate.Id == request.Id);

        if (factor is null)
        {
            factor = CorrectionFactor.Create(request.Id, request.TestCode, request.Name, request.Expression);

            _unitOfWork.Add(factor);
        }
        else
        {
            factor.SetExpression(request.Expression);

            _unitOfWork.Update(factor);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return new CorrectionFactorDto(
            factor.Id,
            factor.TestCode,
            factor.Name,
            factor.Expression,
            factor.IsActive);
    }
}

/// <summary>
/// Handles the GetCorrectionFactors use case.
/// </summary>
public sealed class GetCorrectionFactorsHandler
    : IRequestHandler<GetCorrectionFactorsQuery, IReadOnlyList<CorrectionFactorDto>>
{
    private readonly IAppDbContext _db;

    /// <summary>Initialises a new handler.</summary>
    public GetCorrectionFactorsHandler(IAppDbContext db)
    {
        _db = db;
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<CorrectionFactorDto>> Handle(
        GetCorrectionFactorsQuery request,
        CancellationToken cancellationToken)
    {
        var factors = _db.Set<CorrectionFactor>()
            .Where(factor => factor.TestCode == request.TestCode && factor.IsActive)
            .OrderBy(factor => factor.Id)
            .Select(factor => new CorrectionFactorDto(
                factor.Id,
                factor.TestCode,
                factor.Name,
                factor.Expression,
                factor.IsActive))
            .ToArray();

        return Task.FromResult<IReadOnlyList<CorrectionFactorDto>>(factors);
    }
}
