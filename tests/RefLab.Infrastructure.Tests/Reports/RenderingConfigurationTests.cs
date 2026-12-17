using System.Text;
using RefLab.Application.Common;
using RefLab.Domain.Configuration;
using RefLab.Domain.Enums;
using RefLab.Infrastructure.Reports;

namespace RefLab.Infrastructure.Tests.Reports;

/// <summary>
/// The rendering of the documents over two configurations of the laboratory.
/// </summary>
/// <remarks>
/// <para>
/// The release gate RG-6 requires the rendering to be proved over two
/// configurations that differ in their identity, their paper and their
/// currency. The two documents are produced by the real exporter and read
/// back, so the assertions are on what the documents actually say and on the
/// size of the page they were written on.
/// </para>
/// </remarks>
public sealed class RenderingConfigurationTests
{
    private const string FirstLaboratory = "Synthetic Laboratory One";

    private const string SecondLaboratory = "Synthetic Laboratory Two";

    private const string FirstFooter = "Synthetic footer of the first laboratory";

    private const string SecondFooter = "Synthetic footer of the second laboratory";

    [Fact]
    public async Task Two_configurations_produce_two_visibly_different_documents()
    {
        var first = await ExportAsync(FirstLaboratory, "USD", PaperSize.A4, FirstFooter);
        var second = await ExportAsync(SecondLaboratory, "EUR", PaperSize.A5, SecondFooter);

        Assert.True(
            PdfText.Contains(first, FirstLaboratory),
            "The first document does not carry the identity of the first laboratory.");

        Assert.False(
            PdfText.Contains(first, SecondLaboratory),
            "The first document carries the identity of the second laboratory.");

        Assert.True(
            PdfText.Contains(second, SecondLaboratory),
            "The second document does not carry the identity of the second laboratory.");
    }

    [Fact]
    public async Task The_currency_of_the_laboratory_is_printed()
    {
        var first = await ExportAsync(FirstLaboratory, "USD", PaperSize.A4, FirstFooter);
        var second = await ExportAsync(SecondLaboratory, "EUR", PaperSize.A5, SecondFooter);

        Assert.True(PdfText.Contains(first, "USD"), "The first document does not carry its currency.");
        Assert.True(PdfText.Contains(second, "EUR"), "The second document does not carry its currency.");
    }

    [Fact]
    public async Task The_configured_footer_is_printed_and_is_not_overwritten()
    {
        var first = await ExportAsync(FirstLaboratory, "USD", PaperSize.A4, FirstFooter);

        Assert.True(
            PdfText.Contains(first, "Synthetic footer of the first laboratory"),
            "The configured footer is not printed on the document.");

        Assert.False(
            PdfText.Contains(first, "Issued on:"),
            "The document carries the issue line instead of the configured footer.");
    }

    [Fact]
    public async Task The_paper_size_of_the_laboratory_is_the_size_of_the_page()
    {
        var first = await ExportAsync(FirstLaboratory, "USD", PaperSize.A4, FirstFooter);
        var second = await ExportAsync(SecondLaboratory, "EUR", PaperSize.A5, SecondFooter);

        // A4 is 595 by 842 points and A5 is 420 by 595.
        Assert.Contains("595 842", MediaBoxOf(first), StringComparison.Ordinal);
        Assert.Contains("420 595", MediaBoxOf(second), StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_margins_of_the_laboratory_are_applied()
    {
        var narrow = await ExportAsync(
            FirstLaboratory,
            "USD",
            new ReportLayout(PaperSize.A4, LeftMargin: 3m, RightMargin: 1m, TopMargin: 8m, BottomMargin: 1m),
            FirstFooter);

        var wide = await ExportAsync(FirstLaboratory, "USD", new ReportLayout(PaperSize.A4), FirstFooter);

        // The margins of the laboratory are the margins of the page the
        // content is laid out on, so two layouts with different margins lay
        // the same content out differently.
        Assert.False(
            narrow.SequenceEqual(wide),
            "The margins of the laboratory did not change the document.");
    }

    /// <summary>
    /// Produces a document of one configuration of the laboratory.
    /// </summary>
    private static async Task<byte[]> ExportAsync(
        string laboratory,
        string currency,
        PaperSize paperSize,
        string footer)
    {
        var layout = new ReportLayout(paperSize);

        return await ExportAsync(laboratory, currency, layout, footer);
    }

    /// <summary>
    /// Produces a document of one configuration of the laboratory.
    /// </summary>
    private static async Task<byte[]> ExportAsync(
        string laboratory,
        string currency,
        ReportLayout layout,
        string footer)
    {
        var identity = new ReportIdentity(
            LaboratoryName: laboratory,
            CurrencyCode: currency,
            DoctorName: "Dr Synthetic",
            DoctorSignature: "Signature Synthetic",
            ThanksText: "Thanks Synthetic");

        var document = new ReportDocument(
            "LABORATORY REPORT",
            null,
            new[]
            {
                new ReportSection(
                    "Results",
                    new[] { new ReportRow(new[] { "Hgb", "13.4", "g/dL" }) }),
            },
            "Synthetic header",
            footer,
            PatientLine: "Patient: Synthetic",
            Category: ReportCategory.Individual,
            Layout: layout,
            Identity: identity);

        var exporter = new QuestPdfExporter();

        var directory = Path.Combine(Path.GetTempPath(), "reflab-render-" + Guid.NewGuid().ToString("N"));

        try
        {
            var exported = await exporter.ExportAsync(document, directory);

            return File.ReadAllBytes(exported.FullPath);
        }
        finally
        {
            if (Directory.Exists(directory))
            {
                Directory.Delete(directory, recursive: true);
            }
        }
    }

    /// <summary>
    /// The page box of the produced document.
    /// </summary>
    private static string MediaBoxOf(byte[] pdf)
    {
        var text = Encoding.Latin1.GetString(pdf);

        var at = text.IndexOf("/MediaBox", StringComparison.Ordinal);

        if (at < 0)
        {
            return string.Empty;
        }

        return text.Substring(at, Math.Min(64, text.Length - at));
    }
}
