using RefLab.Domain.Exceptions;
using RefLab.Domain.Identity;
using RefLab.Domain.Rules;

namespace RefLab.Domain.Tests.Rules;

/// <summary>
/// The invariant that the laboratory is never left without administrative access.
/// </summary>
/// <remarks>
/// The guard is defined against the effective authority of an account — the
/// administrator flag or the explicit permission that administers the
/// operators — and not against the flag alone.
/// </remarks>
public class AdministratorGuardTests
{
    private static Operator CreateOperator(
        int id,
        string name,
        bool administrator = false,
        bool active = true,
        params Permission[] permissions)
    {
        var @operator = Operator.Create(id, name, "hash-placeholder");

        @operator.SetAdministrator(administrator);
        @operator.SetActive(active);

        foreach (var permission in permissions)
        {
            @operator.Grant(permission);
        }

        return @operator;
    }

    [Fact]
    public void The_last_active_administrator_cannot_be_deactivated()
    {
        var administrator = CreateOperator(1, "developer", administrator: true);
        var operators = new[] { administrator };

        var exception = Assert.Throws<AuthorizationException>(() =>
            AdministratorGuard.EnsureMayDeactivate(operators, administrator, actingOperatorId: null));

        Assert.Contains("developer", exception.Message, StringComparison.Ordinal);
        Assert.Contains("administrative access", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void The_last_active_holder_of_the_management_permission_cannot_be_deactivated()
    {
        var administrator = CreateOperator(1, "chief", permissions: Permission.ManageOperators);
        var operators = new[] { administrator };

        Assert.Throws<AuthorizationException>(() =>
            AdministratorGuard.EnsureMayDeactivate(operators, administrator, actingOperatorId: null));
    }

    [Fact]
    public void An_administrator_can_be_deactivated_while_another_one_remains()
    {
        var first = CreateOperator(1, "first", administrator: true);
        var second = CreateOperator(2, "second", administrator: true);

        AdministratorGuard.EnsureMayDeactivate(new[] { first, second }, first, actingOperatorId: null);
    }

    [Fact]
    public void An_operator_who_is_not_an_administrator_can_be_deactivated()
    {
        var technician = CreateOperator(1, "bench.tech", permissions: Permission.EnterResults);
        var administrator = CreateOperator(2, "developer", administrator: true);

        AdministratorGuard.EnsureMayDeactivate(new[] { technician, administrator }, technician, actingOperatorId: null);
    }

    [Fact]
    public void An_operator_cannot_deactivate_their_own_account()
    {
        var @operator = CreateOperator(1, "bench.tech");
        var administrator = CreateOperator(2, "developer", administrator: true);

        var exception = Assert.Throws<AuthorizationException>(() =>
            AdministratorGuard.EnsureMayDeactivate(
                new[] { @operator, administrator },
                @operator,
                actingOperatorId: @operator.Id));

        Assert.Contains("own account", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void An_operator_who_administers_the_laboratory_cannot_deactivate_their_own_account()
    {
        var administrator = CreateOperator(1, "chief", permissions: Permission.ManageOperators);

        Assert.Throws<AuthorizationException>(() =>
            AdministratorGuard.EnsureMayDeactivate(
                new[] { administrator },
                administrator,
                actingOperatorId: administrator.Id));
    }

    [Fact]
    public void The_last_administrator_cannot_lose_the_management_permission()
    {
        var administrator = CreateOperator(1, "chief", permissions: Permission.ManageOperators);
        var operators = new[] { administrator };

        var exception = Assert.Throws<AuthorizationException>(() =>
            AdministratorGuard.EnsureAuthorityRemains(operators, administrator, retainsAuthority: false));

        Assert.Contains("chief", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void The_management_permission_can_be_removed_while_another_administrator_remains()
    {
        var first = CreateOperator(1, "chief", permissions: Permission.ManageOperators);
        var second = CreateOperator(2, "developer", administrator: true);

        AdministratorGuard.EnsureAuthorityRemains(
            new[] { first, second },
            first,
            retainsAuthority: false);
    }

    [Fact]
    public void The_administrator_flag_can_be_removed_while_the_account_keeps_the_management_permission()
    {
        var administrator = CreateOperator(
            1,
            "chief",
            administrator: true,
            permissions: Permission.ManageOperators);

        var other = CreateOperator(2, "developer", administrator: true);

        AdministratorGuard.EnsureAuthorityRemains(
            new[] { administrator, other },
            administrator,
            retainsAuthority: true);
    }

    [Fact]
    public void The_permissions_of_an_account_that_administres_nothing_may_be_replaced()
    {
        var technician = CreateOperator(1, "bench.tech", permissions: Permission.EnterResults);

        // The account holds no administrative authority, so nothing
        // administrative can be lost by changing its grants.
        AdministratorGuard.EnsureAuthorityRemains(
            new[] { technician },
            technician,
            retainsAuthority: false);
    }
}
