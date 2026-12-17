using RefLab.Domain.Billing;
using RefLab.Domain.ValueObjects;

namespace RefLab.Application.Features.Billing;

/// <summary>
/// A payment as presented to the application layer.
/// </summary>
public sealed record PaymentDto(
    Guid Id,
    Guid OrderId,
    string? LegacyOrderIdentifier,
    DateTimeOffset PaidDate,
    int Type,
    string? ReferringPartyCode,
    string? TestSimpleName,
    decimal Amount,
    string CurrencyCode,
    string? TreatingPhysicianCode,
    string? Comment,
    long Number,
    int? OperatorId = null,
    string? OperatorName = null,
    string? AmendedBy = null,
    DateTimeOffset? AmendedAt = null)
{
    /// <summary>Projects a payment onto its DTO.</summary>
    public static PaymentDto FromDomain(Payment payment) =>
        new(
            payment.Id,
            payment.OrderId,
            payment.LegacyOrderIdentifier,
            payment.PaidDate,
            payment.Type,
            payment.ReferringPartyCode,
            payment.TestSimpleName,
            payment.Amount.Amount,
            payment.Amount.CurrencyCode,
            payment.TreatingPhysicianCode,
            payment.Comment,
            payment.Number,
            payment.OperatorId,
            payment.OperatorName,
            payment.AmendedBy,
            payment.AmendedAt);
}

/// <summary>
/// A referring party as presented to the application layer.
/// </summary>
public sealed record ReferringPartyDto(
    int Id,
    string Code,
    string Name,
    string? ContactPersonName,
    string? City,
    string? Phone,
    string? Mobile,
    bool IsActive,
    bool IsSpecial,
    decimal CommissionRate,
    string? PriceMethod,
    string? TreatingPhysicianCode,
    PartyKind Kind = PartyKind.ExternalParty,
    string? Address = null,
    string? ContactPersonCode = null,
    string? ContactPhone = null,
    string? Fax = null,
    string? Email = null,
    string? Website = null,
    decimal SpecialLimit = 0m,
    bool PrintOrderNumber = false,
    int? TreatingPhysicianId = null)
{
    /// <summary>Projects a referring party onto its DTO.</summary>
    public static ReferringPartyDto FromDomain(ReferringParty party) =>
        new(
            party.Id,
            party.Code,
            party.Name,
            party.ContactPersonName,
            party.City,
            party.Phone,
            party.Mobile,
            party.IsActive,
            party.IsSpecial,
            party.CommissionRate?.Value ?? 0m,
            party.PriceMethod,
            party.TreatingPhysicianCode,
            party.Kind,
            party.Address,
            party.ContactPersonCode,
            party.ContactPhone,
            party.Fax,
            party.Email,
            party.Website,
            party.SpecialLimit,
            party.PrintOrderNumber,
            party.TreatingPhysicianId);
}

/// <summary>
/// The computed commission earned by a referring party.
/// </summary>
public sealed record CommissionDto(
    int ReferringPartyId,
    string ReferringPartyName,
    decimal CommissionRate,
    decimal BaseAmount,
    decimal CommissionAmount,
    string CurrencyCode)
{
    /// <summary>Projects a commission result onto its DTO.</summary>
    public static CommissionDto FromDomain(
        ReferringParty party,
        Percentage rate,
        Money baseAmount,
        Money commission) =>
        new(
            party.Id,
            party.Name,
            rate.Value,
            baseAmount.Amount,
            commission.Amount,
            commission.CurrencyCode);
}

/// <summary>
/// A price list line as presented to the application layer.
/// </summary>
public sealed record PriceListDto(long Id, string PriceListName, string TestSimpleName, decimal Price)
{
    /// <summary>Projects a price list line onto its DTO.</summary>
    public static PriceListDto FromDomain(PriceList priceList) =>
        new(priceList.Id, priceList.PriceListName, priceList.TestSimpleName, priceList.Price);
}

/// <summary>
/// The outcome of a stock-take over a period.
/// </summary>
/// <remarks>
/// <para>
/// The figures are the ones the reference laboratory reports: the total of
/// the samples, the value of the discounts, what has been collected, what has
/// not been collected, what is in the till and the net profit after the
/// commission has been settled.
/// </para>
/// <para>
/// <see cref="GrossAmount"/> is the money that was collected and
/// <see cref="DiscountedAmount"/> is the total value of the orders in the
/// scope. The two names are the historical ones and are kept, so that the
/// reports that already consume the stock take keep working.
/// </para>
/// </remarks>
public sealed record StockTakeDto(
    DateTimeOffset From,
    DateTimeOffset To,
    string? ReferringPartyCode,
    string? TreatingPhysicianCode,
    int OrderCount,
    decimal GrossAmount,
    decimal DiscountedAmount,
    decimal CommissionAmount,
    string CurrencyCode,
    decimal DiscountAmount = 0m,
    decimal CollectedAmount = 0m,
    decimal NotCollectedAmount = 0m,
    decimal TillAmount = 0m,
    decimal NetProfitAmount = 0m,
    StockTakeShape Shape = StockTakeShape.Period,
    string? OperatorName = null,
    int SendOutCount = 0,
    decimal SendOutCostAmount = 0m,
    decimal SendOutChargedAmount = 0m);

/// <summary>
/// A treating physician as presented to the application layer.
/// </summary>
public sealed record TreatingPhysicianDto(int Id, string Code, string Name, string? Phone)
{
    /// <summary>Projects a treating physician onto its DTO.</summary>
    public static TreatingPhysicianDto FromDomain(TreatingPhysician physician) =>
        new(physician.Id, physician.Code, physician.Name, physician.Phone);
}
