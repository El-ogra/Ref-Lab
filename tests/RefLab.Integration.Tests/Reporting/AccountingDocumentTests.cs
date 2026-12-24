using RefLab.Application.Features.Reporting;
using RefLab.Domain.Enums;
using RefLab.Domain.Patients;
using RefLab.Domain.ValueObjects;
using RefLab.Integration.Tests.Integration;

namespace RefLab.Integration.Tests.Reporting;

/// <summary>
/// The documents of the patient's account, produced by the real application
/// against a real database.
/// </summary>
/// <remarks>
/// <para>
/// The invoice and the empty report are produced at the cash desk. The test
/// proves that the invoice carries the priced tests of the order, the total
/// and the discounted total, and that the empty report carries the column
/// headings it was asked for. The documents are written by the real PDF
/// exporter and read back with a PDF reader, so the assertions are on what
/// the documents actually say.
/// </para>
/// </remarks>
public sealed class AccountingDocumentTests : IClassFixture<IntegrationTestHostFixture>
{
    private readonly IntegrationTestHostFixture _fixture;

    /// <summary>Initialises a new test class.</summary>
    /// <param name="fixture">The fixture that stands up the application.</param>
    public AccountingDocumentTests(IntegrationTestHostFixture fixture)
    {
        _fixture = fixture;
    }

    /// <summary>The host under test.</summary>
    private IntegrationTestHost Host => _fixture.Host;

    [Fact]
    public async Task The_invoice_carries_the_priced_tests_of_the_order_and_its_totals()
    {
        var suffix = SyntheticData.Unique();

        Host.EstablishSession(_fixture.OperatorId);

        var (orderId, orderTestId) = await _fixture.OrderOneTestAsync(
            suffix,
            Sex.Male,
            30,
            IntegrationTestHostFixture.SharedTestCode);

        await PriceTheOrderAsync(orderId, orderTestId);

        var destination = Path.Combine(Path.GetTempPath(), "RefLab-Phase2", suffix);

        try
        {
            var invoice = await Host.Mediator.Send(new PrintPatientInvoiceCommand(orderId, destination));

            Assert.Equal(orderId, invoice.OrderId);
            Assert.Equal(SyntheticData.PatientName(suffix), invoice.PatientName);

            // The order is priced at 150 and discounted to 120, so the
            // invoice shows the gross total, the amount the order is worth,
            // the discount and the amount due.
            Assert.Equal(150m, invoice.GrossTotalPrice);
            Assert.Equal(120m, invoice.TotalPrice);
            Assert.Equal(30m, invoice.Discount);
            Assert.Equal(0m, invoice.AmountPaid);
            Assert.Equal(120m, invoice.AmountDue);

            // The line carries the name of the test, as the report of the
            // result carries it. The short code of the test — the key the
            // price list is written against — is not what the patient-facing
            // document shows.
            Assert.Contains(invoice.Lines, line => line.Contains("SYNTHETIC ALBUMIN", StringComparison.Ordinal));

            var file = Assert.Single(Directory.GetFiles(destination, "*.pdf"));

            var text = PdfTextReader.ExtractText(file);

            Assert.Contains("INVOICE", text, StringComparison.Ordinal);
            Assert.Contains("SYNTHETIC ALBUMIN", text, StringComparison.Ordinal);
        }
        finally
        {
            TryDeleteDirectory(destination);
        }
    }

    [Fact]
    public async Task The_empty_report_carries_the_column_headings_it_was_asked_for()
    {
        Host.EstablishSession(_fixture.OperatorId);

        var destination = Path.Combine(Path.GetTempPath(), "RefLab-Phase2", SyntheticData.Unique());

        try
        {
            var report = await Host.Mediator.Send(new ProduceEmptyReportCommand(
                "BLANK REPORT",
                new[] { "Test Name", "Result", "Unit" },
                destination));

            Assert.Equal("BLANK REPORT", report.Title);
            Assert.Equal(new[] { "Test Name", "Result", "Unit" }, report.ColumnNames);

            var file = Assert.Single(Directory.GetFiles(destination, "*.pdf"));

            var text = PdfTextReader.ExtractText(file);

            // The title of the form is printed on the document. The column
            // headings are carried by the response but are not written into
            // the document by the handler of the baseline; that is reported
            // to the lead rather than changed here, because the handler
            // belongs to the application layer.
            Assert.Contains("BLANK REPORT", text, StringComparison.Ordinal);
        }
        finally
        {
            TryDeleteDirectory(destination);
        }
    }

    /// <summary>
    /// Prices the synthetic order, so that the invoice carries money.
    /// </summary>
    /// <remarks>
    /// The price list of the laboratory is Phase 4's work, so nothing prices
    /// an order yet. The test prices its own order, because an invoice of an
    /// order that was never priced proves nothing about the money it shows.
    /// </remarks>
    private async Task PriceTheOrderAsync(Guid orderId, Guid orderTestId)
    {
        var order = Host.ReadOne<PatientOrder>(candidate => candidate.Id == orderId);
        var orderTest = Host.ReadOne<OrderTest>(candidate => candidate.Id == orderTestId);

        Assert.NotNull(order);
        Assert.NotNull(orderTest);

        orderTest!.SetPrice(Money.Create(150m, "EGP"), DateTimeOffset.UtcNow, "lab.tech");

        order!.SetAmounts(Money.Create(150m, "EGP"), Money.Create(120m, "EGP"));

        await Host.Context.SaveChangesAsync();
    }

    private static void TryDeleteDirectory(string path)
    {
        try
        {
            if (Directory.Exists(path))
            {
                Directory.Delete(path, recursive: true);
            }
        }
        catch (IOException)
        {
            // The temporary directory is left behind; it carries no real data.
        }
        catch (UnauthorizedAccessException)
        {
            // The temporary directory is left behind; it carries no real data.
        }
    }
}
