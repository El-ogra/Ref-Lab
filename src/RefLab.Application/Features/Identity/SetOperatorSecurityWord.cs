using MediatR;
using RefLab.Application.Abstractions;
using RefLab.Application.Behaviors;
using RefLab.Application.Common;
using RefLab.Domain.Exceptions;
using RefLab.Domain.Identity;

namespace RefLab.Application.Features.Identity;

/// <summary>
/// Sets the internal password of an operator account.
/// </summary>
/// <remarks>
/// <para>
/// The internal password is the second lock on the windows the reference
/// system protects with its internal password: the operator administration
/// window and the stock-take window.
/// </para>
/// <para>
/// It is a per-operator password and it is stored as a hash, exactly like the
/// sign-in password. The clear-text password never reaches the store.
/// </para>
/// </remarks>
public sealed record SetOperatorSecurityWordCommand(int OperatorId, string SecurityWord)
    : IRequest<OperatorDto>, IRequirePermission
{
    /// <inheritdoc />
    public Permission Permission => Permission.ManageOperators;
}

/// <summary>
/// Handles the SetOperatorSecurityWord use case.
/// </summary>
public sealed class SetOperatorSecurityWordHandler
    : IRequestHandler<SetOperatorSecurityWordCommand, OperatorDto>
{
    private readonly IAppDbContext _db;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IPasswordHasher _hasher;

    /// <summary>Initialises a new handler.</summary>
    public SetOperatorSecurityWordHandler(
        IAppDbContext db,
        IUnitOfWork unitOfWork,
        IPasswordHasher hasher)
    {
        _db = db;
        _unitOfWork = unitOfWork;
        _hasher = hasher;
    }

    /// <inheritdoc />
    public async Task<OperatorDto> Handle(
        SetOperatorSecurityWordCommand request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.SecurityWord))
        {
            throw new RequestValidationException(new[] { "The internal password is required." });
        }

        var @operator = _db.Set<Operator>()
            .FirstOrDefault(candidate => candidate.Id == request.OperatorId)
            ?? throw new NotFoundException(nameof(Operator), request.OperatorId);

        // The protected administrator account of the laboratory is never
        // modified by an operator action.
        ProtectedAccountPolicy.EnsureMayBeModified(
            @operator,
            "Setting the internal password of the account");

        @operator.SetSecurityWordHash(_hasher.Hash(request.SecurityWord.Trim()));

        _unitOfWork.Update(@operator);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return OperatorDto.FromDomain(@operator);
    }
}
