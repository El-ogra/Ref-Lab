using RefLab.Application.Abstractions;
using RefLab.Application.Features.Billing;
using RefLab.Application.Features.Patients;
using RefLab.Application.Features.Reporting;
using RefLab.Application.Features.Results;
using RefLab.Domain.Billing;
using RefLab.Domain.Enums;
using RefLab.Domain.Patients;
using RefLab.Domain.ValueObjects;
using RefLab.Integration.Tests.Integration;

namespace RefLab.Integration.Tests.Workflow;

/// <summary>
/// The reconciliation of the money: the order, the invoice and the stock take
/// of one visit.
/// </summary>
/// <remarks>
/// <para>
/// The test is the instrument the roadmap requires for the commercial chain:
/// for a contracted patient and for an uncontracted one, the order total, the
/// invoice total and the stock-take total must agree.
/// </para>
/// <para>
/// The contracted case carries a price list, a discount, an extra charge and
/// a commission, because those are the figures the reference laboratory
/// reconciles. The uncontracted case carries none of them, because a patient
/// with no contract is charged the catalogue price.
/// </para>
/// </remarks>
public sealed class MoneyReconciliationTests : IClassFixture<IntegrationTestHostFixture>
{
    private readonly IntegrationTestHostFixture _fixture;

    /// <summary>Initialises a new test class.</summary>
    /// <param name="fixture">The fixture that stands up the application.</param>
    public MoneyReconciliationTests(IntegrationTestHostFixture fixture)
    {
        _fixture = fixture;
    }

    /// <summary>The host under test.</summary>
    private IntegrationTestHost Host => _fixture.Host;

    [Fact]
    public async Task The_order_the_invoice_and_the_stock_take_agree_for_a_contracted_patient()
    {
        Host.EstablishSession(_fixture.OperatorId);

        var suffix = SyntheticData.Unique();
        var partyCode = $"SYN{suffix}";
        var listName = $"SYNL{suffix}";

        // The contracting party and its price list. The list prices the
        // synthetic analyte at a hundred, against the catalogue price of a
        // hundred and fifty.
        var party = ReferringParty.Create(SyntheticData.NextCatalogueId(), partyCode, $"Synthetic Clinic {suffix}");
        party.SetPriceMethod(listName);
        party.SetCommissionRate(Percentage.Create(10m));

        var unitOfWork = (IUnitOfWork)Host.Context;

        unitOfWork.Add(party);
        unitOfWork.Add(PriceList.Create(SyntheticData.NextCatalogueId(), "SYNALB", listName, 100m));

        await unitOfWork.SaveChangesAsync();

        var order = await RegisterAsync(suffix, partyCode, $"SYNPHYS{suffix}");
        var ordered = await Host.Mediator.Send(
            new OrderTestsCommand(order.Id, new[] { IntegrationTestHostFixture.SharedTestCode }));

        var orderTest = Assert.Single(ordered);

        // The contracted price governs the charge.
        Assert.Equal(100m, orderTest.Price);
        Assert.Equal(listName, orderTest.PriceMethod);

        // A discount of ten per cent and an extra charge of twenty.
        var amounts = await Host.Mediator.Send(new SetOrderDiscountCommand(order.Id, 10m));

        Assert.Equal(100m, amounts.TotalPrice);
        Assert.Equal(90m, amounts.CommissionBaseAmount);
        Assert.Equal(9m, amounts.CommissionAmount);

        amounts = await Host.Mediator.Send(new AddAdditiveChargeCommand(order.Id, 20m, "Reconciliation"));

        Assert.Equal(110m, amounts.AmountDue);

        // The order on disk carries the same figure.
        var stored = Host.ReadOne<PatientOrder>(candidate => candidate.Id == order.Id);

        Assert.NotNull(stored);
        Assert.Equal(110m, stored!.TotalPriceAfterDiscount!.Amount);
        Assert.Equal(9m, stored.CommissionAmount!.Amount);

        // The invoice of the visit carries the same figure.
        var invoice = await Host.Mediator.Send(new PrintPatientInvoiceCommand(order.Id, Destination(suffix)));

        Assert.Equal(110m, invoice.TotalPrice);
        Assert.Equal(100m, invoice.GrossTotalPrice);
        Assert.Equal(10m, invoice.Discount);
        Assert.Equal(20m, invoice.AdditiveCharge);

        // The stock take of the party carries the same figure, and it reports
        // the commission that was recorded on the order.
        var stockTake = await Host.Mediator.Send(new RunStockTakeByPhysicianOrPartyQuery(
            DateTimeOffset.UtcNow.AddDays(-1),
            DateTimeOffset.UtcNow.AddDays(1),
            null,
            partyCode,
            null));

        Assert.Equal(1, stockTake.OrderCount);
        Assert.Equal(110m, stockTake.DiscountedAmount);
        Assert.Equal(9m, stockTake.CommissionAmount);
    }

