using QuestPDF.Drawing;
using QuestPDF.Fluent;
using QuestPDF.Infrastructure;
using RefLab.Application.Common;

namespace RefLab.Infrastructure.Reports;

/// <summary>
/// The identity the laboratory prints on its documents.
/// </summary>
/// <remarks>
/// <para>
/// The branding belongs to the rendered document, and the renderer is the only
/// component that composes one. Keeping the strings here means the
/// presentation layer never sees them and never assembles report content.
/// </para>
/// <para>
/// <b>Phase 5 (P5-02): the formatter reads the identity of the laboratory
/// from the document.</b> Nothing of the product's own identity is printed on
/// a document any more: the laboratory's name, its strapline, its Arabic name
/// and its contact line come from the laboratory's own settings, so that two
/// laboratories can run the same build.
/// </para>
/// <para>
/// The Arabic lines are printed with an Arabic-capable font. The font that
/// ships with the PDF engine has no Arabic glyphs, and the engine refuses to
/// render a glyph it cannot resolve, so an Arabic-capable font is registered
/// from the operating system. When no such font can be found the Arabic lines
/// are omitted rather than rendered as replacement characters.
/// </para>
/// </remarks>
public static class ReportBranding
{
    /// <summary>The family name of the registered Arabic-capable font.</summary>
    public static string? ArabicFontFamily { get; }

    /// <summary>Whether an Arabic-capable font was found and registered.</summary>
    public static bool IsArabicFontAvailable => ArabicFontFamily is not null;

    /// <summary>The font families used for the Arabic lines, in order of preference.</summary>
    public static string[] FontFamilies { get; } =
        Array.Empty<string>();

    private static readonly (string Path, string Family)[] ArabicFontCandidates =
    {
        // Windows — the integration target.
        (@"C:\Windows\Fonts\tahoma.ttf", "Tahoma"),
        (@"C:\Windows\Fonts\arial.ttf", "Arial"),
        (@"C:\Windows\Fonts\segoeui.ttf", "Segoe UI"),
        (@"C:\Windows\Fonts\calibri.ttf", "Calibri"),
        // Linux — the build agent.
        ("/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf", "DejaVu Sans"),
        ("/usr/share/fonts/dejavu/DejaVuSans.ttf", "DejaVu Sans"),
        ("/usr/share/fonts/TTF/DejaVuSans.ttf", "DejaVu Sans"),
        ("/usr/share/fonts/truetype/freefont/FreeSerif.ttf", "FreeSerif"),
        ("/usr/share/fonts/truetype/liberation/LiberationSans-Regular.ttf", "Liberation Sans"),
    };

    static ReportBranding()
    {
        foreach (var (path, family) in ArabicFontCandidates)
        {
            if (!File.Exists(path))
            {
                continue;
            }

            try
            {
                using var stream = File.OpenRead(path);

                var before = FontManager.GetRegisteredFonts().Select(font => font.FamilyName).ToHashSet(StringComparer.Ordinal);

                FontManager.RegisterFontFromStream(stream);

                var registered = FontManager.GetRegisteredFonts()
                    .Select(font => font.FamilyName)
                    .FirstOrDefault(name => !before.Contains(name));

                ArabicFontFamily = registered ?? family;

                FontFamilies = new[] { "Lato", ArabicFontFamily };

                break;
            }
            catch (IOException)
            {
                // The candidate could not be opened; try the next one.
            }
            catch (UnauthorizedAccessException)
            {
                // The candidate could not be opened; try the next one.
            }
        }
    }

    /// <summary>
    /// Applies the identity of the laboratory to the top of a column.
    /// </summary>
    /// <param name="column">The column the identity is added to.</param>
    /// <param name="identity">
    /// The identity of the laboratory, as it was read from its settings.
    /// </param>
    /// <remarks>
    /// The identity is printed in this order: the Arabic name of the
    /// laboratory, its name, its strapline, its contact line and the currency
    /// it bills in. Every line is optional: a laboratory that has configured
    /// none of them prints a document with no identity block at all, which is
    /// the correct behaviour for an installation that has not configured its
    /// own identity yet.
    /// </remarks>
    public static void Apply(ColumnDescriptor column, ReportIdentity? identity)
    {
        ArgumentNullException.ThrowIfNull(column);

        if (identity is null)
        {
            return;
        }

        if (IsArabicFontAvailable && !string.IsNullOrWhiteSpace(identity.LaboratoryNameArabic))
        {
            column.Item()
                .Text(identity.LaboratoryNameArabic)
                .FontFamily(FontFamilies)
                .DirectionFromRightToLeft()
                .FontSize(11)
                .SemiBold();
        }

        if (!string.IsNullOrWhiteSpace(identity.LaboratoryName))
        {
            column.Item().Text(identity.LaboratoryName).FontSize(11).SemiBold();
        }

        if (!string.IsNullOrWhiteSpace(identity.LaboratoryStrapline))
        {
            column.Item().Text(identity.LaboratoryStrapline).FontSize(9);
        }

        if (!string.IsNullOrWhiteSpace(identity.LaboratoryContact))
        {
            column.Item().Text(identity.LaboratoryContact).FontSize(8);
        }

        if (!string.IsNullOrWhiteSpace(identity.CurrencyCode))
        {
            column.Item().Text("Currency: " + identity.CurrencyCode).FontSize(8);
        }
    }

    /// <summary>
    /// Whether a text carries Arabic characters.
    /// </summary>
    /// <param name="text">The text to examine.</param>
    /// <returns>
    /// <see langword="true"/> when the text carries at least one Arabic
    /// character, and <see langword="false"/> otherwise.
    /// </returns>
    /// <remarks>
    /// The clinical data of a laboratory is written in the language of the
    /// laboratory: the name of a patient is Arabic in most installations, and
    /// such a name has to be printed with the Arabic-capable font and read
    /// from right to left, or it is printed as a row of disconnected
    /// characters.
    /// </remarks>
    public static bool ContainsArabic(string? text) =>
        !string.IsNullOrEmpty(text) && text.Any(character => character is >= '\u0600' and <= '\u06FF'
            or >= '\u0750' and <= '\u077F'
            or >= '\u08A0' and <= '\u08FF'
            or >= '\uFB50' and <= '\uFDFF'
            or >= '\uFE70' and <= '\uFEFF');

    /// <summary>
    /// Reads a colour the laboratory configured, when it configured one.
    /// </summary>
    /// <param name="value">
    /// The hexadecimal value the laboratory configured, with or without the
    /// leading hash.
    /// </param>
    /// <returns>The colour, or <see langword="null"/> when there is none.</returns>
    public static Color? ReadColour(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var hex = value.Trim();

        if (hex.StartsWith("#", StringComparison.Ordinal))
        {
            hex = hex[1..];
        }

        if (hex.Length != 6 ||
            !hex.All(Uri.IsHexDigit))
        {
            return null;
        }

        return Color.FromHex(hex);
    }
}
