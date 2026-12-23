using MediatR;
using RefLab.Application.Abstractions;
using RefLab.Application.Common;
using RefLab.Application.Features.Reporting;
using RefLab.Domain.Configuration;
using RefLab.Application.Behaviors;
using RefLab.Domain.ClinicalKnowledge;
using RefLab.Domain.Enums;
using RefLab.Domain.Identity;
using RefLab.Domain.Patients;

namespace RefLab.Application.Features.Worksheets;

/// <summary>
/// Builds the census of the tests performed in a period, and writes it to a PDF.
/// </summary>
/// <remarks>
/// <para>
/// The census is the third work-sheet product of the laboratory: the two
/// work sheets list the cases and the results of a selection, and the census
/// answers the question the bench asks of a period — how many times each
/// analyte was carried out.
/// </para>
/// <para>
/// An <b>execution</b> is one requested test of one order. The census counts
/// the executions of every analyte in the period, and nothing else: a test
/// that was requested and never resulted is still an execution of that
/// analyte, and the bench counts the work it was asked to do.
/// </para>
/// <para>
/// The counts are aggregated by the database. The result set of a busy
/// laboratory is large, and a census that brought every row of the period into
/// the application layer in order to count them would be the one work-sheet
/// product that the laboratory cannot run on a busy day.
/// </para>
/// </remarks>
public sealed record BuildPeriodCensusCommand(
    DateTimeOffset From,
    DateTimeOffset To,
    string DestinationDirectory) : IRequest<PeriodCensusDto>, IRequirePermission
{
    /// <inheritdoc />
    public Permission Permission => Permission.PrintReports;
}

/// <summary>
/// One analyte of the census, with the number of times it was carried out.
/// </summary>
public sealed record PeriodCensusRowDto(
    int TestCode,
    string TestName,
    int ExecutionCount);

/// <summary>
/// The census of the tests performed in a period.
/// </summary>
public sealed record PeriodCensusDto(
    string Title,
    DateTimeOffset From,
    DateTimeOffset To,
    int TestCount,
    int TotalExecutions,
    IReadOnlyList<PeriodCensusRowDto> Rows,
    RenderedDocumentDto? Document);

/// <summary>
/// Handles the BuildPeriodCensus use case.
/// </summary>
public sealed class BuildPeriodCensusHandler
    : IRequestHandler<BuildPeriodCensusCommand, PeriodCensusDto>
{
    private readonly IAppDbContext _db;
    private readonly IReportRenderer _reportRenderer;
    private readonly IPdfExporter _pdfExporter;
    private readonly PrintAuditWriter _audit;
    private readonly ICultureProvider _culture;


    /// <summary>Initialises a new handler.</summary>
    public BuildPeriodCensusHandler(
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
    public async Task<PeriodCensusDto> Handle(
        BuildPeriodCensusCommand request,
        CancellationToken cancellationToken)
    {
        // The orders of the period are selected first, and the executions are
        // counted where the rows live. Only the counts come back.
        var orderIds = _db.Set<PatientOrder>()
            .Where(order => order.RequestDate >= request.From && order.RequestDate <= request.To)
            .Select(order => order.Id);

        var counts = _db.Set<OrderTest>()
            .Where(test => orderIds.Contains(test.OrderId))
            .GroupBy(test => test.TestCode)
            .Select(group => new { TestCode = group.Key, ExecutionCount = group.Count() })
            .ToArray();

        var codes = counts.Select(count => count.TestCode).ToArray();

        var names = _db.Set<TestDefinition>()
            .Where(definition => codes.Contains(definition.Code))
            .Select(definition => new { definition.Code, definition.Name })
            .ToDictionary(definition => definition.Code, definition => definition.Name);

        var rows = counts
            .OrderBy(count => count.TestCode)
            .Select(count => new PeriodCensusRowDto(
                count.TestCode,
                names.TryGetValue(count.TestCode, out var name) ? name : string.Empty,
                count.ExecutionCount))
            .ToArray();

        var document = _reportRenderer.RenderLaboratoryReport(new ReportRenderRequest(
            "PERIOD CENSUS",
            null,
            null,
            null,
            null,
            null,
            request.From.ToString("d", _culture.Current),
            request.To.ToString("d", _culture.Current),
            null,
            null,
            new[]
            {
                new ReportSection(
                    "Tests performed",
                    rows.Select(row => new ReportRow(new[]
                    {
                        row.TestCode.ToString(System.Globalization.CultureInfo.InvariantCulture),
                        row.TestName,
                        row.ExecutionCount.ToString(System.Globalization.CultureInfo.InvariantCulture),
                    })).ToArray()),
            },
            Role: PrinterRole.WorkSheet));

        var exported = await _pdfExporter.ExportAsync(document, request.DestinationDirectory, cancellationToken);

        await _audit.WriteAsync(null, ReportCategory.Individual, "Period census");

        return new PeriodCensusDto(
            "PERIOD CENSUS",
            request.From,
            request.To,
            rows.Length,
            rows.Sum(row => row.ExecutionCount),
            rows,
            new RenderedDocumentDto(exported.FileName, exported.FullPath, exported.Category, exported.Print));
    }
}
