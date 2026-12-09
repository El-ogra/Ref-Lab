using RefLab.Domain.ClinicalKnowledge;
using RefLab.Domain.Rules;

namespace RefLab.Domain.Tests.Rules;

/// <summary>
/// The international normalised ratio is computed with the standard equation
/// and from the laboratory's own approved configuration — or it is not
/// computed at all.
/// </summary>
/// <remarks>
/// <para>
/// INR = (Patient PT / MNPT) ^ ISI. The mean normal prothrombin time and the
/// sensitivity index are calibration settings of the laboratory's own
/// thromboplastin lot on its own measurement system; they are never assumed,
/// and they are never taken from a profile the laboratory has not approved.
/// </para>
/// </remarks>
public sealed class InternationalNormalisedRatioTests
{
    private static readonly DateTimeOffset TestDate = new(2026, 3, 1, 9, 0, 0, TimeSpan.Zero);

    [Fact]
    public void The_ratio_is_the_patient_time_over_the_mean_raised_to_the_sensitivity_index()
    {
        // INR = (PT / MNPT) ^ ISI = (16.0 / 12.0) ^ 1.2.
        // 16 / 12 = 1.333333..., and 1.333333... ^ 1.2 = 1.4122984547...,
        // which is 1.41 to two decimal places.
        var ratio = InternationalNormalisedRatio.Calculate(16m, 12m, 1.2m);

        Assert.Equal(1.41m, ratio);
    }

    [Fact]
    public void A_prothrombin_time_equal_to_the_mean_gives_a_ratio_of_one()
    {
        var ratio = InternationalNormalisedRatio.Calculate(12m, 12m, 1.2m);

        Assert.Equal(1.00m, ratio);
    }

    [Fact]
    public void A_zero_or_negative_value_is_refused()
    {
        Assert.Throws<InvalidClinicalDerivationException>(
            () => InternationalNormalisedRatio.Calculate(0m, 12m, 1.2m));
        Assert.Throws<InvalidClinicalDerivationException>(
            () => InternationalNormalisedRatio.Calculate(-16m, 12m, 1.2m));
        Assert.Throws<InvalidClinicalDerivationException>(
            () => InternationalNormalisedRatio.Calculate(16m, 0m, 1.2m));
        Assert.Throws<InvalidClinicalDerivationException>(
            () => InternationalNormalisedRatio.Calculate(16m, -12m, 1.2m));
        Assert.Throws<InvalidClinicalDerivationException>(
            () => InternationalNormalisedRatio.Calculate(16m, 12m, 0m));
        Assert.Throws<InvalidClinicalDerivationException>(
            () => InternationalNormalisedRatio.Calculate(16m, 12m, -1.2m));
    }

    [Fact]
    public void An_approved_profile_is_selected_and_its_own_values_are_used()
    {
        var profile = Profile(1, internationalSensitivityIndex: 1.2m, meanNormalProthrombinTime: 12m);

        var selection = CoagulationProfileSelector.Select(new[] { profile }, TestDate);

        Assert.False(selection.IsAmbiguous);
        Assert.NotNull(selection.Profile);
        Assert.Equal(1.2m, selection.Profile!.InternationalSensitivityIndex);
        Assert.Equal(12m, selection.Profile.MeanNormalProthrombinTime);

        var ratio = InternationalNormalisedRatio.Calculate(
            16m,
            selection.Profile.MeanNormalProthrombinTime!.Value,
            selection.Profile.InternationalSensitivityIndex!.Value);

        Assert.Equal(1.41m, ratio);
    }

    [Fact]
    public void A_missing_profile_produces_no_ratio()
    {
        var selection = CoagulationProfileSelector.Select(Array.Empty<CoagulationProfile>(), TestDate);

        Assert.Null(selection.Profile);
        Assert.Empty(selection.Candidates);
        Assert.False(selection.IsAmbiguous);
    }

