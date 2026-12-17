using RefLab.Domain.Billing;

namespace RefLab.Domain.Rules;

/// <summary>
/// The price that was charged for one test, and the method that produced it.
/// </summary>
/// <param name="Amount">The price charged.</param>
/// <param name="PriceMethod">
/// The price list the price came from, or
/// <see cref="PriceResolver.CataloguePriceMethod"/> when the catalogue
/// patient price was used.
/// </param>
/// <param name="IsFromPriceList">
/// Whether the price came from a contracted price list rather than from the
/// catalogue.
/// </param>
public sealed record ResolvedPrice(decimal Amount, string PriceMethod, bool IsFromPriceList);

/// <summary>
/// Resolves the price of a test for an order.
/// </summary>
/// <remarks>
/// <para>
/// A patient referred by a contracting party is charged from that party's
/// price list. A test that the party's price list does not carry falls back
/// to the catalogue patient price, and the fallback is visible: the resolved
/// price carries the method it came from, so that the order, the invoice and
/// the stock take all show what the patient was actually charged and why.
/// </para>
/// <para>
/// The rule lives in the domain, so that the ordering path, the invoice and
/// the stock take read the price in exactly one way.
/// </para>
/// </remarks>
public static class PriceResolver
{
    /// <summary>
    /// The price method of a price that came from the catalogue rather than
    /// from a contracted price list.
    /// </summary>
    public const string CataloguePriceMethod = "Catalogue";

    /// <summary>
    /// Resolves the price of one test.
    /// </summary>
    /// <param name="cataloguePrice">The catalogue patient price of the test.</param>
    /// <param name="testSimpleName">
    /// The simplified analyte name the price list is keyed on.
    /// </param>
    /// <param name="priceListName">
    /// The name of the price list the party is contracted on, when the party
    /// has one.
    /// </param>
    /// <param name="priceList">
    /// The price list lines the price is looked up in.
    /// </param>
    /// <returns>The price charged and the method it came from.</returns>
    public static ResolvedPrice Resolve(
        decimal cataloguePrice,
        string testSimpleName,
        string? priceListName,
        IEnumerable<PriceList> priceList)
    {
        ArgumentNullException.ThrowIfNull(priceList);

        if (string.IsNullOrWhiteSpace(priceListName) || string.IsNullOrWhiteSpace(testSimpleName))
        {
            return new ResolvedPrice(cataloguePrice, CataloguePriceMethod, false);
        }

        var list = priceListName.Trim();

        var analyte = testSimpleName.Trim();

        var line = priceList.FirstOrDefault(candidate =>
            string.Equals(candidate.PriceListName?.Trim(), list, StringComparison.OrdinalIgnoreCase) &&
            string.Equals(candidate.TestSimpleName?.Trim(), analyte, StringComparison.OrdinalIgnoreCase));

        if (line is null)
        {
            // The party's price list does not carry this analyte. The
            // catalogue price is charged, and the method says so.
            return new ResolvedPrice(cataloguePrice, CataloguePriceMethod, false);
        }

        return new ResolvedPrice(line.Price, line.PriceListName.Trim(), true);
    }
}
