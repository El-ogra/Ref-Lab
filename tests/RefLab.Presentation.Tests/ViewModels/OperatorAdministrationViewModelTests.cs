using System.Collections.ObjectModel;
using Microsoft.Extensions.DependencyInjection;
using RefLab.Application.Features.Identity;
using RefLab.Domain.Identity;
using RefLab.Presentation.Common;
using RefLab.Presentation.Tests.Fakes;
using RefLab.Presentation.ViewModels;

namespace RefLab.Presentation.Tests.ViewModels;

/// <summary>
/// The operator administration screen and the permission list on it.
/// </summary>
/// <remarks>
/// <para>
/// The permission list is destructive: the submitted set is the operator's
/// complete desired set, so a permission missing from it is revoked. These
/// tests pin the three properties that make that safe — the screen shows the
/// operator's real permissions, it sends exactly what is ticked, and an empty
/// selection never reaches the application.
/// </para>
/// <para>
/// The screen is an administrative surface and refuses to act before an
/// operator has signed in.
/// </para>
/// </remarks>
public sealed class OperatorAdministrationViewModelTests
{
    private static readonly OperatorDto Operator = new(
        7,
        "p6.operator",
        "Senior",
        IsAdministrator: false,
        IsActive: true,
        new[] { nameof(Permission.EnterResults), nameof(Permission.PrintReports) });

    [Fact]
    public void Selecting_an_operator_loads_that_operators_permissions()
    {
        using var host = new PresentationTestHost(MediatorReturning(Operator));

        var viewModel = CreateViewModel(host);

        viewModel.SelectedOperator = Operator;

        Assert.Equal(
            new[] { nameof(Permission.EnterResults), nameof(Permission.PrintReports) },
            viewModel.GrantedPermissions);
    }

    [Fact]
    public async Task The_assignment_command_sends_exactly_the_ticked_permissions()
    {
        using var host = new PresentationTestHost(MediatorReturning(Operator));
        var mediator = (StubMediator)host.Services.GetRequiredService<MediatR.IMediator>();

        SignIn(host, Operator);

        var viewModel = CreateViewModel(host);
        viewModel.SelectedOperator = Operator;

        viewModel.PermissionChoices
            .Single(choice => choice.Name == nameof(Permission.EnterResults))
            .IsSelected = false;

        await viewModel.AssignPermissionsCommand.ExecuteAsync(null);

        var request = Assert.IsType<AssignOperatorPermissionsCommand>(
            Assert.Single(mediator.Sent, item => item is AssignOperatorPermissionsCommand));

        Assert.Equal(
            new[] { nameof(Permission.PrintReports) },
            request.Permissions);

        // The operator the permissions were sent to is the operator that was
        // selected when the administrator pressed the button.
        Assert.Equal(Operator.Id, request.OperatorId);
    }

    [Fact]
    public async Task An_empty_selection_is_refused_and_nothing_is_sent()
    {
        using var host = new PresentationTestHost(MediatorReturning(Operator));
        var mediator = (StubMediator)host.Services.GetRequiredService<MediatR.IMediator>();

        SignIn(host, Operator);

        var viewModel = CreateViewModel(host);
        viewModel.SelectedOperator = Operator;

        foreach (var choice in viewModel.PermissionChoices)
        {
            choice.IsSelected = false;
        }

        await viewModel.AssignPermissionsCommand.ExecuteAsync(null);

        Assert.DoesNotContain(mediator.Sent, item => item is AssignOperatorPermissionsCommand);
        Assert.NotNull(viewModel.ErrorMessage);
    }

    [Fact]
    public async Task The_clear_all_operation_is_refused_without_a_confirmation()
    {
        using var host = new PresentationTestHost(MediatorReturning(Operator));
        var mediator = (StubMediator)host.Services.GetRequiredService<MediatR.IMediator>();

        SignIn(host, Operator);

        var viewModel = CreateViewModel(host);
        viewModel.SelectedOperator = Operator;

        await viewModel.ClearAllPermissionsCommand.ExecuteAsync(null);

        Assert.DoesNotContain(mediator.Sent, item => item is AssignOperatorPermissionsCommand);
        Assert.NotNull(viewModel.ErrorMessage);
    }

    [Fact]
    public async Task The_clear_all_operation_states_that_the_removal_is_intentional()
    {
        using var host = new PresentationTestHost(MediatorReturning(Operator));
        var mediator = (StubMediator)host.Services.GetRequiredService<MediatR.IMediator>();

        SignIn(host, Operator);

        var viewModel = CreateViewModel(host);
        viewModel.SelectedOperator = Operator;
        viewModel.IsClearAllConfirmed = true;

        await viewModel.ClearAllPermissionsCommand.ExecuteAsync(null);

        var request = Assert.IsType<AssignOperatorPermissionsCommand>(
            Assert.Single(mediator.Sent, item => item is AssignOperatorPermissionsCommand));

        Assert.Empty(request.Permissions);
        Assert.True(request.ConfirmClearAll);
    }

