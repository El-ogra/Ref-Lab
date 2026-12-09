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
/// The service keeps a small history so that the shell can return to the
/// previous screen. The current view is published as a notifying property so
/// that the shell's navigation region binds to it directly.
/// </remarks>
public sealed class NavigationService : INavigationService
{
    private readonly IViewLocator _viewLocator;
    private readonly OperatorSession _session;
    private readonly List<(string ScreenKey, object? Parameter)> _history = new();
    private UserControl? _currentView;
    private string? _currentScreenKey;

    /// <summary>Initialises a new navigation service.</summary>
    public NavigationService(IViewLocator viewLocator, OperatorSession session)
    {
        _viewLocator = viewLocator ?? throw new ArgumentNullException(nameof(viewLocator));
        _session = session ?? throw new ArgumentNullException(nameof(session));
    }

    /// <inheritdoc />
    public event PropertyChangedEventHandler? PropertyChanged;

    /// <inheritdoc />
    public object? CurrentView => _currentView;

    /// <inheritdoc />
    public string? CurrentScreenKey => _currentScreenKey;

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

        if (view.DataContext is INavigationAware arriving)
        {
            arriving.OnNavigatedTo(parameter);
        }

        OnPropertyChanged(nameof(CurrentView));
        OnPropertyChanged(nameof(CurrentScreenKey));

        return true;
    }

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}
