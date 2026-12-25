using RefLab.Domain.Rules;
using RefLab.Presentation.Common;
using RefLab.Presentation.Tests.Fakes;

namespace RefLab.Presentation.Tests.ViewModels;

public sealed class DerivationProblemTextTests
{
    [Fact]
    public void A_known_reason_reads_from_the_dictionary()
    {
        TestDictionary.Register();

        Assert.Equal(
            UnapprovedClinicalDerivations.Reason,
            DerivationProblemText.Localize(UnapprovedClinicalDerivations.Reason));
    }

    [Fact]
    public void The_number_of_disagreeing_configurations_is_kept()
    {
        TestDictionary.Register();

        var reason = "2" + CoagulationProfileSelector.ConflictingConfigurationsSuffix;

        Assert.Equal(reason, DerivationProblemText.Localize(reason));
    }

    /// <summary>
    /// Every reason the haematocrit derivation can refuse with is localised.
    /// </summary>
    [Fact]
    public void Every_reason_the_haematocrit_derivation_refuses_with_is_localised()
    {
        TestDictionary.RegisterWithArabicOverlay();

        var reasons = new[]
        {
            HaematocritDerivationPolicy.NoProfileConfiguredReason,
            HaematocritDerivationPolicy.ProfileNotApprovedReason,
            HaematocritDerivationPolicy.ProfileNotValidAtReason,
            HaematocritDerivationPolicy.AnalyserReportedReason,
            HaematocritDerivationPolicy.ManualEntryReason,
            HaematocritDerivationPolicy.RedCellMeasurementsRequiredReason,
            HaematocritDerivationPolicy.HaemoglobinRequiredReason,
            HaematocritDerivationPolicy.NoMultiplierReason,
            HaematocritDerivationPolicy.UnknownMethodReason,
        };

        Assert.All(reasons, reason =>
        {
            var localised = DerivationProblemText.Localize(reason) ?? string.Empty;

            Assert.NotEqual(reason, localised);
            Assert.False(
                localised.StartsWith("Msg.", StringComparison.Ordinal),
                "The reason was not resolved to a message: " + localised);
        });
    }

    /// <summary>
    /// The reason of the haematocrit derivation is read in the language of the
    /// workstation.
    /// </summary>
    [Fact]
    public void The_reason_of_the_haematocrit_derivation_follows_the_language()
    {
        TestDictionary.RegisterWithArabicOverlay();

        var localised = DerivationProblemText.Localize(HaematocritDerivationPolicy.NoProfileConfiguredReason) ?? string.Empty;

        Assert.NotEqual(HaematocritDerivationPolicy.NoProfileConfiguredReason, localised);
        Assert.DoesNotContain("Msg.", localised, StringComparison.Ordinal);
        Assert.Contains("\u0627", localised, StringComparison.Ordinal);
    }
}
