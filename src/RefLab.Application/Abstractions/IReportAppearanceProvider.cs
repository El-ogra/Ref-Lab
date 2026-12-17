using RefLab.Application.Common;

namespace RefLab.Application.Abstractions;

/// <summary>
/// Reads the appearance of the laboratory from its settings.
/// </summary>
/// <remarks>
/// The appearance is the laboratory's own: the paper, the margins, the
/// colours, the identity and the currency. It is read once per document, so
/// that every document of a laboratory carries the same appearance.
/// </remarks>
public interface IReportAppearanceProvider
{
    /// <summary>The appearance of the laboratory.</summary>
    ReportAppearance Get();
}
