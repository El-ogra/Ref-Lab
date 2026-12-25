using RefLab.Domain.Identity;
using RefLab.Presentation.Common;

namespace RefLab.Presentation.Navigation;

/// <summary>
/// The label of a permission, in the language of the workstation.
/// </summary>
/// <remarks>
/// <para>
/// The permission is a technical identifier, and the identifier is what the
/// operator-administration screen shows. The refusal of a screen, however, is
/// read by an operator who has to decide what to ask for, so the refusal
/// carries the Arabic name of the permission where the interface is Arabic.
/// </para>
/// <para>
/// A permission whose label is missing from the dictionary falls back to the
/// identifier, so that a refusal always names something the operator can act
/// on rather than nothing at all.
/// </para>
/// </remarks>
public static class PermissionLabel
{
    /// <summary>The prefix of the key of a permission label.</summary>
    public const string KeyPrefix = "Permission.";

    /// <summary>
    /// The name of a permission, in the language of the workstation.
    /// </summary>
    /// <param name="permission">The permission.</param>
    /// <returns>The label of the permission, or its identifier.</returns>
    public static string NameOf(Permission permission)
    {
        var key = KeyPrefix + permission;

        var resolved = UiText.Resolve(key);

        return string.Equals(resolved, key, StringComparison.Ordinal)
            ? permission.ToString()
            : resolved;
    }
}
