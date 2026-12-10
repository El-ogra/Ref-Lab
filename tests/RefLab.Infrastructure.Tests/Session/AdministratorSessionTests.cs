using RefLab.Domain.Identity;
using RefLab.Infrastructure.Session;

namespace RefLab.Infrastructure.Tests.Session;

/// <summary>
/// The administrator bypass, materialised in the session.
/// </summary>
/// <remarks>
/// The owner approved OPT-A on 2026-12-10: an account flagged as an
/// administrator receives every permission when the session is established,
/// and the authority comes from the flag rather than from explicit grants.
/// </remarks>
public class AdministratorSessionTests
{
    [Fact]
    public void An_administrator_receives_every_permission_at_sign_in()
    {
        var session = new SessionCurrentUser();

        var @operator = Operator.Create(1, "developer", "hash");
        @operator.SetAdministrator(true);

        session.SignIn(@operator);

        foreach (var permission in Enum.GetValues<Permission>())
        {
            Assert.True(session.HasPermission(permission), $"The administrator did not receive {permission}.");
        }
    }

    [Fact]
    public void The_authority_of_an_administrator_comes_from_the_flag_and_not_from_a_grant()
    {
        var session = new SessionCurrentUser();

        var @operator = Operator.Create(1, "developer", "hash");
        @operator.SetAdministrator(true);

        session.SignIn(@operator);

        Assert.Empty(@operator.Permissions);
        Assert.True(session.HasPermission(Permission.ManageOperators));
    }

    [Fact]
    public void A_normal_user_receives_exactly_the_permissions_granted_to_it()
    {
        var session = new SessionCurrentUser();

        var @operator = Operator.Create(2, "bench.tech", "hash");
        @operator.Grant(Permission.EnterResults);

        session.SignIn(@operator);

        Assert.True(session.HasPermission(Permission.EnterResults));
        Assert.False(session.HasPermission(Permission.PrintReports));
        Assert.False(session.HasPermission(Permission.ManageOperators));
    }

    [Fact]
    public void Signing_out_clears_the_authority_of_an_administrator()
    {
        var session = new SessionCurrentUser();

        var @operator = Operator.Create(1, "developer", "hash");
        @operator.SetAdministrator(true);

        session.SignIn(@operator);
        session.SignOut();

        Assert.False(session.IsAuthenticated);
        Assert.False(session.HasPermission(Permission.ManageOperators));
    }
}
