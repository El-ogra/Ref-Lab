using RefLab.Application.Common;
using RefLab.Application.Features.Identity;
using RefLab.Application.Tests.Fakes;
using RefLab.Domain.Identity;

namespace RefLab.Application.Tests.Features.Identity;

/// <summary>
/// The protected administrator account of the laboratory, and the invariant
/// that the laboratory is never left without administrative access.
/// </summary>
/// <remarks>
/// The refusals are raised by the domain as authorisation failures and reach
/// the caller as a conflict, so that the screen shows the message that names
/// the account and the reason.
/// </remarks>
public class OperatorProtectionTests
{
    private const string Credential = "Password2026!";

    private static Operator Protected(int id = 1)
    {
        var @operator = Operator.Create(id, "developer", $"hash:{Credential}");

        @operator.SetAdministrator(true);

        return @operator;
    }

    private static Operator Administrator(int id, string name)
    {
        var @operator = Operator.Create(id, name, $"hash:{Credential}");

        @operator.Grant(Permission.ManageOperators);

        return @operator;
    }

    private static ApplicationTestHost HostWith(params Operator[] operators)
    {
        var host = new ApplicationTestHost();

        foreach (var @operator in operators)
        {
            host.Db.Seed(@operator);
        }

        return host;
    }

    [Fact]
    public async Task The_protected_account_refuses_to_be_renamed()
    {
        using var host = HostWith(Protected());

        var exception = await Assert.ThrowsAsync<ConflictException>(() =>
            host.Sender.Send(
                new UpdateOperatorCommand(1, "renamed", null, true, IsAdministrator: true),
                CancellationToken.None));

        Assert.Contains("developer", exception.Message, StringComparison.Ordinal);
        Assert.Contains("protected", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_protected_account_refuses_to_be_deactivated()
    {
        using var host = HostWith(Protected());

        await Assert.ThrowsAsync<ConflictException>(() =>
            host.Sender.Send(
                new UpdateOperatorCommand(1, "developer", null, false, IsAdministrator: true),
                CancellationToken.None));
    }

    [Fact]
    public async Task The_protected_account_refuses_to_be_demoted()
    {
        using var host = HostWith(Protected());

        await Assert.ThrowsAsync<ConflictException>(() =>
            host.Sender.Send(
                new UpdateOperatorCommand(1, "developer", null, true, IsAdministrator: false),
                CancellationToken.None));
    }

    [Fact]
    public async Task The_protected_account_refuses_to_have_its_permissions_replaced()
    {
        using var host = HostWith(Protected());

        var exception = await Assert.ThrowsAsync<ConflictException>(() =>
            host.Sender.Send(
                new AssignOperatorPermissionsCommand(1, new[] { nameof(Permission.EnterResults) }),
                CancellationToken.None));

        Assert.Contains("developer", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_protected_account_refuses_to_have_its_password_reset()
    {
        using var host = HostWith(Protected());

        // The administrator resets the credential of another account.
        host.User.OperatorId = 99;

        var exception = await Assert.ThrowsAsync<ConflictException>(() =>
            host.Sender.Send(
                new ResetOperatorPasswordCommand(1, "AnotherPassword2026!"),
                CancellationToken.None));

        Assert.Contains("developer", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task An_ordinary_account_accepts_a_rename()
    {
        using var host = HostWith(TestData.CreateOperator(1, "bench.tech"));

        var result = await host.Sender.Send(
            new UpdateOperatorCommand(1, "senior.tech", "Senior", true, IsAdministrator: false),
            CancellationToken.None);

        Assert.Equal("senior.tech", result.Name);
    }

    [Fact]
    public async Task The_last_administrator_cannot_be_deactivated()
    {
        using var host = HostWith(Administrator(1, "chief"));

        host.User.OperatorId = 99;

        var exception = await Assert.ThrowsAsync<ConflictException>(() =>
            host.Sender.Send(
                new UpdateOperatorCommand(1, "chief", null, false, IsAdministrator: true),
                CancellationToken.None));

        Assert.Contains("chief", exception.Message, StringComparison.Ordinal);
        Assert.Contains("administrative access", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task An_administrator_can_be_deactivated_while_another_one_remains()
    {
        using var host = HostWith(Administrator(1, "chief"), Protected(2));

        host.User.OperatorId = 99;

        var result = await host.Sender.Send(
            new UpdateOperatorCommand(1, "chief", null, false, IsAdministrator: true),
            CancellationToken.None);

        Assert.False(result.IsActive);
    }

    [Fact]
    public async Task An_operator_cannot_deactivate_their_own_account()
    {
        using var host = HostWith(TestData.CreateOperator(1, "bench.tech"), Protected(2));

        var exception = await Assert.ThrowsAsync<ConflictException>(() =>
            host.Sender.Send(
                new UpdateOperatorCommand(1, "bench.tech", null, false, IsAdministrator: false),
                CancellationToken.None));

        Assert.Contains("own account", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_last_administrator_cannot_lose_the_management_permission()
    {
        using var host = HostWith(Administrator(1, "chief"));

        var exception = await Assert.ThrowsAsync<ConflictException>(() =>
            host.Sender.Send(
                new AssignOperatorPermissionsCommand(1, new[] { nameof(Permission.EnterResults) }),
                CancellationToken.None));

        Assert.Contains("chief", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task An_account_named_after_the_protected_one_cannot_be_created()
    {
        using var host = new ApplicationTestHost();

        var exception = await Assert.ThrowsAsync<ConflictException>(() =>
            host.Sender.Send(
                new CreateOperatorCommand("developer", Credential, null, false, Array.Empty<string>()),
                CancellationToken.None));

        Assert.Contains("developer", exception.Message, StringComparison.Ordinal);
        Assert.Contains("reserved", exception.Message, StringComparison.Ordinal);
    }
}
