namespace RefLab.Domain.Auditing;

/// <summary>
/// The configurable parameters of the attendance derivation rule.
/// </summary>
/// <remarks>
/// <para>
/// The reference system records the four attendance events but does not
/// document the arithmetic by which overtime and lateness are derived. The
/// rule therefore holds no numbers of its own: every number it uses lives in
/// this policy, so the laboratory can set its own working day, its own grace
/// and its own standard day without a source change.
/// </para>
/// <para>
/// The defaults describe the ordinary laboratory day used when an
/// installation has not set its own policy. They are a starting value, not a
/// clinical or contractual assertion.
/// </para>
/// </remarks>
/// <param name="WorkdayStart">The moment at which work is expected to begin.</param>
/// <param name="WorkdayEnd">The moment at which work is expected to end.</param>
/// <param name="GraceMinutes">The minutes of lateness that are tolerated.</param>
/// <param name="StandardWorkMinutes">The minutes of work in a standard day, breaks excluded.</param>
public sealed record AttendancePolicy(
    TimeOnly WorkdayStart,
    TimeOnly WorkdayEnd,
    int GraceMinutes,
    int StandardWorkMinutes)
{
    /// <summary>The policy of an installation that has not set its own.</summary>
    public static AttendancePolicy Default { get; } = new(
        new TimeOnly(8, 0),
        new TimeOnly(17, 0),
        10,
        480);

    /// <summary>Creates a policy, refusing parameters that cannot describe a day.</summary>
    public static AttendancePolicy Create(
        TimeOnly workdayStart,
        TimeOnly workdayEnd,
        int graceMinutes,
        int standardWorkMinutes)
    {
        if (graceMinutes < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(graceMinutes), "The grace cannot be negative.");
        }

        if (standardWorkMinutes <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(standardWorkMinutes), "A standard day must be positive.");
        }

        return new AttendancePolicy(workdayStart, workdayEnd, graceMinutes, standardWorkMinutes);
    }
}
