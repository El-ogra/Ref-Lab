using MediatR;
using RefLab.Application.Abstractions;
using RefLab.Application.Common;
using RefLab.Application.Features.Patients;
using RefLab.Application.Features.Catalogue;
using RefLab.Domain.ClinicalKnowledge;
using RefLab.Domain.Enums;
using RefLab.Domain.Exceptions;
using RefLab.Domain.Patients;
using RefLab.Domain.Rules;
using RefLab.Domain.ValueObjects;

namespace RefLab.Application.Features.Catalogue;

/// <summary>
/// Resolves the reference range that applies to a given patient and analyte,
/// and refreshes the range that is frozen onto a requested test.
/// </summary>
/// <remarks>
/// <para>
/// The reference range that was in force when a test was ordered is frozen
/// onto the order row, so that the printed report shows the policy that was
/// in force when the analyte was measured. When the laboratory amends its
/// ranges, the frozen copy of a test that has not been released yet may be
/// refreshed — through this request, which is the sanctioned path for that
/// change.
/// </para>
/// <para>
/// The refresh goes through the guarded mutator of the domain, so that it
/// satisfies the release guard rather than bypassing it: a result that has
/// already been reviewed, printed or handed over is not reclassified against
/// another range in place, unless the operator explicitly overrides the
/// refusal. The override is recorded in the audit trail of the row, because a
/// refresh changes what a re-issued report shows.
/// </para>
/// </remarks>
public sealed record GetReferenceRangeForPatientQuery(
    Guid PatientId,
    int TestCode,
    Guid? OrderTestId = null,
    bool OverrideReleasedResult = false) : IRequest<ReferenceRangeDto>;

