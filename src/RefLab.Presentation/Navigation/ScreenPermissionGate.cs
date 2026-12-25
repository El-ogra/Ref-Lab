using RefLab.Application.Abstractions;
using RefLab.Domain.Identity;
using RefLab.Presentation.Common;

namespace RefLab.Presentation.Navigation;

/// <summary>
/// Decides whether the signed-in operator may open a screen.
/// </summary>
/// <remarks>
/// <para>
/// The gate is the screen-level counterpart of the authorisation behaviour of
/// the Application layer. That behaviour refuses an operation; this one
/// refuses the screen, so that an operator is not shown a working surface
/// they cannot use and is not shown the data it discloses.
/// </para>
/// <para>
/// The rule is "at least one of the permissions the screen requires": an
/// operator who holds one of them may open the screen, because the screen is
/// the working surface of that permission, and the Application layer still
/// refuses every individual operation they are not entitled to. A screen
/// whose own requests carry no permission is never gated.
/// </para>
/// <para>
/// The refusal names the permission that is missing, in the language of the
/// workstation, and the message is a key of the resource dictionaries — not a
/// literal in the code — so that the Arabic interface carries it as well.
/// </para>
/// </remarks>
public sealed class ScreenPermissionGate
{
    /// <summary>The key of the message shown when one permission is missing.</summary>
    public const string RefusedMessageKey = "Msg.ScreenNotPermitted";

    /// <summary>The key of the message shown when several permissions are missing.</summary>
    public const string SeveralRefusedMessageKey = "Msg.ScreenNotPermittedSeveral";

    private readonly ICurrentUser _currentUser;

    /// <summary>Initialises a new gate.</summary>
    /// <param name="currentUser">The signed-in operator.</param>
    public ScreenPermissionGate(ICurrentUser currentUser)
    {
        _currentUser = currentUser ?? throw new ArgumentNullException(nameof(currentUser));
    }

    /// <summary>
    /// The permissions the screen requires.
    /// </summary>
    /// <param name="screenKey">The key of the screen.</param>
    /// <returns>The permissions of the screen.</returns>
    public IReadOnlyList<Permission> RequiredFor(string screenKey) =>
        ScreenPermissionRegistry.RequiredBy(screenKey);

    /// <summary>
    /// Whether the signed-in operator may open the screen.
    /// </summary>
    /// <param name="screenKey">The key of the screen.</param>
    /// <returns><see langword="true"/> when the screen may be opened.</returns>
    public bool CanOpen(string screenKey)
    {
        var required = RequiredFor(screenKey);

        if (required.Count == 0)
        {
            // A screen whose own requests carry no permission is open to
            // every signed-in operator: there is nothing to refuse.
            return true;
        }

        return required.Any(_currentUser.HasPermission);
    }

    /// <summary>
    /// The permissions the signed-in operator does not hold.
    /// </summary>
    /// <param name="screenKey">The key of the screen.</param>
    /// <returns>
    /// The missing permissions, in the order the screen declares them. The
    /// list is empty when the screen may be opened.
    /// </returns>
    public IReadOnlyList<Permission> MissingFor(string screenKey)
    {
        var required = RequiredFor(screenKey);

        if (required.Count == 0)
        {
            return Array.Empty<Permission>();
        }

        return required.Where(permission => !_currentUser.HasPermission(permission)).ToArray();
    }

    /// <summary>
    /// The refusal of the screen, in the language of the workstation.
    /// </summary>
    /// <param name="screenKey">The key of the screen.</param>
    /// <returns>
    /// The message shown to the operator, or an empty string when the screen
    /// may be opened.
    /// </returns>
    public string RefusalMessage(string screenKey)
    {
        var missing = MissingFor(screenKey);

        if (missing.Count == 0)
        {
            return string.Empty;
        }

        var names = string.Join(", ", missing.Select(PermissionLabel.NameOf));

        return missing.Count == 1
            ? UiText.Format(RefusedMessageKey, names)
            : UiText.Format(SeveralRefusedMessageKey, names);
    }
}
