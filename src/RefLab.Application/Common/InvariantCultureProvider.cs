using System.Globalization;
using RefLab.Application.Abstractions;

namespace RefLab.Application.Common;

/// <summary>
/// The culture of an installation that has not chosen one.
/// </summary>
/// <remarks>
/// <para>
/// The provider writes the dates, the numbers and the amounts of a document
/// in the form the product has always used, which is the invariant form: the
/// dates are written year first, so that a date on a document reads the same
/// way whichever country reads it. The presentation layer replaces it with
/// the culture of the language the operator has chosen.
/// </para>
/// <para>
/// The culture is a copy of the invariant culture with the date form of the
/// product, because the invariant culture of the framework writes its short
/// date in the American form.
/// </para>
/// </remarks>
public sealed class InvariantCultureProvider : ICultureProvider
{
    private static readonly CultureInfo Default = Build();

    /// <inheritdoc />
    public CultureInfo Current => Default;

    /// <summary>
    /// The invariant culture with the date form of the product.
    /// </summary>
    private static CultureInfo Build()
    {
        var culture = (CultureInfo)CultureInfo.InvariantCulture.Clone();

        culture.DateTimeFormat.ShortDatePattern = "yyyy-MM-dd";

        return culture;
    }
}
