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
/// Records a payment against a patient order.
/// </summary>
public sealed record RecordPaymentCommand(
    Guid OrderId,
    decimal Amount,
    int PaymentType = 0,
    string? ReferringPartyCode = null,
    string? TestSimpleName = null,
    string? TreatingPhysicianCode = null,
    string? Comment = null) : IRequest<PaymentDto>, IRequirePermission
{
    /// <inheritdoc />
    public Permission Permission => Permission.ManageAccounting;
}

/// <summary>
/// Allocates the receipt number of a payment.
/// </summary>
/// <remarks>
/// <para>
/// The receipt number is the sequence the cash desk prints on the receipt, and
/// it was computed in memory as <c>MAX() + 1</c>, so that two concurrent
/// hand-overs could take the same number. Phase 3 (P3-03) adds the unique
/// index and a database-backed allocation.
/// </para>
/// <para>
/// This interface is the seam that Phase 3 replaces: the handlers ask for a
/// number and never compute one themselves, so a database-backed sequence can
/// take the place of the current implementation without a rewrite. The number
/// has exactly one source of truth — the payment table itself — and no second
/// counter that could drift away from it.
/// </para>
/// </remarks>
public interface IPaymentNumberAllocator
{
    /// <summary>Allocates the next receipt number.</summary>
    /// <returns>The receipt number of the next payment.</returns>
    long Next();
}

/// <summary>
/// Allocates the receipt number from the payments that are already stored.
/// </summary>
/// <remarks>
/// This is the Phase 1 implementation of <see cref="IPaymentNumberAllocator"/>:
/// it reads the highest number the payment table holds and hands out the next
/// one. It is deliberately the only place in the product that knows how a
/// receipt number is produced, so that Phase 3 can replace it with a
/// database-backed sequence that no two callers can collide on.
/// </remarks>
public sealed class StoredPaymentNumberAllocator : IPaymentNumberAllocator
{
    private readonly IAppDbContext _db;

    /// <summary>Initialises a new allocator.</summary>
    /// <param name="db">The store the payments are read from.</param>
    public StoredPaymentNumberAllocator(IAppDbContext db)
    {
        ArgumentNullException.ThrowIfNull(db);

        _db = db;
    }

    /// <inheritdoc />
    /// <remarks>
    /// The number is read as a nullable maximum and coalesced to zero, so that
    /// the expression is one the database can translate: the sequence of the
    /// legacy <c>MAX() + 1</c> was not translatable and therefore failed
    /// against the real store.
    /// </remarks>
    public long Next() =>
        (_db.Set<Payment>()
            .Select(payment => (long?)payment.Number)
            .Max() ?? 0L) + 1L;
}

/// <summary>
/// The single write path through which a payment is recorded against an
/// order.
/// </summary>
/// <remarks>
/// <para>
/// The cash desk and the hand-over desk both take money, and both write it
/// through this path, so that the two can never disagree about how a payment
/// is numbered, how it is attributed to the operator who took it and how much
/// of the balance it may settle.
/// </para>
/// <para>
/// The path refuses a payment that exceeds the outstanding balance of the
/// order. The refusal is the documented default: the laboratory refuses an
/// over-payment rather than recording it as a credit, so that the balance of
/// an order always means what it says.
/// </para>
/// </remarks>
public sealed class PaymentWritePath
{
    private readonly IAppDbContext _db;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IClock _clock;
    private readonly ICurrentUser _currentUser;
    private readonly IPaymentNumberAllocator _numbers;

    /// <summary>Initialises a new write path.</summary>
    /// <param name="db">The store the order and its payments are read from.</param>
    /// <param name="unitOfWork">The store the payment is written to.</param>
    /// <param name="clock">The source of the moment the money was taken.</param>
    /// <param name="currentUser">The operator who takes the money.</param>
    /// <param name="numbers">The allocator of the receipt number.</param>
    public PaymentWritePath(
        IAppDbContext db,
        IUnitOfWork unitOfWork,
        IClock clock,
        ICurrentUser currentUser,
        IPaymentNumberAllocator numbers)
    {
        ArgumentNullException.ThrowIfNull(db);
        ArgumentNullException.ThrowIfNull(unitOfWork);
        ArgumentNullException.ThrowIfNull(clock);
        ArgumentNullException.ThrowIfNull(currentUser);
        ArgumentNullException.ThrowIfNull(numbers);

        _db = db;
        _unitOfWork = unitOfWork;
        _clock = clock;
        _currentUser = currentUser;
        _numbers = numbers;
    }

