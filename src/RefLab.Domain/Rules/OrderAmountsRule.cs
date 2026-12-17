using RefLab.Domain.Billing;
using RefLab.Domain.Patients;
using RefLab.Domain.ValueObjects;

namespace RefLab.Domain.Rules;

/// <summary>
/// The amounts of an order, as computed from the prices of its tests.
/// </summary>
/// <param name="TotalPrice">The gross total, before the discount.</param>
/// <param name="TotalPriceAfterDiscount">
/// The amount the order is worth: the discounted total plus the extra charge.
/// </param>
/// <param name="CommissionBaseAmount">
/// The amount the referring party's commission is earned on.
/// </param>
/// <param name="CommissionAmount">
/// The commission earned, when the referring party carries a rate.
/// </param>
public sealed record OrderAmounts(
    Money TotalPrice,
    Money TotalPriceAfterDiscount,
    Money CommissionBaseAmount,
    Money? CommissionAmount);

/// <summary>
/// Computes the amounts of an order.
/// </summary>
/// <remarks>
/// <para>
/// The totals of an order are a property of the tests it carries, of the
/// discount granted on the account and of the extra charge added to it. The
/// computation therefore belongs to the domain, so that the ordering path,
/// the discount path and the extra-charge path all produce the same figures
/// and cannot drift apart.
/// </para>
/// <para>
/// The definitions are these:
/// </para>
/// <list type="bullet">
/// <item>
/// <description>
/// The <b>gross total</b> is the sum of the prices of the tests.
/// </description>
/// </item>
/// <item>
/// <description>
/// The <b>discounted total</b> is the gross total less the discount granted.
/// </description>
/// </item>
/// <item>
/// <description>
/// The <b>commission base</b> is the discounted total. The extra charge is
/// not part of it: the extra charge is collected from the patient and is not
/// earned by the referring party.
/// </description>
/// </item>
/// <item>
/// <description>
/// The <b>amount the order is worth</b> is the discounted total plus the
/// extra charge.
/// </description>
/// </item>
/// </list>
/// </remarks>
public static class OrderAmountsRule
{
    /// <summary>
    /// Computes the amounts of an order.
    /// </summary>
    /// <param name="order">The order.</param>
    /// <param name="commissionRate">
    /// The commission rate of the referring party, when the order has one.
    /// </param>
    /// <returns>The amounts of the order.</returns>
    public static OrderAmounts Compute(PatientOrder order, Percentage? commissionRate = null)
    {
        ArgumentNullException.ThrowIfNull(order);

        var currency = order.CurrencyCode;

        var total = Money.Create(
            order.Tests.Sum(test => test.Price?.Amount ?? 0m),
            currency);

        var discount = order.Discount;

        var discounted = discount is null
            ? total
            : Money.Create(
                Math.Max(0m, total.Amount - discount.Apply(total.Amount)),
                currency);

        var charge = order.AdditiveCharge?.Amount ?? 0m;

        var amountDue = Money.Create(discounted.Amount + charge, currency);

        var commission = commissionRate is null
            ? null
            : CommissionCalculator.Calculate(commissionRate, discounted);

        return new OrderAmounts(total, amountDue, discounted, commission);
    }

    /// <summary>
    /// Computes the amounts of an order and writes them onto it.
    /// </summary>
    /// <param name="order">The order.</param>
    /// <param name="commissionRate">
    /// The commission rate of the referring party, when the order has one.
    /// </param>
    /// <returns>The amounts of the order.</returns>
    public static OrderAmounts Apply(PatientOrder order, Percentage? commissionRate = null)
    {
        ArgumentNullException.ThrowIfNull(order);

        var amounts = Compute(order, commissionRate);

        order.SetAmounts(
            amounts.TotalPrice,
            amounts.TotalPriceAfterDiscount,
            amounts.CommissionBaseAmount,
            order.Discount,
            order.Discount100);

        order.SetCommissionAmount(amounts.CommissionAmount);

        return amounts;
    }
}
