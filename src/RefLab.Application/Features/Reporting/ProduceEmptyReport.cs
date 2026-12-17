using MediatR;
using RefLab.Application.Abstractions;
using RefLab.Application.Common;
using RefLab.Domain.Enums;
using RefLab.Application.Features.Reporting;
using RefLab.Application.Behaviors;
using RefLab.Domain.Identity;
using RefLab.Application.Features.Results;

namespace RefLab.Application.Features.Reporting;

/// <summary>
/// Produces an empty report template with the requested column headings.
/// </summary>
/// <remarks>
/// Legacy evidence: the vendor guide documents the capability of producing an empty report — a blank laboratory report form.
/// </remarks>
public sealed record ProduceEmptyReportCommand(string Title, IReadOnlyList<string> ColumnNames, string DestinationDirectory, string? Subtitle = null) : IRequest<EmptyReportDto>, IRequirePermission

{
    /// <inheritdoc />
    public Permission Permission => Permission.PrintReports;
}

/// <summary>
/// Handles the ProduceEmptyReport use case.
/// </summary>
public sealed class ProduceEmptyReportHandler : IRequestHandler<ProduceEmptyReportCommand, EmptyReportDto>
{
    private readonly IReportRenderer _reportRenderer;
    private readonly IPdfExporter _pdfExporter;
    private readonly PrintAuditWriter _audit;

    /// <summary>Initialises a new handler.</summary>
    public ProduceEmptyReportHandler(
        IReportRenderer reportRenderer,
        IPdfExporter pdfExporter,
        PrintAuditWriter audit)
    {
        _reportRenderer = reportRenderer;
        _pdfExporter = pdfExporter;
        _audit = audit;
    }
    /// <inheritdoc />
    public async Task<EmptyReportDto> Handle(ProduceEmptyReportCommand request, CancellationToken cancellationToken)
    {
        var document = _reportRenderer.RenderLaboratoryReport(new ReportRenderRequest(
            request.Title,
            request.Subtitle,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            new[]
            {
                new ReportSection(
                    request.Title,
                    new[]
                    {
                        // The empty report is a template: the headings the
                        // laboratory asked for are written into it, and the
                        // rows beneath them are left for the laboratory to
                        // fill in.
                        new ReportRow(request.ColumnNames.ToArray()),
                    }),
            }));

        var exported = await _pdfExporter.ExportAsync(document, request.DestinationDirectory, cancellationToken);

        await _audit.WriteAsync(null, ReportCategory.Individual, "Empty report");

        return new EmptyReportDto(
            request.Title,
            request.Subtitle,
            request.ColumnNames,
            new RenderedDocumentDto(exported.FileName, exported.FullPath, exported.Category, exported.Print));
    }
}
