using System.Globalization;
using RefLab.Application.Abstractions;

namespace RefLab.Application.Tests.Fakes;

/// <summary>
/// A culture provider that always answers with the culture of the test.
/// </summary>
/// <remarks>
/// The provider stands in for the culture of the workstation, which the
/// presentation layer derives from the language the operator has chosen.
/// </remarks>
public sealed class FixedCultureProvider : ICultureProvider
{
    private readonly CultureInfo _culture;

    /// <summary>Initialises a new provider.</summary>
    /// <param name="culture">The culture the provider answers with.</param>
    public FixedCultureProvider(CultureInfo culture)
    {
        _culture = culture;
    }

    /// <inheritdoc />
    public CultureInfo Current => _culture;
}
