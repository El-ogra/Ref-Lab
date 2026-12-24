using RefLab.Application.Features.Catalogue;
using RefLab.Domain.Rules;

namespace RefLab.Presentation.Common;

/// <summary>
/// Shows the reason a derived value is withheld in the language of the workstation.
/// </summary>
/// <remarks>
/// <para>
/// Every reason the domain and the application can produce for this panel is
/// mapped here to a key of the interface dictionaries, so that the operator
/// reads it in the language of the workstation. A reason that is not mapped
/// is returned unchanged, and it therefore reaches the Arabic interface in
/// English — the guard
/// <c>DerivationReasonMappingGuardTests</c> fails the build when a reason is
/// added without a mapping.
/// </para>
/// </remarks>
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

        if (problem == HaematocritDerivationPolicy.NoProfileConfiguredReason)
        {
            return UiText.Resolve("Msg.HaematocritMethodNotConfigured");
        }

        if (problem == HaematocritDerivationPolicy.ProfileNotApprovedReason)
        {
            return UiText.Resolve("Msg.HaematocritConfigurationNotApproved");
        }

        if (problem == HaematocritDerivationPolicy.ProfileNotValidAtReason)
        {
            return UiText.Resolve("Msg.HaematocritConfigurationNotValidAtResult");
        }

        if (problem == HaematocritDerivationPolicy.AnalyserReportedReason)
        {
            return UiText.Resolve("Msg.HaematocritMeasuredByAnalyser");
        }

        if (problem == HaematocritDerivationPolicy.ManualEntryReason)
        {
            return UiText.Resolve("Msg.HaematocritEnteredByHand");
        }

        if (problem == HaematocritDerivationPolicy.RedCellMeasurementsRequiredReason)
        {
            return UiText.Resolve("Msg.HaematocritNeedsRedCellCountAndVolume");
        }

        if (problem == HaematocritDerivationPolicy.HaemoglobinRequiredReason)
        {
            return UiText.Resolve("Msg.HaematocritNeedsHaemoglobin");
        }

        if (problem == HaematocritDerivationPolicy.NoMultiplierReason)
        {
            return UiText.Resolve("Msg.HaematocritHasNoMultiplier");
        }

        if (problem == HaematocritDerivationPolicy.UnknownMethodReason)
        {
            return UiText.Resolve("Msg.HaematocritMethodUnknown");
        }

        var suffix = CoagulationProfileSelector.ConflictingConfigurationsSuffix;

        return problem.EndsWith(suffix, StringComparison.Ordinal)
            ? UiText.Format("Msg.CoagulationConfigurationsDisagree", problem[..^suffix.Length])
            : problem;
    }
}
