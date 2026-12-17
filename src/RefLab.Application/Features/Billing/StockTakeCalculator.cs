using RefLab.Domain.Billing;
using RefLab.Domain.Patients;
using RefLab.Domain.Rules;
using RefLab.Domain.SendOut;

namespace RefLab.Application.Features.Billing;

/// <summary>
/// Computes the figures of a stock take.
/// </summary>
/// <remarks>
/// <para>
/// The figures are defined once, here, so that every shape of the stock take
/// reports the same numbers in the same way. The definitions are:
/// </para>
/// <list type="bullet">
/// <item>
/// <description>
/// The <b>total of the samples</b> is the sum of the amounts the orders in
/// the scope are worth.
/// </description>
/// </item>
/// <item>
/// <description>
/// The <b>discounts</b> are the value that the discounts granted on those
/// orders took off.
/// </description>
/// </item>
/// <item>
/// <description>
/// The <b>collected</b> amount is the money that was actually taken.
/// </description>
/// </item>
/// <item>
/// <description>
/// The <b>not collected</b> amount is what the orders in the scope are still
/// worth and have not been paid for.
/// </description>
/// </item>
/// <item>
/// <description>
/// The <b>till</b> is the money that was collected and is available at the
/// cash desk.
/// </description>
/// </item>
/// <item>
/// <description>
/// The <b>net profit</b> is what the laboratory keeps after the commission
/// owed to the referring parties is deducted from what was collected.
/// </description>
/// </item>
/// </list>
/// </remarks>
internal static class StockTakeCalculator
{
    /// <summary>
    /// Computes the figures of a stock take.
    /// </summary>
    /// <param name="from">The start of the period.</param>
    /// <param name="to">The end of the period.</param>
    /// <param name="shape">The shape of the report.</param>
    /// <param name="orders">The orders in the scope.</param>
    /// <param name="tests">The requested tests of the orders in the scope.</param>
    /// <param name="payments">The payments in the scope.</param>
    /// <param name="parties">The referring parties of the laboratory.</param>
    /// <param name="sendOutRequests">The send-out requests of the laboratory.</param>
    /// <param name="referringPartyCode">The referring party the report is scoped to.</param>
    /// <param name="treatingPhysicianCode">The treating physician the report is scoped to.</param>
    /// <param name="operatorName">The operator the report is scoped to.</param>
    /// <param name="currencyCode">The currency the figures are reported in.</param>
    public static StockTakeDto Compute(
        DateTimeOffset from,
        DateTimeOffset to,
        StockTakeShape shape,
        IReadOnlyList<PatientOrder> orders,
        IReadOnlyList<OrderTest> tests,
        IReadOnlyList<Payment> payments,
        IReadOnlyList<ReferringParty> parties,
        IReadOnlyList<SendOutRequest> sendOutRequests,
        string? referringPartyCode,
        string? treatingPhysicianCode,
        string? operatorName,
        string currencyCode)
    {
        var total = orders.Sum(order => order.TotalPriceAfterDiscount?.Amount ?? 0m);

        var discounts = orders.Sum(order =>
        {
            var gross = order.TotalPrice?.Amount ?? 0m;
            var baseAmount = order.CommissionBaseAmount?.Amount ?? gross;

            return gross - baseAmount;
        });

        var collected = payments.Sum(payment => payment.Amount.Amount);

        var commission = CommissionOf(orders, parties);

        var notCollected = Math.Max(0m, total - collected);

        var netProfit = collected - commission;

        var sendOutTests = SendOutTestsOf(tests, sendOutRequests);

        var sendOutCost = sendOutTests.Sum(pair => pair.Request.OutPrice ?? 0m);

        var sendOutCharged = sendOutTests.Sum(pair => pair.Test.Price?.Amount ?? 0m);

        return new StockTakeDto(
            from,
            to,
            referringPartyCode,
            treatingPhysicianCode,
            orders.Count,
            collected,
            total,
            commission,
            currencyCode,
            discounts,
            collected,
            notCollected,
            collected,
            netProfit,
            shape,
            operatorName,
            sendOutTests.Count,
            sendOutCost,
            sendOutCharged);
    }

    /// <summary>
    /// The commission earned by the parties on the orders in the scope.
    /// </summary>
    /// <remarks>
    /// The recorded commission of the order is the authority: it is the figure
    /// the laboratory has on record. An order that carries no recorded
    /// commission — an order that was priced before the commission was
    /// recorded — is computed from the party's rate over its commission base,
    /// so that the stock take of an existing installation is not empty.
    /// </remarks>
    private static decimal CommissionOf(
        IReadOnlyList<PatientOrder> orders,
        IReadOnlyList<ReferringParty> parties)
    {
        var commission = 0m;

        foreach (var order in orders)
        {
            if (order.CommissionAmount is not null)
            {
                commission += order.CommissionAmount.Amount;
                continue;
            }

            if (order.ReferringPartyId is not { } partyId || order.CommissionBaseAmount is null)
            {
                continue;
            }

            var party = parties.FirstOrDefault(candidate => candidate.Id == partyId);

            if (party?.CommissionRate is null)
            {
                continue;
            }

            commission += CommissionCalculator
                .Calculate(party.CommissionRate, order.CommissionBaseAmount)
                .Amount;
        }

        return commission;
    }

    private static List<(SendOutRequest Request, OrderTest Test)> SendOutTestsOf(
        IReadOnlyList<OrderTest> tests,
        IReadOnlyList<SendOutRequest> sendOutRequests)
    {
        var pairs = new List<(SendOutRequest, OrderTest)>();

        foreach (var test in tests)
        {
            var request = sendOutRequests.FirstOrDefault(candidate => candidate.OrderTestId == test.Id);

            if (request is not null)
            {
                pairs.Add((request, test));
            }
        }

        return pairs;
    }
}
