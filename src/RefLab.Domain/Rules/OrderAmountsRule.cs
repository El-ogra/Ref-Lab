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
    /// The amount the discount took off the gross total of an order.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The discount is what the discount took off the gross total, and it is
    /// computed from the gross total and from the net the order is worth.
    /// It is <b>never</b> computed from the commission base: the commission
    /// belongs to the referring party, and a figure that belongs to the
    /// referring party has no place in the money the patient is shown.
    /// </para>
    /// <para>
    /// The net the order is worth carries the extra charge the cash desk
    /// added to the account, and an extra charge is not a discount. The
    /// charge is therefore taken out of the net before the discount is
    /// computed, so that the discount is the discount and the charge is the
    /// charge.
    /// </para>
    /// </remarks>
    /// <param name="gross">The gross total, before the discount.</param>
    /// <param name="net">
    /// The net the order is worth, when the order carries one. An order that
    /// carries no net has not been discounted, and its discount is nothing.
    /// </param>
    /// <param name="extraCharge">The extra charge added to the account.</param>
    /// <returns>The amount the discount took off the gross total.</returns>
    public static decimal DiscountAmount(decimal gross, decimal? net, decimal extraCharge)
    {
        if (net is null)
        {
            return 0m;
        }

        var discounted = net.Value - extraCharge;

        return discounted >= gross ? 0m : gross - discounted;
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