    [Fact]
    public async Task The_order_the_invoice_and_the_stock_take_agree_for_an_uncontracted_patient()
    {
        Host.EstablishSession(_fixture.OperatorId);

        var suffix = SyntheticData.Unique();
        var physicianCode = $"SYN{suffix}";

        var order = await RegisterAsync(suffix, null, physicianCode);

        var ordered = await Host.Mediator.Send(
            new OrderTestsCommand(order.Id, new[] { IntegrationTestHostFixture.SharedTestCode }));

        var orderTest = Assert.Single(ordered);

        // The catalogue price governs the charge.
        Assert.Equal(150m, orderTest.Price);

        var stored = Host.ReadOne<PatientOrder>(candidate => candidate.Id == order.Id);

        Assert.NotNull(stored);
        Assert.Equal(150m, stored!.TotalPriceAfterDiscount!.Amount);

        var invoice = await Host.Mediator.Send(new PrintPatientInvoiceCommand(order.Id, Destination(suffix)));

        Assert.Equal(150m, invoice.TotalPrice);
        Assert.Equal(0m, invoice.Discount);
        Assert.Equal(0m, invoice.AdditiveCharge);

        // The stock take of the physician carries the same figure.
        var stockTake = await Host.Mediator.Send(new RunStockTakeByPhysicianOrPartyQuery(
            DateTimeOffset.UtcNow.AddDays(-1),
            DateTimeOffset.UtcNow.AddDays(1),
            null,
            null,
            physicianCode));

        Assert.Equal(1, stockTake.OrderCount);
        Assert.Equal(150m, stockTake.DiscountedAmount);
    }

    [Fact]
    public async Task The_commission_is_recorded_on_the_order_and_reported_by_the_stock_take()
    {
        Host.EstablishSession(_fixture.OperatorId);

        var suffix = SyntheticData.Unique();
        var partyCode = $"SYN{suffix}";

        var party = ReferringParty.Create(SyntheticData.NextCatalogueId(), partyCode, $"Synthetic Clinic {suffix}");
        party.SetCommissionRate(Percentage.Create(20m));

        var unitOfWork = (IUnitOfWork)Host.Context;

        unitOfWork.Add(party);

        await unitOfWork.SaveChangesAsync();

        var order = await RegisterAsync(suffix, partyCode, $"SYNPHYS{suffix}");

        await Host.Mediator.Send(
            new OrderTestsCommand(order.Id, new[] { IntegrationTestHostFixture.SharedTestCode }));

        var stored = Host.ReadOne<PatientOrder>(candidate => candidate.Id == order.Id);

        Assert.NotNull(stored);
        Assert.NotNull(stored!.CommissionAmount);
        Assert.Equal(30m, stored.CommissionAmount!.Amount);

        var stockTake = await Host.Mediator.Send(new RunStockTakeByPhysicianOrPartyQuery(
            DateTimeOffset.UtcNow.AddDays(-1),
            DateTimeOffset.UtcNow.AddDays(1),
            null,
            partyCode,
            null));

        Assert.Equal(30m, stockTake.CommissionAmount);
    }

    private async Task<PatientOrderDto> RegisterAsync(
        string suffix,
        string? referringPartyCode,
        string treatingPhysicianCode)
    {
        return await Host.Mediator.Send(new RegisterPatientCommand(
            SyntheticData.PatientName(suffix),
            Sex.Male,
            30,
            AgeUnit.Years,
            null,
            null,
            null,
            null,
            null,
            null,
            treatingPhysicianCode,
            null,
            "EGP",
            CreateOrder: true,
            ReferringPartyCode: referringPartyCode));
    }

    private static string Destination(string suffix) =>
        Path.Combine(Path.GetTempPath(), "RefLab-Phase4", suffix);
}
