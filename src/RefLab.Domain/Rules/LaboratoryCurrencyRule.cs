using RefLab.Domain.Configuration;

namespace RefLab.Domain.Rules;

/// <summary>
/// Resolves the currency the laboratory bills in.
/// </summary>
/// <remarks>
/// <para>
/// The currency is a setting of the laboratory, not a constant of the
/// product. This rule is the single place that resolves the effective
/// currency, so that the order, the stock take and the printed document can
/// never disagree about it.
/// </para>
/// <para>
/// The fallback is the currency the reference catalogue is priced in. An
/// installation that carries that catalogue without configuring a currency
/// of its own keeps the currency its existing orders are already in.
/// </para>
/// </remarks>
public static class LaboratoryCurrencyRule
{
    /// <summary>
    /// Resolves the effective currency of the laboratory.
    /// </summary>
    /// <param name="settings">
    /// The laboratory settings, when the laboratory has configured any.
    /// </param>
    /// <returns>The currency code the laboratory bills in.</returns>
    public static string Resolve(LaboratorySettings? settings)
    {
        if (settings is null || string.IsNullOrWhiteSpace(settings.DefaultCurrencyCode))
        {
            return LaboratorySettings.FallbackCurrencyCode;
        }

        return settings.DefaultCurrencyCode;
    }
}
