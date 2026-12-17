using MediatR;
using RefLab.Application.Abstractions;
using RefLab.Application.Behaviors;
using RefLab.Application.Common;
using RefLab.Domain.Identity;
using RefLab.Domain.Patients;
using RefLab.Domain.Rules;

namespace RefLab.Application.Features.Patients;

/// <summary>
/// A treatment the patient is receiving.
/// </summary>
public sealed record PatientTreatmentDto(
    Guid Id,
    string Name,
    DateOnly? StartedOn,
    DateOnly? StoppedOn,
    string? Notes);

/// <summary>
/// An imaging examination the patient underwent.
/// </summary>
public sealed record PatientImagingDto(
    Guid Id,
    string Description,
    DateOnly PerformedOn,
    string? Notes,
    bool IsRecent);

/// <summary>
/// The medical background of a patient.
/// </summary>
/// <param name="PatientId">The patient the background belongs to.</param>
/// <param name="ConditionCode">The condition the patient suffers from.</param>
/// <param name="Notes">The notes recorded with the patient.</param>
/// <param name="Treatments">The treatments the patient is receiving.</param>
/// <param name="Imaging">The imaging recorded for the patient.</param>
/// <param name="RecentImaging">The imaging of the two days before the sample.</param>
public sealed record PatientMedicalBackgroundDto(
    Guid PatientId,
    string? ConditionCode,
    string? Notes,
    IReadOnlyList<PatientTreatmentDto> Treatments,
    IReadOnlyList<PatientImagingDto> Imaging,
    IReadOnlyList<PatientImagingDto> RecentImaging);

/// <summary>
/// Records a treatment the patient is receiving.
/// </summary>
public sealed record RecordPatientTreatmentCommand(
    Guid PatientId,
    string Name,
    DateOnly? StartedOn = null,
    string? Notes = null) : IRequest<PatientTreatmentDto>, IRequirePermission
{
    /// <inheritdoc />
    public Permission Permission => Permission.RegisterPatient;
}

/// <summary>
/// Records an imaging examination the patient underwent.
/// </summary>
public sealed record RecordPatientImagingCommand(
    Guid PatientId,
    string Description,
    DateOnly PerformedOn,
    string? Notes = null) : IRequest<PatientImagingDto>, IRequirePermission
{
    /// <inheritdoc />
    public Permission Permission => Permission.RegisterPatient;
}

/// <summary>
/// Returns the medical background of a patient.
/// </summary>
public sealed record GetPatientMedicalBackgroundQuery(Guid PatientId, DateOnly? On = null)
    : IRequest<PatientMedicalBackgroundDto>;

/// <summary>
/// Handles the RecordPatientTreatment use case.
/// </summary>
public sealed class RecordPatientTreatmentHandler
    : IRequestHandler<RecordPatientTreatmentCommand, PatientTreatmentDto>
{
    private readonly IAppDbContext _db;
    private readonly IUnitOfWork _unitOfWork;

    /// <summary>Initialises a new handler.</summary>
    public RecordPatientTreatmentHandler(IAppDbContext db, IUnitOfWork unitOfWork)
    {
        _db = db;
        _unitOfWork = unitOfWork;
    }

    /// <inheritdoc />
    public async Task<PatientTreatmentDto> Handle(
        RecordPatientTreatmentCommand request,
        CancellationToken cancellationToken)
    {
        var patient = _db.Set<Patient>()
            .FirstOrDefault(candidate => candidate.Id.Value == request.PatientId)
            ?? throw new NotFoundException(nameof(Patient), request.PatientId);

        var treatment = PatientTreatment.Create(
            patient.Id,
            request.Name,
            request.StartedOn,
            request.Notes);

        _unitOfWork.Add(treatment);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return new PatientTreatmentDto(
            treatment.Id,
            treatment.Name,
            treatment.StartedOn,
            treatment.StoppedOn,
            treatment.Notes);
    }
}

/// <summary>
/// Handles the RecordPatientImaging use case.
/// </summary>
public sealed class RecordPatientImagingHandler
    : IRequestHandler<RecordPatientImagingCommand, PatientImagingDto>
{
    private readonly IAppDbContext _db;
    private readonly IUnitOfWork _unitOfWork;

    /// <summary>Initialises a new handler.</summary>
    public RecordPatientImagingHandler(IAppDbContext db, IUnitOfWork unitOfWork)
    {
        _db = db;
        _unitOfWork = unitOfWork;
    }

    /// <inheritdoc />
    public async Task<PatientImagingDto> Handle(
        RecordPatientImagingCommand request,
        CancellationToken cancellationToken)
    {
        var patient = _db.Set<Patient>()
            .FirstOrDefault(candidate => candidate.Id.Value == request.PatientId)
            ?? throw new NotFoundException(nameof(Patient), request.PatientId);

        var imaging = PatientImaging.Create(
            patient.Id,
            request.Description,
            request.PerformedOn,
            request.Notes);

        _unitOfWork.Add(imaging);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return new PatientImagingDto(
            imaging.Id,
            imaging.Description,
            imaging.PerformedOn,
            imaging.Notes,
            false);
    }
}

/// <summary>
/// Handles the GetPatientMedicalBackground use case.
/// </summary>
public sealed class GetPatientMedicalBackgroundHandler
    : IRequestHandler<GetPatientMedicalBackgroundQuery, PatientMedicalBackgroundDto>
{
    private readonly IAppDbContext _db;

    /// <summary>Initialises a new handler.</summary>
    public GetPatientMedicalBackgroundHandler(IAppDbContext db)
    {
        _db = db;
    }

    /// <inheritdoc />
    public Task<PatientMedicalBackgroundDto> Handle(
        GetPatientMedicalBackgroundQuery request,
        CancellationToken cancellationToken)
    {
        var patient = _db.Set<Patient>()
            .FirstOrDefault(candidate => candidate.Id.Value == request.PatientId)
            ?? throw new NotFoundException(nameof(Patient), request.PatientId);

        var treatments = _db.Set<PatientTreatment>()
            .Where(treatment => treatment.PatientId == patient.Id)
            .OrderByDescending(treatment => treatment.StartedOn)
            .ToArray();

        var imaging = _db.Set<PatientImaging>()
            .Where(examination => examination.PatientId == patient.Id)
            .OrderByDescending(examination => examination.PerformedOn)
            .ToArray();

        var on = request.On ?? DateOnly.FromDateTime(DateTime.UtcNow);

        var recent = MedicalBackgroundRule.RecentImaging(imaging, on);

        var recentIds = recent.Select(examination => examination.Id).ToHashSet();

        return Task.FromResult(new PatientMedicalBackgroundDto(
            patient.Id.Value,
            patient.ConditionCode,
            patient.AdditionalInfo,
            treatments
                .Select(treatment => new PatientTreatmentDto(
                    treatment.Id,
                    treatment.Name,
                    treatment.StartedOn,
                    treatment.StoppedOn,
                    treatment.Notes))
                .ToArray(),
            imaging
                .Select(examination => new PatientImagingDto(
                    examination.Id,
                    examination.Description,
                    examination.PerformedOn,
                    examination.Notes,
                    recentIds.Contains(examination.Id)))
                .ToArray(),
            recent
                .Select(examination => new PatientImagingDto(
                    examination.Id,
                    examination.Description,
                    examination.PerformedOn,
                    examination.Notes,
                    true))
                .ToArray()));
    }
}