    [Fact]
    public async Task The_operator_is_reloaded_after_the_permissions_were_assigned()
    {
        using var host = new PresentationTestHost(MediatorReturning(Operator));
        var mediator = (StubMediator)host.Services.GetRequiredService<MediatR.IMediator>();

        SignIn(host, Operator);

        var viewModel = CreateViewModel(host);
        viewModel.SelectedOperator = Operator;

        await viewModel.AssignPermissionsCommand.ExecuteAsync(null);

        // The register is read again after the write, so that the screen
        // shows the permissions the laboratory actually holds.
        Assert.Equal(1, mediator.Sent.Count(item => item is GetOperatorsQuery));

        Assert.Equal(
            new[] { nameof(Permission.EnterResults), nameof(Permission.PrintReports) },
            viewModel.GrantedPermissions);
    }

    [Fact]
    public async Task The_screen_refuses_to_act_before_an_operator_has_signed_in()
    {
        using var host = new PresentationTestHost(MediatorReturning(Operator));
        var mediator = (StubMediator)host.Services.GetRequiredService<MediatR.IMediator>();

        var viewModel = CreateViewModel(host);
        viewModel.SelectedOperator = Operator;

        await viewModel.AssignPermissionsCommand.ExecuteAsync(null);

        Assert.DoesNotContain(mediator.Sent, item => item is AssignOperatorPermissionsCommand);
        Assert.NotNull(viewModel.ErrorMessage);
    }

    [Fact]
    public async Task An_operator_changes_their_own_password_through_the_self_service_command()
    {
        using var host = new PresentationTestHost(MediatorReturning(Operator));
        var mediator = (StubMediator)host.Services.GetRequiredService<MediatR.IMediator>();

        SignIn(host, Operator);

        var viewModel = CreateViewModel(host);
        viewModel.SelectedOperator = Operator;
        viewModel.CurrentPassword = "Password2026!";
        viewModel.NewPassword = "NewPassword2026!";

        await viewModel.ChangePasswordCommand.ExecuteAsync(null);

        Assert.Contains(mediator.Sent, item => item is ChangeOwnPasswordCommand);
        Assert.DoesNotContain(mediator.Sent, item => item is ResetOperatorPasswordCommand);
    }

    [Fact]
    public async Task An_administrator_resets_another_operators_password_through_the_administrative_command()
    {
        using var host = new PresentationTestHost(MediatorReturning(Operator));
        var mediator = (StubMediator)host.Services.GetRequiredService<MediatR.IMediator>();

        SignIn(host, Operator with { Id = 99, Name = "administrator" });

        var viewModel = CreateViewModel(host);
        viewModel.SelectedOperator = Operator;
        viewModel.NewPassword = "NewPassword2026!";

        await viewModel.ChangePasswordCommand.ExecuteAsync(null);

        Assert.Contains(mediator.Sent, item => item is ResetOperatorPasswordCommand);
        Assert.DoesNotContain(mediator.Sent, item => item is ChangeOwnPasswordCommand);
    }

    [Fact]
    public void The_set_of_permissions_that_is_displayed_changes_when_a_permission_is_ticked()
    {
        using var host = new PresentationTestHost(MediatorReturning(Operator));

        SignIn(host, Operator);

        var viewModel = CreateViewModel(host);
        viewModel.SelectedOperator = Operator;

        var changed = new List<string?>();

        viewModel.PropertyChanged += (_, args) => changed.Add(args.PropertyName);

        viewModel.PermissionChoices
            .Single(choice => choice.Name == nameof(Permission.ReviewResults))
            .IsSelected = true;

        Assert.Contains(nameof(OperatorAdministrationViewModel.GrantedPermissions), changed);

        Assert.Contains(nameof(Permission.ReviewResults), viewModel.GrantedPermissions);
    }

    private static OperatorAdministrationViewModel CreateViewModel(PresentationTestHost host) =>
        new(
            host.Services.GetRequiredService<RequestExecutor>(),
            host.Services.GetRequiredService<OperatorSession>());

    private static void SignIn(PresentationTestHost host, OperatorDto @operator) =>
        host.Services.GetRequiredService<OperatorSession>().Establish(@operator);

    private static StubMediator MediatorReturning(OperatorDto @operator) =>
        StubMediator.Immediate(request => request switch
        {
            GetOperatorsQuery => (object)new[] { @operator },
            AssignOperatorPermissionsCommand => @operator,
            _ => null,
        });
}
