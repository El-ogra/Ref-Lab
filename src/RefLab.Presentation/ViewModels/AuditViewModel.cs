using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using RefLab.Application.Common;
using RefLab.Application.Features.Auditing;
using RefLab.Domain.Enums;
using RefLab.Presentation.Common;

namespace RefLab.Presentation.ViewModels;

/// <summary>
/// The view model of the audit trail and attendance screen.
/// </summary>
public sealed partial class AuditViewModel : ViewModelBase
{
    /// <summary>Initialises a new view model.</summary>
    public AuditViewModel(RequestExecutor executor)
        : base(executor)
    {
    }

    /// <inheritdoc />
    public override string Title => "Audit trail and attendance";

    /// <summary>The print audit trail.</summary>
    public ObservableCollection<PrintAuditDto> PrintAudits { get; } = new();

    /// <summary>The attendance entries.</summary>
    public ObservableCollection<AttendanceEntryDto> Attendance { get; } = new();

    /// <summary>The attendance register read back for the administrator.</summary>
    public ObservableCollection<AttendanceEntryDto> AttendanceRegister { get; } = new();

    /// <summary>The overtime and lateness derived from the register.</summary>
    public ObservableCollection<AttendanceDaySummaryDto> AttendanceSummaries { get; } = new();

    /// <summary>The four attendance events offered by the screen.</summary>
    public IReadOnlyList<AttendanceEventType> AttendanceEventTypes { get; } =
        Enum.GetValues<AttendanceEventType>();

    /// <summary>The event the operator is about to record.</summary>
    [ObservableProperty]
    private AttendanceEventType _selectedAttendanceEventType = AttendanceEventType.StartedWork;

    /// <summary>The page of the attendance register that is shown.</summary>
    [ObservableProperty]
    private int _attendancePageNumber = 1;

    /// <summary>The number of records on an attendance page.</summary>
    [ObservableProperty]
    private int _attendancePageSize = 25;

    /// <summary>The total number of attendance records.</summary>
    [ObservableProperty]
    private int _attendanceTotalCount;

    /// <summary>The page of the audit trail that is shown.</summary>
    [ObservableProperty]
    private int _pageNumber = 1;

    /// <summary>The number of records on a page.</summary>
    [ObservableProperty]
    private int _pageSize = 25;

    /// <summary>The total number of audit records.</summary>
    [ObservableProperty]
    private int _totalCount;

    /// <summary>Reloads the audit trail.</summary>
    [RelayCommand]
    private async Task LoadAsync()
    {
        await RunAsync(async () =>
        {
            var page = new PageRequest(PageNumber, PageSize);

            var result = await _executor.SendAsync(new GetPrintAuditTrailQuery(null, page));

            PrintAudits.Clear();

            foreach (var audit in result.Items)
            {
                PrintAudits.Add(audit);
            }

            TotalCount = result.TotalCount;

            StatusMessage = UiText.Format("Msg.ResultTotalCountAuditRecordS", result.TotalCount);
        }).ConfigureAwait(true);
    }

    /// <summary>Reads the attendance register back for the administrator.</summary>
    [RelayCommand]
    private async Task LoadAttendanceAsync()
    {
        await RunAsync(async () =>
        {
            var page = new PageRequest(AttendancePageNumber, AttendancePageSize);

            var result = await _executor.SendAsync(
                new GetAttendanceRegisterQuery(null, null, null, page));

            AttendanceRegister.Clear();

            foreach (var entry in result.Items)
            {
                AttendanceRegister.Add(entry);
            }

            AttendanceTotalCount = result.TotalCount;

            StatusMessage = UiText.Format("Msg.ResultTotalCountAttendanceRecordS", result.TotalCount);
        }).ConfigureAwait(true);
    }

    /// <summary>Derives the overtime and the lateness from the register.</summary>
    [RelayCommand]
    private async Task LoadAttendanceSummaryAsync()
    {
        await RunAsync(async () =>
        {
            var summaries = await _executor.SendAsync(
                new GetAttendanceSummaryQuery(null, null, null));

            AttendanceSummaries.Clear();

            foreach (var summary in summaries)
            {
                AttendanceSummaries.Add(summary);
            }

            StatusMessage = UiText.Format("Msg.SummariesCountAttendanceDaySDerived", summaries.Count);
        }).ConfigureAwait(true);
    }

    /// <summary>Records an attendance event for the signed-in operator.</summary>
    [RelayCommand]
    private async Task RecordAttendanceAsync()
    {
        await RunAsync(async () =>
        {
            var entry = await _executor.SendAsync(
                new RecordAttendanceCommand(SelectedAttendanceEventType));

            Attendance.Add(entry);

            StatusMessage = UiText.Resolve("Msg.AttendanceEventRecorded");
        }).ConfigureAwait(true);
    }
}
