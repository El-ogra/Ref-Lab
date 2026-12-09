using RefLab.Application.Behaviors;
using RefLab.Application.Common;
using RefLab.Application.Features.Identity;
using RefLab.Domain.Identity;

namespace RefLab.Application.Tests.Features.Identity;

/// <summary>
/// The shape of the two password operations.
/// </summary>
/// <remarks>
/// <para>
/// Changing one's own password and resetting the password of another operator
/// are two operations with two different authorisations. The separation is
/// what keeps an ordinary operator from aiming a password change at another
/// account, so the shape of the two commands is itself part of the contract
/// and is checked here.
/// </para>
/// </remarks>
public sealed class IdentityCommandContractTests
{
    [Fact]
    public void The_self_service_password_change_names_no_operator()
    {
        var parameters = typeof(ChangeOwnPasswordCommand)
            .GetConstructors()
            .SelectMany(constructor => constructor.GetParameters())
            .Select(parameter => parameter.Name ?? string.Empty)
            .ToArray();

        Assert.DoesNotContain(parameters, name =>
            name.Contains("Operator", StringComparison.OrdinalIgnoreCase));

        Assert.DoesNotContain(
            typeof(ChangeOwnPasswordCommand).GetProperties(),
            property => property.Name.Contains("Operator", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void The_self_service_password_change_requires_no_permission()
    {
        // The self-service operation is available to every signed-in
        // operator; it is not an administrative act.
        Assert.False(
            typeof(IRequirePermission).IsAssignableFrom(typeof(ChangeOwnPasswordCommand)));
    }

    [Fact]
    public void The_administrative_reset_names_the_operator_it_resets()
    {
        var parameters = typeof(ResetOperatorPasswordCommand)
            .GetConstructors()
            .SelectMany(constructor => constructor.GetParameters())
            .Select(parameter => parameter.Name ?? string.Empty)
            .ToArray();

        Assert.Contains("OperatorId", parameters);
    }

    [Fact]
    public void The_administrative_reset_requires_the_management_permission()
    {
        var command = new ResetOperatorPasswordCommand(1, "Password2026!");

        Assert.Equal(Permission.ManageOperators, command.Permission);
    }

    [Fact]
    public void The_permission_assignment_requires_the_management_permission()
    {
        var command = new AssignOperatorPermissionsCommand(1, Array.Empty<string>());

        Assert.Equal(Permission.ManageOperators, command.Permission);
    }

    [Fact]
    public void The_operator_register_requires_the_management_permission()
    {
        var query = new GetOperatorsQuery();

        Assert.Equal(Permission.ManageOperators, query.Permission);
    }
}
