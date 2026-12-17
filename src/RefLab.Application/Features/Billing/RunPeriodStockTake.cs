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
/// Runs the stock-take of the laboratory over a period and reports the income, the discount and the commission.
/// </summary>
/// <remarks>
/// <para>
/// Legacy evidence: the stock-take of a period reports the laboratory income, the discount and the commission earned by each referring party.
/// </para>
/// <para>
/// The currency is the currency of the laboratory. It is resolved from the
/// laboratory settings when the caller does not state one, so that the
/// configured currency governs the stock take and not a constant of the
/// product.
/// </para>
/// </remarks>
public sealed record RunPeriodStockTakeQuery(DateTimeOffset From, DateTimeOffset To, string? CurrencyCode = null) : IRequest<StockTakeDto>, IRequirePermission, IRequireInternalAccess

{
    /// <inheritdoc />
    public Permission Permission => Permission.ManageAccounting;
}

/// <summary>
/// Handles the RunPeriodStockTake use case.
/// </summary>
public sealed class RunPeriodStockTakeHandler : IRequestHandler<RunPeriodStockTakeQuery, StockTakeDto>
{
    private readonly IAppDbContext _db;

    /// <summary>Initialises a new handler.</summary>
    public RunPeriodStockTakeHandler(
        IAppDbContext db)
    {
        _db = db;
    }
    /// <inheritdoc />
    public Task<StockTakeDto> Handle(RunPeriodStockTakeQuery request, CancellationToken cancellationToken)
    {
        var orders = _db.Set<PatientOrder>()
            // The period is applied in the process: the comparison of the
            // request date is not translatable by every provider the
            // product is proved against, and the meaning of the filter is
            // the same either way.
            .AsEnumerable()
            .Where(order => order.RequestDate >= request.From && order.RequestDate <= request.To)
            .ToArray();

        var payments = _db.Set<Payment>()
            .AsEnumerable()
            .Where(payment => payment.PaidDate >= request.From && payment.PaidDate <= request.To)
            .ToArray();

        var orderIds = orders.Select(order => order.Id).ToArray();

        var tests = _db.Set<OrderTest>()
            .Where(test => orderIds.Contains(test.OrderId))
            .ToArray();

        var parties = _db.Set<ReferringParty>().ToArray();

        var sendOutRequests = _db.Set<SendOutRequest>().ToArray();

        var currency = request.CurrencyCode ?? LaboratoryCurrencyRule.Resolve(
            _db.Set<LaboratorySettings>().FirstOrDefault());

        return Task.FromResult(StockTakeCalculator.Compute(
            request.From,
            request.To,
            StockTakeShape.Period,
            orders,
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