/// <summary>
/// Handles the resolution of the applicable reference range.
/// </summary>
public sealed class GetReferenceRangeForPatientHandler
    : IRequestHandler<GetReferenceRangeForPatientQuery, ReferenceRangeDto>
{
    private readonly IAppDbContext _db;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUser _currentUser;
    private readonly IClock _clock;

    /// <summary>Initialises a new handler.</summary>
    /// <param name="db">The store the patient and the ranges are read from.</param>
    /// <param name="unitOfWork">The store the refreshed snapshot is written to.</param>
    /// <param name="currentUser">The operator the refresh is recorded against.</param>
    /// <param name="clock">The source of the moment the range was captured.</param>
    public GetReferenceRangeForPatientHandler(
        IAppDbContext db,
        IUnitOfWork unitOfWork,
        ICurrentUser currentUser,
        IClock clock)
    {
        _db = db;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
        _clock = clock;
    }

    /// <inheritdoc />
    public async Task<ReferenceRangeDto> Handle(
        GetReferenceRangeForPatientQuery request,
        CancellationToken cancellationToken)
    {
        // The patient is selected by its identifier as the value object
        // it is: the identifier is stored as a plain GUID, and the
        // persistence engine compares the two converted values.
        var patientId = PatientId.From(request.PatientId);

        var patient = _db.Set<Patient>()
            .FirstOrDefault(candidate => candidate.Id == patientId)
            ?? throw new NotFoundException(nameof(Patient), request.PatientId);

        var ranges = _db.Set<ReferenceRange>()
            .Where(range => range.TestCode == request.TestCode)
            .ToArray();

        var orders = _db.Set<PatientOrder>()
            .Where(candidate => candidate.PatientId == patient.Id)
            .ToArray();

        // The order test whose range is refreshed, and the encounter it
        // belongs to.
        OrderTest? orderTest = null;
        DateOnly? encounter = null;

        if (request.OrderTestId.HasValue)
        {
            orderTest = _db.Set<OrderTest>()
                .FirstOrDefault(candidate => candidate.Id == request.OrderTestId.Value)
                ?? throw new NotFoundException(nameof(OrderTest), request.OrderTestId.Value);

            var order = _db.Set<PatientOrder>()
                .FirstOrDefault(candidate => candidate.Id == orderTest.OrderId)
                ?? throw new NotFoundException(nameof(PatientOrder), orderTest.OrderId);

            if (order.PatientId != patient.Id)
            {
                throw new ConflictException(
                    "The requested test does not belong to the patient the reference range was resolved for.");
            }

            encounter = DateOnly.FromDateTime(order.RequestDate.UtcDateTime);
        }

        // The age of the patient on the day of the encounter the range is
        // resolved for: the encounter of the order test that is refreshed,
        // and the most recent visit otherwise. The same age semantics the
        // ordering of a test uses.
        //
        // A range that is refreshed is judged against the age the patient
        // had when the test was ordered. Resolving the age on the most
        // recent visit instead would re-point a historical result at the
        // band of the patient's present age — a four-month-old's
        // haemoglobin judged against the band of an adult — and the report
        // would print the new limits as if they had always applied.
        var patientAge = encounter.HasValue
            ? PatientAgeResolver.For(patient, encounter.Value)
            : PatientAgeResolver.ForPatient(patient, orders);

        var selection = ReferenceRangeSelector.SelectDetailed(
            ranges,
            request.TestCode,
            patient.Sex,
            patientAge,
            patient.ConditionCode);

        if (selection.IsAmbiguous)
        {
            throw new AmbiguousReferenceRangeException(
                request.TestCode,
                selection.AmbiguousCandidates.Select(candidate => candidate.Id).ToArray());
        }

        var selected = selection.Range;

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

            // The age is recorded in a unit that no band of this analyte
            // is expressed in. The bands of the catalogue divide the years
            // of life into days, into months and into years, and a band of the
            // first 120 days cannot be selected for a patient whose age is
            // recorded in years. The age is not converted into the unit of
            // the band, because that would invent a precision the record does
            // not hold; the laboratory is asked for the date of birth, or for
            // an age in the unit of the band.
            if (selection.NoMatchCause == ReferenceRangeNoMatchCause.AgeUnitDoesNotMatchCatalogue)
            {
                throw new LocalizedRefusalException("Msg.ReferenceRangeAgeUnitDoesNotMatchCatalogue");
            }

            // The age and its unit are both recorded and no band of this
            // analyte covers them. The report says what was looked for, so
            // that the laboratory can see whether the catalogue is missing a
            // band or whether the patient belongs to another one.
            throw new RequestValidationException(new[]
            {
                $"No reference range of analyte {request.TestCode} covers a {patient.Sex} patient of " +
                $"{patientAge.PresentedAge} {patientAge.PresentationUnit}.",
            });
        }

        if (orderTest is not null)
        {
            await RefreshSnapshotAsync(orderTest, request, selected, cancellationToken);
        }

        return ReferenceRangeDto.FromDomain(selected);
    }

    /// <summary>
    /// Refreshes the reference range that is frozen onto a requested test.
    /// </summary>
    /// <remarks>
    /// The frozen copy is replaced through the mutator of the domain, so that
    /// the release guard applies: a result that has already been reviewed,
    /// printed or handed over keeps the range it was reported against. The
    /// refresh is recorded against the operator who performed it and against
    /// the moment it was performed.
    /// </remarks>
    /// <param name="orderTest">The requested test whose range is refreshed.</param>
    /// <param name="request">The request that carries the refresh.</param>
    /// <param name="selected">The range that applies.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    private async Task RefreshSnapshotAsync(
        OrderTest orderTest,
        GetReferenceRangeForPatientQuery request,
        ReferenceRange selected,
        CancellationToken cancellationToken)
    {
        // A result that has been confirmed as reviewed is not reclassified
        // against another range in place, unless the operator explicitly
        // overrides the refusal. The refusal is named here, so that the
        // operator knows that the override is what is missing.
        if (orderTest.IsResultReviewed && !request.OverrideReleasedResult)
        {
            throw new ConflictException(
                "The result of this test has already been confirmed as reviewed. " +
                "Its reference range can only be refreshed with an explicit override, " +
                "and the override is recorded in the audit trail of the result.");
        }

        var now = _clock.UtcNow;
        var operatorName = _currentUser.OperatorName ?? "unknown";

        orderTest.AttachRefreshedReferenceSnapshot(
            ReferenceSnapshot.Capture(selected, now),
            now,
            operatorName,
            request.OverrideReleasedResult);

        _unitOfWork.Update(orderTest);

        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
