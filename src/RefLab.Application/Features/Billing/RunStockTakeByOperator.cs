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
/// Runs the stock-take of the production of one operator over a period.
/// </summary>
/// <remarks>
/// The reference laboratory reports the stock take by operator, so that the
/// production of every operator can be reconciled against what the
/// laboratory collected.
/// </remarks>
public sealed record RunStockTakeByOperatorQuery(
    DateTimeOffset From,
    DateTimeOffset To,
    string? OperatorName = null,
    int? OperatorId = null,
    string? CurrencyCode = null) : IRequest<StockTakeDto>, IRequirePermission, IRequireInternalAccess

{
    /// <inheritdoc />
    public Permission Permission => Permission.ManageAccounting;
}

/// <summary>
/// Handles the RunStockTakeByOperator use case.
/// </summary>
public sealed class RunStockTakeByOperatorHandler : IRequestHandler<RunStockTakeByOperatorQuery, StockTakeDto>
{
    private readonly IAppDbContext _db;

    /// <summary>Initialises a new handler.</summary>
    public RunStockTakeByOperatorHandler(
        IAppDbContext db)
    {
        _db = db;
    }

    /// <inheritdoc />
    public Task<StockTakeDto> Handle(RunStockTakeByOperatorQuery request, CancellationToken cancellationToken)
    {
        if (request.OperatorName is null && request.OperatorId is null)
        {
            throw new RequestValidationException(
                new[] { "An operator must be supplied." });
        }

        var orders = _db.Set<PatientOrder>()
            // The period is applied in the process: the comparison of the
            // request date is not translatable by every provider the
            // product is proved against, and the meaning of the filter is
            // the same either way.
            .AsEnumerable()
            .Where(order => order.RequestDate >= request.From && order.RequestDate <= request.To)
            .ToArray();

        if (request.OperatorId is { } operatorId)
        {
            orders = orders.Where(order => order.CreatedByOperatorId == operatorId).ToArray();
        }

        if (request.OperatorName is not null)
        {
            var name = request.OperatorName.Trim();

            orders = orders.Where(order => order.CreatedBy == name).ToArray();
        }

        var orderIds = orders.Select(order => order.Id).ToArray();

        var payments = _db.Set<Payment>()
            .Where(payment => orderIds.Contains(payment.OrderId))
            .ToArray();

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
            StockTakeShape.ByOperator,
            orders,
            tests,
            payments,
            parties,
            sendOutRequests,
            null,
            null,
            request.OperatorName,
            currency));
    }
}
