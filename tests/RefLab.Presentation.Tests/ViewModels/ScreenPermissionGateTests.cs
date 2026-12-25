using System.Windows.Controls;
using System.Runtime.ExceptionServices;
using System.Threading;
using System;
using RefLab.Domain.Identity;
using RefLab.Infrastructure.Session;
using RefLab.Presentation.Common;
using RefLab.Presentation.Navigation;
using RefLab.Presentation.Tests.Fakes;

namespace RefLab.Presentation.Tests.ViewModels;

/// <summary>
/// The screen-level permission gate of finding F-44.
/// </summary>
/// <remarks>
/// <para>
/// Before this gate existed, every screen of the laboratory was visible and
/// navigable to every signed-in operator: the refusal arrived after the
/// click as a generic error, and the screen itself disclosed which patient
/// data the laboratory holds. The gate refuses the screen instead.
/// </para>
/// <para>
/// These tests exercise the gate and the navigation service. The
/// correspondence between the table of the gate and the requests of the
/// screens is proved by the contract test of the integration suite, which
/// runs on the build agent.
/// </para>
/// </remarks>
public sealed class ScreenPermissionGateTests
{
    [Fact]
    public void A_screen_whose_own_requests_carry_no_permission_is_open_to_any_operator()
    {
        var gate = new ScreenPermissionGate(new OperatorWith(new HashSet<Permission>()));

        // The audit trail, the test catalogue and the about screen send no
        // permission-bearing request, so there is nothing to refuse.
        Assert.True(gate.CanOpen(ScreenKeys.Audit));
        Assert.True(gate.CanOpen(ScreenKeys.TestCatalogue));
        Assert.True(gate.CanOpen(ScreenKeys.About));
        Assert.Empty(gate.MissingFor(ScreenKeys.Audit));
    }

    [Fact]
    public void A_screen_an_operator_holds_no_permission_of_is_refused()
    {
        var gate = new ScreenPermissionGate(new OperatorWith(new HashSet<Permission>()));

        Assert.False(gate.CanOpen(ScreenKeys.Statistics));
        Assert.Equal(new[] { Permission.ViewStatistics }, gate.MissingFor(ScreenKeys.Statistics));
    }

    [Fact]
    public void A_screen_an_operator_holds_one_permission_of_is_opened()
    {
        var gate = new ScreenPermissionGate(new OperatorWith(new HashSet<Permission> { Permission.ViewStatistics }));

        Assert.True(gate.CanOpen(ScreenKeys.Statistics));
        Assert.Empty(gate.MissingFor(ScreenKeys.Statistics));
    }

    [Fact]
    public void The_reception_desk_is_gated_by_the_permission_of_the_follow_up_register()
    {
        var gate = new ScreenPermissionGate(new OperatorWith(new HashSet<Permission> { Permission.RegisterPatient }));

        // The follow-up register of the reception desk requires
        // SearchPatients, and the desk is not opened without it.
        Assert.False(gate.CanOpen(ScreenKeys.Reception));
        Assert.Equal(new[] { Permission.SearchPatients }, gate.MissingFor(ScreenKeys.Reception));
    }

    [Fact]
    public void The_refusal_names_the_permission_that_is_missing()
    {
        TestDictionary.Register();

        var gate = new ScreenPermissionGate(new OperatorWith(new HashSet<Permission>()));

        var message = gate.RefusalMessage(ScreenKeys.Statistics);

        Assert.False(string.IsNullOrWhiteSpace(message));
        Assert.DoesNotContain("Msg.ScreenNotPermitted", message, StringComparison.Ordinal);
        Assert.Contains("View the statistics", message, StringComparison.Ordinal);
    }

    [Fact]
    public void The_navigation_service_refuses_a_screen_the_operator_may_not_use()
    {
        TestDictionary.Register();

        var session = new SessionCurrentUser();

        var principal = Operator.Create(1, "operator", "hash", "Operator");

        principal.SetActive(true);

        session.SignIn(principal);

        var navigation = new NavigationService(
            new NullViewLocator(),
            new OperatorSession(session),
            new ScreenPermissionGate(new OperatorWith(new HashSet<Permission>())));

        navigation.NavigateTo(ScreenKeys.Statistics);

        Assert.Null(navigation.CurrentScreenKey);
        Assert.NotNull(navigation.LastRefusal);
        Assert.Contains("View the statistics", navigation.LastRefusal!, StringComparison.Ordinal);
    }

    [Fact]
    public void A_navigation_that_is_not_refused_leaves_no_refusal_behind()
    {
        RunOnStaThread(() =>
        {
            TestDictionary.Register();

            var session = new SessionCurrentUser();
            var principal = Operator.Create(1, "operator", "hash", "Operator");
            principal.SetActive(true);
            session.SignIn(principal);

            var navigation = new NavigationService(
                new AuditViewLocator(),
                new OperatorSession(session),
                new ScreenPermissionGate(new OperatorWith(new HashSet<Permission>())));

            navigation.NavigateTo(ScreenKeys.Statistics);

            Assert.NotNull(navigation.LastRefusal);

            navigation.NavigateTo(ScreenKeys.Audit);

            Assert.Null(navigation.LastRefusal);
            Assert.Equal(ScreenKeys.Audit, navigation.CurrentScreenKey);
        });
    }

    /// <summary>
    /// An operator whose session holds no permission.
    /// </summary>
    private sealed class OperatorWith : Application.Abstractions.ICurrentUser
    {
        private readonly HashSet<Permission> _permissions;

        public OperatorWith(HashSet<Permission> permissions)
        {
            _permissions = permissions;
        }

        public int? OperatorId => 1;

        public string? OperatorName => "operator";

        public bool IsAuthenticated => true;

        public bool HasPermission(Permission permission) => _permissions.Contains(permission);
    }

    /// <summary>
    /// A locator that finds no view.
    /// </summary>
    /// <remarks>
    /// The tests of the gate are about the refusal, not about the view, and a
    /// locator that finds nothing keeps the tests free of a window and of the
    /// apartment that a window needs.
    /// </remarks>
    private sealed class NullViewLocator : IViewLocator
    {
        public object? Locate(string screenKey) => null;
    }

    [Fact]
    public void An_authorized_navigation_that_cannot_locate_a_view_keeps_the_previous_refusal()
    {
        TestDictionary.Register();

        var session = new SessionCurrentUser();
        var principal = Operator.Create(1, "operator", "hash", "Operator");
        principal.SetActive(true);
        session.SignIn(principal);

        var navigation = new NavigationService(
            new NullViewLocator(),
            new OperatorSession(session),
            new ScreenPermissionGate(new OperatorWith(new HashSet<Permission>())));

        navigation.NavigateTo(ScreenKeys.Statistics);

        Assert.NotNull(navigation.LastRefusal);

        navigation.NavigateTo(ScreenKeys.Audit);

        Assert.NotNull(navigation.LastRefusal);
    }

    private static void RunOnStaThread(Action action)
    {
        Exception? failure = null;

        var thread = new Thread(() =>
        {
            try
            {
                action();
            }
            catch (Exception exception)
            {
                failure = exception;
            }
        });

        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();

        if (!thread.Join(TimeSpan.FromSeconds(30)))
            throw new TimeoutException("The STA test thread did not finish within 30 seconds.");

        if (failure is not null)
            ExceptionDispatchInfo.Capture(failure).Throw();
    }

    private sealed class AuditViewLocator : IViewLocator
    {
        public object? Locate(string screenKey) =>
            screenKey == ScreenKeys.Audit ? new UserControl() : null;
    }
}
