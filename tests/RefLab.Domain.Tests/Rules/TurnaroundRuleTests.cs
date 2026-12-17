using RefLab.Domain.Exceptions;
using RefLab.Domain.Rules;

namespace RefLab.Domain.Tests.Rules;

/// <summary>
/// The expected moment of a result.
/// </summary>
public sealed class TurnaroundRuleTests
{
    [Fact]
    public void The_expected_moment_is_the_request_plus_the_turnaround()
    {
        var requested = new DateTimeOffset(2026, 3, 1, 9, 0, 0, TimeSpan.Zero);

        var expected = TurnaroundRule.ExpectedCompletion(requested, 120);

        Assert.Equal(new DateTimeOffset(2026, 3, 1, 11, 0, 0, TimeSpan.Zero), expected);
    }

    [Fact]
    public void A_test_without_a_turnaround_has_no_expected_moment()
    {
        var requested = new DateTimeOffset(2026, 3, 1, 9, 0, 0, TimeSpan.Zero);

        Assert.Null(TurnaroundRule.ExpectedCompletion(requested, null));
    }

    [Fact]
    public void A_turnaround_of_no_minutes_is_refused()
    {
        Assert.Throws<InvalidPatientOrderException>(() =>
            TurnaroundRule.ExpectedCompletion(DateTimeOffset.UtcNow, 0));
    }
}
