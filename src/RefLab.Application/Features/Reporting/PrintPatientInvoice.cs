using MediatR;
using RefLab.Application.Abstractions;
using RefLab.Application.Common;
using RefLab.Domain.Enums;
using RefLab.Application.Features.Reporting;
using RefLab.Application.Behaviors;
using RefLab.Domain.Identity;
using RefLab.Application.Features.Results;
using RefLab.Application.Features.Patients;
using RefLab.Domain.Billing;
using RefLab.Domain.Configuration;
using RefLab.Domain.Patients;
using RefLab.Domain.Rules;

namespace RefLab.Application.Features.Reporting;

/// <summary>
/// Prints the invoice of a patient order, showing the ordered tests, the total and the amount due.
/// </summary>
/// <remarks>
/// Legacy evidence: the invoice is printed from the order, with the order total, the discount and the amount settled.
/// </remarks>
public sealed record PrintPatientInvoiceCommand(
    Guid OrderId,
    string DestinationDirectory,
    ReceiptVariant Variant = ReceiptVariant.Itemised) : IRequest<InvoiceDto>, IRequirePermission

{
    /// <inheritdoc />
    public Permission Permission => Permission.HandOverResults;
}

/// <summary>
/// Handles the PrintPatientInvoice use case.
/// </summary>
public sealed class PrintPatientInvoiceHandler : IRequestHandler<PrintPatientInvoiceCommand, InvoiceDto>
{
    private readonly IAppDbContext _db;
    private readonly IReportRenderer _reportRenderer;
    private readonly IPdfExporter _pdfExporter;
    private readonly PrintAuditWriter _audit;
    private readonly ICultureProvider _culture;


    /// <summary>Initialises a new handler.</summary>
    public PrintPatientInvoiceHandler(
        IAppDbContext db,
        IReportRenderer reportRenderer,
        IPdfExporter pdfExporter,
        PrintAuditWriter audit,
        ICultureProvider culture)
    {
        _culture = culture;

        _db = db;
        _reportRenderer = reportRenderer;
        _pdfExporter = pdfExporter;
        _audit = audit;
    }
    /// <inheritdoc />
    public async Task<InvoiceDto> Handle(PrintPatientInvoiceCommand request, CancellationToken cancellationToken)
    {
        var order = _db.Set<PatientOrder>()
            .FirstOrDefault(candidate => candidate.Id == request.OrderId)
            ?? throw new NotFoundException(nameof(PatientOrder), request.OrderId);

        var patient = _db.Set<Patient>()
            .FirstOrDefault(candidate => candidate.Id == order.PatientId)
            ?? throw new NotFoundException(nameof(Patient), order.PatientId.Value);

        var tests = _db.Set<OrderTest>()
            .Where(test => test.OrderId == order.Id)
            .OrderBy(test => test.ArrangementNumber)
            .ToArray();

        // P7-04: the compact receipt suppresses the per-test lines; the
        // itemised receipt prints them. The money is identical in both forms.
        var lines = request.Variant == ReceiptVariant.Compact
            ? Array.Empty<string>()
            : tests
                .Select(test => $"{test.TestName ?? test.TestSimpleName}: {test.Price?.Amount.ToString(_culture.Current) ?? "0"}")
                .ToArray();

        // The cash-desk receipt carries the header and the footer the
        // laboratory configured for it, not a constant of the product.
        var settings = _db.Set<LaboratorySettings>().FirstOrDefault();

        var gross = order.TotalPrice?.Amount ?? tests.Sum(test => test.Price?.Amount ?? 0m);

        // The extra charge the cash desk added to the account. It is not a
        // discount: it is collected from the patient on top of the money the
        // tests of the order are worth.
        var charge = order.AdditiveCharge?.Amount ?? 0m;

        // The net the order is worth: the discounted total plus the extra
        // charge. It is the figure the invoice, the order and the stock take
        // all carry.
        var net = order.TotalPriceAfterDiscount?.Amount ?? gross;
        var total = net;

        // The discount is the value the discount took off the gross total.
        // It is computed from the price and from the net, and never from the
        // commission: the commission is the referring party's figure, and it
        // must never appear on the patient's invoice, nor take part in the
        // money the patient is shown.
        var discount = OrderAmountsRule.DiscountAmount(
            gross,
            order.TotalPriceAfterDiscount?.Amount,
            charge);

        // The amount still owed is what the patient has not paid yet. It is
        // measured against the payments recorded against the order, so that
        // an invoice shows the outstanding balance rather than the full
        // amount whatever has already been settled.
        // The payments are read and summed in the process, exactly as the
        // balance rule of the domain sums them: the sum of a monetary column
        // is not translatable by every provider the test harness runs on.
        var payments = _db.Set<Payment>()
            .Where(payment => payment.OrderId == order.Id)
            .ToArray();

        var paid = payments.Sum(payment => payment.Amount.Amount);

        var due = Math.Max(0m, net - paid);

        // The renderer composes a table with one column per cell of the
        // first row. A compact receipt suppresses the per-test lines, but it
        // still carries one total line so that the document can be composed.
        var renderedLines = lines.Length == 0
            ? new[] { $"Total: {total.ToString(_culture.Current)} {order.CurrencyCode}" }
            : lines;

        // The money of the invoice, in the order the laboratory's rule
        // states: the original price, then the extra charges, then the
        // discount, then the net. The extra-charge line appears only when the
        // cash desk added a charge to the account; an order without a charge
        // carries no such line. The referring party's commission is not one of
        // these lines and never appears on this document.
        var moneyRows = new List<ReportRow>
        {
            new ReportRow(new[] { $"Original price: {gross.ToString(_culture.Current)} {order.CurrencyCode}" }),
        };

        if (charge > 0m)
        {
            moneyRows.Add(new ReportRow(new[] { $"Extra charges: {charge.ToString(_culture.Current)} {order.CurrencyCode}" }));
        }

        moneyRows.Add(new ReportRow(new[] { $"Discount: {discount.ToString(_culture.Current)} {order.CurrencyCode}" }));
        moneyRows.Add(new ReportRow(new[] { $"Net: {total.ToString(_culture.Current)} {order.CurrencyCode}" }));

        var document = _reportRenderer.RenderLaboratoryReport(new ReportRenderRequest(
            "INVOICE",
            null,
            patient.Name,
            order.LegacyIdentifier?.Value,
            null,
            null,
            order.RequestDate.ToString("d", _culture.Current),
            null,
            settings?.ConnectionReceiptHeader,
            settings?.ConnectionReceiptFooter,
            new[]
            {
                new ReportSection("Invoice", renderedLines.Select(line => new ReportRow(new[] { line })).ToArray()),
                new ReportSection("TOTALS", moneyRows),
            },
            Role: PrinterRole.Zarf));

        var exported = await _pdfExporter.ExportAsync(document, request.DestinationDirectory, cancellationToken);

        await _audit.WriteAsync(tests.FirstOrDefault()?.Id, ReportCategory.Individual, "Invoice");

        return new InvoiceDto(
            order.Id,
            order.LegacyIdentifier?.Value,
            patient.Name,
            order.CurrencyCode,
            total,
            discount,
            paid,
            due,
            lines,
            new RenderedDocumentDto(exported.FileName, exported.FullPath, exported.Category, exported.Print),
            gross,
            order.AdditiveCharge?.Amount ?? 0m,
            request.Variant);
    }
}
