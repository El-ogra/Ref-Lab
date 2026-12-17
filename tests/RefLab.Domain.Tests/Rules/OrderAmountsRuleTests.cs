using RefLab.Domain.Billing;
using RefLab.Domain.Patients;
using RefLab.Domain.Rules;
using RefLab.Domain.ValueObjects;

namespace RefLab.Domain.Tests.Rules;

/// <summary>
/// The rule that computes the amounts of an order.
/// </summary>
public sealed class OrderAmountsRuleTests
{
    [Fact]
    public void An_order_without_a_discount_is_worth_its_gross_total()
    {
        var order = OrderOf(150m);

        var amounts = OrderAmountsRule.Compute(order);

        Assert.Equal(150m, amounts.TotalPrice.Amount);
        Assert.Equal(150m, amounts.TotalPriceAfterDiscount.Amount);
        Assert.Equal(150m, amounts.CommissionBaseAmount.Amount);
    }

    [Fact]
    public void A_discount_is_taken_off_the_total()
    {
        var order = OrderOf(200m);
        order.SetAmounts(null, null, null, Percentage.Create(10m));

        var amounts = OrderAmountsRule.Compute(order);

        Assert.Equal(200m, amounts.TotalPrice.Amount);
        Assert.Equal(180m, amounts.TotalPriceAfterDiscount.Amount);
        Assert.Equal(180m, amounts.CommissionBaseAmount.Amount);
    }

    [Fact]
    public void The_extra_charge_is_added_to_the_amount_the_order_is_worth()
    {
        var order = OrderOf(200m);
        order.SetAmounts(null, null, null, Percentage.Create(10m));
        order.SetAdditiveCharge(Money.Create(25m, "EGP"), "Urgent");

        var amounts = OrderAmountsRule.Compute(order);

        Assert.Equal(180m, amounts.CommissionBaseAmount.Amount);
        Assert.Equal(205m, amounts.TotalPriceAfterDiscount.Amount);
    }

    [Fact]
    public void The_extra_charge_is_not_part_of_the_commission_base()
    {
        var order = OrderOf(200m);
        order.SetAdditiveCharge(Money.Create(25m, "EGP"));

        var amounts = OrderAmountsRule.Compute(order, Percentage.Create(10m));

        Assert.Equal(200m, amounts.CommissionBaseAmount.Amount);
        Assert.Equal(20m, amounts.CommissionAmount!.Amount);
    }

    [Fact]
    public void The_commission_is_computed_over_the_discounted_total()
    {
        var order = OrderOf(200m);
        order.SetAmounts(null, null, null, Percentage.Create(10m));

        var amounts = OrderAmountsRule.Compute(order, Percentage.Create(10m));

        Assert.Equal(18m, amounts.CommissionAmount!.Amount);
    }

    [Fact]
    public void An_order_without_a_party_earns_no_commission()
    {
        var order = OrderOf(200m);

        var amounts = OrderAmountsRule.Compute(order);

        Assert.Null(amounts.CommissionAmount);
    }

    [Fact]
    public void Applying_the_amounts_writes_them_onto_the_order()
    {
        var order = OrderOf(200m);
        order.SetAmounts(null, null, null, Percentage.Create(10m));

        OrderAmountsRule.Apply(order, Percentage.Create(10m));

        Assert.Equal(200m, order.TotalPrice!.Amount);
        Assert.Equal(180m, order.TotalPriceAfterDiscount!.Amount);
        Assert.Equal(180m, order.CommissionBaseAmount!.Amount);
        Assert.Equal(18m, order.CommissionAmount!.Amount);
    }

    [Fact]
    public void The_totals_of_an_order_that_carries_no_test_are_zero()
    {
        var patient = Patient.Create("A Patient", RefLab.Domain.Enums.Sex.Male);
        var order = PatientOrder.Create(patient.Id, DateTimeOffset.UtcNow, "EGP", "lab.tech");

        var amounts = OrderAmountsRule.Compute(order);

        Assert.Equal(0m, amounts.TotalPrice.Amount);
    }

    private static PatientOrder OrderOf(decimal price)
    {
        var patient = Patient.Create("A Patient", RefLab.Domain.Enums.Sex.Male);
        var order = PatientOrder.Create(patient.Id, DateTimeOffset.UtcNow, "EGP", "lab.tech");

        var test = OrderTest.Create(order.Id, 56, "Hgb", 11, DateTimeOffset.UtcNow, "lab.tech");

        test.SetPrice(Money.Create(price, "EGP"), DateTimeOffset.UtcNow, "lab.tech");

        order.AddTest(test);

        return order;
    }
}
