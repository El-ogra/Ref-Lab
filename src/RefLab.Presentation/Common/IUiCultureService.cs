using System.Globalization;
using RefLab.Application.Abstractions;

namespace RefLab.Presentation.Common;

/// <summary>
/// The culture the workstation operates in.
/// </summary>
/// <remarks>
/// <para>
/// The culture follows the language the operator has chosen, so that the
/// dates, the numbers and the amounts of the interface and of the documents
/// it prints are written in the form the laboratory operates them in.
/// </para>
/// <para>
/// The service is also the culture provider of the Application layer, so that
/// the documents the application composes are written in the same culture as
/// the interface around them.
/// </para>
/// </remarks>
public interface IUiCultureService : ICultureProvider
{
    /// <summary>The culture a language is written in.</summary>
    /// <param name="language">The language the interface is shown in.</param>
    /// <returns>The culture of the language.</returns>
    CultureInfo CultureOf(UiLanguage language);

    /// <summary>Makes a language the culture of the workstation.</summary>
    /// <param name="language">The language the interface is shown in.</param>
    void Apply(UiLanguage language);
}