    [Fact]
    public void An_incomplete_profile_produces_no_ratio()
    {
        var withoutIndex = Profile(1, internationalSensitivityIndex: null);
        var withoutMean = Profile(2, meanNormalProthrombinTime: null);
        var withoutUnit = Profile(3, meanNormalProthrombinTimeUnit: null);

        foreach (var profile in new[] { withoutIndex, withoutMean, withoutUnit })
        {
            Assert.False(profile.IsComplete);

            var selection = CoagulationProfileSelector.Select(new[] { profile }, TestDate);

            Assert.Null(selection.Profile);
            Assert.Empty(selection.Candidates);
        }
    }

    [Fact]
    public void An_unapproved_profile_produces_no_ratio()
    {
        var profile = Profile(1, approve: false);

        var selection = CoagulationProfileSelector.Select(new[] { profile }, TestDate);

        Assert.Null(selection.Profile);
        Assert.Empty(selection.Candidates);
    }

    [Fact]
    public void An_expired_profile_produces_no_ratio()
    {
        var expired = Profile(
            1,
            effectiveFrom: TestDate.AddDays(-60),
            effectiveTo: TestDate.AddDays(-1));

        var selection = CoagulationProfileSelector.Select(new[] { expired }, TestDate);

        Assert.Null(selection.Profile);
        Assert.Empty(selection.Candidates);
    }

    [Fact]
    public void Two_profiles_that_disagree_and_cannot_be_narrowed_are_ambiguous()
    {
        var first = Profile(1, internationalSensitivityIndex: 1.2m, reagentLotNumber: "LOT-A");
        var second = Profile(2, internationalSensitivityIndex: 1.5m, reagentLotNumber: "LOT-B");

        var selection = CoagulationProfileSelector.Select(new[] { first, second }, TestDate);

        Assert.True(selection.IsAmbiguous);
        Assert.Null(selection.Profile);
        Assert.NotNull(selection.ConfigurationProblem);
        Assert.Equal(2, selection.Candidates.Count);
    }

    [Fact]
    public void The_reagent_lot_narrows_two_profiles_that_disagree()
    {
        var first = Profile(1, internationalSensitivityIndex: 1.2m, reagentLotNumber: "LOT-A");
        var second = Profile(2, internationalSensitivityIndex: 1.5m, reagentLotNumber: "LOT-B");

        var selection = CoagulationProfileSelector.Select(
            new[] { first, second },
            TestDate,
            reagentLotNumber: "LOT-B");

        Assert.False(selection.IsAmbiguous);
        Assert.NotNull(selection.Profile);
        Assert.Equal(2, selection.Profile!.Id);
        Assert.Equal(1.5m, selection.Profile.InternationalSensitivityIndex);
    }

    private static CoagulationProfile Profile(
        int id,
        decimal? internationalSensitivityIndex = 1.2m,
        decimal? meanNormalProthrombinTime = 12m,
        string? meanNormalProthrombinTimeUnit = "s",
        string? reagentLotNumber = "LOT-A",
        bool approve = true,
        DateTimeOffset? effectiveFrom = null,
        DateTimeOffset? effectiveTo = null)
    {
        var profile = CoagulationProfile.Create(
            id,
            $"Coagulation profile {id}",
            instrumentManufacturer: "Sysmex",
            instrumentModel: "CS-5100",
            reagentManufacturer: "Dako",
            reagentProduct: "Thrombin",
            reagentLotNumber: reagentLotNumber,
            internationalSensitivityIndex: internationalSensitivityIndex,
            meanNormalProthrombinTime: meanNormalProthrombinTime,
            meanNormalProthrombinTimeUnit: meanNormalProthrombinTimeUnit,
            measurementMethod: "Clauss",
            sourceDocument: "Manufacturer insert",
            effectiveFrom: effectiveFrom,
            effectiveTo: effectiveTo);

        if (approve)
        {
            profile.Approve(TestDate.AddDays(-30), "Laboratory manager");
        }

        return profile;
    }
}
