using System.Globalization;
using System.Text;
using RefLab.Application.Common;
using RefLab.Infrastructure.Reports;
using RefLab.Integration.Tests.Integration;

namespace RefLab.Integration.Tests.Reporting;

/// <summary>
/// The Arabic body of the printed document.
/// </summary>
/// <remarks>
/// <para>
/// The printed output of the reference product carries the Arabic title of the
/// laboratory report beside the English headings, and the clinical data of
/// the laboratory is written in the language of the laboratory: the name of
/// a patient is Arabic in most installations. Such a name has to be printed
/// with a font that carries the Arabic glyphs and read from right to left, or
/// it is printed as a row of disconnected characters.
/// </para>
/// <para>
/// The test renders a real document with the real exporter and reads it back
/// with a PDF reader, so the assertion is on what the document actually says.
/// The reader returns the characters in the visual order of the page and in
/// the shaped forms the font stores them in, so the line is reversed and
/// normalised before it is compared with the text that was written.
/// </para>
/// </remarks>
public sealed class ArabicReportBodyTests
{
    /// <summary>The Arabic name of a patient, as the laboratory records it.</summary>
    private const string ArabicPatientName = "محمد أحمد";

    private static ReportDocument BuildDocument() =>
        new(
            "LABORATORY REPORT",
            null,
            new[]
            {
                new ReportSection(
                    "PATIENT",
                    new[] { new ReportRow(new[] { "Patient", ArabicPatientName }) }),
            },
            "header",
            "footer",
            PatientLine: "Patient: " + ArabicPatientName);

    /// <summary>
    /// The readable lines of a produced document, in the order they were
    /// written rather than in the visual order of the page.
    /// </summary>
    private static string[] ReadLines(string path) =>
        PdfTextReader.ExtractText(path)
            .Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
            .Select(line => new string(line.Reverse().ToArray()).Normalize(NormalizationForm.FormKC).Trim())
            .ToArray();

    [Fact]
    public async Task The_document_carries_the_arabic_title_of_the_laboratory_report()
    {
        var exporter = new QuestPdfExporter();
        var directory = Path.Combine(Path.GetTempPath(), "reflab-arabic-" + Guid.NewGuid().ToString("N"));

        try
        {
            var exported = await exporter.ExportAsync(BuildDocument(), directory);

            var lines = ReadLines(exported.FullPath);

            Assert.Contains(lines, line => line.Contains(ReportText.ArabicReportTitle, StringComparison.Ordinal));
        }
        finally
        {
            if (Directory.Exists(directory))
            {
                Directory.Delete(directory, recursive: true);
            }
        }
    }

    [Fact]
    public async Task The_arabic_clinical_data_of_the_document_is_rendered_in_arabic()
    {
        var exporter = new QuestPdfExporter();
        var directory = Path.Combine(Path.GetTempPath(), "reflab-arabic-" + Guid.NewGuid().ToString("N"));

        try
        {
            var exported = await exporter.ExportAsync(BuildDocument(), directory);

            var lines = ReadLines(exported.FullPath);

            Assert.Contains(lines, line => line.Contains(ArabicPatientName, StringComparison.Ordinal));
        }
        finally
        {
            if (Directory.Exists(directory))
            {
                Directory.Delete(directory, recursive: true);
            }
        }
    }

    [Fact]
    public async Task The_english_headings_of_the_document_stay_in_english()
    {
        var exporter = new QuestPdfExporter();
        var directory = Path.Combine(Path.GetTempPath(), "reflab-arabic-" + Guid.NewGuid().ToString("N"));

        try
        {
            var exported = await exporter.ExportAsync(BuildDocument(), directory);

            var text = PdfTextReader.ExtractText(exported.FullPath);

            Assert.Contains("LABORATORY REPORT", text, StringComparison.Ordinal);
            Assert.Contains("PATIENT", text, StringComparison.Ordinal);
        }
        finally
        {
            if (Directory.Exists(directory))
            {
                Directory.Delete(directory, recursive: true);
            }
        }
    }

    [Fact]
    public void A_text_that_carries_no_arabic_character_is_not_arabic()
    {
        Assert.False(ReportBranding.ContainsArabic("LABORATORY REPORT"));
        Assert.False(ReportBranding.ContainsArabic("13.4 g/dL"));
        Assert.False(ReportBranding.ContainsArabic(null));
        Assert.False(ReportBranding.ContainsArabic(string.Empty));

        Assert.True(ReportBranding.ContainsArabic(ArabicPatientName));
    }
}
