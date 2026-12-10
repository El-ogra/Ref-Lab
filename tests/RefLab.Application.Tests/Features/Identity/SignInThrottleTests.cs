using RefLab.Application.Security;
using RefLab.Application.Tests.Fakes;

namespace RefLab.Application.Tests.Features.Identity;

/// <summary>
/// The sign-in throttle.
/// </summary>
/// <remarks>
/// The throttle has two duties that pull against each other: it must slow a
/// guesser down, and it must not lock a legitimate operator out of the
/// laboratory. The tests below pin down the balance: a short lockout, an
/// interval that is not extended while it runs, and a count that is kept
/// per operator and per source.
/// </remarks>
public class SignInThrottleTests
{
    private const int Threshold = 3;
    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(15);

    [Fact]
    public void The_operator_is_refused_once_the_threshold_is_reached()
    {
        var clock = new FakeClock();
        var throttle = CreateThrottle(clock);

        Assert.False(throttle.RecordFailure("lab.tech"));
        Assert.False(throttle.RecordFailure("lab.tech"));

        Assert.True(throttle.RecordFailure("lab.tech"));
        Assert.True(throttle.IsBlocked("lab.tech"));
    }

    [Fact]
    public void The_operator_is_released_when_the_interval_ends()
    {
        var clock = new FakeClock();
        var throttle = CreateThrottle(clock);

        for (var attempt = 0; attempt < Threshold; attempt++)
        {
            throttle.RecordFailure("lab.tech");
        }

        Assert.True(throttle.IsBlocked("lab.tech"));

        clock.UtcNow = clock.UtcNow.Add(Interval).AddSeconds(1);

        Assert.False(throttle.IsBlocked("lab.tech"));
    }

    [Fact]
    public void The_lockout_is_not_extended_by_further_attempts()
    {
        var clock = new FakeClock();
        var throttle = CreateThrottle(clock);

        for (var attempt = 0; attempt < Threshold; attempt++)
        {
            throttle.RecordFailure("lab.tech");
        }

        var lockedUntil = clock.UtcNow.Add(Interval);

        // The operator keeps trying. The lockout must not be pushed back, or
        // a legitimate operator who keeps trying would never be let in.
        clock.UtcNow = clock.UtcNow.AddSeconds(5);

        throttle.RecordFailure("lab.tech");

        clock.UtcNow = lockedUntil.AddSeconds(1);

        Assert.False(throttle.IsBlocked("lab.tech"));
    }

    [Fact]
    public void A_success_clears_the_failed_attempts()
    {
        var clock = new FakeClock();
        var throttle = CreateThrottle(clock);

        throttle.RecordFailure("lab.tech");
        throttle.RecordFailure("lab.tech");

        throttle.RecordSuccess("lab.tech");

        // The count starts again from nothing.
        Assert.False(throttle.RecordFailure("lab.tech"));
        Assert.False(throttle.IsBlocked("lab.tech"));
    }

    [Fact]
    public void The_count_is_kept_per_operator()
    {
        var clock = new FakeClock();
        var throttle = CreateThrottle(clock);

        for (var attempt = 0; attempt < Threshold; attempt++)
        {
            throttle.RecordFailure("lab.tech");
        }

        Assert.True(throttle.IsBlocked("lab.tech"));

        // Another operator is not slowed down by the failures of this one.
        Assert.False(throttle.IsBlocked("other.tech"));
    }

    [Fact]
    public void The_count_is_kept_per_source()
    {
        var clock = new FakeClock();
        var first = CreateThrottle(clock, "bench-1");
        var second = CreateThrottle(clock, "bench-2");

        for (var attempt = 0; attempt < Threshold; attempt++)
        {
            first.RecordFailure("lab.tech");
        }

        Assert.True(first.IsBlocked("lab.tech"));

        // The failures recorded on one workstation do not slow down another
        // one.
        Assert.False(second.IsBlocked("lab.tech"));
    }

    [Fact]
    public void The_operator_name_is_matched_without_regard_to_its_case()
    {
        var clock = new FakeClock();
        var throttle = CreateThrottle(clock);

        for (var attempt = 0; attempt < Threshold; attempt++)
        {
            throttle.RecordFailure("Lab.Tech");
        }

        Assert.True(throttle.IsBlocked("lab.tech"));
    }

    private static InMemorySignInThrottle CreateThrottle(FakeClock clock, string source = "bench-1") =>
        new(clock, Threshold, Interval, source);
}
