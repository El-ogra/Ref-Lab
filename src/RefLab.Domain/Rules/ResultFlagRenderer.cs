using RefLab.Domain.Configuration;
using RefLab.Domain.Enums;

namespace RefLab.Domain.Rules;

/// <summary>
/// Renders the marker of an abnormal result in the form the laboratory chose.
/// </summary>
/// <remarks>
/// <para>
/// The reference system offered the marker as a letter, as a word or as a
/// symbol set, and the choice was the laboratory's. The three modes are
/// defined here, and the laboratory chooses between them with the
/// flag-rendering setting.
/// </para>
/// <para>
/// A normal result carries no marker in the letter and in the symbol mode:
/// the marker marks what is abnormal. In the word mode the classification is
/// printed as it is, because that is the mode the laboratory chooses when it
/// wants the word rather than the symbol.
/// </para>
/// </remarks>
public static class ResultFlagRenderer
{
    /// <summary>
    /// Renders the marker of a classification.
    /// </summary>
    /// <param name="classification">
    /// The classification of the result, when the result carries one.
    /// </param>
    /// <param name="mode">The rendering mode the laboratory configured.</param>
    /// <returns>The marker, or an empty string when the result carries none.</returns>
    public static string Render(ResultClassification? classification, int mode)
    {
        if (classification is null)
        {
            return string.Empty;
        }

        var value = classification.Value;

        return mode switch
        {
            LaboratorySettings.FlagRenderingLetter => Letter(value),
            LaboratorySettings.FlagRenderingSymbol => Symbol(value),
            _ => value.ToString(),
        };
    }

    /// <summary>The letter of a classification.</summary>
    private static string Letter(ResultClassification classification) =>
        classification switch
        {
            ResultClassification.High => "H",
            ResultClassification.Low => "L",
            ResultClassification.Critical => "C",
            ResultClassification.Normal => string.Empty,
            ResultClassification.Abnormal => "A",
            ResultClassification.Unclassified => "?",
            _ => string.Empty,
        };

    /// <summary>The symbol of a classification.</summary>
    private static string Symbol(ResultClassification classification) =>
        classification switch
        {
            ResultClassification.High => "\u25B2",
            ResultClassification.Low => "\u25BC",
            ResultClassification.Critical => "\u25A0",
            ResultClassification.Normal => string.Empty,
            ResultClassification.Abnormal => "\u25CF",
            ResultClassification.Unclassified => "\u25CB",
            _ => string.Empty,
        };
}
