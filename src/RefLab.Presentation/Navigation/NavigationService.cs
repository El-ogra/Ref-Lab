using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Controls;
using RefLab.Presentation.Common;

namespace RefLab.Presentation.Navigation;

/// <summary>
/// The default navigation service.
/// </summary>
/// <remarks>
/// <para>
/// The service keeps a small history so that the shell can return to the
/// previous screen. The current view is published as a notifying property so
/// that the shell's navigation region binds to it directly.
/// </para>
/// <para>
/// <b>A screen an operator may not use is not opened.</b> The authorisation
/// behaviour of the Application layer refuses the operations; this service
/// refuses the screen, so that the operator is not shown a working surface
/// they cannot use, and is not shown the data the screen discloses. The
/// refusal is published as <see cref="LastRefusal"/>, and the shell shows it
/// in the status strip with the name of the permission that is missing.
/// </para>
/// </remarks>
public sealed class NavigationService : INavigationService
{
    private readonly IViewLocator _viewLocator;
    private readonly OperatorSession _session;
    private readonly ScreenPermissionGate _permissions;
    private readonly List<(string ScreenKey, object? Parameter)> _history = new();
    private UserControl? _currentView;
    private string? _currentScreenKey;
    private string? _lastRefusedScreenKey;

    /// <summary>Initialises a new navigation service.</summary>
    /// <param name="viewLocator">The locator of the views.</param>
    /// <param name="session">The session of the signed-in operator.</param>
    /// <param name="permissions">The gate of the screens.</param>
    public NavigationService(
        IViewLocator viewLocator,
        OperatorSession session,
        ScreenPermissionGate permissions)
    {
        _viewLocator = viewLocator ?? throw new ArgumentNullException(nameof(viewLocator));
        _session = session ?? throw new ArgumentNullException(nameof(session));
        _permissions = permissions ?? throw new ArgumentNullException(nameof(permissions));
    }

    /// <inheritdoc />
    public event PropertyChangedEventHandler? PropertyChanged;

    /// <inheritdoc />
    public object? CurrentView => _currentView;

    /// <inheritdoc />
    public string? CurrentScreenKey => _currentScreenKey;

    /// <inheritdoc />
    /// <remarks>
    /// The refusal of the last navigation, in the language of the workstation,
    /// or <see langword="null"/> when the last navigation was not refused.
    /// The message is read again every time it is asked for, so that it
    /// follows the language the operator chooses.
    /// </remarks>
    public string? LastRefusal => _lastRefusedScreenKey is null
        ? null
        : _permissions.RefusalMessage(_lastRefusedScreenKey);

    /// <inheritdoc />
    public void NavigateTo(string screenKey, object? parameter = null)
    {
        if (string.IsNullOrWhiteSpace(screenKey))
        {
            return;
        }

        var previous = _currentScreenKey;

        if (!SwitchTo(screenKey, parameter))
        {
            // The navigation was refused, so the screen that is on the
            // screen stays the current one and the history is left as it
            // was.
            return;
        }

        if (previous is not null &&
            !string.Equals(previous, screenKey, StringComparison.Ordinal))
        {
            _history.Add((previous, null));
        }
    }

    /// <inheritdoc />
    public bool GoBack()
    {
        if (_history.Count == 0)
        {
            return false;
        }

        var previous = _history[^1];

        // The screen that is left is not pushed onto the history again: the
        // back stack is a stack, and walking back has to shorten it rather
        // than reorder it.
        _history.RemoveAt(_history.Count - 1);

        var before = _currentScreenKey;

        if (!SwitchTo(previous.ScreenKey, previous.Parameter))
        {
            // The navigation was refused, for example because the session
            // has ended. The stack is left exactly as it was.
            _history.Add(previous);

            return false;
        }

        // The return value says whether the screen was really returned to,
        // so that a caller is not told that it was when it was not.
        return !string.Equals(before, _currentScreenKey, StringComparison.Ordinal);
    }

    /// <inheritdoc />
    public void ClearHistory() => _history.Clear();

    /// <summary>
    /// Shows a screen, without touching the history.
    /// </summary>
    /// <remarks>
    /// A screen is not opened before an operator has signed in. The
    /// application layer gates the operations themselves, so this is a
    /// second line of defence rather than the only one: it keeps the
    /// administrative screens closed before the session exists.
    /// </remarks>
    private bool SwitchTo(string screenKey, object? parameter)
    {
        if (string.IsNullOrWhiteSpace(screenKey))
        {
            return false;
        }

        if (!string.Equals(screenKey, ScreenKeys.SignIn, StringComparison.Ordinal) &&
            !_session.IsAuthenticated)
        {
            return false;
        }

        // The screen-level gate. An operator who holds none of the
        // permissions the screen requires is not shown the screen at all;
        // the refusal names the permission that is missing.
        if (!_permissions.CanOpen(screenKey))
        {
            SetRefusal(screenKey);

            return false;
        }

        // The gate did not refuse this navigation, so the refusal of an
        // earlier navigation is cleared. The screen is not opened when no
        // view is found for it, but the refusal is not kept either: the
        // refusal reports the verdict of the gate on the last navigation,
        // and not the refusal of any earlier navigation.
        SetRefusal(null);

        if (_viewLocator.Locate(screenKey) is not UserControl view)
        {
            return false;
        }

        if (_currentView?.DataContext is INavigationAware leaving)
        {
            leaving.OnNavigatedFrom();
        }

        _currentScreenKey = screenKey;
        _currentView = view;

        SetRefusal(null);

        if (view.DataContext is INavigationAware arriving)
        {
            arriving.OnNavigatedTo(parameter);
        }

        OnPropertyChanged(nameof(CurrentView));
        OnPropertyChanged(nameof(CurrentScreenKey));

        return true;
    }

    /// <summary>
    /// Records the refusal of a navigation, or forgets the last one.
    /// </summary>
    /// <param name="screenKey">
    /// The screen that was refused, or <see langword="null"/> when the
    /// navigation was not refused.
    /// </param>
    private void SetRefusal(string? screenKey)
    {
        if (string.Equals(_lastRefusedScreenKey, screenKey, StringComparison.Ordinal))
        {
            return;
        }

        _lastRefusedScreenKey = screenKey;

        OnPropertyChanged(nameof(LastRefusal));
    }

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}
