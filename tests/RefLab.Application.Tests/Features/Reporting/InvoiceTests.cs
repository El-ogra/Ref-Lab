using RefLab.Application.Common;
using RefLab.Application.Features.Billing;
using RefLab.Application.Features.Reporting;
using RefLab.Application.Features.Results;
using RefLab.Application.Tests.Fakes;
using RefLab.Domain.Billing;
using RefLab.Domain.Configuration;
using RefLab.Domain.Enums;
using RefLab.Domain.ValueObjects;

namespace RefLab.Application.Tests.Features.Reporting;

public sealed class InvoiceTests
{
    [Fact]
    public async Task The_amount_due_is_the_discounted_total_less_the_payments_recorded_against_the_order()
    {
        using var host = new ApplicationTestHost();
        var patient = TestData.CreatePatient();
        var order = TestData.CreateOrder(patient);
        order.SetAmounts(
            Money.Create(100m, "EGP"),
            Money.Create(100m, "EGP"),
            Money.Create(100m, "EGP"));
        host.Db.Seed(patient, order);
        host.Db.Seed(Payment.Create(order.Id, TestData.Now, Money.Create(40m, "EGP"), 1));

        var result = await host.Sender.Send(
            new PrintPatientInvoiceCommand(order.Id, @"D:\out"),
            CancellationToken.None);

        Assert.Equal(100m, result.TotalPrice);
        Assert.Equal(40m, result.AmountPaid);
        Assert.Equal(60m, result.AmountDue);
    }

    [Fact]
    public async Task An_order_without_a_payment_is_due_its_discounted_total()
    {
        using var host = new ApplicationTestHost();
        var patient = TestData.CreatePatient();
        var order = TestData.CreateOrder(patient);
        order.SetAmounts(
            Money.Create(100m, "EGP"),
            Money.Create(80m, "EGP"),
            Money.Create(80m, "EGP"));
        host.Db.Seed(patient, order);

        var result = await host.Sender.Send(
            new PrintPatientInvoiceCommand(order.Id, @"D:\out"),
            CancellationToken.None);

        Assert.Equal(0m, result.AmountPaid);
        Assert.Equal(80m, result.AmountDue);
    }

    [Fact]
    public async Task The_amount_due_is_never_negative()
    {
        using var host = new ApplicationTestHost();
        var patient = TestData.CreatePatient();
        var order = TestData.CreateOrder(patient);
        order.SetAmounts(
            Money.Create(100m, "EGP"),
            Money.Create(100m, "EGP"),
            Money.Create(100m, "EGP"));
        host.Db.Seed(patient, order);
        host.Db.Seed(Payment.Create(order.Id, TestData.Now, Money.Create(150m, "EGP"), 1));

        var result = await host.Sender.Send(
            new PrintPatientInvoiceCommand(order.Id, @"D:\out"),
            CancellationToken.None);

        Assert.Equal(150m, result.AmountPaid);
        Assert.Equal(0m, result.AmountDue);
    }

    [Fact]
    public async Task An_unknown_order_is_rejected()
    {
        using var host = new ApplicationTestHost();

        await Assert.ThrowsAsync<NotFoundException>(() =>
            host.Sender.Send(new PrintPatientInvoiceCommand(Guid.NewGuid(), @"D:\out"), CancellationToken.None));
    }

