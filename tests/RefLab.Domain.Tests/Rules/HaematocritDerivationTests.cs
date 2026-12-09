using RefLab.Domain.ClinicalKnowledge;
using RefLab.Domain.Enums;
using RefLab.Domain.Exceptions;
using RefLab.Domain.Rules;

namespace RefLab.Domain.Tests.Rules;

/// <summary>
/// How one laboratory obtains the haematocrit of a patient, and what the
/// product does when it cannot be obtained.
/// </summary>
/// <remarks>
/// <para>
/// The haematocrit is measured by some analysers and entered by hand by some
/// laboratories; it is derived from the red cell count and the mean
/// corpuscular volume by some, and from the haemoglobin by a multiplier the
/// laboratory configured. Which way applies is a configuration of the
/// laboratory, and no factor is assumed by the product.
/// </para>
/// </remarks>
public sealed class HaematocritDerivationTests
{
    private static readonly DateTimeOffset Moment = new(2026, 3, 1, 9, 0, 0, TimeSpan.Zero);

    [Fact]
    public void The_analyser_reported_method_produces_no_derived_value()
    {
        // The haematocrit is measured by the analyser and entered by the
        // technologist; nothing is derived from another measurement.
        var profile = Profile(1, HaematocritMethodKind.AnalyserReported);

        var result = HaematocritDerivationPolicy.Derive(
            profile,
            Moment,
            redCellCount: 4.5m,
            meanCorpuscularVolume: 90m,
            haemoglobin: 15m);

        Assert.False(result.HasValue);
        Assert.Null(result.Value);
        Assert.NotNull(result.Reason);
    }

    [Fact]
    public void The_manual_method_produces_no_derived_value()
    {
        var profile = Profile(1, HaematocritMethodKind.ManualEntry);

        var result = HaematocritDerivationPolicy.Derive(
            profile,
            Moment,
            redCellCount: 4.5m,
            meanCorpuscularVolume: 90m,
            haemoglobin: 15m);

        Assert.False(result.HasValue);
        Assert.Null(result.Value);
        Assert.NotNull(result.Reason);
    }

    [Fact]
    public void The_red_cell_derivation_multiplies_the_count_by_the_volume_and_divides_by_ten()
    {
        var profile = Profile(2, HaematocritMethodKind.DerivedFromRedCells);

        var result = HaematocritDerivationPolicy.Derive(
            profile,
            Moment,
            redCellCount: 4.5m,
            meanCorpuscularVolume: 90m);

        Assert.True(result.HasValue);
        Assert.Null(result.Reason);
        Assert.Equal(40.5m, result.Value);
        Assert.Equal(40.5m, HaematocritDerivation.FromRedCells(4.5m, 90m));
    }

    [Fact]
    public void The_red_cell_derivation_needs_both_measurements()
    {
        var profile = Profile(2, HaematocritMethodKind.DerivedFromRedCells);

        var withoutVolume = HaematocritDerivationPolicy.Derive(profile, Moment, redCellCount: 4.5m);
        var withoutCount = HaematocritDerivationPolicy.Derive(profile, Moment, meanCorpuscularVolume: 90m);

        Assert.False(withoutVolume.HasValue);
        Assert.NotNull(withoutVolume.Reason);
        Assert.False(withoutCount.HasValue);
        Assert.NotNull(withoutCount.Reason);
    }

    [Fact]
    public void The_haemoglobin_derivation_uses_the_multiplier_the_laboratory_configured()
    {
        var profile = Profile(3, HaematocritMethodKind.DerivedFromHaemoglobin, haemoglobinMultiplier: 3.1m);

        var result = HaematocritDerivationPolicy.Derive(profile, Moment, haemoglobin: 15m);

        Assert.True(result.HasValue);
        Assert.Null(result.Reason);
        Assert.Equal(46.5m, result.Value);
        Assert.Equal(46.5m, HaematocritDerivation.FromHaemoglobin(15m, 3.1m));
    }

    [Fact]
    public void A_missing_profile_produces_no_value_and_an_explanation()
    {
        var result = HaematocritDerivationPolicy.Derive(
            null,
            Moment,
            redCellCount: 4.5m,
            meanCorpuscularVolume: 90m,
            haemoglobin: 15m);

        Assert.False(result.HasValue);
        Assert.Null(result.Value);
        Assert.Null(result.Profile);
        Assert.NotNull(result.Reason);
    }

