using MediatR;
using RefLab.Application.Abstractions;
using RefLab.Application.Behaviors;
using RefLab.Application.Common;
using RefLab.Domain.Exceptions;
using RefLab.Domain.Identity;

namespace RefLab.Application.Features.Identity;

/// <summary>
/// Verifies the internal password of the signed-in operator.
/// </summary>
/// <remarks>
/// The verification opens the windows the reference system protects with its
/// internal password. It is verified once per session.
/// </remarks>
public sealed record VerifyInternalAccessCommand(string SecurityWord)
    : IRequest<InternalAccessDto>;

/// <summary>
/// The state of the internal access of the laboratory.
/// </summary>
public sealed record InternalAccessDto(bool IsVerified);

/// <summary>
/// Handles the VerifyInternalAccess use case.
/// </summary>
public sealed class VerifyInternalAccessHandler
    : IRequestHandler<VerifyInternalAccessCommand, InternalAccessDto>
{
    private readonly IAppDbContext _db;
    private readonly ICurrentUser _currentUser;
    private readonly IPasswordHasher _hasher;
    private readonly IInternalAccessGate _gate;

    /// <summary>Initialises a new handler.</summary>
    public VerifyInternalAccessHandler(
        IAppDbContext db,
        ICurrentUser currentUser,
        IPasswordHasher hasher,
        IInternalAccessGate gate)
    {
        _db = db;
        _currentUser = currentUser;
        _hasher = hasher;
        _gate = gate;
    }

    /// <inheritdoc />
    public Task<InternalAccessDto> Handle(
        VerifyInternalAccessCommand request,
        CancellationToken cancellationToken)
    {
        if (_currentUser.OperatorId is not { } operatorId)
        {
            throw new ForbiddenException("An operator must be signed in to use the internal window.");
        }

        var @operator = _db.Set<Operator>()
            .FirstOrDefault(candidate => candidate.Id == operatorId)
            ?? throw new NotFoundException(nameof(Operator), operatorId);

        if (string.IsNullOrWhiteSpace(@operator.SecurityWordHash))
        {
            // The operator carries no internal password, so there is no
            // second lock to open.
            return Task.FromResult(new InternalAccessDto(true));
        }

        if (string.IsNullOrWhiteSpace(request.SecurityWord) ||
            !_hasher.Verify(request.SecurityWord.Trim(), @operator.SecurityWordHash))
        {
            // The refusal says nothing about what was wrong: the internal
            // password is refused in the same words whatever the mistake was.
            throw new ForbiddenException("The internal password is incorrect.");
        }

        _gate.Verify();

        return Task.FromResult(new InternalAccessDto(true));
    }
}
