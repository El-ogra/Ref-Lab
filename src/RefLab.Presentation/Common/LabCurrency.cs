namespace RefLab.Presentation.Common;

/// <summary>
/// The laboratory's currency.
/// </summary>
/// <remarks>
/// <para>
/// The project owner fixed the laboratory currency as <c>EGP</c>. The
/// <see cref="RefLab.Domain.ValueObjects.Money"/> value object requires an
/// ISO 4217 currency code and deliberately has no default, so the currency is
/// a configuration decision that the owner makes rather than a value this
/// layer may invent. This constant is the single place in the presentation
/// layer where that decision is expressed.
/// </para>
/// <para>
/// The constant is used only to <em>supply</em> the currency to the Application
/// layer when a command requires one. Money is never formatted from this
/// constant: the display of an amount always uses the
/// <c>CurrencyCode</c> that the Application layer returns on the DTO, so that
/// the value shown is the value the domain actually stored.
/// </para>
/// </remarks>
public static class LabCurrency
{
    /// <summary>
    /// The ISO 4217 code an installation falls back to when it has not chosen
    /// a currency of its own.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The currency of the laboratory is a setting of the laboratory: it is
    /// read from the laboratory settings and the operator changes it on the
    /// laboratory settings screen. This constant is only the fallback for an
    /// installation that carries the catalogue of the reference system without
    /// having configured a currency, because the orders it already holds are in
    /// that currency.
    /// </para>
    /// </remarks>
    public const string Code = "EGP";
}
