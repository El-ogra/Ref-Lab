using System.ComponentModel;
using System.Windows;
using System.Windows.Markup;
using Microsoft.Extensions.DependencyInjection;
using RefLab.Presentation.Common;
using RefLab.Presentation.Navigation;
using RefLab.Presentation.Views;

namespace RefLab.Presentation;

public partial class SignInWindow : Window
{
    private readonly IServiceProvider _services;
    private readonly INavigationService _navigation;
    private readonly IUiLanguageService _language;
    private readonly ILayoutDirectionService _direction;
    private readonly IUiCultureService _culture;
    private bool _transitioned;

    public SignInWindow(
        SignInView signInView,
        IServiceProvider services,
        INavigationService navigation,
        IUiLanguageService language,
        ILayoutDirectionService direction,
        IUiCultureService culture)
    {
        ArgumentNullException.ThrowIfNull(signInView);
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(navigation);
        ArgumentNullException.ThrowIfNull(language);
        ArgumentNullException.ThrowIfNull(direction);
        ArgumentNullException.ThrowIfNull(culture);

        InitializeComponent();

        Content = signInView;
        _services = services;
        _navigation = navigation;
        _language = language;
        _direction = direction;
        _culture = culture;

        // The sign-in window is a root of its own while it is on the screen,
        // so it carries the direction of the layout and the culture of the
        // interface as well.
        _language.LanguageChanged += OnLanguageChanged;

        ApplyChrome();

        _navigation.PropertyChanged += OnNavigationChanged;
        Closed += OnClosed;
    }

    private void ApplyChrome()
    {
        _direction.Apply(this, _language.Current);

        Language = XmlLanguage.GetLanguage(_culture.Current.Name);
    }

    private void OnLanguageChanged(object? sender, EventArgs e) => ApplyChrome();

    private void OnNavigationChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (_transitioned)
        {
            return;
        }

        if (!string.Equals(e.PropertyName, nameof(INavigationService.CurrentScreenKey), StringComparison.Ordinal))
        {
            return;
        }

        if (!string.Equals(_navigation.CurrentScreenKey, ScreenKeys.PatientWork, StringComparison.Ordinal))
        {
            return;
        }

        _transitioned = true;

        Dispatcher.Invoke(() =>
        {
            var mainWindow = _services.GetRequiredService<MainWindow>();
            System.Windows.Application.Current.MainWindow = mainWindow;
            mainWindow.Show();
            Close();
        });
    }

    private void OnClosed(object? sender, EventArgs e)
    {
        _navigation.PropertyChanged -= OnNavigationChanged;
    }
}