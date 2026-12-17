using RefLab.Domain.Auditing;
using RefLab.Domain.Enums;

namespace RefLab.Application.Features.Auditing;

/// <summary>
/// A print audit record as presented to the application layer.
/// </summary>
public sealed record PrintAuditDto(
    Guid Id,
    Guid? OrderTestId,
    string Operator,
    DateTimeOffset PrintedAt,
    long SequenceNumber,
    ReportCategory Category,
    string? DocumentKind = null)
{
    /// <summary>Projects a print audit record onto its DTO.</summary>
    public static PrintAuditDto FromDomain(PrintAudit audit) =>
        new(audit.Id, audit.OrderTestId, audit.Operator, audit.PrintedAt, audit.SequenceNumber, audit.Category, audit.DocumentKind);
}

/// <summary>
/// An attendance entry as presented to the application layer.
/// </summary>
public sealed record AttendanceEntryDto(
    Guid Id,
    int OperatorId,
    string OperatorName,
    AttendanceEventType EventType,
    DateTimeOffset OccurredAt)
{
    /// <summary>Projects an attendance entry onto its DTO.</summary>
    public static AttendanceEntryDto FromDomain(AttendanceEntry entry) =>
        new(entry.Id, entry.OperatorId, entry.OperatorName, entry.EventType, entry.OccurredAt);
}

/// <summary>
/// The attendance figures derived for one operator on one day.
/// </summary>
public sealed record AttendanceDaySummaryDto(
    int OperatorId,
    string OperatorName,
    DateOnly Day,
    decimal WorkedMinutes,
    decimal OvertimeMinutes,
    decimal LatenessMinutes)
{
    /// <summary>Projects a derived day onto its DTO.</summary>
    public static AttendanceDaySummaryDto FromDomain(AttendanceDaySummary summary) =>
        new(
            summary.OperatorId,
            summary.OperatorName,
            summary.Day,
            summary.WorkedMinutes,
            summary.OvertimeMinutes,
            summary.LatenessMinutes);
}
