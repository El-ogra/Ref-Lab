using System.Windows;
using System.Windows.Markup;
using RefLab.Presentation.Common;
using RefLab.Presentation.ViewModels;

namespace RefLab.Presentation;

/// <summary>
/// The shell window of the application.
/// </summary>
/// <remarks>
/// <para>
/// The main window is the shell, not a screen. It owns the module toolbar, the
/// operator identity strip and the navigation region, and it shows one screen
/// at a time. The screens themselves are resolved from the dependency-injection
/// container by the navigation service.
/// </para>
/// <para>
/// The window is the root of the visual tree, so it is the element that
/// carries the direction of the layout. It is registered with the
/// layout-direction service on construction, which lays it out in the
/// language the operator has chosen.
/// </para>
/// </remarks>
public partial class MainWindow : Window
{
    private readonly IUiLanguageService _language;
    private readonly ILayoutDirectionService _direction;
    private readonly IUiCultureService _culture;

    /// <summary>Initialises a new instance.</summary>
    /// <param name="shellViewModel">The shell view model.</param>
    /// <param name="language">The service that owns the language of the interface.</param>
    /// <param name="direction">The service that lays the interface out.</param>
    /// <param name="culture">The service that carries the culture of the workstation.</param>
    public MainWindow(
        ShellViewModel shellViewModel,
        IUiLanguageService language,
        ILayoutDirectionService direction,
        IUiCultureService culture)
    {
        ArgumentNullException.ThrowIfNull(shellViewModel);
        ArgumentNullException.ThrowIfNull(language);
        ArgumentNullException.ThrowIfNull(direction);
        ArgumentNullException.ThrowIfNull(culture);

        InitializeComponent();

        DataContext = shellViewModel;

        _language = language;
        _direction = direction;
        _culture = culture;

        _language.LanguageChanged += OnLanguageChanged;

        ApplyChrome();
    }

    /// <summary>
    /// Applies the direction and the culture of the active language.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The window is the root of the visual tree, so it is the element that
    /// carries both the direction of the layout and the culture of the
    /// interface. Every screen inherits the direction from it, and every
    /// binding in it is converted in the culture of the language.
    /// </para>
    /// </remarks>
    private void ApplyChrome()
    {
        _direction.Apply(this, _language.Current);

        Language = XmlLanguage.GetLanguage(_culture.Current.Name);
    }

    private void OnLanguageChanged(object? sender, EventArgs e) => ApplyChrome();
}
