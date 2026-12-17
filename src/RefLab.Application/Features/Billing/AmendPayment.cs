using MediatR;
using RefLab.Application.Abstractions;
using RefLab.Application.Behaviors;
using RefLab.Application.Common;
using RefLab.Domain.Billing;
using RefLab.Domain.Exceptions;
using RefLab.Domain.Identity;
using RefLab.Domain.Patients;
using RefLab.Domain.Rules;
using RefLab.Domain.ValueObjects;

namespace RefLab.Application.Features.Billing;

/// <summary>
/// Amends a payment that was already taken.
/// </summary>
/// <remarks>
/// <para>
/// The cash desk amends a payment when the amount taken was wrong or when the
/// comment is to be corrected. The amendment is permission-gated and it is
/// recorded on the receipt: who amended it and when.
/// </para>
/// <para>
/// The amendment may not take the payment beyond what the order owes once
/// the payment itself is taken into account, so that an amendment cannot
/// create an over-payment that the cash desk would have refused.
/// </para>
/// </remarks>
public sealed record AmendPaymentCommand(Guid PaymentId, decimal Amount, string? Comment = null)
    : IRequest<PaymentDto>, IRequirePermission
{
    /// <inheritdoc />
    public Permission Permission => Permission.ManageAccounting;
}

/// <summary>
/// Handles the AmendPayment use case.
/// </summary>
public sealed class AmendPaymentHandler : IRequestHandler<AmendPaymentCommand, PaymentDto>
{
    private readonly IAppDbContext _db;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUser _currentUser;
    private readonly IClock _clock;

    /// <summary>Initialises a new handler.</summary>
    public AmendPaymentHandler(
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
    public async Task<PaymentDto> Handle(
        AmendPaymentCommand request,
        CancellationToken cancellationToken)
    {
        var payment = _db.Set<Payment>()
            .FirstOrDefault(candidate => candidate.Id == request.PaymentId)
            ?? throw new NotFoundException(nameof(Payment), request.PaymentId);

        var order = _db.Set<PatientOrder>()
            .FirstOrDefault(candidate => candidate.Id == payment.OrderId)
            ?? throw new NotFoundException(nameof(PatientOrder), payment.OrderId);

        var money = Money.Create(request.Amount, order.CurrencyCode);

        // The balance of the order is computed with the payment itself left
        // out, because the payment is what is being changed.
        var others = _db.Set<Payment>()
            .Where(candidate => candidate.OrderId == order.Id && candidate.Id != payment.Id)
            .ToArray();

        var outstanding = OrderBalanceRule.Outstanding(order, others);

        OrderBalanceRule.EnsurePaymentWithinBalance(money, outstanding);

        payment.Amend(
            money,
            request.Comment,
            _clock.UtcNow,
            _currentUser.OperatorName ?? "unknown",
            _currentUser.OperatorId);

        _unitOfWork.Update(payment);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return PaymentDto.FromDomain(payment);
    }
}
