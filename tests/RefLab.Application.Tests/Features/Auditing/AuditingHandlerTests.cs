using RefLab.Application.Common;
using RefLab.Application.Features.Auditing;
using RefLab.Application.Tests.Fakes;
using RefLab.Domain.Auditing;
using RefLab.Domain.Enums;

namespace RefLab.Application.Tests.Features.Auditing;

public class RecordAttendanceHandlerTests
{
    [Fact]
    public async Task A_work_start_is_recorded_on_the_operator_and_in_the_log()
    {
        using var host = new ApplicationTestHost();
        var @operator = TestData.CreateOperator();
        host.Db.Seed(@operator);

        var entry = await host.Sender.Send(
            new RecordAttendanceCommand(AttendanceEventType.StartedWork),
            CancellationToken.None);

        Assert.Equal(AttendanceEventType.StartedWork, entry.EventType);
        Assert.NotNull(@operator.AttendanceStart);
        Assert.Single(host.Db.Items<AttendanceEntry>());
    }

    [Fact]
    public async Task An_unsigned_operator_is_rejected()
    {
        using var host = new ApplicationTestHost();
        host.User.OperatorId = null;

        await Assert.ThrowsAsync<ForbiddenException>(() =>
            host.Sender.Send(new RecordAttendanceCommand(AttendanceEventType.StartedWork), CancellationToken.None));
    }
}

public class GetPrintAuditTrailHandlerTests
{
    [Fact]
    public async Task The_audit_trail_is_returned_newest_first()
    {
        using var host = new ApplicationTestHost();
        var orderTestId = Guid.NewGuid();

        host.Db.Seed(
            PrintAudit.Create(orderTestId, "lab.tech", new DateTimeOffset(2026, 3, 1, 9, 0, 0, TimeSpan.Zero), 1984),
            PrintAudit.Create(orderTestId, "lab.tech", new DateTimeOffset(2026, 3, 2, 9, 0, 0, TimeSpan.Zero), 1985));

        var result = await host.Sender.Send(
            new GetPrintAuditTrailQuery(orderTestId, PageRequest.First()),
            CancellationToken.None);

        Assert.Equal(2, result.TotalCount);
        Assert.Equal(1985, result.Items[0].SequenceNumber);
    }

    [Fact]
    public async Task The_trail_is_filtered_by_requested_test()
    {
        using var host = new ApplicationTestHost();
        var wanted = Guid.NewGuid();

        host.Db.Seed(
            PrintAudit.Create(wanted, "lab.tech", DateTimeOffset.UtcNow, 1984),
            PrintAudit.Create(Guid.NewGuid(), "lab.tech", DateTimeOffset.UtcNow, 1985));

        var result = await host.Sender.Send(
            new GetPrintAuditTrailQuery(wanted, PageRequest.First()),
            CancellationToken.None);

        Assert.Single(result.Items);
        Assert.Equal(wanted, result.Items[0].OrderTestId);
        Assert.Equal(1984, result.Items[0].SequenceNumber);
    }
}

public class AttendanceRegisterHandlerTests
{
    [Fact]
    public async Task The_register_is_read_back_paged_and_newest_first()
    {
        using var host = new ApplicationTestHost();
        host.Db.Seed(
            AttendanceEntry.Create(1, "lab.tech", AttendanceEventType.StartedWork, TestData.Now.AddHours(-2)),
            AttendanceEntry.Create(1, "lab.tech", AttendanceEventType.EndedWork, TestData.Now.AddHours(-1)),
            AttendanceEntry.Create(2, "other.tech", AttendanceEventType.StartedWork, TestData.Now));

        var result = await host.Sender.Send(
            new GetAttendanceRegisterQuery(null, null, null, new PageRequest(1, 2)),
            CancellationToken.None);

        Assert.Equal(3, result.TotalCount);
        Assert.Equal(2, result.Items.Count);
        Assert.Equal(TestData.Now, result.Items[0].OccurredAt);
    }

    [Fact]
    public async Task The_register_is_filtered_by_operator()
    {
        using var host = new ApplicationTestHost();
        host.Db.Seed(
            AttendanceEntry.Create(1, "lab.tech", AttendanceEventType.StartedWork, TestData.Now),
            AttendanceEntry.Create(2, "other.tech", AttendanceEventType.StartedWork, TestData.Now));

        var result = await host.Sender.Send(
            new GetAttendanceRegisterQuery(null, null, 2, PageRequest.First()),
            CancellationToken.None);

        Assert.Equal(1, result.TotalCount);
        Assert.Equal("other.tech", result.Items[0].OperatorName);
    }

    [Fact]
    public async Task The_register_is_an_administrators_view()
    {
        using var host = new ApplicationTestHost(grantAllPermissions: false);

        await Assert.ThrowsAsync<ForbiddenException>(() =>
            host.Sender.Send(
                new GetAttendanceRegisterQuery(null, null, null, PageRequest.First()),
                CancellationToken.None));

        await Assert.ThrowsAsync<ForbiddenException>(() =>
            host.Sender.Send(
                new GetAttendanceSummaryQuery(null, null, null),
                CancellationToken.None));
    }

    [Fact]
    public async Task The_summary_uses_the_configurable_domain_policy()
    {
        using var host = new ApplicationTestHost();
        var day = new DateTimeOffset(2026, 3, 2, 0, 0, 0, TimeSpan.Zero);
        host.Db.Seed(
            AttendanceEntry.Create(1, "lab.tech", AttendanceEventType.StartedWork, day.AddHours(8).AddMinutes(15)),
            AttendanceEntry.Create(1, "lab.tech", AttendanceEventType.StartedBreak, day.AddHours(12)),
            AttendanceEntry.Create(1, "lab.tech", AttendanceEventType.EndedBreak, day.AddHours(13)),
            AttendanceEntry.Create(1, "lab.tech", AttendanceEventType.EndedWork, day.AddHours(17).AddMinutes(30)));

        var summaries = await host.Sender.Send(
            new GetAttendanceSummaryQuery(null, null, null),
            CancellationToken.None);

        var summary = Assert.Single(summaries);
        Assert.Equal(15m, summary.OvertimeMinutes);
        Assert.Equal(5m, summary.LatenessMinutes);
    }

    [Fact]
    public async Task All_four_events_are_recordable_from_the_screen()
    {
        using var host = new ApplicationTestHost();
        host.Db.Seed(TestData.CreateOperator());

        foreach (var type in Enum.GetValues<AttendanceEventType>())
        {
            var entry = await host.Sender.Send(
                new RecordAttendanceCommand(type),
                CancellationToken.None);

            Assert.Equal(type, entry.EventType);
        }

        Assert.Equal(4, host.Db.Items<AttendanceEntry>().Count);
    }
}
