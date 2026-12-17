using RefLab.Application.Common;
using RefLab.Application.Features.Billing;
using RefLab.Application.Features.Patients;
using RefLab.Application.Features.Results;
using RefLab.Application.Tests.Fakes;
using RefLab.Domain.Billing;
using RefLab.Domain.Configuration;
using RefLab.Domain.Exceptions;
using RefLab.Domain.Identity;
using RefLab.Domain.Patients;
using RefLab.Domain.ValueObjects;

namespace RefLab.Application.Tests.Features.Billing;

/// <summary>
/// The commercial chain: the price of an order, the discount, the extra
/// charge, the payment ledger, the discount ceiling, the settlement gate and
/// the patient's visibility in the accounting.
/// </summary>
public sealed class CommercialChainTests
{
    [Fact]
    public async Task A_contracted_patient_is_charged_the_contracted_price()
    {
        using var host = new ApplicationTestHost();
        var patient = TestData.CreatePatient();
        var order = TestData.CreateOrder(patient);

        var party = ReferringParty.Create(19, "CL-01", "Clinic One");
        party.SetPriceMethod("Contract A");
        party.SetCommissionRate(Percentage.Create(10m));

        host.Db.Seed(patient, order, party);
        host.Db.Seed(PriceList.Create(1, "Hgb", "Contract A", 120m));
        host.Db.Seed(TestData.CreateTestDefinition(patientPrice: 150m));

        order.SetReferringParty(party.Id);

        var result = await host.Sender.Send(
            new OrderTestsCommand(order.Id, new[] { 56 }),
            CancellationToken.None);

        var test = result.Single();

        Assert.Equal(120m, test.Price);
        Assert.Equal("Contract A", test.PriceMethod);
        Assert.True(test.IsContractedPrice);
    }

    [Fact]
    public async Task An_uncontracted_patient_is_charged_the_catalogue_price()
    {
        using var host = new ApplicationTestHost();
        var patient = TestData.CreatePatient();
        var order = TestData.CreateOrder(patient);

        host.Db.Seed(patient, order);
        host.Db.Seed(TestData.CreateTestDefinition(patientPrice: 150m));

        var result = await host.Sender.Send(
            new OrderTestsCommand(order.Id, new[] { 56 }),
            CancellationToken.None);

        var test = result.Single();

        Assert.Equal(150m, test.Price);
        Assert.Equal(RefLab.Domain.Rules.PriceResolver.CataloguePriceMethod, test.PriceMethod);
        Assert.False(test.IsContractedPrice);
    }

    [Fact]
    public async Task An_analyte_the_price_list_does_not_carry_falls_back_to_the_catalogue_price()
    {
        using var host = new ApplicationTestHost();
        var patient = TestData.CreatePatient();
        var order = TestData.CreateOrder(patient);

        var party = ReferringParty.Create(19, "CL-01", "Clinic One");
        party.SetPriceMethod("Contract A");

        host.Db.Seed(patient, order, party);
        host.Db.Seed(PriceList.Create(1, "Glucose", "Contract A", 90m));
        host.Db.Seed(TestData.CreateTestDefinition(patientPrice: 150m));

        order.SetReferringParty(party.Id);

        var result = await host.Sender.Send(
            new OrderTestsCommand(order.Id, new[] { 56 }),
            CancellationToken.None);

        var test = result.Single();

        Assert.Equal(150m, test.Price);
        Assert.False(test.IsContractedPrice);
    }

    [Fact]
    public async Task The_order_records_the_method_it_was_priced_by()
    {
        using var host = new ApplicationTestHost();
        var patient = TestData.CreatePatient();
        var order = TestData.CreateOrder(patient);

        var party = ReferringParty.Create(19, "CL-01", "Clinic One");
        party.SetPriceMethod("Contract A");

        host.Db.Seed(patient, order, party);
        host.Db.Seed(TestData.CreateTestDefinition(patientPrice: 150m));

        order.SetReferringParty(party.Id);

        await host.Sender.Send(new OrderTestsCommand(order.Id, new[] { 56 }), CancellationToken.None);

        Assert.Equal("Contract A", order.PriceMethod);
    }

