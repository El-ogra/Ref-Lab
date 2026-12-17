using RefLab.Domain.Configuration;
using RefLab.Domain.Rules;

namespace RefLab.Application.Common;

/// <summary>
/// The appearance of the documents the laboratory prints: the layout of the
/// page and the identity printed on it.
/// </summary>
/// <remarks>
/// The appearance is read from the laboratory settings, so that two
/// laboratories running the same build print their own documents.
/// </remarks>
public sealed record ReportAppearance(
    ReportLayout Layout,
    ReportIdentity Identity,
    IReadOnlyDictionary<string, string> Printers)
{
    /// <summary>
    /// Reads the appearance of the laboratory from its settings.
    /// </summary>
    /// <param name="settings">
    /// The laboratory settings, when the laboratory has configured any.
    /// </param>
    /// <returns>
    /// The layout and the identity of the laboratory. A laboratory that has
    /// configured nothing gets the defaults of the product: A4, two
    /// centimetres of margin, no identity and the currency the catalogue is
    /// priced in.
    /// </returns>
    public static ReportAppearance Of(LaboratorySettings? settings)
    {
        var layout = new ReportLayout(
            settings?.PaperSize ?? PaperSize.A4,
            settings?.LeftMargin ?? LaboratorySettings.DefaultMargin,
            settings?.RightMargin ?? LaboratorySettings.DefaultMargin,
            settings?.TopMargin ?? LaboratorySettings.DefaultMargin,
            settings?.BottomMargin ?? LaboratorySettings.DefaultMargin,
            settings?.BackgroundColour,
            settings?.HeaderColour,
            settings?.FooterColour,
            settings?.FlagRenderingMode ?? LaboratorySettings.FlagRenderingWord,
            settings?.LayoutText);

        var branding = new ReportIdentity(
            settings?.LaboratoryName,
            settings?.LaboratoryStrapline,
            settings?.LaboratoryNameArabic,
            settings?.LaboratoryContact,
            settings?.DoctorName,
            settings?.DoctorSignature,
            settings?.ThanksText,
            settings?.LabLogoPath,
            settings?.ReportLogoPath,
            settings?.LogoWidthPx,
            settings?.LogoHeightPx,
            LaboratoryCurrencyRule.Resolve(settings),
            settings?.GlobalHeaderText,
            settings?.GlobalHeaderSecondaryText);

        return new ReportAppearance(
            layout,
            branding,
            settings?.Printers.ToDictionary(pair => pair.Key.ToString(), pair => pair.Value)
                ?? new Dictionary<string, string>());
    }
}
