using MediatR;
using Microsoft.Extensions.DependencyInjection;
using RefLab.Application.Common;
using RefLab.Application.Features.Reporting;
using RefLab.Application.Features.Results;
using RefLab.Presentation.Common;
using RefLab.Presentation.Tests.Fakes;
using RefLab.Presentation.ViewModels;

namespace RefLab.Presentation.Tests.ViewModels;

/// <summary>
/// The accounting and cash desk screen.
/// </summary>
/// <remarks>
/// The screen settles the account of a patient order and produces the two
/// documents of the cash desk: the invoice of the order and the blank
/// laboratory report form. The tests cover the guards of the two commands,
/// the requests they dispatch and the file they report back to the operator.
/// </remarks>
public sealed class AccountingViewModelTests
{
    [Fact]
    public void The_invoice_command_refuses_when_no_order_is_named()
    {
        using var host = new PresentationTestHost(StubMediator.Immediate(_ => null));

        var viewModel = CreateViewModel(host);

        viewModel.DestinationDirectory = @"C:\Synthetic\Reports";

        viewModel.PrintInvoiceCommand.Execute(null);

        Assert.Equal("An order is required.", viewModel.ErrorMessage);
        Assert.Null(viewModel.StatusMessage);
    }

    [Fact]
    public void The_invoice_command_refuses_when_no_destination_is_chosen()
    {
        using var host = new PresentationTestHost(StubMediator.Immediate(_ => null));

        var viewModel = CreateViewModel(host);

        viewModel.OrderId = Guid.NewGuid();
        viewModel.DestinationDirectory = "   ";

        viewModel.PrintInvoiceCommand.Execute(null);

        Assert.Equal("Choose a destination directory first.", viewModel.ErrorMessage);
    }

    [Fact]
    public async Task The_invoice_command_is_dispatched_with_its_order_and_its_destination()
    {
        var orderId = Guid.NewGuid();

        var mediator = StubMediator.Immediate(request =>
            request is PrintPatientInvoiceCommand ? CreateInvoice(orderId) : null);

        using var host = new PresentationTestHost(mediator);

        var viewModel = CreateViewModel(host);

        viewModel.OrderId = orderId;
        viewModel.DestinationDirectory = @"C:\Synthetic\Reports";

        await viewModel.PrintInvoiceCommand.ExecuteAsync(null);

        var sent = Assert.IsType<PrintPatientInvoiceCommand>(
            Assert.Single(mediator.Sent, item => item is PrintPatientInvoiceCommand));

        Assert.Equal(orderId, sent.OrderId);
        Assert.Equal(@"C:\Synthetic\Reports", sent.DestinationDirectory);

        // The file the invoice was written to is surfaced to the operator.
        Assert.Equal(@"C:\Synthetic\Reports\INVOICE.pdf", viewModel.LastInvoicePath);
        Assert.Contains(@"C:\Synthetic\Reports\INVOICE.pdf", viewModel.StatusMessage!, StringComparison.Ordinal);
    }

    [Fact]
    public void The_empty_report_command_refuses_when_no_title_is_typed()
    {
        using var host = new PresentationTestHost(StubMediator.Immediate(_ => null));

        var viewModel = CreateViewModel(host);

        viewModel.EmptyReportTitle = "   ";
        viewModel.DestinationDirectory = @"C:\Synthetic\Reports";

        viewModel.ProduceEmptyReportCommand.Execute(null);

        Assert.Equal("A report title is required.", viewModel.ErrorMessage);
    }

    [Fact]
    public void The_empty_report_command_refuses_when_no_column_is_typed()
    {
        using var host = new PresentationTestHost(StubMediator.Immediate(_ => null));

        var viewModel = CreateViewModel(host);

        viewModel.EmptyReportColumnNames = "  ,  ";
        viewModel.DestinationDirectory = @"C:\Synthetic\Reports";

        viewModel.ProduceEmptyReportCommand.Execute(null);

        Assert.Equal("At least one column name is required.", viewModel.ErrorMessage);
    }

    [Fact]
    public async Task The_empty_report_command_is_dispatched_with_its_title_columns_and_destination()
    {
        var mediator = StubMediator.Immediate(request =>
            request is ProduceEmptyReportCommand ? CreateEmptyReport() : null);

        using var host = new PresentationTestHost(mediator);

        var viewModel = CreateViewModel(host);

        viewModel.EmptyReportTitle = "BLANK REPORT";
        viewModel.EmptyReportColumnNames = "Test Name, Result, Unit";
        viewModel.DestinationDirectory = @"C:\Synthetic\Reports";

        await viewModel.ProduceEmptyReportCommand.ExecuteAsync(null);

        var sent = Assert.IsType<ProduceEmptyReportCommand>(
            Assert.Single(mediator.Sent, item => item is ProduceEmptyReportCommand));

        Assert.Equal("BLANK REPORT", sent.Title);
        Assert.Equal(new[] { "Test Name", "Result", "Unit" }, sent.ColumnNames);
        Assert.Equal(@"C:\Synthetic\Reports", sent.DestinationDirectory);

        // The file the empty report was written to is surfaced to the
        // operator.
        Assert.Equal(@"C:\Synthetic\Reports\BLANK_REPORT.pdf", viewModel.LastEmptyReportPath);
        Assert.Contains(@"C:\Synthetic\Reports\BLANK_REPORT.pdf", viewModel.StatusMessage!, StringComparison.Ordinal);
    }

    private static AccountingViewModel CreateViewModel(PresentationTestHost host)
    {
        var executor = host.Services.GetRequiredService<RequestExecutor>();

        return new AccountingViewModel(executor);
    }

    private static InvoiceDto CreateInvoice(Guid orderId) =>
        new(
            orderId,
            "1511032410037",
            "SYNTHETIC PATIENT",
            "EGP",
            150m,
            30m,
            20m,
            100m,
            new[] { "SYNALB: 150" },
            new RenderedDocumentDto("INVOICE.pdf", @"C:\Synthetic\Reports\INVOICE.pdf", "Individual"));

    private static EmptyReportDto CreateEmptyReport() =>
        new(
            "BLANK REPORT",
            null,
            new[] { "Test Name", "Result", "Unit" },
            new RenderedDocumentDto("BLANK_REPORT.pdf", @"C:\Synthetic\Reports\BLANK_REPORT.pdf", "Individual"));
}
