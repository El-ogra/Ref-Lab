using RefLab.Presentation.Bootstrap;
using RefLab.Presentation.Navigation;

namespace RefLab.Presentation.Tests.Bootstrap;

/// <summary>
/// The guard of the screen registration of the presentation layer.
/// </summary>
/// <remarks>
/// <para>
/// The guard refuses the start-up of the application when a registered screen
/// view cannot receive its view model. The refusal it once made was wrong:
/// it derived the name of the view model from the name of the view, and it
/// read "SignInView" + "ViewModel" — a view model that does not exist — so
/// the laboratory did not start at all.
/// </para>
/// <para>
/// These tests are the regression test of that failure: every screen of the
/// registry is checked against its view model, and the guard is shown to
/// refuse a screen that cannot receive one.
/// </para>
/// </remarks>
public sealed class ScreenRegistrationGuardTests
{
    /// <summary>
    /// Every screen of the registry receives its view model, so the
    /// application starts.
    /// </summary>
    [Fact]
    public void Every_registered_screen_receives_its_view_model()
    {
        // The guard runs when the presentation layer is registered. It throws
        // when a screen cannot receive its view model, and the application
        // does not start.
        ScreenRegistrationGuard.EnsureScreenViewsReceiveTheirViewModels();
    }

    /// <summary>
    /// A screen whose view model does not exist is refused.
    /// </summary>
    [Fact]
    public void A_screen_whose_view_model_does_not_exist_is_refused()
    {
        var screens = new Dictionary<string, Type>(StringComparer.Ordinal)
        {
            ["Ghost"] = typeof(GhostView),
        };

        var exception = Assert.Throws<InvalidOperationException>(
            () => ScreenRegistrationGuard.EnsureScreenViewsReceiveTheirViewModels(screens));

        Assert.Contains("GhostViewModel", exception.Message, StringComparison.Ordinal);
    }

    /// <summary>
    /// A screen that does not receive its view model is refused.
    /// </summary>
    /// <remarks>
    /// The work sheet view is not a screen of the registry, and it declares no
    /// constructor at all, so it is the counter-example the guard exists for.
    /// </remarks>
    [Fact]
    public void A_screen_that_does_not_receive_its_view_model_is_refused()
    {
        var screens = new Dictionary<string, Type>(StringComparer.Ordinal)
        {
            ["WorkSheet"] = typeof(RefLab.Presentation.Views.WorkSheetView),
        };

        var exception = Assert.Throws<InvalidOperationException>(
            () => ScreenRegistrationGuard.EnsureScreenViewsReceiveTheirViewModels(screens));

        Assert.Contains("WorkSheetViewModel", exception.Message, StringComparison.Ordinal);
    }

    /// <summary>
    /// A view that no view model of the laboratory goes with.
    /// </summary>
    private sealed class GhostView
    {
    }
}
