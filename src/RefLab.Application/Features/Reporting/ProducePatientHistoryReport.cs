using MediatR;
using RefLab.Application.Abstractions;
using RefLab.Application.Common;
using RefLab.Application.Features.Reporting;
using RefLab.Application.Behaviors;
using RefLab.Domain.Enums;
using RefLab.Domain.Identity;
using RefLab.Domain.Patients;
using RefLab.Domain.ValueObjects;

namespace RefLab.Application.Features.Reporting;

/// <summary>
/// Builds the history of one patient or of several patients over a period, and
/// writes it to a PDF.
/// </summary>
/// <remarks>
/// <para>
/// The history document lists the visits of the patient with their dates and
/// their results, so that the clinician reads the current result against
/// everything the laboratory has reported before. The reference system shows
/// exactly this: the patient's visits with the dates and the tests of each.
/// </para>
/// <para>
/// The document may cover one patient or several. A laboratory that reviews a
/// batch of patients — a round of therapy, for instance — issues one document
/// for the whole batch, and a history that could only ever describe one
/// patient at a time could not be produced for that work.
/// </para>
/// <para>
/// The document carries the previous results the laboratory recorded when a
/// repeated analyte was measured, so that the sheet the laboratory keeps and
/// the document the laboratory issues are read together.
/// </para>
/// </remarks>
public sealed record ProducePatientHistoryReportCommand(
    DateTimeOffset From,
    DateTimeOffset To,
    IReadOnlyList<Guid> PatientIds,
    string DestinationDirectory) : IRequest<PatientHistoryReportDto>, IRequirePermission
{
    /// <inheritdoc />
    public Permission Permission => Permission.PrintReports;
}

/// <summary>
/// One recorded result of the history of a patient.
/// </summary>
public sealed record PatientHistoryVisitDto(
    Guid PatientId,
    string PatientName,
    DateTimeOffset VisitDate,
    string TestName,
    string? Value,
    string? Unit,
    string? Flag);

/// <summary>
/// The history of one patient or of several patients over a period.
/// </summary>
public sealed record PatientHistoryReportDto(
    string Title,
    DateTimeOffset From,
    DateTimeOffset To,
    int PatientCount,
    int VisitCount,
    IReadOnlyList<PatientHistoryVisitDto> Visits,
    RenderedDocumentDto? Document);

/// <summary>
/// Handles the ProducePatientHistoryReport use case.
/// </summary>
public sealed class ProducePatientHistoryReportHandler
    : IRequestHandler<ProducePatientHistoryReportCommand, PatientHistoryReportDto>
{
    private readonly IAppDbContext _db;
    private readonly IReportRenderer _reportRenderer;
    private readonly IPdfExporter _pdfExporter;
    private readonly PrintAuditWriter _audit;

    /// <summary>Initialises a new handler.</summary>
    public ProducePatientHistoryReportHandler(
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
    public async Task<PatientHistoryReportDto> Handle(
        ProducePatientHistoryReportCommand request,
        CancellationToken cancellationToken)
    {
        // The patients are selected by the database, and the period by the
        // application layer when the caller names the patients: the report
        // loads the visits of the period in any case, and the visits of a
        // patient are the cheaper selection.
        var selectedPatientIds = request.PatientIds
            .Select(PatientId.From)
            .ToArray();

        var selectedOrders = selectedPatientIds.Length > 0
            ? _db.Set<PatientOrder>()
                .Where(order => selectedPatientIds.Contains(order.PatientId))
                .ToArray()
            : _db.Set<PatientOrder>()
                .Where(order => order.RequestDate >= request.From && order.RequestDate <= request.To)
                .ToArray();

        var orders = selectedOrders
            .Where(order => order.RequestDate >= request.From && order.RequestDate <= request.To)
            .ToArray();

        var orderIds = orders.Select(order => order.Id).ToArray();

        var tests = _db.Set<OrderTest>()
            .Where(test => orderIds.Contains(test.OrderId))
            .ToArray();

        var patients = _db.Set<Patient>().ToArray();

        // A visit is a result the laboratory reported. The visits without a
        // result carry nothing to read.
        var visits = tests
            .Where(test => test.Result is not null)
            .OrderBy(test => test.RequestDate)
            .Select(test =>
            {
                var order = orders.First(candidate => candidate.Id == test.OrderId);

                var patientName = patients
                    .FirstOrDefault(patient => patient.Id == order.PatientId)?.Name ?? string.Empty;

                return new PatientHistoryVisitDto(
                    order.PatientId.Value,
                    patientName,
                    order.RequestDate,
                    test.TestName ?? test.TestSimpleName,
                    test.Result?.Text,
                    test.TestUnit,
                    test.Classification?.ToString());
            })
            .ToArray();

        // The previous results the laboratory recorded when a repeated
        // analyte was measured. The sheets belong to the patients of the
        // selected visits.
        var sheetPatientIds = orders
            .Select(order => order.PatientId)
            .Distinct()
            .ToArray();

        var sheets = _db.Set<PatientHistory>()
            .Where(sheet => sheetPatientIds.Contains(sheet.PatientId))
            .OrderBy(sheet => sheet.Selector)
            .ToArray();

        var sections = new List<ReportSection>
        {
            new ReportSection(
                "Visits",
                visits.Select(visit => new ReportRow(new[]
                {
                    visit.PatientName,
                    visit.VisitDate.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture),
                    visit.TestName,
                    visit.Value ?? string.Empty,
                    visit.Unit ?? string.Empty,
                    visit.Flag ?? string.Empty,
                })).ToArray()),
        };

        var recorded = sheets
            .Select(PatientHistorySheet.ReadPreviousResult)
            .Where(recordedResult => recordedResult is not null)
            .Select(recordedResult => recordedResult!)
            .ToArray();

        if (recorded.Length > 0)
        {
            sections.Add(new ReportSection(
                "Recorded previous results",
                recorded.Select(recordedResult => new ReportRow(new[]
                {
                    recordedResult.TestName,
                    recordedResult.Value ?? string.Empty,
                    recordedResult.Unit ?? string.Empty,
                })).ToArray()));
        }

        var document = _reportRenderer.RenderLaboratoryReport(new ReportRenderRequest(
            "PATIENT HISTORY",
            null,
            null,
            null,
            null,
            null,
            request.From.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture),
            request.To.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture),
            null,
            null,
            sections));

        var exported = await _pdfExporter.ExportAsync(document, request.DestinationDirectory, cancellationToken);

        await _audit.WriteAsync(null, ReportCategory.Individual, "History report");

        return new PatientHistoryReportDto(
            "PATIENT HISTORY",
            request.From,
            request.To,
            visits.Select(visit => visit.PatientId).Distinct().Count(),
            visits.Length,
            visits,
            new RenderedDocumentDto(exported.FileName, exported.FullPath, exported.Category, exported.Print));
    }
}
