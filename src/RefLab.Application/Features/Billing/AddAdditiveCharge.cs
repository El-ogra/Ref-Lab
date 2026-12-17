using MediatR;
using RefLab.Application.Abstractions;
using RefLab.Application.Behaviors;
using RefLab.Application.Common;
using RefLab.Domain.Billing;
using RefLab.Domain.Identity;
using RefLab.Domain.Patients;
using RefLab.Domain.Rules;
using RefLab.Domain.ValueObjects;

namespace RefLab.Application.Features.Billing;

/// <summary>
/// Adds an extra charge to the account of a patient order.
/// </summary>
/// <remarks>
/// The reference system adds an extra charge to an account by entering the
/// amount with a leading plus sign. The charge is a separate figure on the
/// order and it participates in the amount the order is worth, so that the
/// order, the invoice and the stock take all show it.
/// </remarks>
public sealed record AddAdditiveChargeCommand(Guid OrderId, decimal Amount, string? Comment = null)
    : IRequest<OrderAmountsDto>, IRequirePermission
{
    /// <inheritdoc />
    public Permission Permission => Permission.ManageAccounting;
}

/// <summary>
/// Handles the AddAdditiveCharge use case.
/// </summary>
public sealed class AddAdditiveChargeHandler : IRequestHandler<AddAdditiveChargeCommand, OrderAmountsDto>
{
    private readonly IAppDbContext _db;
    private readonly IUnitOfWork _unitOfWork;

    /// <summary>Initialises a new handler.</summary>
    public AddAdditiveChargeHandler(
        IAppDbContext db,
        IUnitOfWork unitOfWork)
    {
        _db = db;
        _unitOfWork = unitOfWork;
    }

    /// <inheritdoc />
    public async Task<OrderAmountsDto> Handle(
        AddAdditiveChargeCommand request,
        CancellationToken cancellationToken)
    {
        var order = _db.Set<PatientOrder>()
            .FirstOrDefault(candidate => candidate.Id == request.OrderId)
            ?? throw new NotFoundException(nameof(PatientOrder), request.OrderId);

        order.SetAdditiveCharge(
            Money.Create(request.Amount, order.CurrencyCode),
            request.Comment);

        var commissionRate = CommissionRateOf(order);

        var amounts = OrderAmountsRule.Apply(order, commissionRate);

        _unitOfWork.Update(order);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return new OrderAmountsDto(
            order.Id,
            order.CurrencyCode,
            amounts.TotalPrice.Amount,
            order.Discount?.Value ?? 0m,
            amounts.TotalPrice.Amount - amounts.CommissionBaseAmount.Amount,
            order.AdditiveCharge?.Amount ?? 0m,
            amounts.TotalPriceAfterDiscount.Amount,
            amounts.CommissionAmount?.Amount ?? 0m,
            order.PriceMethod,
            amounts.CommissionBaseAmount.Amount);
    }

    private Percentage? CommissionRateOf(PatientOrder order)
    {
        if (order.ReferringPartyId is not { } partyId)
        {
            return null;
        }

        var party = _db.Set<ReferringParty>()
            .FirstOrDefault(candidate => candidate.Id == partyId);

        return party?.CommissionRate;
    }
}