    [Fact]
    public void An_unapproved_profile_produces_no_value()
    {
        var profile = Profile(4, HaematocritMethodKind.DerivedFromRedCells, approve: false);

        var result = HaematocritDerivationPolicy.Derive(
            profile,
            Moment,
            redCellCount: 4.5m,
            meanCorpuscularVolume: 90m);

        Assert.False(result.HasValue);
        Assert.Null(result.Value);
        Assert.NotNull(result.Reason);
    }

    [Fact]
    public void A_profile_that_carries_no_multiplier_can_never_be_created_and_therefore_produces_no_value()
    {
        // The derivation that multiplies the haemoglobin cannot exist without
        // the multiplier it was approved with, so no value can ever be
        // produced from it.
        Assert.Throws<InvalidTestDefinitionException>(() =>
            HaematocritProfile.Create(5, "No multiplier", HaematocritMethodKind.DerivedFromHaemoglobin));

        // And a multiplier belongs to that derivation alone.
        Assert.Throws<InvalidTestDefinitionException>(() =>
            HaematocritProfile.Create(
                6,
                "Unneeded multiplier",
                HaematocritMethodKind.DerivedFromRedCells,
                haemoglobinMultiplier: 3m));
    }

    [Fact]
    public void No_value_is_ever_produced_from_an_assumed_multiplier()
    {
        // Fifteen grams per decilitre of haemoglobin multiplied by three is
        // forty-five, and multiplied by three point three is forty-nine and a
        // half. Neither is produced unless the laboratory configured that
        // multiplier, and the product carries no factor of its own.
        const decimal Haemoglobin = 15m;
        const decimal AssumedByThree = 45m;
        const decimal AssumedByThreePointThree = 49.5m;

        var configured = Profile(7, HaematocritMethodKind.DerivedFromHaemoglobin, haemoglobinMultiplier: 3.1m);

        var derived = HaematocritDerivationPolicy.Derive(configured, Moment, haemoglobin: Haemoglobin);

        Assert.True(derived.HasValue);
        Assert.Equal(46.5m, derived.Value);
        Assert.NotEqual(AssumedByThree, derived.Value);
        Assert.NotEqual(AssumedByThreePointThree, derived.Value);

        var fromCells = HaematocritDerivationPolicy.Derive(
            Profile(8, HaematocritMethodKind.DerivedFromRedCells),
            Moment,
            redCellCount: 4.5m,
            meanCorpuscularVolume: 90m,
            haemoglobin: Haemoglobin);

        Assert.True(fromCells.HasValue);
        Assert.Equal(40.5m, fromCells.Value);
        Assert.NotEqual(AssumedByThree, fromCells.Value);
        Assert.NotEqual(AssumedByThreePointThree, fromCells.Value);

        var reported = HaematocritDerivationPolicy.Derive(
            Profile(9, HaematocritMethodKind.AnalyserReported),
            Moment,
            haemoglobin: Haemoglobin);

        Assert.False(reported.HasValue);

        var entered = HaematocritDerivationPolicy.Derive(
            Profile(10, HaematocritMethodKind.ManualEntry),
            Moment,
            haemoglobin: Haemoglobin);

        Assert.False(entered.HasValue);

        var withoutProfile = HaematocritDerivationPolicy.Derive(null, Moment, haemoglobin: Haemoglobin);

        Assert.False(withoutProfile.HasValue);
    }

    private static HaematocritProfile Profile(
        int id,
        HaematocritMethodKind method,
        decimal? haemoglobinMultiplier = null,
        bool approve = true)
    {
        var profile = HaematocritProfile.Create(
            id,
            $"Haematocrit method {id}",
            method,
            haemoglobinMultiplier,
            multiplierUnit: haemoglobinMultiplier.HasValue ? "factor" : null,
            sourceDocument: "Laboratory procedure manual");

        if (approve)
        {
            profile.Approve(Moment.AddDays(-30), "Laboratory manager");
        }

        return profile;
    }
}
