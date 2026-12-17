using MediatR;
using RefLab.Application.Abstractions;
using RefLab.Application.Common;
using RefLab.Application.Behaviors;
using RefLab.Domain.Identity;
using RefLab.Domain.Rules;

namespace RefLab.Application.Features.Identity;

/// <summary>
/// Updates the identity, the role, the active state and the administrator flag
/// of an operator account.
/// </summary>
/// <remarks>
/// <para>
/// Legacy evidence: the operator table carries the name, the role caption and the active flag.
/// </para>
/// <para>
/// The administrator flag is part of the command because the owner approved
/// OPT-A on 2026-12-10: an account flagged as an administrator receives every
/// permission when its session is established, and the flag itself has to be
/// grantable and revocable after the account has been created. Without it the
/// laboratory would have no way of conferring or withdrawing the authority the
/// session honours.
/// </para>
/// <para>
/// Two invariants are enforced here rather than in the screen, because a
/// screen is not the only way to issue the command: the protected account is
/// never modified, and the laboratory is never left without administrative
/// access.
/// </para>
/// </remarks>
/// <param name="OperatorId">The operator whose account is updated.</param>
/// <param name="Name">The new name of the account.</param>
/// <param name="RoleCaption">The new role caption, when one is given.</param>
/// <param name="IsActive">Whether the account is active afterwards.</param>
/// <param name="IsAdministrator">Whether the account carries the administrator flag afterwards.</param>
public sealed record UpdateOperatorCommand(
    int OperatorId,
    string Name,
    string? RoleCaption,
    bool IsActive,
    bool IsAdministrator,
    decimal? MaximumDiscountPercent = null) : IRequest<OperatorDto>, IRequirePermission, IRequireInternalAccess
{
    /// <inheritdoc />
    public Permission Permission => Permission.ManageOperators;
}

/// <summary>
/// Handles the UpdateOperator use case.
/// </summary>
public sealed class UpdateOperatorHandler : IRequestHandler<UpdateOperatorCommand, OperatorDto>
{
    private readonly IAppDbContext _db;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUser _currentUser;

    /// <summary>Initialises a new handler.</summary>
    public UpdateOperatorHandler(
        IAppDbContext db,
        IUnitOfWork unitOfWork,
        ICurrentUser currentUser)
    {
        _db = db;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
    }

    /// <inheritdoc />
    public async Task<OperatorDto> Handle(UpdateOperatorCommand request, CancellationToken cancellationToken)
    {
        var operators = _db.Set<Operator>().ToArray();

        var @operator = operators.FirstOrDefault(candidate => candidate.Id == request.OperatorId)
            ?? throw new NotFoundException(nameof(Operator), request.OperatorId);

        // The protected administrator account of the laboratory is not
        // modified by any operator action: not renamed, not deactivated, not
        // demoted, and not re-flagged.
        ProtectedAccountPolicy.EnsureMayBeModified(
            @operator,
            "Renaming, deactivating, demoting or re-flagging the account");

        // The laboratory is never left without administrative access. Both
        // checks below run before anything is changed, so that a refused
        // command leaves the account exactly as it was.
        if (!request.IsActive)
        {
            AdministratorGuard.EnsureMayDeactivate(operators, @operator, _currentUser.OperatorId);
        }

        if (@operator.IsAdministrator && !request.IsAdministrator)
        {
            // The flag is being removed. The account keeps its authority only
            // if it also holds the permission that administers the operators.
            var retainsAuthority = @operator.Permissions.Contains(Permission.ManageOperators);

            AdministratorGuard.EnsureAuthorityRemains(operators, @operator, retainsAuthority);
        }

        @operator.SetName(request.Name);

        if (request.RoleCaption is not null)
        {
            @operator.SetRoleCaption(request.RoleCaption);
        }

        @operator.SetActive(request.IsActive);
        @operator.SetAdministrator(request.IsAdministrator);

        // The ceiling of the discount the operator may grant on an account.
        // It is left alone when the command does not state one, so that an
        // amendment that does not concern the ceiling does not clear it.
        if (request.MaximumDiscountPercent.HasValue)
        {
            @operator.SetMaximumDiscountPercent(request.MaximumDiscountPercent);
        }

        _unitOfWork.Update(@operator);

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return OperatorDto.FromDomain(@operator);
    }
}
