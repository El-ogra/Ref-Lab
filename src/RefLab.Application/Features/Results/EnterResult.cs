using MediatR;
using RefLab.Application.Abstractions;
using RefLab.Application.Behaviors;
using RefLab.Application.Common;
using RefLab.Application.Features.Patients;
using RefLab.Application.Features.Reporting;
using RefLab.Domain.ClinicalKnowledge;
using RefLab.Domain.Enums;
using RefLab.Domain.Identity;
using RefLab.Domain.Rules;
using RefLab.Domain.Patients;
using RefLab.Domain.ValueObjects;

namespace RefLab.Application.Features.Results;

/// <summary>
/// Enters a result value against a requested test.
/// </summary>
public sealed record EnterResultCommand(
    Guid OrderTestId,
    string Value,
    string? Unit = null,
    string? Comment = null,
    bool? SampleTakenOutsideLab = null) : IRequest<OrderTestDto>, IRequirePermission
{
    /// <inheritdoc />
    public Permission Permission => Permission.EnterResults;
}

/// <summary>
/// Handles the entry of a result value.
/// </summary>
public sealed class EnterResultHandler : IRequestHandler<EnterResultCommand, OrderTestDto>
{
    private readonly IAppDbContext _db;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUser _currentUser;
    private readonly IClock _clock;

    /// <summary>Initialises a new handler.</summary>
    public EnterResultHandler(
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
    public async Task<OrderTestDto> Handle(EnterResultCommand request, CancellationToken cancellationToken)
    {
        var orderTest = _db.Set<OrderTest>()
            .FirstOrDefault(candidate => candidate.Id == request.OrderTestId)
            ?? throw new NotFoundException(nameof(OrderTest), request.OrderTestId);

        var now = _clock.UtcNow;
        var operatorName = _currentUser.OperatorName ?? "unknown";
        var operatorId = _currentUser.OperatorId;

        var value = ResultValue.Create(request.Value, request.Unit);

        // A textual result is classified against the outcome vocabulary the
        // laboratory configured for this test. The interpretation is frozen onto
        // the row, so that a later change to the vocabulary never rewrites a
        // reported result.
        var qualitative = value.IsNumeric
            ? (ResultClassification?)null
            : ResultClassificationPolicy.ClassifyQualitative(value, _db.Set<TestOutcome>()
                .Where(outcome => outcome.TestCode == orderTest.TestCode)
                .ToArray());

        orderTest.EnterResult(value, now, operatorName, qualitative, operatorId);

        if (!string.IsNullOrWhiteSpace(request.Comment))
        {
            orderTest.SetComment(request.Comment, now, operatorName, operatorId);
        }

        if (request.SampleTakenOutsideLab.HasValue)
        {
            orderTest.SetSampleTakenOutsideLab(
                request.SampleTakenOutsideLab.Value,
                now,
                operatorName,
                operatorId);
        }

        _unitOfWork.Update(orderTest);

        // The patient's history is recorded at the moment the result is
        // entered. A first occurrence records nothing, because there is no
        // previous result to carry; a repeated analyte records the result the
        // patient already has, so that the report can show it and so that the
        // laboratory keeps the history of the patient.
        var history = CaptureHistory(orderTest);

        if (history is not null)
        {
            _unitOfWork.Add(history);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return OrderTestDto.FromDomain(orderTest);
    }

    /// <summary>
    /// Records the patient's previous result of the same analyte, when the
    /// patient has had the analyte measured before.
    /// </summary>
    /// <param name="orderTest">The requested test whose result was entered.</param>
    /// <returns>
    /// The history sheet that carries the previous result, or
    /// <see langword="null"/> when this is the first occurrence of the analyte
    /// for this patient.
    /// </returns>
    private PatientHistory? CaptureHistory(OrderTest orderTest)
    {
        var order = _db.Set<PatientOrder>()
            .FirstOrDefault(candidate => candidate.Id == orderTest.OrderId);

        if (order is null)
        {
            // A requested test without an order has no patient, and a
            // patient's history cannot be recorded without a patient.
            return null;
        }

        var previous = PatientHistoryResolver.FindPreviousResult(_db, orderTest);

        if (previous is null)
        {
            return null;
        }

        // Every recorded sheet of the patient has its own selector, so that
        // the history of a patient is a sequence rather than one overwritten
        // row.
        var selectors = _db.Set<PatientHistory>()
            .Where(sheet => sheet.PatientId == order.PatientId)
            .Select(sheet => sheet.Selector)
            .ToArray();

        var selector = selectors.Length == 0 ? 1 : selectors.Max() + 1;

        var sheet = PatientHistory.Create(order.PatientId, selector, previous.RequestDate);

        PatientHistorySheet.WritePreviousResult(sheet, previous);

        return sheet;
    }
}
