using System.Globalization;
using RefLab.Application.Abstractions;

namespace RefLab.Presentation.Common;

/// <summary>
/// The culture the workstation operates in, driven by the language.
/// </summary>
/// <remarks>
/// <para>
/// The English interface is written in the English culture and the Arabic
/// interface in the Arabic culture of the country the reference product
/// operates in. The choice is a decision of the workstation rather than of
/// the operating system of the machine: an operator who shows the interface
/// in Arabic expects the dates and the amounts of the laboratory to be read
/// in the same form as the captions around them.
/// </para>
/// <para>
/// The service also sets the culture of the thread it is called on, so that
/// the code that formats a value without naming a culture writes it in the
/// culture of the operator. The culture travels with the execution context,
/// so the background work of the application writes it as well.
/// </para>
/// </remarks>
public sealed class UiCultureService : IUiCultureService
{
    /// <summary>The name of the culture the English interface is written in.</summary>
    public const string EnglishCultureName = "en-US";

    /// <summary>The name of the culture the Arabic interface is written in.</summary>
    public const string ArabicCultureName = "ar-EG";

    /// <inheritdoc />
    public CultureInfo Current { get; private set; } = CultureInfo.GetCultureInfo(EnglishCultureName);

    /// <inheritdoc />
    public CultureInfo CultureOf(UiLanguage language) => language switch
    {
        UiLanguage.Arabic => CultureInfo.GetCultureInfo(ArabicCultureName),
        _ => CultureInfo.GetCultureInfo(EnglishCultureName),
    };

    /// <inheritdoc />
    public void Apply(UiLanguage language)
    {
        var culture = CultureOf(language);

        Current = culture;

        CultureInfo.CurrentCulture = culture;
        CultureInfo.CurrentUICulture = culture;
    }
}
