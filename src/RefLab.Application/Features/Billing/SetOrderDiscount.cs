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
/// Grants a discount on the account of a patient order.
/// </summary>
/// <remarks>
/// <para>
/// The discount is the account-level figure the reference system reports in
/// the stock take. Before this operation the field existed but nothing ever
/// wrote it, so the discount of an account was structurally always zero.
/// </para>
/// <para>
/// The discount is granted by an operator, and the highest discount that
/// operator may grant is the ceiling the laboratory sets for that operator.
/// The ceiling is enforced here, in the application layer, and the rule
/// itself belongs to the domain.
/// </para>
/// </remarks>
public sealed record SetOrderDiscountCommand(Guid OrderId, decimal DiscountPercent)
    : IRequest<OrderAmountsDto>, IRequirePermission
{
    /// <inheritdoc />
    public Permission Permission => Permission.ManageAccounting;
}

/// <summary>
/// The amounts of an order, as presented to the application layer.
/// </summary>
public sealed record OrderAmountsDto(
    Guid OrderId,
    string CurrencyCode,
    decimal TotalPrice,
    decimal DiscountPercent,
    decimal DiscountAmount,
    decimal AdditiveCharge,
    decimal AmountDue,
    decimal CommissionAmount,
    string? PriceMethod,
    decimal CommissionBaseAmount = 0m);

/// <summary>
/// Handles the SetOrderDiscount use case.
/// </summary>
public sealed class SetOrderDiscountHandler : IRequestHandler<SetOrderDiscountCommand, OrderAmountsDto>
{
    private readonly IAppDbContext _db;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUser _currentUser;
    private readonly IClock _clock;

    /// <summary>Initialises a new handler.</summary>
    public SetOrderDiscountHandler(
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
    public async Task<OrderAmountsDto> Handle(
        SetOrderDiscountCommand request,
        CancellationToken cancellationToken)
    {
        var order = _db.Set<PatientOrder>()
            .FirstOrDefault(candidate => candidate.Id == request.OrderId)
            ?? throw new NotFoundException(nameof(PatientOrder), request.OrderId);

        var discount = Percentage.Create(request.DiscountPercent);

        var ceiling = CeilingOf();

        DiscountRule.EnsureWithinCeiling(
            discount,
            ceiling,
            _currentUser.OperatorName ?? "the operator");

        order.SetAmounts(
            order.TotalPrice,
            order.TotalPriceAfterDiscount,
            order.CommissionBaseAmount,
            discount,
            order.Discount100);

        var commissionRate = CommissionRateOf(order);

        var amounts = OrderAmountsRule.Apply(order, commissionRate);

        // The discount changes the money of every test on the order, so the
        // amendment is recorded on every row of the order. The order's own
        // amendment trail is the laboratory's record of what was done to the
        // money.
        var operatorName = _currentUser.OperatorName ?? "unknown";
        var now = _clock.UtcNow;

        foreach (var test in order.Tests)
        {
            test.SetPrice(
                test.Price ?? Money.Create(0m, order.CurrencyCode),
                now,
                operatorName,
                _currentUser.OperatorId);
        }

        _unitOfWork.Update(order);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return new OrderAmountsDto(
            order.Id,
            order.CurrencyCode,
            amounts.TotalPrice.Amount,
            discount.Value,
            amounts.TotalPrice.Amount - amounts.CommissionBaseAmount.Amount,
            order.AdditiveCharge?.Amount ?? 0m,
            amounts.TotalPriceAfterDiscount.Amount,
            amounts.CommissionAmount?.Amount ?? 0m,
            order.PriceMethod,
            amounts.CommissionBaseAmount.Amount);
    }

    private decimal? CeilingOf()
    {
        if (_currentUser.OperatorId is not { } operatorId)
        {
            return null;
        }

        var @operator = _db.Set<Operator>()
            .FirstOrDefault(candidate => candidate.Id == operatorId);

        return @operator?.MaximumDiscountPercent;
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
