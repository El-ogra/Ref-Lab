using RefLab.Domain.Billing;
using RefLab.Domain.Rules;

namespace RefLab.Domain.Tests.Billing;

/// <summary>
/// The rule that resolves the price of a test for an order.
/// </summary>
public sealed class PriceResolverTests
{
    [Fact]
    public void A_contracted_analyte_is_charged_from_the_price_list()
    {
        var list = new[] { PriceList.Create(1, "Hgb", "Clinic One", 120m) };

        var resolved = PriceResolver.Resolve(150m, "Hgb", "Clinic One", list);

        Assert.Equal(120m, resolved.Amount);
        Assert.True(resolved.IsFromPriceList);
        Assert.Equal("Clinic One", resolved.PriceMethod);
    }

    [Fact]
    public void An_analyte_the_list_does_not_carry_falls_back_to_the_catalogue_price()
    {
        var list = new[] { PriceList.Create(1, "Hgb", "Clinic One", 120m) };

        var resolved = PriceResolver.Resolve(150m, "Glucose", "Clinic One", list);

        Assert.Equal(150m, resolved.Amount);
        Assert.False(resolved.IsFromPriceList);
        Assert.Equal(PriceResolver.CataloguePriceMethod, resolved.PriceMethod);
    }

    [Fact]
    public void An_order_without_a_price_list_is_charged_the_catalogue_price()
    {
        var resolved = PriceResolver.Resolve(150m, "Hgb", null, Array.Empty<PriceList>());

        Assert.Equal(150m, resolved.Amount);
        Assert.False(resolved.IsFromPriceList);
    }

    [Fact]
    public void The_analyte_and_the_list_are_matched_without_regard_to_case()
    {
        var list = new[] { PriceList.Create(1, "hgb", "clinic one", 120m) };

        var resolved = PriceResolver.Resolve(150m, "HGB", "CLINIC ONE", list);

        Assert.Equal(120m, resolved.Amount);
        Assert.True(resolved.IsFromPriceList);
    }

    [Fact]
    public void A_line_of_another_list_does_not_price_the_analyte()
    {
        var list = new[] { PriceList.Create(1, "Hgb", "Clinic Two", 90m) };

        var resolved = PriceResolver.Resolve(150m, "Hgb", "Clinic One", list);

        Assert.Equal(150m, resolved.Amount);
    }
}
