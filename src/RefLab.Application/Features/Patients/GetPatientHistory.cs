using MediatR;
using RefLab.Application.Abstractions;
using RefLab.Application.Features.Patients;
using RefLab.Domain.Patients;
using RefLab.Domain.ValueObjects;

namespace RefLab.Application.Features.Patients;

/// <summary>
/// Returns the medical history sheets of a patient.
/// </summary>
public sealed record GetPatientHistoryQuery(Guid PatientId) : IRequest<IReadOnlyList<PatientHistoryDto>>;

/// <summary>
/// Handles the patient history query.
/// </summary>
public sealed class GetPatientHistoryHandler
    : IRequestHandler<GetPatientHistoryQuery, IReadOnlyList<PatientHistoryDto>>
{
    private readonly IAppDbContext _db;

    /// <summary>Initialises a new handler.</summary>
    public GetPatientHistoryHandler(IAppDbContext db)
    {
        _db = db;
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<PatientHistoryDto>> Handle(
        GetPatientHistoryQuery request,
        CancellationToken cancellationToken)
    {
        // The patient is compared as the value object it is. The
        // identifier of the patient is stored as a plain GUID, and the
        // persistence engine compares the two converted values; comparing
        // the unwrapped GUID is a form the provider cannot always translate.
        var patientId = PatientId.From(request.PatientId);

        var sheets = _db.Set<PatientHistory>()
            .Where(sheet => sheet.PatientId == patientId)
            .OrderBy(sheet => sheet.Selector)
            .Select(sheet => PatientHistoryDto.FromDomain(sheet))
            .ToArray();

        return Task.FromResult<IReadOnlyList<PatientHistoryDto>>(sheets);
    }
}
