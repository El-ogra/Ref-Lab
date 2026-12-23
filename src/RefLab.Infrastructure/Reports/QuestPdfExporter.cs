using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using RefLab.Application.Abstractions;
using RefLab.Application.Common;
using RefLab.Domain.Configuration;
using RefLab.Infrastructure.Configuration;

namespace RefLab.Infrastructure.Reports;

/// <summary>
/// Writes a rendered laboratory report to a PDF file with QuestPDF.
/// </summary>
/// <remarks>
/// <para>
/// <b>Phase 5 (P5-01): this is the single composition path of the product.</b>
/// The exporter is the only component that composes a PDF; the renderer
/// prepares the data of the document and the exporter writes it. Before this
/// phase the renderer composed a document and threw it away, and the exporter
/// composed a second one that differed from it.
/// </para>
/// <para>
/// The exporter owns the file naming and the destination directory. The four
/// destination categories of the legacy system — contracts, free, individual
/// and laboratory-to-laboratory — are a commercial classification, so the
/// category is carried on the exported document rather than baked into the
/// exporter.
/// </para>
/// </remarks>
public sealed class QuestPdfExporter : IPdfExporter
{
    /// <summary>
    /// The number of points in one inch, used to turn the pixel dimensions of
    /// the logo into the units of the paper engine.
    /// </summary>
    private const float PointsPerInch = 72f;

    /// <summary>The number of pixels in one inch, the resolution of the logo
    /// dimensions the laboratory configures.</summary>
    private const float PixelsPerInch = 96f;

    /// <summary>
    /// Initialises a new exporter.
    /// </summary>
    /// <summary>
    /// The print service of the installation.
    /// </summary>
    private readonly IPrintService? _printService;

    private readonly WorkstationConfiguration? _configuration;

    /// <summary>
    /// Initialises a new exporter.
    /// </summary>
    /// <param name="printService">
    /// The print service of the installation. When it is absent, the document
    /// is written and not printed.
    /// </param>
    /// <param name="configuration">
    /// The configuration of the workstation. It carries the identity the
    /// laboratory falls back on when its own settings name none.
    /// </param>
    public QuestPdfExporter(
        IPrintService? printService = null,
        WorkstationConfiguration? configuration = null)
    {
        QuestPDF.Settings.License = LicenseType.Community;

        _printService = printService;
        _configuration = configuration;
    }

