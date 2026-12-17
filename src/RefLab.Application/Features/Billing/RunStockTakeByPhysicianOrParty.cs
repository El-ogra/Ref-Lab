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
/// Runs the stock-take of one treating physician or one referring party over a period.
/// </summary>
/// <remarks>
/// Legacy evidence: the vendor guide documents the stock-take by treating physician and the stock-take by referring party as separate capabilities.
/// </remarks>
public sealed record RunStockTakeByPhysicianOrPartyQuery(DateTimeOffset From, DateTimeOffset To, string? CurrencyCode = null, string? ReferringPartyCode = null, string? TreatingPhysicianCode = null) : IRequest<StockTakeDto>, IRequirePermission, IRequireInternalAccess

{
    /// <inheritdoc />
    public Permission Permission => Permission.ManageAccounting;
}

/// <summary>
/// Handles the RunStockTakeByPhysicianOrParty use case.
/// </summary>
public sealed class RunStockTakeByPhysicianOrPartyHandler : IRequestHandler<RunStockTakeByPhysicianOrPartyQuery, StockTakeDto>
{
    private readonly IAppDbContext _db;

    /// <summary>Initialises a new handler.</summary>
    public RunStockTakeByPhysicianOrPartyHandler(
        IAppDbContext db)
    {
        _db = db;
    }
    /// <inheritdoc />
    public Task<StockTakeDto> Handle(RunStockTakeByPhysicianOrPartyQuery request, CancellationToken cancellationToken)
    {
        if (request.ReferringPartyCode is null && request.TreatingPhysicianCode is null)
        {
            throw new RequestValidationException(
                new[] { "A referring party or a treating physician must be supplied." });
        }

        var orders = _db.Set<PatientOrder>()
            // The period is applied in the process: the comparison of the
            // request date is not translatable by every provider the
            // product is proved against, and the meaning of the filter is
            // the same either way.
            .AsEnumerable()
            .Where(order => order.RequestDate >= request.From && order.RequestDate <= request.To)
            .ToArray();

        if (request.ReferringPartyCode is not null)
        {
            var party = _db.Set<ReferringParty>()
                .FirstOrDefault(candidate => candidate.Code == request.ReferringPartyCode)
                ?? throw new NotFoundException(nameof(ReferringParty), request.ReferringPartyCode);

            orders = orders.Where(order => order.ReferringPartyId == party.Id).ToArray();
        }

        if (request.TreatingPhysicianCode is not null)
        {
            orders = orders
                .Where(order => order.TreatingPhysicianCode == request.TreatingPhysicianCode)
                .ToArray();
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

        var shape = request.ReferringPartyCode is not null
            ? StockTakeShape.ByReferringParty
            : StockTakeShape.ByTreatingPhysician;

        return Task.FromResult(StockTakeCalculator.Compute(
            request.From,
            request.To,
            shape,
            orders,
            tests,
            payments,
            parties,
            sendOutRequests,
            request.ReferringPartyCode,
            request.TreatingPhysicianCode,
            null,
            currency));
    }
}
