namespace RefLab.Domain.Auditing;

/// <summary>
/// The figures derived from one operator's attendance on one day.
/// </summary>
/// <param name="OperatorId">The operator the day belongs to.</param>
/// <param name="OperatorName">The operator name at the time of the events.</param>
/// <param name="Day">The day the events were recorded on.</param>
/// <param name="WorkedMinutes">The minutes between the start and the end, breaks excluded.</param>
/// <param name="OvertimeMinutes">The minutes worked beyond the standard day.</param>
/// <param name="LatenessMinutes">The minutes by which the start exceeded the expected start and the grace.</param>
public sealed record AttendanceDaySummary(
    int OperatorId,
    string OperatorName,
    DateOnly Day,
    decimal WorkedMinutes,
    decimal OvertimeMinutes,
    decimal LatenessMinutes);