    /// <inheritdoc />
    public Task<ExportedDocument> ExportAsync(
        ReportDocument document,
        string destinationDirectory,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(document);

        if (string.IsNullOrWhiteSpace(destinationDirectory))
        {
            throw new ArgumentException("A destination directory is required.", nameof(destinationDirectory));
        }

        Directory.CreateDirectory(destinationDirectory);

        var fileName = BuildFileName(document);

        var path = Path.Combine(destinationDirectory, fileName);

        var layout = document.Layout ?? new ReportLayout();

        var identity = WithConfiguredIdentity(document.Identity);

        var bytes = QuestPDF.Fluent.Document
            .Create(container => container.Page(page =>
            {
                page.Size(SizeOf(layout.PaperSize));

                page.MarginLeft((float)layout.LeftMargin, Unit.Centimetre);
                page.MarginRight((float)layout.RightMargin, Unit.Centimetre);
                page.MarginTop((float)layout.TopMargin, Unit.Centimetre);
                page.MarginBottom((float)layout.BottomMargin, Unit.Centimetre);

                var background = ReportBranding.ReadColour(layout.BackgroundColour);

                if (background is not null)
                {
                    page.PageColor(background.Value);
                }

                page.DefaultTextStyle(style => style.FontSize(10));

                page.Content().Column(column =>
                {
                    column.Spacing(8);

                    // The identity of the laboratory is applied to every
                    // document. This is the single point at which the report
                    // layer reaches the identity; the presentation layer never
                    // sees the strings and never assembles report content.
                    ReportBranding.Apply(column, identity);

                    // The laboratory logo, when the laboratory has set one. The
                    // file is read from the path the laboratory configured; a
                    // missing or unreadable file does not stop the document.
                    var logo = ReadLogo(identity?.LabLogoPath ?? document.LabLogoPath);

                    if (logo is not null)
                    {
                        var width = identity?.LogoWidthPx ?? document.LogoWidthPx;
                        var height = identity?.LogoHeightPx ?? document.LogoHeightPx;

                        if (width is > 0 && height is > 0)
                        {
                            // The laboratory configured the size of its logo.
                            var item = column.Item();

                            item.Width(width.Value * PointsPerInch / PixelsPerInch);
                            item.Height(height.Value * PointsPerInch / PixelsPerInch);

                            item.Image(logo).FitArea();
                        }
                        else
                        {
                            column.Item().Image(logo).FitArea();
                        }
                    }

                    if (!string.IsNullOrWhiteSpace(document.Title))
                    {
                        column.Item().Text(document.Title).FontSize(16).SemiBold();
                    }

                    // The Arabic title of the document. The reference product
                    // printed the Arabic title of the laboratory report beside
                    // the English headings of the clinical report, and the
                    // printed output of the laboratory keeps it. The line is
                    // written with the Arabic-capable font and read from right
                    // to left; when no such font can be found the line is
                    // omitted rather than printed as replacement characters.
                    if (ReportBranding.IsArabicFontAvailable)
                    {
                        column.Item()
                            .Text(ReportText.ArabicReportTitle)
                            .FontFamily(ReportBranding.FontFamilies)
                            .DirectionFromRightToLeft()
                            .FontSize(16)
                            .SemiBold();
                    }

                    if (!string.IsNullOrWhiteSpace(document.Subtitle))
                    {
                        column.Item().Text(document.Subtitle).FontSize(11);
                    }

                    if (!string.IsNullOrWhiteSpace(document.HeaderText))
                    {
                        column.Item().Text(document.HeaderText).FontSize(9);
                    }

                    // The patient line identifies whose results the document
                    // carries. It is printed directly under the header, so
                    // that a report that is separated from its cover sheet
                    // can still be attributed.
                    if (!string.IsNullOrWhiteSpace(document.PatientLine))
                    {
                        var patientLine = column.Item().Text(document.PatientLine);

                        ApplyArabic(patientLine, document.PatientLine);

                        patientLine.FontSize(9);
                    }

                    foreach (var section in document.Sections)
                    {
                        column.Item().Text(section.Name).FontSize(12).SemiBold();

                        column.Item().Table(table =>
                        {
                            table.ColumnsDefinition(columns =>
                            {
                                foreach (var _ in section.Rows.FirstOrDefault()?.Cells ?? Array.Empty<string>())
                                {
                                    columns.RelativeColumn();
                                }
                            });

                            foreach (var row in section.Rows)
                            {
                                foreach (var cell in row.Cells)
                                {
                                    var text = cell ?? string.Empty;

                                    var descriptor = table.Cell().Text(text);

                                    ApplyArabic(descriptor, text);
                                }
                            }
                        });
                    }

                    if (!string.IsNullOrWhiteSpace(document.FooterText))
                    {
                        var footer = column.Item().Text(document.FooterText);

                        ApplyArabic(footer, document.FooterText);

                        footer.FontSize(8);
                    }

                    // The signature block. The reference system prints three
                    // fixed lines at the foot of the clinical report; in Ref
                    // Lab the laboratory owns them.
                    var doctorSignature = identity?.DoctorSignature ?? document.DoctorSignature;
                    var doctorName = identity?.DoctorName ?? document.DoctorName;
                    var thanksText = identity?.ThanksText ?? document.ThanksText;

                    if (!string.IsNullOrWhiteSpace(doctorSignature))
                    {
                        column.Item().Text(doctorSignature).FontSize(9);
                    }

                    if (!string.IsNullOrWhiteSpace(doctorName))
                    {
                        var name = column.Item().Text(doctorName);

                        ApplyArabic(name, doctorName);

                        name.FontSize(9);
                    }

                    if (!string.IsNullOrWhiteSpace(thanksText))
                    {
                        var thanks = column.Item().Text(thanksText);

                        ApplyArabic(thanks, thanksText);

                        thanks.FontSize(9);
                    }
                });
            }))
            .GeneratePdf();

        File.WriteAllBytes(path, bytes);

        // The document is printed after it is written, and the file is kept
        // whatever the outcome: the exported file is the audit artefact of
        // the print, and it is the fallback when no printer is bound.
        var print = _printService?.Print(path, document.PrinterName);

        // The category is the commercial classification the report is filed
        // under. It travels on the document so that the exporter does not have
        // to guess it.
        return Task.FromResult(new ExportedDocument(fileName, path, bytes, document.Category.ToString(), print));
    }

