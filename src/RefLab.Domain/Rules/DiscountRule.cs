using RefLab.Domain.Exceptions;
using RefLab.Domain.ValueObjects;

namespace RefLab.Domain.Rules;

/// <summary>
/// The rules that govern the discount granted on an account.
/// </summary>
/// <remarks>
/// <para>
/// The laboratory may grant a discount on an account, and every operator may
/// be given a ceiling above which that operator may not go. The ceiling is a
/// policy of the laboratory and not a constant of the product: an operator
/// with no ceiling may grant any discount the domain accepts.
/// </para>
/// <para>
/// The rule lives in the domain, so that every path that sets a discount
/// refuses the same over-discount.
/// </para>
/// </remarks>
public static class DiscountRule
{
    /// <summary>
    /// Refuses a discount that is above the ceiling of the operator.
    /// </summary>
    /// <param name="discount">The discount being granted.</param>
    /// <param name="ceilingPercent">
    /// The highest discount the operator may grant, when the laboratory has
    /// set one.
    /// </param>
    /// <param name="operatorName">
    /// The name of the operator, for the refusal message.
    /// </param>
    /// <exception cref="InvalidPaymentException">
    /// The discount is negative or is above the ceiling.
    /// </exception>
    public static void EnsureWithinCeiling(
        Percentage discount,
        decimal? ceilingPercent,
        string? operatorName = null)
    {
        ArgumentNullException.ThrowIfNull(discount);

        if (discount.Value < 0m)
        {
            throw new InvalidPaymentException("A discount cannot be negative.");
        }

        if (ceilingPercent is null)
        {
            return;
        }

        if (discount.Value > ceilingPercent.Value)
        {
            var who = string.IsNullOrWhiteSpace(operatorName) ? "the operator" : operatorName;

            throw new InvalidPaymentException(
                $"A discount of {discount.Value}% is above the maximum of {ceilingPercent.Value}% that {who} may grant.");
        }
    }
}
