using MediatR;
using RefLab.Application.Abstractions;
using RefLab.Application.Common;
using RefLab.Domain.Enums;
using RefLab.Application.Features.Reporting;
using RefLab.Domain.Configuration;
using RefLab.Application.Behaviors;
using RefLab.Domain.Identity;
using RefLab.Domain.Patients;

namespace RefLab.Application.Features.Worksheets;

/// <summary>
/// Builds a work sheet over a test or a test group in a period, and writes it to a PDF.
/// </summary>
/// <remarks>
/// Legacy evidence: the vendor guide documents the work sheet over a test or a test group in a period.
/// </remarks>
public sealed record BuildTestGroupWorkSheetCommand(DateTimeOffset From, DateTimeOffset To, string DestinationDirectory, int? TestCode = null, int? SubGroupCode = null) : IRequest<WorkSheetDto>, IRequirePermission

{
    /// <inheritdoc />
    public Permission Permission => Permission.PrintReports;
}

/// <summary>
/// Handles the BuildTestGroupWorkSheet use case.
/// </summary>
public sealed class BuildTestGroupWorkSheetHandler : IRequestHandler<BuildTestGroupWorkSheetCommand, WorkSheetDto>
{
    private readonly IAppDbContext _db;
    private readonly IReportRenderer _reportRenderer;
    private readonly IPdfExporter _pdfExporter;
    private readonly PrintAuditWriter _audit;

    /// <summary>Initialises a new handler.</summary>
    public BuildTestGroupWorkSheetHandler(
        IAppDbContext db,
        IReportRenderer reportRenderer,
        IPdfExporter pdfExporter,
        PrintAuditWriter audit)
    {
        _db = db;
        _reportRenderer = reportRenderer;
        _pdfExporter = pdfExporter;
        _audit = audit;
    }
    /// <inheritdoc />
    public async Task<WorkSheetDto> Handle(BuildTestGroupWorkSheetCommand request, CancellationToken cancellationToken)
    {
        if (request.TestCode is null && request.SubGroupCode is null)
        {
            throw new RequestValidationException(
                new[] { "A test code or a test-group code must be supplied." });
        }

        var orders = _db.Set<PatientOrder>()
            .Where(order => order.RequestDate >= request.From && order.RequestDate <= request.To)
            .ToArray();

        var orderIds = orders.Select(order => order.Id).ToArray();

        var tests = _db.Set<OrderTest>()
            .Where(test => orderIds.Contains(test.OrderId))
            .ToArray();

        if (request.TestCode.HasValue)
        {
            tests = tests.Where(test => test.TestCode == request.TestCode.Value).ToArray();
        }

        if (request.SubGroupCode.HasValue)
        {
            tests = tests.Where(test => test.SubGroupCode == request.SubGroupCode.Value).ToArray();
        }

        // The per-test patient count closes the sheet: it is the number of
        // patients the test was performed on. It is counted from the rows the
        // sheet carries, so that the count and the rows cannot disagree.
        var testOrderIds = tests
            .Select(test => test.OrderId)
            .ToHashSet();

        var patientIds = orders
            .Where(order => testOrderIds.Contains(order.Id))
            .Select(order => order.PatientId)
            .Distinct()
            .ToArray();

        var patientCount = patientIds.Length;

        // Only the patients the sheet lists are read. The whole patient
        // table is not loaded, so the memory the sheet needs grows with the
        // sheet and not with the size of the laboratory.
        var patients = _db.Set<Patient>()
            .Where(patient => patientIds.Contains(patient.Id))
            .ToArray();

        var ordersById = orders.ToDictionary(order => order.Id);

        var rows = tests
            .OrderBy(test => test.RequestDate)
            .Select(test =>
            {
                var order = ordersById[test.OrderId];
                var patientName = patients
                    .FirstOrDefault(patient => patient.Id == order.PatientId)?.Name ?? string.Empty;

                return new WorkSheetRowDto(
                    test.Id.ToString("N"),
                    patientName,
                    new[]
                    {
                        order.LegacyIdentifier?.Value ?? string.Empty,
                        test.TestName ?? test.TestSimpleName,
                        test.Result?.Text ?? string.Empty,
                        test.TestUnit ?? string.Empty,
                        test.Classification?.ToString() ?? string.Empty,
                    });
            })
            .ToArray();

        var document = _reportRenderer.RenderLaboratoryReport(new ReportRenderRequest(
            "TEST GROUP WORK SHEET",
            null,
            null,
            null,
            null,
            null,
            request.From.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture),
            request.To.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture),
            null,
            // The count header: the number of patients the test was performed
            // on is stated at the foot of the sheet.
            $"Patients: {patientCount}",
            new[]
            {
                new ReportSection(
                    "Tests",
                    rows.Select(row => new ReportRow(new[] { row.Label }.Concat(row.Cells).ToArray())).ToArray()),
            },
            Role: PrinterRole.WorkSheet));

        var exported = await _pdfExporter.ExportAsync(document, request.DestinationDirectory, cancellationToken);

        await _audit.WriteAsync(null, ReportCategory.Individual, "Work sheet");

        return new WorkSheetDto(
            "TEST GROUP WORK SHEET",
            request.From,
            request.To,
            request.TestCode.HasValue
                ? $"Test {request.TestCode}"
                : $"Test group {request.SubGroupCode}",
            rows.Length,
            rows);
    }
}
