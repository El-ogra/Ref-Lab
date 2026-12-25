using System.Globalization;
using System.Text;

namespace RefLab.Infrastructure.Persistence.Seeding;

/// <summary>
/// The text of the report of a catalogue seeding run.
/// </summary>
/// <remarks>
/// <para>
/// The report is the evidence of a seeding run, and it is written in two
/// places: by the owner-run provisioning tool, and by the server role of the
/// installer. Both write the same text, so that the two reports of a
/// laboratory can be compared with one another line by line.
/// </para>
/// <para>
/// The report carries no credential of any kind.
/// </para>
/// </remarks>
public static class ClinicalCatalogueSeedReportText
{
    /// <summary>
    /// The text of the report of a catalogue run.
    /// </summary>
    /// <param name="report">The report of the run.</param>
    /// <returns>The text of the report.</returns>
    public static string Describe(ClinicalCatalogueSeedReport report)
    {
        ArgumentNullException.ThrowIfNull(report);

        var text = new StringBuilder();

        text.AppendLine("Ref Lab — clinical catalogue seeding report");
        text.AppendLine();
        text.AppendLine("Catalogue      received  eligible  seeded  present  rejected");
        text.AppendLine();

        AppendCounts(text, "Sub-groups", report.SubGroups);
        AppendCounts(text, "Tests", report.Tests);
        AppendCounts(text, "Reference ranges", report.ReferenceRanges);
        AppendCounts(text, "Units", report.Units);
        AppendCounts(text, "Conversions", report.Conversions);
        AppendCounts(text, "Abbreviations", report.Abbreviations);
        AppendCounts(text, "Constants", report.Constants);
        AppendCounts(text, "Outcomes", report.Outcomes);

        text.AppendLine();
        text.AppendLine("Conflicts (" + report.Conflicts.Count + ")");

        foreach (var conflict in report.Conflicts)
        {
            text.AppendLine("  " + conflict.Catalogue + " / " + conflict.Key + ": " + conflict.Difference);

            if (conflict.Fields.Count > 0)
            {
                text.AppendLine("    fields: " + string.Join(", ", conflict.Fields));
            }
        }

        text.AppendLine();
        text.AppendLine("Rejections (" + report.Rejections.Count + ")");

        foreach (var rejection in report.Rejections)
        {
            text.AppendLine("  " + rejection.Catalogue + " / " + rejection.Key + ": " + rejection.Reason);
        }

        text.AppendLine();
        text.AppendLine("Warnings (" + report.Warnings.Count + ")");

        foreach (var warning in report.Warnings)
        {
            text.AppendLine("  " + warning);
        }

        // The information is what the run states about the catalogue that is
        // not an action, and it is kept apart from the warnings so that the
        // reader of the report can tell the two apart.
        text.AppendLine();
        text.AppendLine("Information (" + report.Information.Count + ")");

        foreach (var statement in report.Information)
        {
            text.AppendLine("  " + statement);
        }

        return text.ToString();
    }

    /// <summary>
    /// Writes the counts of one catalogue into the report.
    /// </summary>
    private static void AppendCounts(StringBuilder text, string name, ClinicalCatalogueCounts counts)
    {
        text.AppendLine(
            name.PadRight(15)
            + counts.Received.ToString(CultureInfo.InvariantCulture).PadLeft(9)
            + counts.Eligible.ToString(CultureInfo.InvariantCulture).PadLeft(10)
            + counts.Seeded.ToString(CultureInfo.InvariantCulture).PadLeft(8)
            + counts.AlreadyPresent.ToString(CultureInfo.InvariantCulture).PadLeft(9)
            + counts.Rejected.ToString(CultureInfo.InvariantCulture).PadLeft(10));
    }
}
