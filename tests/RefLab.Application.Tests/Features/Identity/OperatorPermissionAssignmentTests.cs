using RefLab.Application.Common;
using RefLab.Application.Features.Identity;
using RefLab.Application.Tests.Fakes;
using RefLab.Domain.Identity;

namespace RefLab.Application.Tests.Features.Identity;

/// <summary>
/// The assignment of permissions is destructive by nature: the submitted set
/// is the operator's complete desired set, so anything missing from it is
/// revoked. These tests pin that behaviour and the guard that stops an
/// accidental empty submission from clearing an account.
/// </summary>
public class OperatorPermissionAssignmentTests
{
    [Fact]
    public async Task An_unchanged_selection_preserves_the_permissions()
    {
        using var host = new ApplicationTestHost();
        var @operator = TestData.CreateOperator();
        @operator.Grant(Permission.EnterResults);
        @operator.Grant(Permission.PrintReports);
        host.Db.Seed(@operator);

        var result = await host.Sender.Send(
            new AssignOperatorPermissionsCommand(
                1,
                new[] { nameof(Permission.EnterResults), nameof(Permission.PrintReports) }),
            CancellationToken.None);

        Assert.Equal(
            new[] { nameof(Permission.EnterResults), nameof(Permission.PrintReports) },
            result.Permissions);
        Assert.Contains(Permission.EnterResults, @operator.Permissions);
        Assert.Contains(Permission.PrintReports, @operator.Permissions);
    }

    [Fact]
    public async Task A_permission_is_added()
    {
        using var host = new ApplicationTestHost();
        var @operator = TestData.CreateOperator();
        @operator.Grant(Permission.EnterResults);
        host.Db.Seed(@operator);

        var result = await host.Sender.Send(
            new AssignOperatorPermissionsCommand(
                1,
                new[] { nameof(Permission.EnterResults), nameof(Permission.ReviewResults) }),
            CancellationToken.None);

        Assert.Contains(nameof(Permission.ReviewResults), result.Permissions);
        Assert.Contains(Permission.ReviewResults, @operator.Permissions);
    }

    [Fact]
    public async Task Removing_one_permission_keeps_the_others()
    {
        using var host = new ApplicationTestHost();
        var @operator = TestData.CreateOperator();
        @operator.Grant(Permission.EnterResults);
        @operator.Grant(Permission.PrintReports);
        host.Db.Seed(@operator);

        var result = await host.Sender.Send(
            new AssignOperatorPermissionsCommand(1, new[] { nameof(Permission.EnterResults) }),
            CancellationToken.None);

        Assert.Equal(new[] { nameof(Permission.EnterResults) }, result.Permissions);
        Assert.DoesNotContain(Permission.PrintReports, @operator.Permissions);
        Assert.Contains(Permission.EnterResults, @operator.Permissions);
    }

    [Fact]
    public async Task Removing_every_permission_is_refused_without_an_explicit_confirmation()
    {
        using var host = new ApplicationTestHost();
        var @operator = TestData.CreateOperator();
        @operator.Grant(Permission.EnterResults);
        host.Db.Seed(@operator);

        await Assert.ThrowsAsync<RequestValidationException>(() =>
            host.Sender.Send(
                new AssignOperatorPermissionsCommand(1, Array.Empty<string>()),
                CancellationToken.None));

        Assert.Contains(Permission.EnterResults, @operator.Permissions);
    }

    [Fact]
    public async Task Removing_every_permission_is_applied_when_it_is_confirmed()
    {
        using var host = new ApplicationTestHost();
        var @operator = TestData.CreateOperator();
        @operator.Grant(Permission.EnterResults);
        host.Db.Seed(@operator);

        var result = await host.Sender.Send(
            new AssignOperatorPermissionsCommand(1, Array.Empty<string>(), ConfirmClearAll: true),
            CancellationToken.None);

        Assert.Empty(result.Permissions);
        Assert.DoesNotContain(Permission.EnterResults, @operator.Permissions);
    }

    [Fact]
    public async Task A_permission_that_the_laboratory_does_not_know_is_refused()
    {
        using var host = new ApplicationTestHost();
        var @operator = TestData.CreateOperator();
        @operator.Grant(Permission.EnterResults);
        host.Db.Seed(@operator);

        await Assert.ThrowsAsync<RequestValidationException>(() =>
            host.Sender.Send(
                new AssignOperatorPermissionsCommand(
                    1,
                    new[] { nameof(Permission.EnterResults), "NotAPermission" }),
                CancellationToken.None));

        Assert.Contains(Permission.EnterResults, @operator.Permissions);
    }

    [Fact]
    public async Task The_assigned_permissions_are_the_permissions_the_operator_holds_afterwards()
    {
        using var host = new ApplicationTestHost();
        var @operator = TestData.CreateOperator();
        host.Db.Seed(@operator);

        var result = await host.Sender.Send(
            new AssignOperatorPermissionsCommand(
                1,
                new[] { nameof(Permission.EnterResults), nameof(Permission.ReviewResults) }),
            CancellationToken.None);

        Assert.Equal(
            new[] { nameof(Permission.EnterResults), nameof(Permission.ReviewResults) },
            result.Permissions);

        // The operator register reports the same set, so that the screen
        // reloads what the laboratory actually holds.
        var operators = await host.Sender.Send(new GetOperatorsQuery(), CancellationToken.None);

        Assert.Equal(result.Permissions, Assert.Single(operators).Permissions);
    }

    [Fact]
    public async Task An_operator_without_the_management_permission_cannot_assign_permissions()
    {
        using var host = new ApplicationTestHost(grantAllPermissions: false);
        host.Db.Seed(TestData.CreateOperator());

        await Assert.ThrowsAsync<ForbiddenException>(() =>
            host.Sender.Send(
                new AssignOperatorPermissionsCommand(1, new[] { nameof(Permission.EnterResults) }),
                CancellationToken.None));
    }

    [Fact]
    public async Task The_operator_register_cannot_be_read_without_the_management_permission()
    {
        using var host = new ApplicationTestHost(grantAllPermissions: false);
        host.Db.Seed(TestData.CreateOperator());

        await Assert.ThrowsAsync<ForbiddenException>(() =>
            host.Sender.Send(new GetOperatorsQuery(), CancellationToken.None));
    }
}
