using MediatR;
using Microsoft.Extensions.Logging;
using RefLab.Application.Abstractions;
using RefLab.Application.Common;
using RefLab.Domain.Identity;

namespace RefLab.Application.Behaviors;

/// <summary>
/// Requires the signed-in operator to hold a specific permission before the
/// request is handled.
/// </summary>
/// <typeparam name="TRequest">The request type.</typeparam>
/// <typeparam name="TResponse">The response type.</typeparam>
public sealed class AuthorizationBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    private readonly ICurrentUser _currentUser;
    private readonly ILogger<AuthorizationBehavior<TRequest, TResponse>> _logger;

    /// <summary>Initialises a new behaviour.</summary>
    public AuthorizationBehavior(
        ICurrentUser currentUser,
        ILogger<AuthorizationBehavior<TRequest, TResponse>> logger)
    {
        _currentUser = currentUser;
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

        if (request is IRequireAuthentication && !_currentUser.IsAuthenticated)
        {
            // The refusal is recorded here, inside the authorisation
            // behaviour, and not left to the logging behaviour. The
            // behaviours run in registration order — validation,
            // authorisation, logging, domain-exception — so a refusal
            // thrown from here never reaches the logging behaviour that
            // sits inside it.
            //
            // The entry names the request and nothing else: the request
            // payload is never written to the log, because a payload can
            // carry a patient identifier.
            _logger.LogWarning(
                "The request {RequestName} was refused: no operator is signed in.",
                typeof(TRequest).Name);

            throw new ForbiddenException(
                "An operator must be signed in to perform this operation.");
        }

        if (request is IRequirePermission requirement && !_currentUser.HasPermission(requirement.Permission))
        {
            // The refusal is recorded for the same reason as above. The
            // entry carries the request type, the operator and the required
            // permission; it never carries the request payload, so no
            // patient identifier can reach the log through it.
            _logger.LogWarning(
                "The request {RequestName} was refused: the operator {OperatorName} does not hold the {RequiredPermission} permission.",
                typeof(TRequest).Name,
                _currentUser.OperatorName ?? "unknown",
                requirement.Permission);

            throw new ForbiddenException(
                $"The operation requires the '{requirement.Permission}' permission.");
        }

        return await next();
    }
}

/// <summary>
/// Implemented by a request that needs a specific function-level permission.
/// </summary>
public interface IRequirePermission
{
    /// <summary>The permission the signed-in operator must hold.</summary>
    Permission Permission { get; }
}

/// <summary>
/// Implemented by a request that needs a signed-in operator but no
/// function-level permission.
/// </summary>
/// <remarks>
/// <para>
/// A request that every operator may issue carries this marker rather than
/// a permission: the laboratory records the attendance of its operators
/// automatically, so there is no function to be granted and nothing for a
/// permission to protect.
/// </para>
/// <para>
/// The marker exists so that the requirement is expressed in the pipeline
/// and not only in the handler. The handler keeps its own check as defence
/// in depth.
/// </para>
/// </remarks>
public interface IRequireAuthentication
{
}