    [Fact]
    public async Task A_discount_reduces_the_total_and_the_commission_base()
    {
        using var host = new ApplicationTestHost();
        var patient = TestData.CreatePatient();
        var order = TestData.CreateOrder(patient);

        var party = ReferringParty.Create(19, "CL-01", "Clinic One");
        party.SetCommissionRate(Percentage.Create(10m));

        host.Db.Seed(patient, order, party);
        host.Db.Seed(TestData.CreateTestDefinition(patientPrice: 200m));

        order.SetReferringParty(party.Id);

        await host.Sender.Send(new OrderTestsCommand(order.Id, new[] { 56 }), CancellationToken.None);

        var amounts = await host.Sender.Send(
            new SetOrderDiscountCommand(order.Id, 10m),
            CancellationToken.None);

        Assert.Equal(200m, amounts.TotalPrice);
        Assert.Equal(180m, amounts.AmountDue);
        Assert.Equal(18m, amounts.CommissionAmount);
    }

    [Fact]
    public async Task A_discount_above_the_ceiling_of_the_operator_is_refused()
    {
        using var host = new ApplicationTestHost();
        var patient = TestData.CreatePatient();
        var order = TestData.CreateOrder(patient);

        var @operator = TestData.CreateOperator();
        @operator.SetMaximumDiscountPercent(10m);

        host.Db.Seed(patient, order, @operator);
        host.Db.Seed(TestData.CreateTestDefinition(patientPrice: 200m));

        await host.Sender.Send(new OrderTestsCommand(order.Id, new[] { 56 }), CancellationToken.None);

        await Assert.ThrowsAsync<ConflictException>(() =>
            host.Sender.Send(new SetOrderDiscountCommand(order.Id, 25m), CancellationToken.None));
    }

    [Fact]
    public async Task The_extra_charge_raises_the_amount_the_order_is_worth()
    {
        using var host = new ApplicationTestHost();
        var patient = TestData.CreatePatient();
        var order = TestData.CreateOrder(patient);

        host.Db.Seed(patient, order);
        host.Db.Seed(TestData.CreateTestDefinition(patientPrice: 200m));

        await host.Sender.Send(new OrderTestsCommand(order.Id, new[] { 56 }), CancellationToken.None);

        var amounts = await host.Sender.Send(
            new AddAdditiveChargeCommand(order.Id, 30m, "Urgent"),
            CancellationToken.None);

        Assert.Equal(230m, amounts.AmountDue);
        Assert.Equal(30m, amounts.AdditiveCharge);
    }

    [Fact]
    public async Task A_payment_is_amended_and_the_amendment_is_recorded()
    {
        using var host = new ApplicationTestHost();
        var patient = TestData.CreatePatient();
        var order = TestData.CreateOrder(patient);

        host.Db.Seed(patient, order);
        host.Db.Seed(Payment.Create(order.Id, TestData.Now, Money.Create(100m, "EGP"), 1));

        order.SetAmounts(Money.Create(300m, "EGP"), Money.Create(300m, "EGP"));

        var payment = host.Db.Items<Payment>().Single();

        var result = await host.Sender.Send(
            new AmendPaymentCommand(payment.Id, 120m, "Corrected"),
            CancellationToken.None);

        Assert.Equal(120m, result.Amount);
        Assert.Equal("Corrected", result.Comment);
        Assert.Equal("lab.tech", result.AmendedBy);
        Assert.NotNull(result.AmendedAt);
    }

    [Fact]
    public async Task A_payment_that_would_exceed_the_balance_is_refused()
    {
        using var host = new ApplicationTestHost();
        var patient = TestData.CreatePatient();
        var order = TestData.CreateOrder(patient);

        host.Db.Seed(patient, order);
        host.Db.Seed(Payment.Create(order.Id, TestData.Now, Money.Create(100m, "EGP"), 1));

        order.SetAmounts(Money.Create(300m, "EGP"), Money.Create(300m, "EGP"));

        var payment = host.Db.Items<Payment>().Single();

        await Assert.ThrowsAsync<ConflictException>(() =>
            host.Sender.Send(new AmendPaymentCommand(payment.Id, 500m), CancellationToken.None));
    }

