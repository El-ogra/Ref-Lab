using RefLab.Domain.Billing;
using RefLab.Domain.Enums;
using RefLab.Domain.Exceptions;
using RefLab.Domain.Patients;
using RefLab.Domain.Rules;
using RefLab.Domain.ValueObjects;

namespace RefLab.Domain.Tests.Rules;

/// <summary>
/// The outstanding balance of an order decides whether the visit may be
/// completed and how much may still be taken for it.
/// </summary>
public class OrderBalanceRuleTests
{
    private static readonly DateTimeOffset Moment = new(2026, 3, 1, 9, 0, 0, TimeSpan.Zero);

    private static PatientOrder CreateOrder(decimal? total = null, decimal? discounted = null)
    {
        var patient = Patient.Create("Patient One", Sex.Male, 30m, AgeUnit.Years);

        var order = PatientOrder.Create(patient.Id, Moment, "EGP", "lab.tech");

        if (total.HasValue || discounted.HasValue)
        {
            order.SetAmounts(
                Money.Create(total ?? 0m, "EGP"),
                Money.Create(discounted ?? total ?? 0m, "EGP"));
        }

        return order;
    }

    private static Payment Take(PatientOrder order, decimal amount, long number = 1) =>
        Payment.Create(order.Id, Moment, Money.Create(amount, "EGP"), number);

    [Fact]
    public void An_unpaid_order_is_due_its_total()
    {
        var order = CreateOrder(total: 300m);

        var outstanding = OrderBalanceRule.Outstanding(order, Array.Empty<Payment>());

        Assert.Equal(300m, outstanding.Amount);
        Assert.Equal("EGP", outstanding.CurrencyCode);
    }

    [Fact]
    public void The_discounted_total_is_the_amount_due()
    {
        var order = CreateOrder(total: 300m, discounted: 250m);

        var due = OrderBalanceRule.Due(order);

        Assert.Equal(250m, due.Amount);
    }

    [Fact]
    public void An_order_without_a_total_is_due_nothing()
    {
        var order = CreateOrder();

        var due = OrderBalanceRule.Due(order);

        Assert.Equal(0m, due.Amount);
        Assert.Equal("EGP", due.CurrencyCode);
    }

    [Fact]
    public void A_paid_order_has_nothing_outstanding()
    {
        var order = CreateOrder(total: 300m);

        var outstanding = OrderBalanceRule.Outstanding(order, new[] { Take(order, 300m) });

        Assert.Equal(0m, outstanding.Amount);
    }

    [Fact]
    public void A_partly_paid_order_owes_the_residue()
    {
        var order = CreateOrder(total: 300m);

        var outstanding = OrderBalanceRule.Outstanding(order, new[] { Take(order, 120m) });

        Assert.Equal(180m, outstanding.Amount);
    }

    [Fact]
    public void An_over_paid_order_has_no_negative_balance()
    {
        var order = CreateOrder(total: 300m);

        var outstanding = OrderBalanceRule.Outstanding(order, new[] { Take(order, 400m) });

        Assert.Equal(0m, outstanding.Amount);
    }

    [Fact]
    public void The_paid_amount_is_the_sum_of_the_payments()
    {
        var order = CreateOrder(total: 300m);

        var paid = OrderBalanceRule.Paid(
            order,
            new[] { Take(order, 120m, 1), Take(order, 80m, 2) });

        Assert.Equal(200m, paid.Amount);
    }

    [Fact]
    public void A_payment_below_the_balance_leaves_the_expected_residue()
    {
        var order = CreateOrder(total: 300m);

        var remaining = OrderBalanceRule.Remaining(
            order,
            Array.Empty<Payment>(),
            Money.Create(120m, "EGP"));

        Assert.Equal(180m, remaining.Amount);
    }

    [Fact]
    public void A_payment_equal_to_the_balance_leaves_nothing()
    {
        var order = CreateOrder(total: 300m);

        var remaining = OrderBalanceRule.Remaining(
            order,
            Array.Empty<Payment>(),
            Money.Create(300m, "EGP"));

        Assert.Equal(0m, remaining.Amount);
    }

    [Fact]
    public void A_payment_above_the_balance_is_refused()
    {
        var order = CreateOrder(total: 300m);

        var outstanding = OrderBalanceRule.Outstanding(order, Array.Empty<Payment>());

        var exception = Assert.Throws<InvalidPaymentException>(() =>
            OrderBalanceRule.EnsurePaymentWithinBalance(
                Money.Create(300.01m, "EGP"),
                outstanding));

        Assert.Contains("300", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void A_payment_equal_to_the_balance_is_accepted()
    {
        var order = CreateOrder(total: 300m);

        var outstanding = OrderBalanceRule.Outstanding(order, Array.Empty<Payment>());

        OrderBalanceRule.EnsurePaymentWithinBalance(Money.Create(300m, "EGP"), outstanding);
    }

    [Fact]
    public void A_payment_below_the_balance_is_accepted()
    {
        var order = CreateOrder(total: 300m);

        var outstanding = OrderBalanceRule.Outstanding(order, Array.Empty<Payment>());

        OrderBalanceRule.EnsurePaymentWithinBalance(Money.Create(299.99m, "EGP"), outstanding);
    }
}