    /// <summary>
    /// Writes a text that carries Arabic characters in the Arabic-capable
    /// font and reads it from right to left.
    /// </summary>
    /// <param name="descriptor">The text of the document.</param>
    /// <param name="text">The text the descriptor carries.</param>
    /// <remarks>
    /// The clinical data of the laboratory is written in the language of the
    /// laboratory, and the name of a patient is Arabic in most installations.
    /// Such a name has to be printed with a font that carries the Arabic
    /// glyphs and read from right to left, or it is printed as a row of
    /// disconnected characters. A text that carries no Arabic character is
    /// left exactly as it is.
    /// </remarks>
    private static void ApplyArabic(TextSpanDescriptor descriptor, string? text)
    {
        if (!ReportBranding.IsArabicFontAvailable || !ReportBranding.ContainsArabic(text))
        {
            return;
        }

        descriptor.FontFamily(ReportBranding.FontFamilies);

        descriptor.DirectionFromRightToLeft();
    }

    /// <summary>
    /// The identity of the laboratory, with the identity the workstation is
    /// configured with as its fallback.
    /// </summary>
    /// <remarks>
    /// The laboratory names itself in its own settings, and those settings
    /// always win. The workstation configuration carries the identity of the
    /// laboratory as its **default**, so that a fresh installation prints the
    /// name of the laboratory before anybody has opened the settings screen.
    /// </remarks>
    /// <param name="identity">The identity the document carries.</param>
    /// <returns>The identity the document is printed with.</returns>
    private ReportIdentity? WithConfiguredIdentity(ReportIdentity? identity)
    {
        if (_configuration is null)
        {
            return identity;
        }

        if (identity is null)
        {
            return new ReportIdentity(
                _configuration.LaboratoryName,
                _configuration.LaboratoryStrapline,
                _configuration.LaboratoryNameArabic,
                _configuration.LaboratoryContact,
                CurrencyCode: _configuration.CurrencyCode);
        }

        return identity with
        {
            LaboratoryName = Coalesce(identity.LaboratoryName, _configuration.LaboratoryName),
            LaboratoryStrapline = Coalesce(identity.LaboratoryStrapline, _configuration.LaboratoryStrapline),
            LaboratoryNameArabic = Coalesce(identity.LaboratoryNameArabic, _configuration.LaboratoryNameArabic),
            LaboratoryContact = Coalesce(identity.LaboratoryContact, _configuration.LaboratoryContact),
            CurrencyCode = Coalesce(identity.CurrencyCode, _configuration.CurrencyCode),
        };
    }

    /// <summary>
    /// The first of two texts that carries one.
    /// </summary>
    private static string? Coalesce(string? first, string? second) =>
        string.IsNullOrWhiteSpace(first) ? second : first;

    /// <summary>
    /// The paper size the laboratory configured.
    /// </summary>
    private static PageSize SizeOf(PaperSize paperSize) =>
        paperSize == PaperSize.A5 ? PageSizes.A5 : PageSizes.A4;

    /// <summary>
    /// Reads the laboratory logo, when the laboratory has configured one.
    /// </summary>
    /// <returns>The image bytes, or <see langword="null"/> when there is no logo or it cannot be read.</returns>
    private static byte[]? ReadLogo(string? path)
    {
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
        {
            return null;
        }

        try
        {
            return File.ReadAllBytes(path);
        }
        catch (IOException)
        {
            // The logo could not be read; the document is still produced.
            return null;
        }
        catch (UnauthorizedAccessException)
        {
            // The logo could not be read; the document is still produced.
            return null;
        }
    }

    private static string BuildFileName(ReportDocument document)
    {
        var title = string.IsNullOrWhiteSpace(document.Title) ? "report" : document.Title;
        var safe = new string(title.Select(character =>
            char.IsLetterOrDigit(character) ? character : '_').ToArray());

        return $"{safe}_{DateTimeOffset.UtcNow:yyyyMMdd_HHmmssfff}.pdf";
    }
}
