using RefLab.Domain.Exceptions;
using RefLab.Domain.Identity;

namespace RefLab.Domain.Rules;

/// <summary>
/// The invariant that the laboratory is never left without administrative access.
/// </summary>
/// <remarks>
/// <para>
/// The baseline could deactivate the last administrator or strip every
/// permission from that account, and because the administrator flag conferred
/// nothing and no command could grant it, there was <b>no recovery path</b>
/// except direct intervention on the database.
/// </para>
/// <para>
/// The invariant is defined against the <em>effective</em> authority of an
/// account — the administrator flag or the explicit
/// <see cref="Permission.ManageOperators"/> grant — and not against the flag
/// alone, so that it holds whichever way the authority was conferred.
/// </para>
/// <para>
/// The rule is a domain rule: it knows the operators and the change that is
/// attempted, and it refuses. The application layer supplies the operators and
/// the change.
/// </para>
/// </remarks>
public static class AdministratorGuard
{
    /// <summary>
    /// Refuses a deactivation that would leave the laboratory without
    /// administrative access, and refuses a self-deactivation outright.
    /// </summary>
    /// <param name="operators">Every operator account of the laboratory.</param>
    /// <param name="target">The account the deactivation aims at.</param>
    /// <param name="actingOperatorId">
    /// The identifier of the signed-in operator, when there is one.
    /// </param>
    /// <exception cref="AuthorizationException">
    /// The operator is deactivating their own account, or the deactivation
    /// would leave the laboratory without administrative access.
    /// </exception>
    public static void EnsureMayDeactivate(
        IReadOnlyCollection<Operator> operators,
        Operator target,
        int? actingOperatorId)
    {
        ArgumentNullException.ThrowIfNull(operators);
        ArgumentNullException.ThrowIfNull(target);

        // An operator who deactivates their own account locks themselves out
        // of the screen they are working on, and — when they are the last
        // administrator — out of the laboratory's administration entirely.
        if (actingOperatorId.HasValue && actingOperatorId.Value == target.Id)
        {
            throw new AuthorizationException(
                $"The operator '{target.Name}' cannot deactivate their own account.");
        }

        if (!target.IsActive || !target.HoldsAdministrativeAuthority)
        {
            return;
        }

        if (!AnyOtherAdministrativeHolder(operators, target))
        {
            throw new AuthorizationException(
                $"The operator '{target.Name}' is the last active administrator of the laboratory. " +
                "The laboratory cannot be left without administrative access, so the account cannot be deactivated.");
        }
    }

    /// <summary>
    /// Refuses a change of authority that would leave the laboratory without
    /// administrative access.
    /// </summary>
    /// <param name="operators">Every operator account of the laboratory.</param>
    /// <param name="target">The account whose authority is changed.</param>
    /// <param name="retainsAuthority">
    /// Whether the account still holds administrative authority after the
    /// change.
    /// </param>
    /// <exception cref="AuthorizationException">
    /// The change would leave the laboratory without administrative access.
    /// </exception>
    public static void EnsureAuthorityRemains(
        IReadOnlyCollection<Operator> operators,
        Operator target,
        bool retainsAuthority)
    {
        ArgumentNullException.ThrowIfNull(operators);
        ArgumentNullException.ThrowIfNull(target);

        // Nothing administrative is being taken away, so nothing can be lost.
        if (!target.HoldsAdministrativeAuthority || retainsAuthority)
        {
            return;
        }

        if (!AnyOtherAdministrativeHolder(operators, target))
        {
            throw new AuthorizationException(
                $"The operator '{target.Name}' is the last active administrator of the laboratory. " +
                "The laboratory cannot be left without administrative access, so the authority cannot be removed.");
        }
    }

    /// <summary>
    /// Whether an account other than the target still holds administrative
    /// authority.
    /// </summary>
    /// <param name="operators">Every operator account of the laboratory.</param>
    /// <param name="target">The account the change aims at.</param>
    private static bool AnyOtherAdministrativeHolder(
        IReadOnlyCollection<Operator> operators,
        Operator target) =>
        operators.Any(candidate =>
            candidate.Id != target.Id &&
            candidate.IsActive &&
            candidate.HoldsAdministrativeAuthority);
}
