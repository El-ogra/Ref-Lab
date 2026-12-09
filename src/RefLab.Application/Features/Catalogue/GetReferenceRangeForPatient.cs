using MediatR;
using RefLab.Application.Abstractions;
using RefLab.Application.Common;
using RefLab.Application.Features.Catalogue;
using RefLab.Domain.ClinicalKnowledge;
using RefLab.Domain.Enums;
using RefLab.Domain.Patients;
using RefLab.Domain.Rules;

namespace RefLab.Application.Features.Catalogue;

/// <summary>
/// Resolves the reference range that applies to a given patient and analyte.
/// </summary>
public sealed record GetReferenceRangeForPatientQuery(
    Guid PatientId,
    int TestCode) : IRequest<ReferenceRangeDto>;

/// <summary>
/// Handles the resolution of the applicable reference range.
/// </summary>
public sealed class GetReferenceRangeForPatientHandler
    : IRequestHandler<GetReferenceRangeForPatientQuery, ReferenceRangeDto>
{
    private readonly IAppDbContext _db;

    /// <summary>Initialises a new handler.</summary>
    public GetReferenceRangeForPatientHandler(IAppDbContext db)
    {
        _db = db;
    }

    /// <inheritdoc />
    public Task<ReferenceRangeDto> Handle(
        GetReferenceRangeForPatientQuery request,
        CancellationToken cancellationToken)
    {
        var patient = _db.Set<Patient>()
            .FirstOrDefault(candidate => candidate.Id.Value == request.PatientId)
            ?? throw new NotFoundException(nameof(Patient), request.PatientId);

        var ranges = _db.Set<ReferenceRange>()
            .Where(range => range.TestCode == request.TestCode)
            .ToArray();

        var selected = ReferenceRangeSelector.Select(
            ranges,
            request.TestCode,
            patient.Sex,
            patient.Age,
            patient.AgeUnit,
            patient.ConditionCode);

        if (selected is null)
        {
            // A patient whose age is not recorded must not be given an
            // age-scoped range. Saying so plainly is better than quietly
            // selecting one, and better than failing with a message that
            // names only the analyte.
            if (patient.Age is null)
            {
                throw new RequestValidationException(new[]
                {
                    "No reference range could be selected because the patient's age is not recorded. Record the age, or qualify the range by a physiological condition rather than by an age window.",
                });
            }

            // The age is recorded but the unit it is expressed in is not. The
            // unit is never read as years: a range states its age window in
            // one unit, and no conversion between days, months and years has
            // been approved, so the recorded age cannot be compared with any
            // band.
            if (patient.AgeUnit is null)
            {
                throw new RequestValidationException(new[]
                {
                    "No reference range could be selected because the patient's age is recorded without the unit it is expressed in. Record the age in years, months or days, or qualify the range by a physiological condition rather than by an age window.",
                });
            }

            // The age and its unit are both recorded and no band of this
            // analyte covers them. The report says what was looked for, so
            // that the laboratory can see whether the catalogue is missing a
            // band or whether the patient belongs to another one.
            throw new RequestValidationException(new[]
            {
                $"No reference range of analyte {request.TestCode} covers a {patient.Sex} patient of {patient.Age} {patient.AgeUnit}.",
            });
        }

        return Task.FromResult(ReferenceRangeDto.FromDomain(selected));
    }
}
