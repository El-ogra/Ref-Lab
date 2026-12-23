using MediatR;
using RefLab.Application.Abstractions;
using RefLab.Application.Behaviors;
using RefLab.Application.Common;
using RefLab.Application.Features.Patients;
using RefLab.Application.Features.Results;
using RefLab.Domain.ClinicalKnowledge;
using RefLab.Domain.Configuration;
using RefLab.Domain.Enums;
using RefLab.Domain.Identity;
using RefLab.Domain.Billing;
using RefLab.Domain.Patients;
using RefLab.Domain.Rules;
using RefLab.Domain.ValueObjects;

namespace RefLab.Application.Features.Results;

/// <summary>
/// Orders one or more tests onto a patient order and freezes the applicable
/// reference range onto every requested test.
/// </summary>
public sealed record OrderTestsCommand(
    Guid OrderId,
    IReadOnlyList<int> TestCodes,
    IReadOnlyDictionary<int, int>? GroupMembers = null) : IRequest<IReadOnlyList<OrderTestDto>>, IRequirePermission
{
    /// <inheritdoc />
    public Permission Permission => Permission.OrderTests;
}

/// <summary>
/// Handles the ordering of tests.
/// </summary>
public sealed class OrderTestsHandler : IRequestHandler<OrderTestsCommand, IReadOnlyList<OrderTestDto>>
{
    private readonly IAppDbContext _db;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUser _currentUser;
    private readonly IClock _clock;

    /// <summary>Initialises a new handler.</summary>
    public OrderTestsHandler(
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
    public async Task<IReadOnlyList<OrderTestDto>> Handle(
        OrderTestsCommand request,
        CancellationToken cancellationToken)
    {
        if (request.TestCodes.Count == 0)
        {
            throw new RequestValidationException(new[] { "At least one test must be requested." });
        }

        var order = _db.Set<PatientOrder>()
            .FirstOrDefault(candidate => candidate.Id == request.OrderId)
            ?? throw new NotFoundException(nameof(PatientOrder), request.OrderId);

        var patient = _db.Set<Patient>()
            .FirstOrDefault(candidate => candidate.Id == order.PatientId)
            ?? throw new NotFoundException(nameof(Patient), order.PatientId.Value);

        var definitions = _db.Set<TestDefinition>()
            .Where(definition => request.TestCodes.Contains(definition.Code))
            .ToArray();

        if (definitions.Length != request.TestCodes.Distinct().Count())
        {
            var found = definitions.Select(definition => definition.Code).ToArray();
            var missing = request.TestCodes.Where(code => !found.Contains(code)).ToArray();

            throw new NotFoundException(nameof(TestDefinition), string.Join(", ", missing));
        }

        var ranges = _db.Set<ReferenceRange>()
            .Where(range => request.TestCodes.Contains(range.TestCode))
            .ToArray();

        // The price of a test comes from the price list of the party the
        // order was referred by. An order that was not referred by a
        // contracting party is charged the catalogue patient price.
        var party = order.ReferringPartyId is { } partyId
            ? _db.Set<ReferringParty>().FirstOrDefault(candidate => candidate.Id == partyId)
            : null;

        var priceListName = party?.PriceMethod;

        var priceList = string.IsNullOrWhiteSpace(priceListName)
            ? Array.Empty<PriceList>()
            : _db.Set<PriceList>()
                .Where(line => line.PriceListName == priceListName)
                .ToArray();

        // The order records the method it was priced by, so that the
        // contracted price and the fallback are both visible on the order.
        order.SetPriceMethod(
            party?.PriceMethod
            ?? _db.Set<LaboratorySettings>().FirstOrDefault()?.DefaultAccountType
            ?? PriceResolver.CataloguePriceMethod);

        var now = _clock.UtcNow;
        var operatorName = _currentUser.OperatorName ?? "unknown";
        var operatorId = _currentUser.OperatorId;
        var arrangement = order.Tests.Count;

        // The age of the patient on the day of this visit.
        var patientAge = PatientAgeResolver.For(
            patient,
            DateOnly.FromDateTime(order.RequestDate.UtcDateTime));

        var created = new List<OrderTest>();

        foreach (var definition in definitions.OrderBy(definition => definition.Code))
        {
            var orderTest = OrderTest.Create(
                order.Id,
                definition.Code,
                definition.SimpleName,
                definition.SubGroupCode,
                now,
                operatorName,
                arrangement++,
                request.GroupMembers?.TryGetValue(definition.Code, out var mainTestCode) == true ? mainTestCode : null,
                operatorId);

            // The age of the patient is read on the day of the visit: the
            // age the operator recorded is advanced from the day it was
            // recorded with calendar arithmetic, so that the ranges of a
            // paediatric patient are the ones that apply on that day. A
            // patient whose age is unknown gets no age-scoped range rather
            // than an infant range, so nothing is frozen onto the order that
            // was never applicable to that patient.
            var range = ReferenceRangeSelector.Select(
                ranges,
                definition.Code,
                patient.Sex,
                patientAge,
                patient.ConditionCode);

            if (range is not null)
            {
                orderTest.AttachReferenceSnapshot(ReferenceSnapshot.Capture(range, now));
            }

            var resolved = PriceResolver.Resolve(
                definition.PatientPrice,
                definition.SimpleName,
                priceListName,
                priceList);

            orderTest.SetPrice(
                Money.Create(resolved.Amount, order.CurrencyCode),
                now,
                operatorName,
                operatorId,
                resolved.PriceMethod);

            // The unit printed on the report is the unit the laboratory
            // configured for the test. The unit of the reference range is
            // used only when the test carries no configured unit, and no
            // number is ever converted.
            orderTest.SetReportingSnapshots(
                definition.Name,
                definition.Abbreviation,
                definition.HistoryName,
                definition.Unit ?? range?.Interval.Unit,
                definition.LogGroup);

            order.AddTest(orderTest);

            _unitOfWork.Add(orderTest);
            created.Add(orderTest);
        }

        // The order's totals are a property of the tests it carries, so they
        // are recomputed whenever tests are added. The commission base is the
        // net amount of the order, because the referring party is paid on
        // what the patient actually owes.
        OrderAmountsRule.Apply(order, party?.CommissionRate);

        _unitOfWork.Update(order);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return created.Select(OrderTestDto.FromDomain).ToArray();
    }
}
