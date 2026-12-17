using MediatR;
using RefLab.Application.Abstractions;
using RefLab.Application.Common;
using RefLab.Application.Behaviors;
using RefLab.Domain.Identity;
using RefLab.Domain.Rules;

namespace RefLab.Application.Features.Identity;

/// <summary>
/// Replaces the set of function-level permissions granted to an operator account.
/// </summary>
/// <remarks>
/// <para>
/// Legacy evidence: the operator table carries seventeen permission bits; Ref
/// Lab grants them by name instead, so that a permission can be audited and
/// reported on.
/// </para>
/// <para>
/// <b>The submitted set is the complete desired set.</b> A permission that is
/// present on the account and absent from the submitted set is revoked. That
/// makes an accidentally empty submission destructive, so the handler refuses
/// an empty set unless the caller states that the removal is intentional.
/// </para>
/// <para>
/// Two invariants are enforced here rather than in the screen: the protected
/// account of the laboratory is never modified, and the laboratory is never
/// left without administrative access.
/// </para>
/// </remarks>
/// <param name="OperatorId">The operator whose permissions are replaced.</param>
/// <param name="Permissions">The complete set of permissions the operator should hold.</param>
/// <param name="ConfirmClearAll">
/// Set only when the caller intends to remove every permission. Without it an
/// empty set is refused rather than applied.
/// </param>
public sealed record AssignOperatorPermissionsCommand(
    int OperatorId,
    IReadOnlyList<string> Permissions,
    bool ConfirmClearAll = false) : IRequest<OperatorDto>, IRequirePermission, IRequireInternalAccess
{
    /// <inheritdoc />
    public Permission Permission => Permission.ManageOperators;
}

/// <summary>
/// Handles the AssignOperatorPermissions use case.
/// </summary>
public sealed class AssignOperatorPermissionsHandler : IRequestHandler<AssignOperatorPermissionsCommand, OperatorDto>
{
    private readonly IAppDbContext _db;
    private readonly IUnitOfWork _unitOfWork;

    /// <summary>Initialises a new handler.</summary>
    public AssignOperatorPermissionsHandler(
        IAppDbContext db,
        IUnitOfWork unitOfWork)
    {
        _db = db;
        _unitOfWork = unitOfWork;
    }

    /// <inheritdoc />
    public async Task<OperatorDto> Handle(AssignOperatorPermissionsCommand request, CancellationToken cancellationToken)
    {
        var operators = _db.Set<Operator>().ToArray();

        var @operator = operators.FirstOrDefault(candidate => candidate.Id == request.OperatorId)
            ?? throw new NotFoundException(nameof(Operator), request.OperatorId);

        // The protected administrator account of the laboratory keeps the
        // grants it has. No operator action replaces them.
        ProtectedAccountPolicy.EnsureMayBeModified(
            @operator,
            "Replacing the permissions of the account");

        var requested = new HashSet<Permission>();

        foreach (var permission in request.Permissions)
        {
            if (!Enum.TryParse<Permission>(permission, ignoreCase: true, out var parsed))
            {
                throw new RequestValidationException(new[] { $"'{permission}' is not a known permission." });
            }

            requested.Add(parsed);
        }

        // An empty set means "remove everything". That is a legitimate
        // administrative action, but it must never be the result of a screen
        // that simply failed to collect a selection, so it has to be stated.
        if (requested.Count == 0 && !request.ConfirmClearAll)
        {
            throw new RequestValidationException(new[]
            {
                "Removing every permission must be confirmed explicitly. Use the clear-all operation to do that.",
            });
        }

        // The laboratory is never left without administrative access. An
        // administrator keeps its authority through the flag, so removing the
        // explicit grants from it changes nothing; any other account that
        // administers the laboratory through the permission loses it here.
        if (!@operator.IsAdministrator && !requested.Contains(Permission.ManageOperators))
        {
            AdministratorGuard.EnsureAuthorityRemains(operators, @operator, retainsAuthority: false);
        }

        foreach (var existing in @operator.Permissions.ToArray())
        {
            if (!requested.Contains(existing))
            {
                @operator.Revoke(existing);
            }
        }

        foreach (var permission in requested)
        {
            @operator.Grant(permission);
        }

        _unitOfWork.Update(@operator);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return OperatorDto.FromDomain(@operator);
    }
}
