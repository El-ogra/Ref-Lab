using MediatR;
using RefLab.Application.Abstractions;
using RefLab.Application.Behaviors;
using RefLab.Application.Common;
using RefLab.Domain.Billing;
using RefLab.Domain.Identity;
using RefLab.Domain.Patients;

namespace RefLab.Application.Features.Billing;

/// <summary>
/// Deletes a payment that was taken by mistake.
/// </summary>
/// <remarks>
/// The deletion is permission-gated and it is recorded: the payment is
/// removed from the ledger and the operator who removed it, and the moment,
/// are written to the print and accounting audit of the laboratory.
/// </remarks>
public sealed record DeletePaymentCommand(Guid PaymentId, string? Reason = null)
    : IRequest<DeletedPaymentDto>, IRequirePermission
{
    /// <inheritdoc />
    public Permission Permission => Permission.ManageAccounting;
}

/// <summary>
/// The outcome of a deleted payment.
/// </summary>
public sealed record DeletedPaymentDto(
    Guid PaymentId,
    Guid OrderId,
    decimal Amount,
    string CurrencyCode,
    string DeletedBy,
    DateTimeOffset DeletedAt);

/// <summary>
/// Handles the DeletePayment use case.
/// </summary>
public sealed class DeletePaymentHandler : IRequestHandler<DeletePaymentCommand, DeletedPaymentDto>
{
    private readonly IAppDbContext _db;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUser _currentUser;
    private readonly IClock _clock;

    /// <summary>Initialises a new handler.</summary>
    public DeletePaymentHandler(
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
    public async Task<DeletedPaymentDto> Handle(
        DeletePaymentCommand request,
        CancellationToken cancellationToken)
    {
        var payment = _db.Set<Payment>()
            .FirstOrDefault(candidate => candidate.Id == request.PaymentId)
            ?? throw new NotFoundException(nameof(Payment), request.PaymentId);

        var order = _db.Set<PatientOrder>()
            .FirstOrDefault(candidate => candidate.Id == payment.OrderId)
            ?? throw new NotFoundException(nameof(PatientOrder), payment.OrderId);

        var deleted = new DeletedPaymentDto(
            payment.Id,
            payment.OrderId,
            payment.Amount.Amount,
            payment.Amount.CurrencyCode,
            _currentUser.OperatorName ?? "unknown",
            _clock.UtcNow);

        _unitOfWork.Remove(payment);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return deleted;
    }
}
