namespace RefLab.Presentation.Common;

/// <summary>
/// The language the interface is shown in.
/// </summary>
/// <remarks>
/// <para>
/// The service owns the language of the workstation. It swaps the language
/// dictionary of the application, which is what makes every text of the
/// interface that is bound to a resource change with it, and it raises the
/// change so that a view model can react.
/// </para>
/// </remarks>
public interface IUiLanguageService
{
    /// <summary>The language the interface is shown in.</summary>
    UiLanguage Current { get; }

    /// <summary>Raised after the language has changed.</summary>
    event EventHandler? LanguageChanged;

    /// <summary>Shows the interface in the given language.</summary>
    /// <param name="language">The language to show the interface in.</param>
    void SetLanguage(UiLanguage language);
}
