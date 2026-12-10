using RefLab.Domain.Billing;
using RefLab.Domain.Exceptions;
using RefLab.Domain.Patients;
using RefLab.Domain.ValueObjects;

namespace RefLab.Domain.Rules;

/// <summary>
/// Computes what a patient order still owes, and refuses a payment that
/// exceeds what is due.
/// </summary>
/// <remarks>
/// <para>
/// The laboratory settles an account at the hand-over desk: the order carries
/// the amount the visit is worth, and the payments recorded against it are the
/// money that was actually taken. What stands between the two is the
/// outstanding balance, and it is the rule that decides whether an order may
/// be completed and how much may still be taken for it.
/// </para>
/// <para>
/// The amount due is the order total <em>after</em> the discount, because
/// that is what the patient owes; the undiscounted total is only the basis
/// the discount is computed from. An order that carries no recorded total is
/// due nothing.
/// </para>
/// <para>
/// The rule lives in the domain, so that the cash desk, the hand-over desk
/// and every future amendment path read the balance in exactly one way.
/// </para>
/// </remarks>
public static class OrderBalanceRule
{
    /// <summary>
    /// The amount the order is due.
    /// </summary>
    /// <param name="order">The order.</param>
    /// <returns>
    /// The discounted total when the order carries one, the plain total
    /// otherwise, and nothing at all when the order carries neither.
    /// </returns>
    public static Money Due(PatientOrder order)
    {
        ArgumentNullException.ThrowIfNull(order);

        var total = order.TotalPriceAfterDiscount ?? order.TotalPrice;

        return total ?? Money.Zero(order.CurrencyCode);
    }

    /// <summary>
    /// The amount that has already been paid against the order.
    /// </summary>
    /// <param name="order">The order the payments settle.</param>
    /// <param name="payments">The payments recorded against the order.</param>
    /// <returns>The sum of the payments.</returns>
    /// <exception cref="CurrencyMismatchException">
    /// A payment was taken in a currency other than the currency of the order.
    /// </exception>
    public static Money Paid(PatientOrder order, IEnumerable<Payment> payments)
    {
        ArgumentNullException.ThrowIfNull(order);
        ArgumentNullException.ThrowIfNull(payments);

        var paid = Money.Zero(order.CurrencyCode);

        foreach (var payment in payments)
        {
            ArgumentNullException.ThrowIfNull(payment);

            paid += payment.Amount;
        }

        return paid;
    }

    /// <summary>
    /// The amount still outstanding on the order.
    /// </summary>
    /// <param name="order">The order.</param>
    /// <param name="payments">The payments recorded against the order.</param>
    /// <returns>
    /// What the patient still owes. The residue is never negative: an order
    /// that was over-paid has a balance of nothing, not a credit — the
    /// laboratory refuses an over-payment rather than recording it.
    /// </returns>
    public static Money Outstanding(PatientOrder order, IEnumerable<Payment> payments)
    {
        var due = Due(order);
        var paid = Paid(order, payments);

        return due > paid ? due - paid : Money.Zero(due.CurrencyCode);
    }

    /// <summary>
    /// The balance that remains when the given payment is taken.
    /// </summary>
    /// <param name="order">The order.</param>
    /// <param name="payments">The payments recorded against the order.</param>
    /// <param name="payment">The payment that is about to be taken.</param>
    /// <returns>
    /// What would still be outstanding after the payment. The residue is never
    /// negative, so a payment that exceeds the balance yields a balance of
    /// nothing.
    /// </returns>
    public static Money Remaining(
        PatientOrder order,
        IEnumerable<Payment> payments,
        Money payment)
    {
        ArgumentNullException.ThrowIfNull(payment);

        var outstanding = Outstanding(order, payments);

        return outstanding > payment
            ? outstanding - payment
            : Money.Zero(outstanding.CurrencyCode);
    }

    /// <summary>
    /// Refuses a payment that exceeds the outstanding balance of the order.
    /// </summary>
    /// <remarks>
    /// The refusal is the documented default: the laboratory refuses an
    /// over-payment rather than recording it as a credit, so that the balance
    /// of an order always means what it says.
    /// </remarks>
    /// <param name="payment">The amount that is about to be taken.</param>
    /// <param name="outstanding">The outstanding balance of the order.</param>
    /// <exception cref="InvalidPaymentException">
    /// The payment exceeds the outstanding balance.
    /// </exception>
    public static void EnsurePaymentWithinBalance(Money payment, Money outstanding)
    {
        ArgumentNullException.ThrowIfNull(payment);
        ArgumentNullException.ThrowIfNull(outstanding);

        if (payment > outstanding)
        {
            throw new InvalidPaymentException(
                $"A payment of {payment.Amount} {payment.CurrencyCode} exceeds the outstanding balance "
                + $"of {outstanding.Amount} {outstanding.CurrencyCode}. The payment is refused.");
        }
    }
}
