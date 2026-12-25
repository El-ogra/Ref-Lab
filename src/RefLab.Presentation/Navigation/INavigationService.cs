using System.ComponentModel;

namespace RefLab.Presentation.Navigation;

/// <summary>
/// Moves between the screens of the shell.
/// </summary>
/// <remarks>
/// The main window is the shell, not a screen: it owns a navigation region
/// and shows one screen at a time. A view model navigates through this
/// abstraction rather than reaching into the window, which keeps the view
/// models unit-testable against a fake.
/// </remarks>
public interface INavigationService : INotifyPropertyChanged
{
    /// <summary>The view of the current screen.</summary>
    object? CurrentView { get; }

    /// <summary>The key of the current screen.</summary>
    string? CurrentScreenKey { get; }

    /// <summary>
    /// The refusal of the last navigation, in the language of the workstation.
    /// </summary>
    /// <remarks>
    /// A navigation is refused when the signed-in operator holds none of the
    /// permissions the screen requires. The refusal names the permission that
    /// is missing, so that the operator knows what to ask for, and it is
    /// <see langword="null"/> when the last navigation was not refused.
    /// </remarks>
    string? LastRefusal { get; }

    /// <summary>Navigates to a screen.</summary>
    /// <param name="screenKey">The key of the target screen.</param>
    /// <param name="parameter">An optional navigation parameter.</param>
    void NavigateTo(string screenKey, object? parameter = null);

    /// <summary>Returns to the previously visited screen, when there is one.</summary>
    /// <returns><see langword="true"/> when a screen was returned to.</returns>
    bool GoBack();

    /// <summary>
    /// Forgets the screens that were visited.
    /// </summary>
    /// <remarks>
    /// The history belongs to the session. When a session ends, the history
    /// ends with it, so that the next operator cannot walk back into the
    /// screens of the previous one.
    /// </remarks>
    void ClearHistory();
}
