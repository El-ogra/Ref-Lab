namespace RefLab.Application.Features.Billing;

/// <summary>
/// The shape of a stock-take report.
/// </summary>
/// <remarks>
/// The reference laboratory reports the stock take in four shapes — by
/// operator, by referring party, by treating physician and for the sent-out
/// samples — over and above the period-wide stock take of the whole
/// laboratory.
/// </remarks>
public enum StockTakeShape
{
    /// <summary>The stock take of the whole laboratory over a period.</summary>
    Period = 1,

    /// <summary>The stock take of the production of one operator.</summary>
    ByOperator = 2,

    /// <summary>The stock take of the orders of one referring party.</summary>
    ByReferringParty = 3,

    /// <summary>The stock take of the orders of one treating physician.</summary>
    ByTreatingPhysician = 4,

    /// <summary>The stock take of the samples referred to another laboratory.</summary>
    BySentOutSamples = 5,
}
