namespace RefLab.Infrastructure.Provisioning;

/// <summary>
/// The state of one operator account, before and after the provisioning.
/// </summary>
/// <param name="Id">The identifier of the account.</param>
/// <param name="Name">The name of the account.</param>
/// <param name="IsProtectedAccount">Whether the account is the protected administrator account.</param>
/// <param name="WasAdministrator">Whether the account carried the administrator flag before.</param>
/// <param name="IsAdministrator">Whether the account carries the administrator flag after.</param>
/// <param name="WasActive">Whether the account was active before.</param>
/// <param name="IsActive">Whether the account is active after.</param>
/// <param name="PermissionsBefore">The grants the account held before.</param>
/// <param name="PermissionsAfter">The grants the account holds after.</param>
/// <param name="Change">A short description of what the provisioning did to the account.</param>
public sealed record OperatorProvisioningEntry(
    int Id,
    string Name,
    bool IsProtectedAccount,
    bool WasAdministrator,
    bool IsAdministrator,
    bool WasActive,
    bool IsActive,
    IReadOnlyList<string> PermissionsBefore,
    IReadOnlyList<string> PermissionsAfter,
    string Change)
{
    /// <summary>Renders the entry for the owner.</summary>
    public string ToDisplayText()
    {
        var before = PermissionsBefore.Count == 0 ? "(none)" : string.Join(", ", PermissionsBefore);
        var after = PermissionsAfter.Count == 0 ? "(none)" : string.Join(", ", PermissionsAfter);

        var protectedMark = IsProtectedAccount ? " [protected]" : string.Empty;

        return $"  {Name} (id {Id}){protectedMark}\n" +
               $"    administrator : {Describe(WasAdministrator)} -> {Describe(IsAdministrator)}\n" +
               $"    active        : {Describe(WasActive)} -> {Describe(IsActive)}\n" +
               $"    permissions   : {before} -> {after}\n" +
               $"    change        : {Change}";
    }

    private static string Describe(bool value) => value ? "yes" : "no";
}

/// <summary>
/// The report of the provisioning of the operator accounts.
/// </summary>
/// <param name="Applied">Whether the report describes a change that was written.</param>
/// <param name="ProtectedAccountName">The name of the protected administrator account.</param>
/// <param name="Entries">One entry per operator account of the laboratory.</param>
public sealed record OperatorProvisioningReport(
    bool Applied,
    string ProtectedAccountName,
    IReadOnlyList<OperatorProvisioningEntry> Entries)
{
    /// <summary>Renders the report for the owner.</summary>
    /// <remarks>
    /// The report never carries a credential, a hash or a permission value
    /// that the owner cannot see on the screen: it carries the name of the
    /// account, the flag, the active state and the names of the grants.
    /// </remarks>
    public string ToDisplayText()
    {
        var header = Applied
            ? $"The provisioning was applied. The protected administrator account is '{ProtectedAccountName}'."
            : $"The provisioning was NOT applied. This is what it would do. The protected administrator account is '{ProtectedAccountName}'.";

        var lines = new List<string> { header, string.Empty };

        foreach (var entry in Entries)
        {
            lines.Add(entry.ToDisplayText());
            lines.Add(string.Empty);
        }

        return string.Join(Environment.NewLine, lines);
    }
}
