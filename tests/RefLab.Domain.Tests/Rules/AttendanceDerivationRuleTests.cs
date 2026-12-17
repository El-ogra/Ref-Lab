using RefLab.Domain.Auditing;
using RefLab.Domain.Enums;
using RefLab.Domain.Rules;

namespace RefLab.Domain.Tests.Rules;

/// <summary>
/// The configurable attendance derivation of P7-03.
/// </summary>
public class AttendanceDerivationRuleTests
{
    private static readonly DateTimeOffset Day = new(2026, 3, 2, 0, 0, 0, TimeSpan.Zero);

    [Fact]
    public void A_complete_day_yields_worked_time_overtime_and_lateness()
    {
        var entries = new[]
        {
            Entry(AttendanceEventType.StartedWork, Day.AddHours(8).AddMinutes(15)),
            Entry(AttendanceEventType.StartedBreak, Day.AddHours(12)),
            Entry(AttendanceEventType.EndedBreak, Day.AddHours(13)),
            Entry(AttendanceEventType.EndedWork, Day.AddHours(17).AddMinutes(30)),
        };

        var summary = Assert.Single(AttendanceDerivationRule.Derive(entries, AttendancePolicy.Default));

        Assert.Equal(495m, summary.WorkedMinutes);
        Assert.Equal(15m, summary.OvertimeMinutes);
        Assert.Equal(5m, summary.LatenessMinutes);
        Assert.Equal(new DateOnly(2026, 3, 2), summary.Day);
    }

    [Fact]
    public void A_day_without_a_start_or_an_end_yields_nothing()
    {
        var entries = new[]
        {
            Entry(AttendanceEventType.StartedWork, Day.AddHours(8)),
            Entry(AttendanceEventType.StartedBreak, Day.AddHours(12)),
        };

        Assert.Empty(AttendanceDerivationRule.Derive(entries, AttendancePolicy.Default));
    }

    [Fact]
    public void The_policy_supplies_every_number_the_rule_uses()
    {
        var entries = new[]
        {
            Entry(AttendanceEventType.StartedWork, Day.AddHours(8).AddMinutes(15)),
            Entry(AttendanceEventType.EndedWork, Day.AddHours(17).AddMinutes(30)),
        };
        var policy = AttendancePolicy.Create(new TimeOnly(8, 0), new TimeOnly(17, 0), 0, 490);

        var summary = Assert.Single(AttendanceDerivationRule.Derive(entries, policy));

        Assert.Equal(555m, summary.WorkedMinutes);
        Assert.Equal(65m, summary.OvertimeMinutes);
        Assert.Equal(15m, summary.LatenessMinutes);
    }

    [Fact]
    public void An_early_start_has_no_lateness_and_a_short_day_has_no_overtime()
    {
        var entries = new[]
        {
            Entry(AttendanceEventType.StartedWork, Day.AddHours(7).AddMinutes(55)),
            Entry(AttendanceEventType.EndedWork, Day.AddHours(15).AddMinutes(55)),
        };

        var summary = Assert.Single(AttendanceDerivationRule.Derive(entries, AttendancePolicy.Default));

        Assert.Equal(0m, summary.LatenessMinutes);
        Assert.Equal(0m, summary.OvertimeMinutes);
    }

    private static AttendanceEntry Entry(AttendanceEventType type, DateTimeOffset at) =>
        AttendanceEntry.Create(1, "lab.tech", type, at);
}
