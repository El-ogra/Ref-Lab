using RefLab.Domain.Auditing;
using RefLab.Domain.Enums;

namespace RefLab.Domain.Rules;

/// <summary>
/// Derives the worked time, the overtime and the lateness of an operator from
/// the four attendance events of the register.
/// </summary>
/// <remarks>
/// <para>
/// The reference records the events but does not specify the arithmetic. The
/// rule therefore contains no thresholds: the expected start, the expected
/// end, the tolerated grace and the standard day all live in
/// <see cref="AttendancePolicy"/>, which the installation supplies.
/// </para>
/// <para>
/// A day is derived only when it carries both a start and an end. A day with
/// no record yields nothing rather than a guessed figure. A break counts only
/// when it has both a start and an end on the same day.
/// </para>
/// <para>
/// Lateness is the number of minutes by which the start followed the expected
/// start, less the grace; overtime is the worked time beyond the standard
/// day. Neither can be negative.
/// </para>
/// </remarks>
public static class AttendanceDerivationRule
{
    /// <summary>Derives one summary per operator and day that has a complete day.</summary>
    /// <param name="entries">The attendance events, in any order.</param>
    /// <param name="policy">The parameters of the derivation.</param>
    public static IReadOnlyList<AttendanceDaySummary> Derive(
        IReadOnlyList<AttendanceEntry> entries,
        AttendancePolicy policy)
    {
        ArgumentNullException.ThrowIfNull(entries);
        ArgumentNullException.ThrowIfNull(policy);

        var summaries = new List<AttendanceDaySummary>();

        var days = entries.GroupBy(entry => (
            entry.OperatorId,
            Day: DateOnly.FromDateTime(entry.OccurredAt.Date)));

        foreach (var day in days)
        {
            var start = day
                .Where(entry => entry.EventType == AttendanceEventType.StartedWork)
                .OrderBy(entry => entry.OccurredAt)
                .FirstOrDefault();

            var end = day
                .Where(entry => entry.EventType == AttendanceEventType.EndedWork)
                .OrderBy(entry => entry.OccurredAt)
                .LastOrDefault();

            if (start is null || end is null || end.OccurredAt <= start.OccurredAt)
            {
                continue;
            }

            var breaks = day
                .Where(entry => entry.EventType == AttendanceEventType.StartedBreak)
                .OrderBy(entry => entry.OccurredAt)
                .Select(breakStart =>
                {
                    var breakEnd = day
                        .Where(entry =>
                            entry.EventType == AttendanceEventType.EndedBreak &&
                            entry.OccurredAt >= breakStart.OccurredAt)
                        .OrderBy(entry => entry.OccurredAt)
                        .FirstOrDefault();

                    return breakEnd is null
                        ? 0m
                        : (decimal)(breakEnd.OccurredAt - breakStart.OccurredAt).TotalMinutes;
                })
                .Sum();

            var worked = Math.Max(0m, (decimal)(end.OccurredAt - start.OccurredAt).TotalMinutes - breaks);

            var expectedStart = new DateTimeOffset(
                day.Key.Day.ToDateTime(policy.WorkdayStart),
                start.OccurredAt.Offset);

            var lateness = Math.Max(
                0m,
                (decimal)(start.OccurredAt - expectedStart).TotalMinutes - policy.GraceMinutes);

            var overtime = Math.Max(0m, worked - policy.StandardWorkMinutes);

            summaries.Add(new AttendanceDaySummary(
                day.Key.OperatorId,
                start.OperatorName,
                day.Key.Day,
                Round(worked),
                Round(overtime),
                Round(lateness)));
        }

        return summaries
            .OrderBy(summary => summary.Day)
            .ThenBy(summary => summary.OperatorId)
            .ToArray();
    }

    private static decimal Round(decimal minutes) =>
        decimal.Round(minutes, 2, MidpointRounding.AwayFromZero);
}
