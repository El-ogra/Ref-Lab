using RefLab.Domain.Exceptions;
using RefLab.Domain.Rules;
using RefLab.Domain.ValueObjects;

namespace RefLab.Domain.Tests.Rules;

/// <summary>
/// The rule that governs the discount granted on an account.
/// </summary>
public sealed class DiscountRuleTests
{
    [Fact]
    public void A_discount_below_the_ceiling_is_accepted()
    {
        DiscountRule.EnsureWithinCeiling(Percentage.Create(10m), 20m);
    }

    [Fact]
    public void A_discount_equal_to_the_ceiling_is_accepted()
    {
        DiscountRule.EnsureWithinCeiling(Percentage.Create(20m), 20m);
    }

    [Fact]
    public void A_discount_above_the_ceiling_is_refused()
    {
        var exception = Assert.Throws<InvalidPaymentException>(() =>
            DiscountRule.EnsureWithinCeiling(Percentage.Create(25m), 20m, "lab.tech"));

        Assert.Contains("20", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void An_operator_without_a_ceiling_may_grant_any_discount()
    {
        DiscountRule.EnsureWithinCeiling(Percentage.Create(100m), null);
    }

    [Fact]
    public void A_negative_discount_cannot_be_built()
    {
        // The percentage itself refuses the value, so the rule never has to
        // see one. The refusal belongs to the value object.
        Assert.Throws<InvalidPercentageException>(() => Percentage.Create(-1m));
    }
}
