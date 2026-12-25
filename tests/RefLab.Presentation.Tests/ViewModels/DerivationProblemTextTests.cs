using RefLab.Domain.Rules;
using RefLab.Presentation.Common;
using RefLab.Presentation.Tests.Fakes;

namespace RefLab.Presentation.Tests.ViewModels;

public sealed class DerivationProblemTextTests : System.IDisposable
{
    public void Dispose() => TestDictionary.Register();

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
            // The reason of the domain is an English sentence, and the
            // English dictionary carries the very same sentence for the
            // message of that reason. The text of the reason is therefore the
            // same in English, and the reason is read in the language of the
            // workstation. The reason is mapped to a message, and not
            // echoed, when the text it reads differs from the text of the
            // same message in the other language: a reason that was not
            // mapped reads the same in every language.
            TestDictionary.Register();

            var english = DerivationProblemText.Localize(reason) ?? string.Empty;

            TestDictionary.RegisterWithArabicOverlay();

            var arabic = DerivationProblemText.Localize(reason) ?? string.Empty;

            Assert.False(
                english.StartsWith("Msg.", StringComparison.Ordinal),
                "The reason was not resolved to a message: " + english);
            Assert.False(
                arabic.StartsWith("Msg.", StringComparison.Ordinal),
                "The reason was not resolved to a message: " + arabic);
            Assert.NotEqual(english, arabic);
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
