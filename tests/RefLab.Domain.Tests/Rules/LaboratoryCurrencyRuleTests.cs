using RefLab.Domain.Configuration;
using RefLab.Domain.Rules;

namespace RefLab.Domain.Tests.Rules;

/// <summary>
/// The rule that resolves the currency the laboratory bills in.
/// </summary>
public sealed class LaboratoryCurrencyRuleTests
{
    [Fact]
    public void The_configured_currency_is_the_effective_currency()
    {
        var settings = LaboratorySettings.Create();
        settings.SetDefaultCurrencyCode("usd");

        Assert.Equal("USD", LaboratoryCurrencyRule.Resolve(settings));
    }

    [Fact]
    public void An_unconfigured_installation_falls_back_to_the_documented_currency()
    {
        Assert.Equal(
            LaboratorySettings.FallbackCurrencyCode,
            LaboratoryCurrencyRule.Resolve(LaboratorySettings.Create()));
    }

    [Fact]
    public void An_installation_without_settings_falls_back_to_the_documented_currency()
    {
        Assert.Equal(
            LaboratorySettings.FallbackCurrencyCode,
            LaboratoryCurrencyRule.Resolve(null));
    }
}