    /// <summary>
    /// Records a payment against the order and stages it for persistence.
    /// </summary>
    /// <param name="order">The order the payment settles.</param>
    /// <param name="amount">The amount taken.</param>
    /// <param name="paymentType">The legacy payment type code.</param>
    /// <param name="comment">The receipt comment.</param>
    /// <param name="referringPartyCode">The legacy referring party code.</param>
    /// <param name="testSimpleName">The analyte the payment relates to.</param>
    /// <param name="treatingPhysicianCode">The legacy treating physician code.</param>
    /// <returns>The staged payment.</returns>
    /// <exception cref="InvalidPaymentException">
    /// The amount exceeds the outstanding balance of the order.
    /// </exception>
    public Payment Record(
        PatientOrder order,
        decimal amount,
        int paymentType = 0,
        string? comment = null,
        string? referringPartyCode = null,
        string? testSimpleName = null,
        string? treatingPhysicianCode = null)
    {
        ArgumentNullException.ThrowIfNull(order);

        var money = Money.Create(amount, order.CurrencyCode);

        var outstanding = OrderBalanceRule.Outstanding(order, PaymentsOf(order));

        OrderBalanceRule.EnsurePaymentWithinBalance(money, outstanding);

        var payment = Payment.Create(
            order.Id,
            _clock.UtcNow,
            money,
            _numbers.Next(),
            paymentType,
            referringPartyCode,
            testSimpleName,
            treatingPhysicianCode,
            order.LegacyIdentifier?.Value,
            _currentUser.OperatorId,
            _currentUser.OperatorName ?? "unknown");

        payment.SetComment(comment);

        _unitOfWork.Add(payment);

        return payment;
    }

    /// <summary>
    /// The payments that are already recorded against the order.
    /// </summary>
    /// <param name="order">The order.</param>
    /// <returns>The recorded payments.</returns>
    public Payment[] PaymentsOf(PatientOrder order)
    {
        ArgumentNullException.ThrowIfNull(order);

        return _db.Set<Payment>()
            .Where(payment => payment.OrderId == order.Id)
            .ToArray();
    }
}

/// <summary>
/// Handles the recording of a payment.
/// </summary>
public sealed class RecordPaymentHandler : IRequestHandler<RecordPaymentCommand, PaymentDto>
{
    private readonly IAppDbContext _db;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IClock _clock;
    private readonly ICurrentUser _currentUser;
    private readonly IPaymentNumberAllocator _numbers;

    /// <summary>Initialises a new handler.</summary>
    /// <param name="db">The store the order is read from.</param>
    /// <param name="unitOfWork">The store the payment is written to.</param>
    /// <param name="clock">The source of the moment the money was taken.</param>
    /// <param name="currentUser">The operator who takes the money.</param>
    /// <param name="numbers">
    /// The allocator of the receipt number. The parameter is optional so that
    /// the container can supply no allocator at all; the payment then takes
    /// its number from the payment table through
    /// <see cref="StoredPaymentNumberAllocator"/>. Phase 3 (P3-03) registers a
    /// database-backed allocator in its place.
    /// </param>
    public RecordPaymentHandler(
        IAppDbContext db,
        IUnitOfWork unitOfWork,
        IClock clock,
        ICurrentUser currentUser,
        IPaymentNumberAllocator? numbers = null)
    {
        ArgumentNullException.ThrowIfNull(db);
        ArgumentNullException.ThrowIfNull(unitOfWork);
        ArgumentNullException.ThrowIfNull(clock);
        ArgumentNullException.ThrowIfNull(currentUser);

        _db = db;
        _unitOfWork = unitOfWork;
        _clock = clock;
        _currentUser = currentUser;
        _numbers = numbers ?? new StoredPaymentNumberAllocator(db);
    }

    /// <inheritdoc />
    public async Task<PaymentDto> Handle(RecordPaymentCommand request, CancellationToken cancellationToken)
    {
        var order = _db.Set<PatientOrder>()
            .FirstOrDefault(candidate => candidate.Id == request.OrderId)
            ?? throw new NotFoundException(nameof(PatientOrder), request.OrderId);

        var writePath = new PaymentWritePath(
            _db,
            _unitOfWork,
            _clock,
            _currentUser,
            _numbers);

        var payment = writePath.Record(
            order,
            request.Amount,
            request.PaymentType,
            request.Comment,
            request.ReferringPartyCode,
            request.TestSimpleName,
            request.TreatingPhysicianCode);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return PaymentDto.FromDomain(payment);
    }
}
