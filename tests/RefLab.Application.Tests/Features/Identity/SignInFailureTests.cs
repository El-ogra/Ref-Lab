using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using RefLab.Application.Common;
using RefLab.Application.Features.Identity;
using RefLab.Application.Security;
using RefLab.Application.Tests.Fakes;

namespace RefLab.Application.Tests.Features.Identity;

/// <summary>
/// The refusals of the sign-in path.
/// </summary>
/// <remarks>
/// <para>
/// A refused sign-in must not tell the caller why it was refused. The tests
/// below therefore pin down that an unknown operator, a wrong password and an
/// inactive account all raise the same exception with the same message, that
/// each of them performs exactly one password-hash derivation, and that the
/// reason is recorded in the log instead of being shown.
/// </para>
/// <para>
/// The throttle is exercised here as well: a laboratory that slows a guesser
/// down must not lock its own operators out, so the tests show that the
/// right password is refused once the threshold is reached and that the
/// operator is released when the interval ends.
/// </para>
/// </remarks>
public class SignInFailureTests
{
    private const string CorrectPassword = "Password2026!";

    [Fact]
    public async Task An_unknown_operator_is_refused_with_the_sign_in_failure_message()
    {
        using var host = new ApplicationTestHost();

        var exception = await Assert.ThrowsAsync<ForbiddenException>(() =>
            host.Sender.Send(new SignInCommand("nobody", CorrectPassword), CancellationToken.None));

        Assert.Equal(SignInCommand.FailureMessage, exception.Message);
    }

    [Fact]
    public async Task A_wrong_password_is_refused_with_the_sign_in_failure_message()
    {
        using var host = new ApplicationTestHost();
        host.Db.Seed(TestData.CreateOperator());

        var exception = await Assert.ThrowsAsync<ForbiddenException>(() =>
            host.Sender.Send(new SignInCommand("lab.tech", "wrong-password"), CancellationToken.None));

        Assert.Equal(SignInCommand.FailureMessage, exception.Message);
    }

    [Fact]
    public async Task An_inactive_operator_is_refused_with_the_sign_in_failure_message()
    {
        using var host = new ApplicationTestHost();
        var @operator = TestData.CreateOperator();
        @operator.SetActive(false);
        host.Db.Seed(@operator);

        var exception = await Assert.ThrowsAsync<ForbiddenException>(() =>
            host.Sender.Send(new SignInCommand("lab.tech", CorrectPassword), CancellationToken.None));

        Assert.Equal(SignInCommand.FailureMessage, exception.Message);
    }

    [Fact]
    public async Task Every_cause_of_a_refusal_carries_the_same_type_and_the_same_message()
    {
        using var host = new ApplicationTestHost();

        var @operator = TestData.CreateOperator();
        @operator.SetActive(false);
        host.Db.Seed(@operator);

        var unknown = await Capture(() =>
            host.Sender.Send(new SignInCommand("nobody", CorrectPassword), CancellationToken.None));

        var wrongPassword = await Capture(() =>
            host.Sender.Send(new SignInCommand("lab.tech", "wrong-password"), CancellationToken.None));

        var inactive = await Capture(() =>
            host.Sender.Send(new SignInCommand("lab.tech", CorrectPassword), CancellationToken.None));

        Assert.Equal(typeof(ForbiddenException), unknown.GetType());
        Assert.Equal(unknown.GetType(), wrongPassword.GetType());
        Assert.Equal(unknown.GetType(), inactive.GetType());

        Assert.Equal(unknown.Message, wrongPassword.Message);
        Assert.Equal(unknown.Message, inactive.Message);
    }

    [Fact]
    public async Task An_unknown_operator_is_verified_against_a_dummy_hash()
    {
        using var host = new ApplicationTestHost();

        await Assert.ThrowsAsync<ForbiddenException>(() =>
            host.Sender.Send(new SignInCommand("nobody", CorrectPassword), CancellationToken.None));

        // The hash is derived exactly once, against a dummy value, so that the
        // refusal of an unknown operator takes the time a real verification
        // takes.
        Assert.Equal(1, host.PasswordHasher.DummyVerificationCount);
        Assert.Equal(0, host.PasswordHasher.VerificationCount);
    }

    [Fact]
    public async Task A_wrong_password_is_verified_against_the_stored_hash()
    {
        using var host = new ApplicationTestHost();
        host.Db.Seed(TestData.CreateOperator());

        await Assert.ThrowsAsync<ForbiddenException>(() =>
            host.Sender.Send(new SignInCommand("lab.tech", "wrong-password"), CancellationToken.None));

        // The hash is derived exactly once, against the stored value, so that
        // the two refusals cost the same.
        Assert.Equal(1, host.PasswordHasher.VerificationCount);
        Assert.Equal(0, host.PasswordHasher.DummyVerificationCount);
    }

