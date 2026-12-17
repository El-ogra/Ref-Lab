using MediatR;
using RefLab.Application.Abstractions;
using RefLab.Application.Common;
using RefLab.Application.Behaviors;
using RefLab.Domain.Exceptions;
using RefLab.Domain.Identity;

namespace RefLab.Application.Features.Identity;

/// <summary>
/// Resets the password of another operator account.
/// </summary>
/// <remarks>
/// <para>
/// This is the administrative operation: it requires the permission to manage
/// operators, and it does not require the current password of the account
/// being reset — the administrator does not know it.
/// </para>
/// <para>
/// It is deliberately a separate command from the self-service password
/// change. The two operations have different authorisation, different
/// evidence requirements and different risk, and merging them is what made it
/// possible for an ordinary operator to aim a password change at another
/// account.
/// </para>
/// </remarks>
/// <param name="OperatorId">The operator whose password is reset.</param>
/// <param name="NewPassword">The new password.</param>
public sealed record ResetOperatorPasswordCommand(
    int OperatorId,
    string NewPassword) : IRequest<NoResult>, IRequirePermission, IRequireInternalAccess
{
    /// <inheritdoc />
    public Permission Permission => Permission.ManageOperators;
}

/// <summary>
/// Handles the administrative password reset.
/// </summary>
public sealed class ResetOperatorPasswordHandler : IRequestHandler<ResetOperatorPasswordCommand, NoResult>
{
    private readonly IAppDbContext _db;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IPasswordHasher _passwordHasher;
    private readonly ICurrentUser _currentUser;

    /// <summary>Initialises a new handler.</summary>
    public ResetOperatorPasswordHandler(
        IAppDbContext db,
        IUnitOfWork unitOfWork,
        IPasswordHasher passwordHasher,
        ICurrentUser currentUser)
    {
        _db = db;
        _unitOfWork = unitOfWork;
        _passwordHasher = passwordHasher;
        _currentUser = currentUser;
    }

    /// <inheritdoc />
    public async Task<NoResult> Handle(ResetOperatorPasswordCommand request, CancellationToken cancellationToken)
    {
        // The administrative reset is for the password of somebody else. An
        // operator who wants to change their own password has to prove that
        // they know the current one, which the administrative reset does not
        // ask for; allowing the reset to aim at the signed-in operator would
        // give that operator a way round the check.
        if (_currentUser.IsAuthenticated && _currentUser.OperatorId == request.OperatorId)
        {
            throw new ForbiddenException(
                "Your own password is changed through the self-service operation, which asks for the current password.");
        }

        var @operator = _db.Set<Operator>()
            .FirstOrDefault(candidate => candidate.Id == request.OperatorId)
            ?? throw new NotFoundException(nameof(Operator), request.OperatorId);

        // The protected administrator account of the laboratory is not
        // modified by any operator action. Its credential belongs to the
        // laboratory owner and is set through the owner-run provisioning path.
        ProtectedAccountPolicy.EnsureMayBeModified(
            @operator,
            "Resetting the password of the account");

        try
        {
            PasswordPolicy.Validate(request.NewPassword);
        }
        catch (WeakPasswordException exception)
        {
            throw new RequestValidationException(new[] { exception.Message });
        }

        @operator.SetPasswordHash(_passwordHasher.Hash(request.NewPassword));

        _unitOfWork.Update(@operator);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return new NoResult();
    }
}
