namespace RefLab.Presentation.Common;

/// <summary>
/// The languages the interface of the laboratory system is shown in.
/// </summary>
/// <remarks>
/// <para>
/// The language changes the text of the interface and nothing else. The
/// clinical catalogue — the test names, the clinical groups, the reference
/// ranges, the results and the units of measurement — is clinical data and
/// stays in English whatever the operator has chosen, because a clinical
/// value that is translated is a clinical value that can be misread.
/// </para>
/// </remarks>
public enum UiLanguage
{
    /// <summary>The English interface.</summary>
    English = 1,

    /// <summary>The Arabic interface.</summary>
    Arabic = 2,
}
