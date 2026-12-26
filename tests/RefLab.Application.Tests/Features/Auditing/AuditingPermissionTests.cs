using RefLab.Application.Common;
using RefLab.Application.Features.Auditing;
using RefLab.Application.Tests.Fakes;
using RefLab.Domain.Enums;
using RefLab.Domain.Identity;

namespace RefLab.Application.Tests.Features.Auditing;

/// <summary>
/// The gates of the auditing module.
/// </summary>
/// <remarks>
/// The print audit trail reads the documents the laboratory has issued for
/// the whole installation, so it is an administrator record and it is gated
/// with the settings permission. The trail of one test is the patient's own
/// record and it names the documents issued for that case, so it is gated
/// with the permission that governs the search of a patient — the permission
/// the reception desk and the bench already hold. The attendance register,
/// on the other hand, records the movement of the laboratory own operators,
/// so it requires a signed-in operator and no permission at all.
/// </remarks>
public class AuditingPermissionTests
{
    [Fact]
    public async Task The_print_audit_trail_is_refused_without_the_settings_permission()
    {
        using var host = new ApplicationTestHost(grantAllPermissions: false);

        await Assert.ThrowsAsync<ForbiddenException>(() =>
            host.Sender.Send(
                new GetPrintAuditTrailQuery(null, PageRequest.First()),
                CancellationToken.None));
    }

    [Fact]
    public async Task The_print_audit_trail_is_permitted_with_the_settings_permission()
    {
        using var host = new ApplicationTestHost(grantAllPermissions: false);
        host.User.Permissions.Add(Permission.ManageSettings);

        var result = await host.Sender.Send(
            new GetPrintAuditTrailQuery(null, PageRequest.First()),
            CancellationToken.None);

        Assert.Empty(result.Items);
    }

    [Fact]
    public async Task An_operator_who_holds_every_permission_is_permitted()
    {
        using var host = new ApplicationTestHost();

        var result = await host.Sender.Send(
            new GetPrintAuditTrailQuery(null, PageRequest.First()),
            CancellationToken.None);

        Assert.Empty(result.Items);
    }

    [Fact]
    public async Task The_print_audit_trail_of_one_test_is_refused_without_the_patient_permission()
    {
        using var host = new ApplicationTestHost(grantAllPermissions: false);
        host.Db.Seed(TestData.CreateOperator());

        await Assert.ThrowsAsync<ForbiddenException>(() =>
            host.Sender.Send(
                new GetPrintAuditTrailQuery(Guid.NewGuid(), PageRequest.First()),
                CancellationToken.None));
    }

    [Fact]
    public async Task The_print_audit_trail_of_one_test_is_permitted_with_the_patient_permission()
    {
        using var host = new ApplicationTestHost(grantAllPermissions: false);
        host.Db.Seed(TestData.CreateOperator());
        host.User.Permissions.Add(Permission.SearchPatients);

        var result = await host.Sender.Send(
            new GetPrintAuditTrailQuery(Guid.NewGuid(), PageRequest.First()),
            CancellationToken.None);

        Assert.Empty(result.Items);
    }

    [Fact]
    public async Task The_print_audit_trail_of_one_test_is_refused_when_no_operator_is_signed_in()
    {
        using var host = new ApplicationTestHost(grantAllPermissions: false);
        host.User.OperatorId = null;

        await Assert.ThrowsAsync<ForbiddenException>(() =>
            host.Sender.Send(
                new GetPrintAuditTrailQuery(Guid.NewGuid(), PageRequest.First()),
                CancellationToken.None));
    }

    [Fact]
    public async Task The_attendance_register_is_refused_when_no_operator_is_signed_in()
    {
        using var host = new ApplicationTestHost();
        host.User.OperatorId = null;

        await Assert.ThrowsAsync<ForbiddenException>(() =>
            host.Sender.Send(
                new RecordAttendanceCommand(AttendanceEventType.StartedWork),
                CancellationToken.None));
    }

    [Fact]
    public async Task The_attendance_register_is_open_to_any_signed_in_operator()
    {
        using var host = new ApplicationTestHost(grantAllPermissions: false);
        host.Db.Seed(TestData.CreateOperator());

        var entry = await host.Sender.Send(
            new RecordAttendanceCommand(AttendanceEventType.StartedWork),
            CancellationToken.None);

        Assert.Equal(AttendanceEventType.StartedWork, entry.EventType);
    }
}
