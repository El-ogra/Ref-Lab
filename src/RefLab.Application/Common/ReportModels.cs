using RefLab.Application.Abstractions;
using RefLab.Domain.Configuration;
using RefLab.Domain.Enums;

namespace RefLab.Application.Common;

/// <summary>
/// One row of a rendered report.
/// </summary>
public sealed record ReportRow(IReadOnlyList<string> Cells);

/// <summary>
/// One section of a rendered report.
/// </summary>
public sealed record ReportSection(string Name, IReadOnlyList<ReportRow> Rows);

/// <summary>
/// The layout of a printed document: the paper, the margins, the colours and
/// the way an abnormal result is marked.
/// </summary>
/// <remarks>
/// <para>
/// The layout is the laboratory's own: it is read from the laboratory
/// settings and it travels on the document, so that the composition reads
/// one set of values and never a constant of the product.
/// </para>
/// <para>
/// The margins are expressed in centimetres, the same unit the paper engine
/// takes. A margin of zero is the margin of the paper engine itself.
/// </para>
/// </remarks>
public sealed record ReportLayout(
    PaperSize PaperSize = PaperSize.A4,
    decimal LeftMargin = 0m,
    decimal RightMargin = 0m,
    decimal TopMargin = 0m,
    decimal BottomMargin = 0m,
    string? BackgroundColour = null,
    string? HeaderColour = null,
    string? FooterColour = null,
    int FlagRenderingMode = LaboratorySettings.FlagRenderingWord,
    string? LayoutText = null,
    string? TemplateName = null);

/// <summary>
/// The identity the laboratory prints on its documents.
/// </summary>
/// <remarks>
/// <para>
/// The identity is the laboratory's own: its name, its strapline, its Arabic
/// name, its contact line, its logo, the doctor who signs the document, the
/// line of thanks and the currency it bills in. Nothing of the product's own
/// identity is printed on a document, because two laboratories must be able to
/// run the same build.
/// </para>
/// </remarks>
public sealed record ReportIdentity(
    string? LaboratoryName = null,
    string? LaboratoryStrapline = null,
    string? LaboratoryNameArabic = null,
    string? LaboratoryContact = null,
    string? DoctorName = null,
    string? DoctorSignature = null,
    string? ThanksText = null,
    string? LabLogoPath = null,
    string? ReportLogoPath = null,
    int? LogoWidthPx = null,
    int? LogoHeightPx = null,
    string? CurrencyCode = null,
    string? GlobalHeaderText = null,
    string? GlobalHeaderSecondaryText = null);

/// <summary>
/// A rendered report, ready to be written to a file or a printer.
/// </summary>
/// <remarks>
/// The patient line identifies whose results the document carries. It is part
/// of the document rather than of a section, because a laboratory report that
/// cannot be attributed to a patient is not a report. The property is
/// optional, so a document that has no patient — an empty report, for
/// instance — is still valid.
/// </remarks>
public sealed record ReportDocument(
    string Title,
    string? Subtitle,
    IReadOnlyList<ReportSection> Sections,
    string? HeaderText,
    string? FooterText,
    string? PatientLine = null,
    ReportCategory Category = ReportCategory.Individual,
    string? DoctorSignature = null,
    string? DoctorName = null,
    string? ThanksText = null,
    string? LabLogoPath = null,
    string? ReportLogoPath = null,
    int? LogoWidthPx = null,
    int? LogoHeightPx = null,
    ReportLayout? Layout = null,
    ReportIdentity? Identity = null,
    PrinterRole Role = PrinterRole.Report,
    string? PrinterName = null);

/// <summary>
/// The data needed to render a laboratory report.
/// </summary>
public sealed record ReportRenderRequest(
    string Title,
    string? Subtitle,
    string? PatientName,
    string? OrderIdentifier,
    string? PatientSex,
    string? PatientAge,
    string? RequestDate,
    string? ReportingDate,
    string? HeaderText,
    string? FooterText,
    IReadOnlyList<ReportSection> Sections,
    string? DoctorSignature = null,
    string? DoctorName = null,
    string? ThanksText = null,
    string? LabLogoPath = null,
    string? ReportLogoPath = null,
    int? LogoWidthPx = null,
    int? LogoHeightPx = null,
    ReportCategory Category = ReportCategory.Individual,
    ReportHeadingMode HeadingMode = ReportHeadingMode.All,
    ReportLayout? Layout = null,
    ReportIdentity? Identity = null,
    string? ReferringPhysician = null,
    PrinterRole Role = PrinterRole.Report);

/// <summary>
/// A PDF file produced by the exporter.
/// </summary>
/// <param name="FileName">The name of the file.</param>
/// <param name="FullPath">The path the document was written to.</param>
/// <param name="Content">The bytes of the document.</param>
/// <param name="Category">The commercial category the document is filed under.</param>
/// <param name="Print">
/// The outcome of the print, when the document was printed after it was
/// written. The document is written whether it was printed or not.
/// </param>
public sealed record ExportedDocument(
    string FileName,
    string FullPath,
    byte[] Content,
    string Category,
    PrintOutcome? Print = null);

/// <summary>
/// A rendered document written to disk.
/// </summary>
public sealed record RenderedDocumentDto(
    string FileName,
    string FullPath,
    string Category,
    PrintOutcome? Print = null);
