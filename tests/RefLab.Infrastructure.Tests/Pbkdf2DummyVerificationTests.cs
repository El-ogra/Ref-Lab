using System.Diagnostics;
using RefLab.Infrastructure.Security;

namespace RefLab.Infrastructure.Tests;

/// <summary>
/// The dummy verification of the password hasher.
/// </summary>
/// <remarks>
/// The sign-in path verifies a hash even when the operator does not exist, so
/// that the refusal of an unknown operator takes the same time as the refusal
/// of a wrong password. These tests pin down that the dummy verification
/// never matches and that it costs what a real verification costs.
/// </remarks>
public class Pbkdf2DummyVerificationTests
{
    [Fact]
    public void The_dummy_verification_never_matches()
    {
        var hasher = new Pbkdf2PasswordHasher();

        Assert.False(hasher.VerifyDummy("Password2026!"));
        Assert.False(hasher.VerifyDummy(string.Empty));
    }

    [Fact]
    public void The_dummy_verification_costs_what_a_real_verification_costs()
    {
        var hasher = new Pbkdf2PasswordHasher();

        var hash = hasher.Hash("Password2026!");

        // The first call pays for the start-up of the process, so the cost is
        // measured over a few calls.
        hasher.VerifyDummy("Password2026!");
        hasher.Verify("Password2026!", hash);

        const int rounds = 3;

        var real = Measure(() => hasher.Verify("Password2026!", hash), rounds);
        var dummy = Measure(() => hasher.VerifyDummy("Password2026!"), rounds);

        // The band is wide on purpose: the test must prove that the dummy
        // verification does the same work, not that it is timed to the
        // microsecond.
        Assert.True(dummy > real / 4, $"The dummy verification was {dummy} ms against {real} ms.");
        Assert.True(dummy < real * 4, $"The dummy verification was {dummy} ms against {real} ms.");
    }

    private static double Measure(Action action, int rounds)
    {
        var stopwatch = Stopwatch.StartNew();

        for (var round = 0; round < rounds; round++)
        {
            action();
        }

        stopwatch.Stop();

        return stopwatch.Elapsed.TotalMilliseconds / rounds;
    }
}
