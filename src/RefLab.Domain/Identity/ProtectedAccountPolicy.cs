using RefLab.Domain.Exceptions;

namespace RefLab.Domain.Identity;

/// <summary>
/// The operator accounts that no operator action may modify.
/// </summary>
/// <remarks>
/// <para>
/// The project owner designated one account of the laboratory — the account
/// named <c>developer</c> — as the laboratory's administrator account and as
/// an account that <b>no operator action may modify</b>: it cannot be
/// renamed, deactivated, demoted, have its administrator flag removed, have
/// its permissions replaced, or have its password reset by an operator.
/// </para>
/// <para>
/// The protection is a rule of the product, not a row of data. It is therefore
/// expressed here, in the domain, beside the password policy, and it is
/// enforced in the application layer and covered by tests. Marking the
/// account with a column would have been a schema change, and Phase 1 makes
/// none; when the laboratory later wants a second protected account, or wants
/// the protected set to be configurable, that is the moment to move the rule
/// into data — and it belongs to a phase that carries a migration.
/// </para>
/// </remarks>
public static class ProtectedAccountPolicy
{
    /// <summary>
    /// The name of the laboratory's protected administrator account.
    /// </summary>
    /// <remarks>
    /// The comparison is case-insensitive, because the sign-in handler
    /// matches the operator name case-insensitively and a differently cased
    /// spelling of the same account must not escape the protection.
    /// </remarks>
    public const string ProtectedOperatorName = "developer";

    /// <summary>Whether the operator is a protected account.</summary>
    /// <param name="operator">The operator account.</param>
    public static bool IsProtected(Operator? @operator) =>
        @operator is not null && IsProtectedName(@operator.Name);

    /// <summary>Whether the name is the name of a protected account.</summary>
    /// <param name="name">The operator name.</param>
    public static bool IsProtectedName(string? name) =>
        !string.IsNullOrWhiteSpace(name) &&
        string.Equals(name.Trim(), ProtectedOperatorName, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Refuses an operation that would modify a protected account.
    /// </summary>
    /// <param name="operator">The operator account the operation aims at.</param>
    /// <param name="operation">
    /// A short description of the refused operation, used in the message.
    /// </param>
    /// <exception cref="AuthorizationException">
    /// The account is a protected account.
    /// </exception>
    public static void EnsureMayBeModified(Operator @operator, string operation)
    {
        ArgumentNullException.ThrowIfNull(@operator);

        if (!IsProtected(@operator))
        {
            return;
        }

        throw new AuthorizationException(
            $"The operator account '{@operator.Name}' is protected and cannot be modified. {operation} is refused.");
    }
}