    [Fact]
    public async Task A_payment_is_deleted_from_the_ledger()
    {
        using var host = new ApplicationTestHost();
        var patient = TestData.CreatePatient();
        var order = TestData.CreateOrder(patient);

        host.Db.Seed(patient, order);
        host.Db.Seed(Payment.Create(order.Id, TestData.Now, Money.Create(100m, "EGP"), 1));

        var payment = host.Db.Items<Payment>().Single();

        var result = await host.Sender.Send(
            new DeletePaymentCommand(payment.Id, "Taken by mistake"),
            CancellationToken.None);

        Assert.Equal(100m, result.Amount);
        Assert.Empty(host.Db.Items<Payment>());
    }

    [Fact]
    public async Task A_patient_is_hidden_from_the_accounting()
    {
        using var host = new ApplicationTestHost();
        var patient = TestData.CreatePatient();

        host.Db.Seed(patient);

        var result = await host.Sender.Send(
            new SetPatientAccountingVisibilityCommand(patient.Id.Value, true),
            CancellationToken.None);

        Assert.True(result.IsHiddenFromAccounting);
        Assert.True(patient.IsHiddenFromAccounting);
    }

    [Fact]
    public async Task The_settlement_gate_blocks_the_print_only_when_it_is_enabled()
    {
        using var host = new ApplicationTestHost();
        var patient = TestData.CreatePatient();
        var order = TestData.CreateOrder(patient);
        var test = TestData.CreateReviewedOrderTest(order);

        host.Db.Seed(patient, order, test);

        // The order is worth three hundred and nothing has been paid
        // against it, so the account is not settled.
        order.SetAmounts(Money.Create(300m, "EGP"), Money.Create(300m, "EGP"));

        // The gate is off: the print is allowed.
        await host.Sender.Send(
            new PrintResultReportCommand(test.Id, RefLab.Domain.Enums.ReportCategory.Individual, @"D:\out"),
            CancellationToken.None);

        // The gate is on and the account is not settled: the print is refused.
        var settings = LaboratorySettings.Create();
        settings.SetSettlementRequiredForPrinting(true);

        host.Db.Seed(settings);

        await Assert.ThrowsAsync<ConflictException>(() =>
            host.Sender.Send(
                new PrintResultReportCommand(test.Id, RefLab.Domain.Enums.ReportCategory.Individual, @"D:\out"),
                CancellationToken.None));
    }

    [Fact]
    public async Task The_stock_take_reports_the_collected_the_uncollected_and_the_net()
    {
        using var host = new ApplicationTestHost();
        var patient = TestData.CreatePatient();
        var order = TestData.CreateOrder(patient);

        order.SetAmounts(Money.Create(1000m, "EGP"), Money.Create(900m, "EGP"), Money.Create(900m, "EGP"));

        var party = TestData.CreateReferringParty();

        order.SetReferringParty(party.Id);

        host.Db.Seed(patient, order, party);
        host.Db.Seed(Payment.Create(order.Id, TestData.Now, Money.Create(400m, "EGP"), 1));

        var result = await host.Sender.Send(
            new RunStockTakeByPhysicianOrPartyQuery(
                TestData.Now.AddDays(-1),
                TestData.Now.AddDays(1),
                "EGP",
                "CL-01",
                null),
            CancellationToken.None);

        Assert.Equal(900m, result.DiscountedAmount);
        Assert.Equal(400m, result.CollectedAmount);
        Assert.Equal(500m, result.NotCollectedAmount);
        Assert.Equal(400m, result.TillAmount);

        // The net profit is what the laboratory keeps: what it collected
        // less the commission it owes to the referring party, which is a
        // tenth of the discounted total.
        Assert.Equal(310m, result.NetProfitAmount);
        Assert.Equal(100m, result.DiscountAmount);
    }
}
