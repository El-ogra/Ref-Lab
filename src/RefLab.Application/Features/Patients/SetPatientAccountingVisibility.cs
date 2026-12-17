using MediatR;
using RefLab.Application.Abstractions;
using RefLab.Application.Behaviors;
using RefLab.Application.Common;
using RefLab.Domain.Identity;
using RefLab.Domain.Patients;

namespace RefLab.Application.Features.Patients;

/// <summary>
/// Takes a patient out of the accounting, or puts them back in.
/// </summary>
/// <remarks>
/// The reference system can hide a patient from the accounting. The patient's
/// clinical record is untouched: the flag governs what the cash desk and the
/// stock take count.
/// </remarks>
public sealed record SetPatientAccountingVisibilityCommand(Guid PatientId, bool IsHidden)
    : IRequest<PatientAccountingVisibilityDto>, IRequirePermission
{
    /// <inheritdoc />
    public Permission Permission => Permission.ManageAccounting;
}

/// <summary>
/// The accounting visibility of a patient.
/// </summary>
public sealed record PatientAccountingVisibilityDto(Guid PatientId, bool IsHiddenFromAccounting);

/// <summary>
/// Handles the SetPatientAccountingVisibility use case.
/// </summary>
public sealed class SetPatientAccountingVisibilityHandler
    : IRequestHandler<SetPatientAccountingVisibilityCommand, PatientAccountingVisibilityDto>
{
    private readonly IAppDbContext _db;
    private readonly IUnitOfWork _unitOfWork;

    /// <summary>Initialises a new handler.</summary>
    public SetPatientAccountingVisibilityHandler(
        IAppDbContext db,
        IUnitOfWork unitOfWork)
    {
        _db = db;
        _unitOfWork = unitOfWork;
    }

    /// <inheritdoc />
    public async Task<PatientAccountingVisibilityDto> Handle(
        SetPatientAccountingVisibilityCommand request,
        CancellationToken cancellationToken)
    {
        var patient = _db.Set<Patient>()
            .FirstOrDefault(candidate => candidate.Id == request.PatientId)
            ?? throw new NotFoundException(nameof(Patient), request.PatientId);

        patient.SetHiddenFromAccounting(request.IsHidden);

        _unitOfWork.Update(patient);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return new PatientAccountingVisibilityDto(patient.Id.Value, patient.IsHiddenFromAccounting);
    }
}
