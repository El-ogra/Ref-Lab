using System.Windows;

namespace RefLab.Presentation.Common;

/// <summary>
/// The language service of the workstation.
/// </summary>
/// <remarks>
/// <para>
/// The application holds one language dictionary at a time. The English
/// dictionary is the base and is always merged; the Arabic dictionary is an
/// overlay that is merged on top of it while the interface is shown in
/// Arabic, so that a key the Arabic dictionary does not carry keeps the
/// English text rather than losing its caption.
/// </para>
/// <para>
/// Merging and unmerging the overlay makes the application re-resolve every
/// text that is bound to a resource, so the whole interface changes with the
/// language. Nothing else is touched: the controls, their positions and their
/// sizes are the same in both languages, and the clinical data is not part of
/// the dictionaries at all.
/// </para>
/// <para>
/// The language also carries the culture of the workstation and the direction
/// of the layout. The service hands the chosen language to the culture
/// service, which writes the dates, the numbers and the amounts of the
/// laboratory in that form, and the window that carries the direction lays
/// the interface out right to left in Arabic and left to right in English.
/// </para>
/// </remarks>
public sealed class UiLanguageService : IUiLanguageService
{
    /// <summary>The address of the Arabic language dictionary.</summary>
    public const string ArabicDictionaryAddress =
        "pack://application:,,,/RefLab.Presentation;component/Resources/Strings.ar.xaml";

    private readonly IUiCultureService _culture;

    private ResourceDictionary? _arabic;

    /// <summary>Initialises a new language service.</summary>
    /// <param name="culture">The service that carries the culture of the workstation.</param>
    public UiLanguageService(IUiCultureService culture)
    {
        _culture = culture ?? throw new ArgumentNullException(nameof(culture));
    }

    /// <inheritdoc />
    public UiLanguage Current { get; private set; } = UiLanguage.English;

    /// <inheritdoc />
    public event EventHandler? LanguageChanged;

    /// <inheritdoc />
    public void SetLanguage(UiLanguage language)
    {
        if (Current == language)
        {
            return;
        }

        var resources = System.Windows.Application.Current?.Resources;

        if (resources is not null)
        {
            var merged = resources.MergedDictionaries;

            var index = _arabic is null ? -1 : merged.IndexOf(_arabic);

            if (language == UiLanguage.Arabic)
            {
                if (index < 0)
                {
                    var overlay = new ResourceDictionary
                    {
                        Source = new Uri(ArabicDictionaryAddress, UriKind.Absolute)
                    };

                    merged.Add(overlay);

                    _arabic = overlay;
                }
            }
            else if (index >= 0)
            {
                merged.RemoveAt(index);

                _arabic = null;
            }
        }

        Current = language;

        // The language carries the culture of the workstation with it: the
        // dates, the numbers and the amounts are written in the form of the
        // language the operator has chosen, and the interface reverses the
        // moment the operator chooses.
        _culture.Apply(language);

        LanguageChanged?.Invoke(this, EventArgs.Empty);
    }
}
