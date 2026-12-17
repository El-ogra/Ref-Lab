using RefLab.Application.Abstractions;
using RefLab.Application.Common;
using RefLab.Domain.Billing;
using RefLab.Domain.Configuration;
using RefLab.Domain.Patients;
using RefLab.Domain.Rules;

namespace RefLab.Application.Features.Billing;

/// <summary>
/// The settlement gate: the rule that refuses to print the result of an
/// order whose account is not settled.
/// </summary>
/// <remarks>
/// <para>
/// The reference system can refuse to deliver a result whose account has not
/// been settled. Ref Lab implements the refusal as a laboratory setting that
/// is <em>off</em> by default: a gate enabled by mistake stops the
/// laboratory printing, so the laboratory turns it on deliberately.
/// </para>
/// <para>
/// The gate is one rule, shared by every path that prints a clinical result,
/// so that the laboratory's decision is honoured in exactly one way.
/// </para>
/// </remarks>
internal static class SettlementGate
{
    /// <summary>
    /// Refuses the print when the laboratory requires settlement and the
    /// account of the order is not settled.
    /// </summary>
    /// <param name="db">The store the payments are read from.</param>
    /// <param name="order">The order the document carries.</param>
    /// <param name="settings">The laboratory settings.</param>
    /// <exception cref="ConflictException">
    /// The laboratory requires settlement and the account is not settled.
    /// </exception>
    public static void EnsureSettled(
        IAppDbContext db,
        PatientOrder order,
        LaboratorySettings? settings)
    {
        ArgumentNullException.ThrowIfNull(db);
        ArgumentNullException.ThrowIfNull(order);

        if (settings is null || !settings.IsSettlementRequiredForPrinting)
        {
            return;
        }

        var payments = db.Set<Payment>()
            .Where(payment => payment.OrderId == order.Id)
            .ToArray();

        var outstanding = OrderBalanceRule.Outstanding(order, payments);

        if (outstanding.Amount > 0m)
        {
            throw new ConflictException(
                "The laboratory requires the account to be settled before the result is printed. "
                + $"The outstanding balance of this order is {outstanding.Amount} {outstanding.CurrencyCode}.");
        }
    }
}
