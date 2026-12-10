using RefLab.Application.Common;
using RefLab.Application.Features.Patients;
using RefLab.Application.Tests.Fakes;
using RefLab.Domain.Identity;

namespace RefLab.Application.Tests.Features.Patients;

/// <summary>
/// The gate of the follow-up register.
/// </summary>
/// <remarks>
/// The reference places the follow-up register with the lab operator and with
/// the laboratory administrator, so the register is not closed to the bench.
/// It is no longer open to every signed-in operator, because it reads the
/// patient records of the whole laboratory.
/// </remarks>
public class FollowUpCasePermissionTests
{
    [Fact]
    public async Task The_follow_up_register_is_refused_without_the_patient_search_permission()
    {
        using var host = new ApplicationTestHost(grantAllPermissions: false);

        await Assert.ThrowsAsync<ForbiddenException>(() =>
            host.Sender.Send(new FollowUpCaseQuery(), CancellationToken.None));
    }

    [Fact]
    public async Task The_follow_up_register_is_permitted_with_the_patient_search_permission()
    {
        using var host = new ApplicationTestHost(grantAllPermissions: false);
        host.User.Permissions.Add(Permission.SearchPatients);

        var result = await host.Sender.Send(new FollowUpCaseQuery(), CancellationToken.None);

        Assert.Empty(result);
    }

    [Fact]
    public async Task An_operator_who_holds_every_permission_is_permitted()
    {
        using var host = new ApplicationTestHost();

        var result = await host.Sender.Send(new FollowUpCaseQuery(), CancellationToken.None);

        Assert.Empty(result);
    }
}
