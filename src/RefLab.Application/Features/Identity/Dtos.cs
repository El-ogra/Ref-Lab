using RefLab.Domain.Identity;

namespace RefLab.Application.Features.Identity;

/// <summary>
/// An operator account as presented to the application layer.
/// </summary>
public sealed record OperatorDto(
    int Id,
    string Name,
    string? RoleCaption,
    bool IsAdministrator,
    bool IsActive,
    IReadOnlyList<string> Permissions,
    decimal? MaximumDiscountPercent = null)
{
    /// <summary>
    /// The permissions the operator actually holds once the session is
    /// established.
    /// </summary>
    /// <remarks>
    /// The owner approved OPT-A on 2026-12-10: an account flagged as an
    /// administrator receives every permission when its session is established.
    /// The grants the account carries explicitly are therefore not the whole
    /// of its authority, and the screen that shows the authority of an
    /// operator has to show this set rather than the explicit one.
    /// </remarks>
    public IReadOnlyList<string> EffectivePermissions =>
        IsAdministrator
            ? Enum.GetNames<Permission>()
                .OrderBy(name => name, StringComparer.Ordinal)
                .ToArray()
            : Permissions;

    /// <summary>Projects an operator onto its DTO.</summary>
    public static OperatorDto FromDomain(Operator @operator) =>
        new(
            @operator.Id,
            @operator.Name,
            @operator.RoleCaption,
            @operator.IsAdministrator,
            @operator.IsActive,
            @operator.Permissions.Select(permission => permission.ToString()).OrderBy(value => value).ToArray(),
            @operator.MaximumDiscountPercent);
}

/// <summary>
/// The outcome of a successful sign-in.
/// </summary>
public sealed record SignInResultDto(OperatorDto Operator, DateTimeOffset SignedInAt);
