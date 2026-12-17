using RefLab.Application.Abstractions;
using RefLab.Application.Common;

namespace RefLab.Infrastructure.Reports;

/// <summary>
/// Prepares the document of a laboratory report.
/// </summary>
/// <remarks>
/// <para>
/// The legacy system produced no PDF at all: it dispatched the print job to a
/// hard-coded external driver named <c>Bullzip PDF Printer</c>. Ref Lab
/// replaces that coupling with a first-class renderer behind the
/// <see cref="IReportRenderer"/> abstraction, so the PDF engine can be replaced
/// without touching the application layer.
/// </para>
/// <para>
/// <b>Phase 5 (P5-01): the renderer no longer composes a document.</b> It
/// prepared a QuestPDF document and returned a plain description of it, and
/// the composed document was thrown away while the exporter composed a
/// second one. The exporter is now the only composition path of the product,
/// and the renderer prepares the data the exporter writes.
/// </para>
/// </remarks>
public sealed class QuestPdfReportRenderer : IReportRenderer
{
    private readonly IReportAppearanceProvider? _appearance;

    /// <summary>
    /// Initialises a new renderer.
    /// </summary>
    /// <param name="appearance">
    /// The provider of the laboratory's appearance. When the provider is
    /// absent — or when the request already carries the appearance — the
    /// document is prepared with the defaults of the product.
    /// </param>
    public QuestPdfReportRenderer(IReportAppearanceProvider? appearance = null)
    {
        _appearance = appearance;
    }

    /// <inheritdoc />
    public ReportDocument RenderLaboratoryReport(ReportRenderRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var appearance = _appearance?.Get();

        var layout = request.Layout ?? appearance?.Layout;

        var identity = request.Identity ?? appearance?.Identity;

        var sections = request.Sections
            .Select(section => new ReportSection(section.Name, section.Rows))
            .ToArray();

        // The printer of the role of the document. The laboratory binds a
        // printer to each role, and the document is sent to the printer of
        // the role it belongs to.
        var printerName = appearance is not null &&
            appearance.Printers.TryGetValue(request.Role.ToString(), out var bound)
            ? bound
            : null;

        return new ReportDocument(
            request.Title,
            request.Subtitle,
            sections,
            request.HeaderText,
            request.FooterText,
            BuildPatientLine(request),
            request.Category,
            request.DoctorSignature,
            request.DoctorName,
            request.ThanksText,
            request.LabLogoPath,
            request.ReportLogoPath,
            request.LogoWidthPx,
            request.LogoHeightPx,
            layout,
            identity,
            request.Role,
            printerName);
    }

    /// <summary>
    /// Builds the patient line of the document.
    /// </summary>
    /// <remarks>
    /// The referring physician is named on the line, because the document has
    /// to say who requested the work.
    /// </remarks>
    private static string BuildPatientLine(ReportRenderRequest request)
    {
        var parts = new List<string>();

        if (!string.IsNullOrWhiteSpace(request.PatientName))
        {
            parts.Add(request.PatientName);
        }

        if (!string.IsNullOrWhiteSpace(request.OrderIdentifier))
        {
            parts.Add(request.OrderIdentifier);
        }

        if (!string.IsNullOrWhiteSpace(request.PatientSex))
        {
            parts.Add(request.PatientSex);
        }

        if (!string.IsNullOrWhiteSpace(request.PatientAge))
        {
            parts.Add(request.PatientAge);
        }

        if (!string.IsNullOrWhiteSpace(request.RequestDate))
        {
            parts.Add(request.RequestDate);
        }

        if (!string.IsNullOrWhiteSpace(request.ReportingDate))
        {
            parts.Add(request.ReportingDate);
        }

        if (!string.IsNullOrWhiteSpace(request.ReferringPhysician))
        {
            parts.Add("Ref. by " + request.ReferringPhysician);
        }

        return string.Join("  |  ", parts);
    }
}
