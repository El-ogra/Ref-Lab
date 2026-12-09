using MediatR;
using RefLab.Application.Abstractions;
using RefLab.Application.Common;
using RefLab.Domain.Exceptions;
using RefLab.Domain.Identity;

namespace RefLab.Application.Features.Identity;

/// <summary>
/// Changes the signed-in operator's own password.
/// </summary>
/// <remarks>
/// <para>
/// The target of the change is the authenticated operator. It is
/// <b>not</b> supplied by the caller, so an ordinary operator cannot aim
/// this command at another account. Changing somebody else's password is a
/// different operation — an administrative reset — with its own command and
/// its own permission.
/// </para>
/// </remarks>
/// <param name="CurrentPassword">The current password of the signed-in operator.</param>
/// <param name="NewPassword">The new password.</param>
public sealed record ChangeOwnPasswordCommand(
    string CurrentPassword,
    string NewPassword) : IRequest<NoResult>;

/// <summary>
/// Handles the self-service password change.
/// </summary>
public sealed class ChangeOwnPasswordHandler : IRequestHandler<ChangeOwnPasswordCommand, NoResult>
{
    private readonly IAppDbContext _db;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IPasswordHasher _passwordHasher;
    private readonly ICurrentUser _currentUser;

    /// <summary>Initialises a new handler.</summary>
    public ChangeOwnPasswordHandler(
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
    public async Task<NoResult> Handle(ChangeOwnPasswordCommand request, CancellationToken cancellationToken)
    {
        if (!_currentUser.IsAuthenticated || _currentUser.OperatorId is null)
        {
            throw new ForbiddenException("You must be signed in to change your password.");
        }

        var operatorId = _currentUser.OperatorId.Value;

        var @operator = _db.Set<Operator>()
            .FirstOrDefault(candidate => candidate.Id == operatorId)
            ?? throw new NotFoundException(nameof(Operator), operatorId);

        if (!_passwordHasher.Verify(request.CurrentPassword, @operator.PasswordHash))
        {
            throw new ForbiddenException("The current password is incorrect.");
        }

        try
        {
            PasswordPolicy.Validate(request.NewPassword);
        }
        catch (WeakPasswordException exception)
        {
            throw new RequestValidationException(new[] { exception.Message });
        }

        if (_passwordHasher.Verify(request.NewPassword, @operator.PasswordHash))
        {
            throw new RequestValidationException(new[] { "The new password must differ from the current one." });
        }

        @operator.SetPasswordHash(_passwordHasher.Hash(request.NewPassword));

        _unitOfWork.Update(@operator);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return new NoResult();
    }
}
