using MediatR;
using RefLab.Application.Abstractions;
using RefLab.Application.Behaviors;
using RefLab.Application.Common;
using RefLab.Application.Features.Billing;
using RefLab.Application.Features.Patients;
using RefLab.Domain.Exceptions;
using RefLab.Domain.Identity;
using RefLab.Domain.Patients;
using RefLab.Domain.Rules;
using RefLab.Domain.ValueObjects;

namespace RefLab.Application.Features.Results;

/// <summary>
/// Hands the reviewed results of an order over to the patient and settles the
/// account.
/// </summary>
/// <remarks>
/// <para>
/// The hand-over is the moment the laboratory closes a visit: the results are
/// delivered and the account is settled. The two belong together — an order
/// whose balance is not settled is not closed, because a completed order and
/// an unpaid invoice may not disagree.
/// </para>
/// <para>
/// The amount the command carries is optional. When it is supplied it is taken
/// at the desk; when it is not, the hand-over only goes ahead if the balance
/// is already settled. Either way the operator is told what is still
/// outstanding when the hand-over is refused.
/// </para>
/// </remarks>
public sealed record HandOverResultsCommand(
    Guid OrderId,
    decimal? Amount = null,
    int PaymentType = 0) : IRequest<IReadOnlyList<OrderTestDto>>, IRequirePermission
{
    /// <inheritdoc />
    public Permission Permission => Permission.HandOverResults;
}

/// <summary>
/// Handles the hand-over of results.
/// </summary>
public sealed class HandOverResultsHandler : IRequestHandler<HandOverResultsCommand, IReadOnlyList<OrderTestDto>>
{
    private readonly IAppDbContext _db;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUser _currentUser;
    private readonly IClock _clock;
    private readonly IPaymentNumberAllocator _numbers;

    /// <summary>Initialises a new handler.</summary>
    /// <param name="db">The store the order and its tests are read from.</param>
    /// <param name="unitOfWork">The store the hand-over is written to.</param>
    /// <param name="currentUser">The operator who hands the results over.</param>
    /// <param name="clock">The source of the moment of the hand-over.</param>
    /// <param name="numbers">
    /// The allocator of the receipt number. The parameter is optional so that
    /// the container can supply no allocator at all; the payment then takes
    /// its number from the payment table through
    /// <see cref="StoredPaymentNumberAllocator"/>. Phase 3 (P3-03) registers a
    /// database-backed allocator in its place.
    /// </param>
    public HandOverResultsHandler(
        IAppDbContext db,
        IUnitOfWork unitOfWork,
        ICurrentUser currentUser,
        IClock clock,
        IPaymentNumberAllocator? numbers = null)
    {
        ArgumentNullException.ThrowIfNull(db);
        ArgumentNullException.ThrowIfNull(unitOfWork);
        ArgumentNullException.ThrowIfNull(currentUser);
        ArgumentNullException.ThrowIfNull(clock);

        _db = db;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
        _clock = clock;
        _numbers = numbers ?? new StoredPaymentNumberAllocator(db);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<OrderTestDto>> Handle(
        HandOverResultsCommand request,
        CancellationToken cancellationToken)
    {
        var order = _db.Set<PatientOrder>()
            .FirstOrDefault(candidate => candidate.Id == request.OrderId)
            ?? throw new NotFoundException(nameof(PatientOrder), request.OrderId);

        var now = _clock.UtcNow;
        var operatorName = _currentUser.OperatorName ?? "unknown";
        var operatorId = _currentUser.OperatorId;

        var tests = _db.Set<OrderTest>()
            .Where(test => test.OrderId == order.Id)
            .OrderBy(test => test.ArrangementNumber)
            .ToArray();

        if (tests.Length == 0)
        {
            throw new ConflictException("An order without a requested test cannot be handed over.");
        }

        foreach (var test in tests)
        {
            test.RequireReviewed();
        }

        // The hand-over takes its money through the same write path as the
        // cash desk, so that the two can never disagree about how a payment is
        // numbered, attributed or bounded.
        var writePath = new PaymentWritePath(
            _db,
            _unitOfWork,
            _clock,
            _currentUser,
            _numbers);

        var payments = writePath.PaymentsOf(order);
        var outstanding = OrderBalanceRule.Outstanding(order, payments);

        Money? taken = null;

        if (request.Amount.HasValue)
        {
            taken = Money.Create(request.Amount.Value, order.CurrencyCode);

            // A payment that exceeds the balance is refused rather than
            // recorded as a credit.
            OrderBalanceRule.EnsurePaymentWithinBalance(taken, outstanding);
        }

        var remaining = taken is null
            ? outstanding
            : OrderBalanceRule.Remaining(order, payments, taken);

        if (remaining.Amount > 0m)
        {
            throw new InvalidPaymentException(
                $"The account of this order is not settled: {remaining.Amount} {remaining.CurrencyCode} "
                + "is still outstanding. Record the payment before the results are handed over.");
        }

        if (taken is not null)
        {
            writePath.Record(order, taken.Amount, request.PaymentType);
        }

        foreach (var test in tests)
        {
            test.MarkGiven(operatorName, now, operatorId);
            _unitOfWork.Update(test);
        }

        order.Close(now);
        order.MarkComplete(true);

        _unitOfWork.Update(order);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return tests.Select(OrderTestDto.FromDomain).ToArray();
    }
}
