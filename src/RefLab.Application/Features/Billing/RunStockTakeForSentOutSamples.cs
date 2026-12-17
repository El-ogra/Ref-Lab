using MediatR;
using RefLab.Application.Abstractions;
using RefLab.Application.Common;
using RefLab.Application.Behaviors;
using RefLab.Domain.Identity;
using RefLab.Domain.Billing;
using RefLab.Domain.Patients;
using RefLab.Domain.Rules;
using RefLab.Domain.SendOut;
using RefLab.Domain.Configuration;

namespace RefLab.Application.Features.Billing;

/// <summary>
/// Runs the stock-take of the samples the laboratory referred to another laboratory.
/// </summary>
/// <remarks>
/// The reference laboratory reports the sent-out samples separately from the
/// laboratory's own work: what the external laboratory cost, what was
/// charged to the patient, and what is still owed to the external
/// laboratory.
/// </remarks>
public sealed record RunStockTakeForSentOutSamplesQuery(
    DateTimeOffset From,
    DateTimeOffset To,
    string? CurrencyCode = null) : IRequest<StockTakeDto>, IRequirePermission, IRequireInternalAccess

{
    /// <inheritdoc />
    public Permission Permission => Permission.ManageAccounting;
}

/// <summary>
/// Handles the RunStockTakeForSentOutSamples use case.
/// </summary>
public sealed class RunStockTakeForSentOutSamplesHandler
    : IRequestHandler<RunStockTakeForSentOutSamplesQuery, StockTakeDto>
{
    private readonly IAppDbContext _db;

    /// <summary>Initialises a new handler.</summary>
    public RunStockTakeForSentOutSamplesHandler(
        IAppDbContext db)
    {
        _db = db;
    }

    /// <inheritdoc />
    public Task<StockTakeDto> Handle(
        RunStockTakeForSentOutSamplesQuery request,
        CancellationToken cancellationToken)
    {
        var orders = _db.Set<PatientOrder>()
            // The period is applied in the process: the comparison of the
            // request date is not translatable by every provider the
            // product is proved against, and the meaning of the filter is
            // the same either way.
            .AsEnumerable()
            .Where(order => order.RequestDate >= request.From && order.RequestDate <= request.To)
            .ToArray();

        var orderIds = orders.Select(order => order.Id).ToArray();

        var sendOutRequests = _db.Set<SendOutRequest>().ToArray();

        var sendOutTestIds = sendOutRequests
            .Select(sendOut => sendOut.OrderTestId)
            .ToHashSet();

        var tests = _db.Set<OrderTest>()
            .Where(test => orderIds.Contains(test.OrderId) && sendOutTestIds.Contains(test.Id))
            .ToArray();

        var scopedIds = tests.Select(test => test.OrderId).ToHashSet();

        var scoped = orders.Where(order => scopedIds.Contains(order.Id)).ToArray();

        var payments = _db.Set<Payment>()
            .Where(payment => scopedIds.Contains(payment.OrderId))
            .ToArray();

        var parties = _db.Set<ReferringParty>().ToArray();

        var currency = request.CurrencyCode ?? LaboratoryCurrencyRule.Resolve(
            _db.Set<LaboratorySettings>().FirstOrDefault());

        return Task.FromResult(StockTakeCalculator.Compute(
            request.From,
            request.To,
            StockTakeShape.BySentOutSamples,
            scoped,
            tests,
            payments,
            parties,
            sendOutRequests,
            null,
            null,
            null,
            currency));
    }
}