    [Fact]
    public async Task A_refused_sign_in_is_recorded_without_the_password()
    {
        using var host = new ApplicationTestHost();
        var logs = CaptureLogs(host);

        await Assert.ThrowsAsync<ForbiddenException>(() =>
            host.Sender.Send(new SignInCommand("lab.tech", "Secret-Password-2026!"), CancellationToken.None));

        var refusals = logs.Entries
            .Where(candidate => candidate.Message.Contains("refused", StringComparison.Ordinal))
            .ToArray();

        var entry = Assert.Single(refusals);

        Assert.Contains("lab.tech", entry.Message, StringComparison.Ordinal);

        // The attempted password is never recorded.
        Assert.DoesNotContain("Secret-Password-2026!", entry.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_correct_password_is_refused_once_the_threshold_is_reached()
    {
        using var host = new ApplicationTestHost();
        host.Db.Seed(TestData.CreateOperator());

        for (var attempt = 0; attempt < InMemorySignInThrottle.DefaultMaxFailedAttempts; attempt++)
        {
            await Assert.ThrowsAsync<ForbiddenException>(() =>
                host.Sender.Send(new SignInCommand("lab.tech", "wrong-password"), CancellationToken.None));
        }

        // The right password is refused as well, and with the same message, so
        // that the throttle cannot be told apart from any other refusal.
        var exception = await Assert.ThrowsAsync<ForbiddenException>(() =>
            host.Sender.Send(new SignInCommand("lab.tech", CorrectPassword), CancellationToken.None));

        Assert.Equal(SignInCommand.FailureMessage, exception.Message);
    }

    [Fact]
    public async Task The_operator_is_released_when_the_interval_ends()
    {
        using var host = new ApplicationTestHost();
        host.Db.Seed(TestData.CreateOperator());

        for (var attempt = 0; attempt < InMemorySignInThrottle.DefaultMaxFailedAttempts; attempt++)
        {
            await Assert.ThrowsAsync<ForbiddenException>(() =>
                host.Sender.Send(new SignInCommand("lab.tech", "wrong-password"), CancellationToken.None));
        }

        await Assert.ThrowsAsync<ForbiddenException>(() =>
            host.Sender.Send(new SignInCommand("lab.tech", CorrectPassword), CancellationToken.None));

        // The lockout is short and it is not extended while it runs, so the
        // operator is let back in when it ends.
        host.Clock.UtcNow = host.Clock.UtcNow
            .Add(InMemorySignInThrottle.DefaultLockoutInterval)
            .AddSeconds(1);

        var result = await host.Sender.Send(
            new SignInCommand("lab.tech", CorrectPassword),
            CancellationToken.None);

        Assert.Equal("lab.tech", result.Operator.Name);
    }

    [Fact]
    public async Task A_successful_sign_in_clears_the_failed_attempts()
    {
        using var host = new ApplicationTestHost();
        host.Db.Seed(TestData.CreateOperator());

        for (var attempt = 0; attempt < InMemorySignInThrottle.DefaultMaxFailedAttempts - 1; attempt++)
        {
            await Assert.ThrowsAsync<ForbiddenException>(() =>
                host.Sender.Send(new SignInCommand("lab.tech", "wrong-password"), CancellationToken.None));
        }

        var signedIn = await host.Sender.Send(
            new SignInCommand("lab.tech", CorrectPassword),
            CancellationToken.None);

        Assert.Equal("lab.tech", signedIn.Operator.Name);

        // The count is cleared, so the operator is not one failure away from
        // the lockout again.
        for (var attempt = 0; attempt < InMemorySignInThrottle.DefaultMaxFailedAttempts - 1; attempt++)
        {
            await Assert.ThrowsAsync<ForbiddenException>(() =>
                host.Sender.Send(new SignInCommand("lab.tech", "wrong-password"), CancellationToken.None));
        }

        var signedInAgain = await host.Sender.Send(
            new SignInCommand("lab.tech", CorrectPassword),
            CancellationToken.None);

        Assert.Equal("lab.tech", signedInAgain.Operator.Name);
    }

    private static async Task<Exception> Capture(Func<Task> operation)
    {
        return await Assert.ThrowsAsync<ForbiddenException>(operation);
    }

    private static CapturingLoggerProvider CaptureLogs(ApplicationTestHost host)
    {
        var provider = new CapturingLoggerProvider();

        var factory = host.Services.GetRequiredService<ILoggerFactory>();

        var concrete = Assert.IsType<LoggerFactory>(factory);

        concrete.AddProvider(provider);

        return provider;
    }
}
