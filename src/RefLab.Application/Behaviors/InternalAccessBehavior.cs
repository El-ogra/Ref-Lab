using MediatR;
using Microsoft.Extensions.Logging;
using RefLab.Application.Abstractions;
using RefLab.Application.Common;
using RefLab.Domain.Identity;

namespace RefLab.Application.Behaviors;

/// <summary>
/// Requires the internal access of the laboratory to have been verified before
/// the request is handled.
/// </summary>
/// <typeparam name="TRequest">The request type.</typeparam>
/// <typeparam name="TResponse">The response type.</typeparam>
/// <remarks>
/// <para>
/// The reference system protects the operator-administration window and the
/// stock-take window with a second password. Ref Lab implements that second
/// gate as the <em>internal password of the operator</em>: the laboratory
/// gives every operator one, and the gate applies to an operator who has one.
/// </para>
/// <para>
/// The gate is deliberately not hard-wired. An operator who carries no
/// internal password is not gated at all, so an installation that has not
/// configured the second lock behaves exactly as it did before. The shared
/// password of the reference system — with its <c>123</c> default — is not
/// implemented: a single shared secret is weaker than the per-operator
/// security word the baseline already carries, and a default of <c>123</c>
/// would be worse still.
/// </para>
/// </remarks>
public sealed class InternalAccessBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    private readonly ICurrentUser _currentUser;
    private readonly IAppDbContext _db;
    private readonly IInternalAccessGate _gate;
    private readonly ILogger<InternalAccessBehavior<TRequest, TResponse>> _logger;

    /// <summary>Initialises a new behaviour.</summary>
    public InternalAccessBehavior(
        ICurrentUser currentUser,
        IAppDbContext db,
        IInternalAccessGate gate,
        ILogger<InternalAccessBehavior<TRequest, TResponse>> logger)
    {
        _currentUser = currentUser;
        _db = db;
        _gate = gate;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(next);

        if (request is IRequireInternalAccess && _gate.IsVerified)
        {
            return await next();
        }

        if (request is IRequireInternalAccess && RequiresInternalPassword())
        {
            // The refusal is recorded, and the entry carries the request type
            // and the operator only: no payload, and therefore no patient
            // identifier, ever reaches the log through it.
            _logger.LogWarning(
                "The request {RequestName} was refused: the internal access of the operator {OperatorName} has not been verified.",
                typeof(TRequest).Name,
                _currentUser.OperatorName ?? "unknown");

            throw new ForbiddenException(
                "This operation is protected by the internal password of the laboratory.");
        }

        return await next();
    }

    /// <summary>
    /// Whether the signed-in operator carries an internal password at all.
    /// </summary>
    /// <remarks>
    /// The gate applies only to an operator who has an internal password.
    /// An operator who has none is not gated, so that an installation that
    /// has not configured the second lock keeps working exactly as it did.
    /// </remarks>
    private bool RequiresInternalPassword()
    {
        if (_currentUser.OperatorId is not { } operatorId)
        {
            return false;
        }

        var @operator = _db.Set<Operator>()
            .FirstOrDefault(candidate => candidate.Id == operatorId);

        return !string.IsNullOrWhiteSpace(@operator?.SecurityWordHash);
    }
}

/// <summary>
/// Implemented by a request that is protected by the internal password of the
/// laboratory.
/// </summary>
public interface IRequireInternalAccess
{
}
