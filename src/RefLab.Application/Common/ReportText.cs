namespace RefLab.Application.Common;

/// <summary>
/// The Arabic wording the laboratory prints on its documents.
/// </summary>
/// <remarks>
/// <para>
/// The wording lives in the Application layer because the report layer is
/// below it and cannot reach the interface dictionaries: the documents of
/// the laboratory are written by the Infrastructure layer, which has no
/// access to the resources of the operator's interface.
/// </para>
/// <para>
/// Every Arabic string of the laboratory is authorised by
/// <c>Docs/ui-labels-verified.md</c>, which records the Arabic of the
/// reference product's own printed output.
/// </para>
/// </remarks>
public static class ReportText
{
    /// <summary>
    /// The Arabic title of the laboratory report.
    /// </summary>
    /// <remarks>
    /// The reference product printed this Arabic title beside the English
    /// headings of the clinical report, and the printed output of the
    /// laboratory keeps it.
    /// </remarks>
    public const string ArabicReportTitle = "التقرير المختبرى";
}
