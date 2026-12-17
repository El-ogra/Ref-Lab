using RefLab.Application.Common;
using RefLab.Application.Features.Reporting;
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
}
