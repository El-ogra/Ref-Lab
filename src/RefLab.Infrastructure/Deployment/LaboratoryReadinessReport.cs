using System.Globalization;
using System.Text;

namespace RefLab.Infrastructure.Deployment;

/// <summary>
/// The report of the readiness of an installation.
/// </summary>
/// <remarks>
/// The report is the evidence of a rehearsal: it states what the laboratory
/// holds, what it still needs and whether it can be used. It carries no
/// credential of any kind.
/// </remarks>
public static class LaboratoryReadinessReport
{
    /// <summary>
    /// Writes the report of the readiness of an installation.
    /// </summary>
    /// <param name="readiness">The readiness of the installation.</param>
    /// <returns>The report, in plain words.</returns>
    public static string Describe(LaboratoryReadiness readiness)
    {
        ArgumentNullException.ThrowIfNull(readiness);

        var text = new StringBuilder();

        text.AppendLine("Ref Lab — the readiness of the laboratory");
        text.AppendLine();
        text.AppendLine("Migrations applied : " + readiness.AppliedMigrations.Count);
        text.AppendLine("Migrations pending : " + readiness.PendingMigrations.Count);

        if (readiness.PendingMigrations.Count > 0)
        {
            text.AppendLine("  pending         : " + string.Join(", ", readiness.PendingMigrations));
        }

        text.AppendLine();
        text.AppendLine("Catalogue");
        text.AppendLine("  Tests           : " + readiness.Catalogue.Tests.ToString(CultureInfo.InvariantCulture));
        text.AppendLine("  Reference ranges: " + readiness.Catalogue.ReferenceRanges.ToString(CultureInfo.InvariantCulture));
        text.AppendLine("  Units           : " + readiness.Catalogue.Units.ToString(CultureInfo.InvariantCulture));
        text.AppendLine("  Conversions     : " + readiness.Catalogue.Conversions.ToString(CultureInfo.InvariantCulture));
        text.AppendLine("  Abbreviations   : " + readiness.Catalogue.Abbreviations.ToString(CultureInfo.InvariantCulture));
        text.AppendLine("  Constant groups : " + readiness.Catalogue.Constants.ToString(CultureInfo.InvariantCulture));
        text.AppendLine("  Outcomes        : " + readiness.Catalogue.Outcomes.ToString(CultureInfo.InvariantCulture));
        text.AppendLine();
        text.AppendLine(
            "Protected administrator account : " +
            (readiness.HasProtectedAdministrator ? "present" : "absent"));

        text.AppendLine();

        if (readiness.IsReady)
        {
            text.AppendLine("The laboratory is ready: the schema is the schema of this build, the catalogue is seeded and the administrator can sign in.");

            return text.ToString();
        }

        text.AppendLine("The laboratory is not ready:");

        foreach (var reason in readiness.Reasons)
        {
            text.AppendLine("  - " + reason);
        }

        return text.ToString();
    }
}
