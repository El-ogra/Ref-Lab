using RefLab.Domain.Exceptions;

namespace RefLab.Domain.ClinicalKnowledge;

/// <summary>
/// The template of a printed document.
/// </summary>
/// <remarks>
/// <para>
/// The reference system prints its reports in ten designs and offers a
/// template per discipline. The mechanism of the selection is documented
/// nowhere, so the product defines the concept and lets the laboratory
/// choose the template of its installation.
/// </para>
/// <para>
/// The general layout is the layout of the baseline: one table of results.
/// A discipline template adds the sections that the discipline prints and
/// nothing else — the sections are named, and their content is the result
/// rows the builder already produces.
/// </para>
/// </remarks>
public sealed record ReportTemplate(string Name, IReadOnlyList<string> Sections)
{
    /// <summary>The general layout: one table of results.</summary>
    public static ReportTemplate General { get; } =
        new("General", new[] { "Patient", "Results" });

    /// <summary>
    /// The template of the haematology discipline: the results are printed
    /// under the blood picture.
    /// </summary>
    public static ReportTemplate Haematology { get; } =
        new("Haematology", new[] { "Patient", "Blood picture", "Results" });

    /// <summary>
    /// The template of the biochemistry discipline: the results are printed
    /// under the chemistry panel.
    /// </summary>
    public static ReportTemplate Biochemistry { get; } =
        new("Biochemistry", new[] { "Patient", "Chemistry", "Results" });

    /// <summary>The templates the product knows.</summary>
    public static IReadOnlyList<ReportTemplate> All { get; } =
        new[] { General, Haematology, Biochemistry };

    /// <summary>
    /// The template of a name.
    /// </summary>
    /// <param name="name">The name of the template.</param>
    /// <returns>
    /// The template, or the general layout when the name is not one the
    /// product knows. An installation that names a template it does not have
    /// prints the general layout rather than nothing.
    /// </returns>
    public static ReportTemplate Of(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return General;
        }

        var wanted = name.Trim();

        return All.FirstOrDefault(template =>
            string.Equals(template.Name, wanted, StringComparison.OrdinalIgnoreCase)) ?? General;
    }
}
