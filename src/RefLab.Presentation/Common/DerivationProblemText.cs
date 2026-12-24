using RefLab.Application.Features.Catalogue;
using RefLab.Domain.Rules;

namespace RefLab.Presentation.Common;

/// <summary>
/// Shows the reason a derived value is withheld in the language of the workstation.
/// </summary>
public static class DerivationProblemText
{
    /// <summary>The localised reason; an unknown reason is returned unchanged.</summary>
    public static string? Localize(string? problem)
    {
        if (string.IsNullOrEmpty(problem))
        {
            return problem;
        }

        if (problem == UnapprovedClinicalDerivations.Reason)
        {
            return UiText.Resolve("Msg.DerivationAwaitingClinicalApproval");
        }

        if (problem == ClinicalDerivationPolicy.HaematocritFactorNotConfiguredReason)
        {
            return UiText.Resolve("Msg.DerivationHaematocritFactorNotConfigured");
        }

        if (problem == CalculateInternationalNormalisedRatioHandler.NoApplicableConfiguration)
        {
            return UiText.Resolve("Msg.CoagulationConfigurationPending");
        }

        if (problem == CoagulationProfileSelector.NoApprovedConfiguration)
        {
            return UiText.Resolve("Msg.CoagulationConfigurationMissing");
        }

        var suffix = CoagulationProfileSelector.ConflictingConfigurationsSuffix;

        return problem.EndsWith(suffix, StringComparison.Ordinal)
            ? UiText.Format("Msg.CoagulationConfigurationsDisagree", problem[..^suffix.Length])
            : problem;
    }
}