    [Fact]
    public async Task The_compact_receipt_suppresses_the_per_test_lines_but_keeps_the_money()
    {
        using var host = new ApplicationTestHost();
        var patient = TestData.CreatePatient();
        var order = TestData.CreateOrder(patient);
        order.SetAmounts(Money.Create(100m, "EGP"), Money.Create(100m, "EGP"), Money.Create(100m, "EGP"));
        var test = TestData.CreateOrderTest(order);
        host.Db.Seed(patient, order, test);

        var result = await host.Sender.Send(
            new PrintPatientInvoiceCommand(order.Id, @"D:\out", ReceiptVariant.Compact),
            CancellationToken.None);

        Assert.Empty(result.Lines);
        Assert.Equal(ReceiptVariant.Compact, result.Variant);
        Assert.Equal(100m, result.TotalPrice);
        var row = Assert.Single(host.Renderer.LastRequest!.Sections[0].Rows);
        Assert.Contains("Total:", row.Cells[0], StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_itemised_receipt_prints_the_per_test_lines()
    {
        using var host = new ApplicationTestHost();
        var patient = TestData.CreatePatient();
        var order = TestData.CreateOrder(patient);
        order.SetAmounts(Money.Create(100m, "EGP"), Money.Create(100m, "EGP"), Money.Create(100m, "EGP"));
        var test = TestData.CreateOrderTest(order);
        host.Db.Seed(patient, order, test);

        var result = await host.Sender.Send(
            new PrintPatientInvoiceCommand(order.Id, @"D:\out", ReceiptVariant.Itemised),
            CancellationToken.None);

        Assert.Single(result.Lines);
        Assert.Equal(ReceiptVariant.Itemised, result.Variant);
        Assert.Single(host.Renderer.LastRequest!.Sections[0].Rows);
    }

    [Fact]
    public async Task The_configured_receipt_header_and_footer_reach_the_document()
    {
        using var host = new ApplicationTestHost();
        var patient = TestData.CreatePatient();
        var order = TestData.CreateOrder(patient);
        var settings = TestData.Settings();
        settings.SetConnectionReceipt("CLINIC HEADER", "CLINIC FOOTER");
        host.Db.Seed(patient, order, settings);

        await host.Sender.Send(
            new PrintPatientInvoiceCommand(order.Id, @"D:\out"),
            CancellationToken.None);

        Assert.Equal("CLINIC HEADER", host.Renderer.LastRequest!.HeaderText);
        Assert.Equal("CLINIC FOOTER", host.Renderer.LastRequest.FooterText);
        Assert.Equal(PrinterRole.Zarf, host.Renderer.LastRequest.Role);
    }

    [Fact]
    public async Task The_original_two_argument_call_remains_itemised()
    {
        using var host = new ApplicationTestHost();
        var patient = TestData.CreatePatient();
        var order = TestData.CreateOrder(patient);
        var test = TestData.CreateOrderTest(order);
        host.Db.Seed(patient, order, test);

        var result = await host.Sender.Send(
            new PrintPatientInvoiceCommand(order.Id, @"D:\out"),
            CancellationToken.None);

        Assert.Equal(ReceiptVariant.Itemised, result.Variant);
        Assert.Single(result.Lines);
    }

    /// <summary>
    /// The discount is the gross total less the net, and it is never taken
    /// from the commission.
    /// </summary>
    /// <remarks>
    /// The order carries a referring party whose commission is 999 and a
    /// commission base of 999. Neither figure may take part in the money the
    /// patient is shown.
    /// </remarks>
    [Fact]
    public async Task The_discount_is_the_gross_total_less_the_net_and_never_the_commission()
    {
        using var host = new ApplicationTestHost();
        var patient = TestData.CreatePatient();
        var order = TestData.CreateOrder(patient);

        order.SetAmounts(
            Money.Create(150m, "EGP"),
            Money.Create(120m, "EGP"),
            Money.Create(999m, "EGP"));
        order.SetCommissionAmount(Money.Create(999m, "EGP"));

        host.Db.Seed(patient, order);

        var result = await host.Sender.Send(
            new PrintPatientInvoiceCommand(order.Id, @"D:\out"),
            CancellationToken.None);

        Assert.Equal(150m, result.GrossTotalPrice);
        Assert.Equal(120m, result.TotalPrice);
        Assert.Equal(30m, result.Discount);
        Assert.Equal(0m, result.AmountPaid);
        Assert.Equal(120m, result.AmountDue);
    }

    /// <summary>
    /// The commission of the referring party never reaches the invoice, and
    /// the invoice carries the money the laboratory's rule states.
    /// </summary>
    [Fact]
    public async Task The_commission_of_the_referring_party_never_reaches_the_invoice()
    {
        using var host = new ApplicationTestHost();
        var patient = TestData.CreatePatient();
        var order = TestData.CreateOrder(patient);

        order.SetAmounts(
            Money.Create(150m, "EGP"),
            Money.Create(120m, "EGP"),
            Money.Create(999m, "EGP"));
        order.SetCommissionAmount(Money.Create(999m, "EGP"));

        host.Db.Seed(patient, order);

        await host.Sender.Send(
            new PrintPatientInvoiceCommand(order.Id, @"D:\out"),
            CancellationToken.None);

        var document = host.Renderer.LastRequest!;

        var text = string.Join(
            " ",
            document.Sections.SelectMany(section => section.Rows).Select(row => string.Join(" ", row.Cells)));

        Assert.DoesNotContain("999", text, StringComparison.Ordinal);
        Assert.DoesNotContain("Commission", text, StringComparison.OrdinalIgnoreCase);

        // An order without a charge carries no extra-charge line.
        Assert.DoesNotContain("Extra charges", text, StringComparison.OrdinalIgnoreCase);

        // The document carries the money of the invoice in the order the
        // laboratory's rule states: the original price, then the discount,
        // then the net.
        var totals = document.Sections.Single(section => section.Name == "TOTALS");

        Assert.Equal(3, totals.Rows.Count);
        Assert.Contains("Original price: 150", totals.Rows[0].Cells[0], StringComparison.Ordinal);
        Assert.Contains("Discount: 30", totals.Rows[1].Cells[0], StringComparison.Ordinal);
        Assert.Contains("Net: 120", totals.Rows[2].Cells[0], StringComparison.Ordinal);
    }

    /// <summary>
    /// The invoice carries no figure of the referring party's commission.
    /// </summary>
    [Fact]
    public void The_invoice_carries_no_commission_figure()
    {
        var names = typeof(InvoiceDto)
            .GetProperties()
            .Select(property => property.Name)
            .ToArray();

        Assert.DoesNotContain(names, name => name.Contains("Commission", StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// The invoice shows the original price, the extra charges, the discount
    /// and the net, in that order.
    /// </summary>
    /// <remarks>
    /// The order is worth 150, the discount is thirty percent of it and the
    /// cash desk added a charge of ten: the patient owes 150 - 30 + 10 = 130.
    /// The order is priced through the real path of the cash desk, so the
    /// amounts the invoice reads are the amounts the domain rule wrote.
    /// </remarks>
    [Fact]
    public async Task The_invoice_shows_the_original_price_the_extra_charges_the_discount_and_the_net()
    {
        using var host = new ApplicationTestHost();
        var patient = TestData.CreatePatient();
        var order = TestData.CreateOrder(patient);
        var test = TestData.CreateOrderTest(order);

        test.SetPrice(Money.Create(150m, "EGP"), DateTimeOffset.UtcNow, "lab.tech");

        order.SetAmounts(null, null, null, Percentage.Create(20m));

        host.Db.Seed(patient, order, test);

        await host.Sender.Send(
            new AddAdditiveChargeCommand(order.Id, 10m, "sample collection"),
            CancellationToken.None);

        var result = await host.Sender.Send(
            new PrintPatientInvoiceCommand(order.Id, @"D:\out"),
            CancellationToken.None);

        Assert.Equal(150m, result.GrossTotalPrice);
        Assert.Equal(10m, result.AdditiveCharge);
        Assert.Equal(30m, result.Discount);
        Assert.Equal(130m, result.TotalPrice);
        Assert.Equal(130m, result.AmountDue);

        var totals = host.Renderer.LastRequest!.Sections.Single(section => section.Name == "TOTALS");

        Assert.Equal(4, totals.Rows.Count);
        Assert.Contains("Original price: 150", totals.Rows[0].Cells[0], StringComparison.Ordinal);
        Assert.Contains("Extra charges: 10", totals.Rows[1].Cells[0], StringComparison.Ordinal);
        Assert.Contains("Discount: 30", totals.Rows[2].Cells[0], StringComparison.Ordinal);
        Assert.Contains("Net: 130", totals.Rows[3].Cells[0], StringComparison.Ordinal);
    }
}
