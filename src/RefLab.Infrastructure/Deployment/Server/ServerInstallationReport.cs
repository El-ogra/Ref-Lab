using System.Text;

namespace RefLab.Infrastructure.Deployment.Server;

/// <summary>
/// The report of a run of the server role.
/// </summary>
/// <remarks>
/// The report is the evidence of the run: it names every step, what the step
/// did and whether the laboratory is ready. It carries no credential of any
/// kind.
/// </remarks>
public sealed record ServerInstallationReport(IReadOnlyList<ServerInstallationStepResult> Steps)
{
    /// <summary>Whether every step of the run succeeded.</summary>
    public bool IsSuccessful => Steps.All(step => step.Outcome != ServerInstallationOutcome.Failed);

    /// <summary>The steps that failed.</summary>
    public IReadOnlyList<ServerInstallationStepResult> Failures =>
        Steps.Where(step => step.Outcome == ServerInstallationOutcome.Failed).ToArray();

    /// <summary>
    /// The report, in plain words.
    /// </summary>
    /// <returns>The text of the report.</returns>
    public string Describe()
    {
        var text = new StringBuilder();

        text.AppendLine("Ref Lab — the installation of the laboratory server");
        text.AppendLine();

        foreach (var step in Steps)
        {
            text.AppendLine(step.Title);
            text.AppendLine("  outcome : " + OutcomeText(step.Outcome));
            text.AppendLine("  detail  : " + step.Detail);
        }

        text.AppendLine();

        if (IsSuccessful)
        {
            text.AppendLine("The laboratory server is installed. Every step of the role was carried out.");

            return text.ToString();
        }

        text.AppendLine("The laboratory server is not ready. These steps failed:");

        foreach (var failure in Failures)
        {
            text.AppendLine("  - " + failure.Title + ": " + failure.Detail);
        }

        return text.ToString();
    }

    private static string OutcomeText(ServerInstallationOutcome outcome) => outcome switch
    {
        ServerInstallationOutcome.Completed => "carried out",
        ServerInstallationOutcome.AlreadySatisfied => "already satisfied; nothing was changed",
        ServerInstallationOutcome.Failed => "failed",
        ServerInstallationOutcome.Skipped => "not applicable",
        _ => "unknown",
    };
}
