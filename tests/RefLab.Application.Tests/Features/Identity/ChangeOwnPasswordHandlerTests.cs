using RefLab.Application.Common;
using RefLab.Application.Features.Identity;
using RefLab.Application.Tests.Fakes;
using RefLab.Domain.Exceptions;
using RefLab.Domain.Identity;

namespace RefLab.Application.Tests.Features.Identity;

public class ChangeOwnPasswordHandlerTests
{
    [Fact]
    public async Task The_password_of_the_signed_in_operator_is_replaced()
    {
        using var host = new ApplicationTestHost();
        var @operator = TestData.CreateOperator(passwordHash: "hash:Password2026!");
        host.Db.Seed(@operator);

        await host.Sender.Send(
            new ChangeOwnPasswordCommand("Password2026!", "NewPassword2026!"),
            CancellationToken.None);

        Assert.Equal("hash:NewPassword2026!", @operator.PasswordHash);
    }

    [Fact]
    public async Task An_incorrect_current_password_is_rejected()
    {
        using var host = new ApplicationTestHost();
        host.Db.Seed(TestData.CreateOperator(passwordHash: "hash:Password2026!"));

        await Assert.ThrowsAsync<ForbiddenException>(() =>
            host.Sender.Send(new ChangeOwnPasswordCommand("wrong", "NewPassword2026!"), CancellationToken.None));
    }

    [Fact]
    public async Task A_weak_new_password_is_rejected()
    {
        using var host = new ApplicationTestHost();
        host.Db.Seed(TestData.CreateOperator(passwordHash: "hash:Password2026!"));

        await Assert.ThrowsAsync<RequestValidationException>(() =>
            host.Sender.Send(new ChangeOwnPasswordCommand("Password2026!", "short"), CancellationToken.None));
    }

    [Fact]
    public async Task An_unauthenticated_caller_cannot_change_a_password()
    {
        using var host = new ApplicationTestHost();
        host.User.OperatorId = null;
        host.Db.Seed(TestData.CreateOperator(passwordHash: "hash:Password2026!"));

        await Assert.ThrowsAsync<ForbiddenException>(() =>
            host.Sender.Send(new ChangeOwnPasswordCommand("Password2026!", "NewPassword2026!"), CancellationToken.None));
    }

    [Fact]
    public async Task The_change_applies_to_the_signed_in_operator_and_to_no_other()
    {
        using var host = new ApplicationTestHost();
        host.User.OperatorId = 2;

        var signedIn = TestData.CreateOperator(2, "second.tech", "hash:Password2026!");
        var other = TestData.CreateOperator(1, "first.tech", "hash:Password2026!");
        host.Db.Seed(signedIn, other);

        await host.Sender.Send(
            new ChangeOwnPasswordCommand("Password2026!", "NewPassword2026!"),
            CancellationToken.None);

        Assert.Equal("hash:NewPassword2026!", signedIn.PasswordHash);
        Assert.Equal("hash:Password2026!", other.PasswordHash);
    }
}

public class ResetOperatorPasswordHandlerTests
{
    [Fact]
    public async Task An_administrator_resets_the_password_of_another_operator()
    {
        using var host = new ApplicationTestHost();
        var @operator = TestData.CreateOperator(2, "other.tech", "hash:Password2026!");
        host.Db.Seed(@operator);

        await host.Sender.Send(
            new ResetOperatorPasswordCommand(2, "ResetPassword2026!"),
            CancellationToken.None);

        Assert.Equal("hash:ResetPassword2026!", @operator.PasswordHash);
    }

    [Fact]
    public async Task An_operator_without_the_management_permission_cannot_reset_a_password()
    {
        using var host = new ApplicationTestHost(grantAllPermissions: false);
        host.Db.Seed(TestData.CreateOperator(2, "other.tech", "hash:Password2026!"));

        await Assert.ThrowsAsync<ForbiddenException>(() =>
            host.Sender.Send(new ResetOperatorPasswordCommand(2, "ResetPassword2026!"), CancellationToken.None));
    }

    [Fact]
    public async Task An_administrator_cannot_reset_the_password_of_the_signed_in_operator()
    {
        using var host = new ApplicationTestHost();
        host.User.OperatorId = 2;

        var signedIn = TestData.CreateOperator(2, "administrator", "hash:Password2026!");
        host.Db.Seed(signedIn);

        // The signed-in operator changes their own password through the
        // self-service operation, which asks for the current one. The
        // administrative reset must not be a way round that check.
        await Assert.ThrowsAsync<ForbiddenException>(() =>
            host.Sender.Send(
                new ResetOperatorPasswordCommand(2, "ResetPassword2026!"),
                CancellationToken.None));

        Assert.Equal("hash:Password2026!", signedIn.PasswordHash);
    }

    [Fact]
    public async Task A_weak_new_password_is_rejected()
    {
        using var host = new ApplicationTestHost();
        host.Db.Seed(TestData.CreateOperator(2, "other.tech", "hash:Password2026!"));

        await Assert.ThrowsAsync<RequestValidationException>(() =>
            host.Sender.Send(new ResetOperatorPasswordCommand(2, "short"), CancellationToken.None));
    }

    [Fact]
    public async Task An_unknown_operator_is_rejected()
    {
        using var host = new ApplicationTestHost();

        await Assert.ThrowsAsync<NotFoundException>(() =>
            host.Sender.Send(new ResetOperatorPasswordCommand(99, "ResetPassword2026!"), CancellationToken.None));
    }
}
