using MediatR;
using RefLab.Application.Abstractions;
using RefLab.Application.Common;
using RefLab.Application.Features.Reporting;
using RefLab.Application.Behaviors;
using RefLab.Application.Features.Results;
using RefLab.Domain.Configuration;
using RefLab.Domain.Enums;
using RefLab.Domain.Identity;
using RefLab.Domain.Patients;

namespace RefLab.Application.Features.Reporting;

/// <summary>
/// Builds one document that carries a selected, ordered set of one patient's
/// tests, and writes it to a PDF.
/// </summary>
/// <remarks>
/// <para>
/// This is <b>not</b> the period-wide consolidated report. The consolidated
/// report — <see cref="ProduceConsolidatedReportCommand"/> — lists the
/// results of every patient of a period, one line each, and is a
/// management listing. This operation builds the report of <em>one</em>
/// patient, carrying exactly the tests the operator transferred to it, in the
/// order the operator put them in. The two products are different documents
/// and keep different names.
/// </para>
/// <para>
/// The operator selects the tests on the patient's list and reorders them
/// before the document is issued, so that the document reads in the order the
/// clinician asked for rather than in the order the tests were requested.
/// </para>
/// <para>
/// The document is built by <see cref="LaboratoryReportBuilder"/>, so that it
/// is laid out exactly like every other laboratory report of the product.
/// </para>
/// </remarks>
public sealed record ProducePatientReportCommand(
    Guid OrderId,
    IReadOnlyList<int> TestCodes,
    ReportCategory Category,
    string DestinationDirectory) : IRequest<PatientReportDto>, IRequirePermission
{
    /// <inheritdoc />
    public Permission Permission => Permission.PrintReports;
}

/// <summary>
/// One result line of a patient report.
/// </summary>
public sealed record PatientReportRowDto(
    int TestCode,
    string TestName,
    string? Value,
    string? Unit,
    string? Flag,
    string? NormalRangeText);

/// <summary>
/// The report of one patient, carrying the selected tests in the selected order.
/// </summary>
public sealed record PatientReportDto(
    Guid OrderId,
    string PatientName,
    string Title,
    IReadOnlyList<PatientReportRowDto> Rows,
    RenderedDocumentDto? Document);

/// <summary>
/// Handles the ProducePatientReport use case.
/// </summary>
public sealed class ProducePatientReportHandler
    : IRequestHandler<ProducePatientReportCommand, PatientReportDto>
{
    private readonly IAppDbContext _db;
    private readonly IReportRenderer _reportRenderer;
    private readonly IPdfExporter _pdfExporter;
    private readonly PrintAuditWriter _audit;
    private readonly IClock _clock;
    private readonly ICultureProvider _culture;


    /// <summary>Initialises a new handler.</summary>
    public ProducePatientReportHandler(
        IAppDbContext db,
        IReportRenderer reportRenderer,
        IPdfExporter pdfExporter,
        IClock clock,
        PrintAuditWriter audit,
        ICultureProvider culture)
    {
        _culture = culture;

        _db = db;
        _reportRenderer = reportRenderer;
        _pdfExporter = pdfExporter;
        _audit = audit;
        _clock = clock;
    }

    /// <inheritdoc />
    public async Task<PatientReportDto> Handle(
        ProducePatientReportCommand request,
        CancellationToken cancellationToken)
    {
        if (request.TestCodes.Count == 0)
        {
            throw new RequestValidationException(
                new[] { "At least one test must be selected for the report." });
        }

        var order = _db.Set<PatientOrder>()
            .FirstOrDefault(candidate => candidate.Id == request.OrderId)
            ?? throw new NotFoundException(nameof(PatientOrder), request.OrderId);

        var patient = _db.Set<Patient>()
            .FirstOrDefault(candidate => candidate.Id == order.PatientId)
            ?? throw new NotFoundException(nameof(Patient), order.PatientId.Value);

        var tests = _db.Set<OrderTest>()
            .Where(test => test.OrderId == order.Id)
            .ToArray();

        // The tests are taken in the order the operator selected them, and
        // only those: the document carries the selection and nothing else.
        var selected = new List<OrderTest>();

        foreach (var code in request.TestCodes)
        {
            var test = tests.FirstOrDefault(candidate => candidate.TestCode == code);

            if (test is null)
            {
                throw new NotFoundException(nameof(OrderTest), code);
            }

            selected.Add(test);
        }

        var settings = _db.Set<LaboratorySettings>().FirstOrDefault();

        // The previous result of every repeated analyte is carried with the
        // test it belongs to, so that the clinician reads the report against
        // the patient's history.
        var previousResults = new Dictionary<Guid, OrderTest>();

        foreach (var test in selected)
        {
            var previous = PatientHistoryResolver.FindPreviousResult(_db, test);

            if (previous is not null)
            {
                previousResults[test.Id] = previous;
            }
        }

        var document = _reportRenderer.RenderLaboratoryReport(
            LaboratoryReportBuilder.Build(
                selected,
                order,
                patient,
                settings,
                request.Category,
                _clock.UtcNow,
                previousResults,
                _culture.Current));

        var exported = await _pdfExporter.ExportAsync(document, request.DestinationDirectory, cancellationToken);

        await _audit.WriteAsync(null, ReportCategory.Individual, "Patient report");

        var rows = selected
            .Select(test => new PatientReportRowDto(
                test.TestCode,
                test.TestName ?? test.TestSimpleName,
                test.Result?.Text,
                test.TestUnit,
                test.Classification is ResultClassification.High or ResultClassification.Low
                    ? test.Classification.Value.ToString()
                    : null,
                test.ReferenceSnapshot?.Interval.RangeText))
            .ToArray();

        return new PatientReportDto(
            order.Id,
            patient.Name,
            "LABORATORY REPORT",
            rows,
            new RenderedDocumentDto(exported.FileName, exported.FullPath, exported.Category, exported.Print));
    }
}
