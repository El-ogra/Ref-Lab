using RefLab.Domain.ClinicalKnowledge;
using RefLab.Domain.Enums;
using RefLab.Domain.Exceptions;
using RefLab.Domain.Rules;
using RefLab.Domain.ValueObjects;

namespace RefLab.Domain.Tests.Rules;

/// <summary>
/// What happens when two reference ranges apply to the same patient equally.
/// </summary>
/// <remarks>
/// <para>
/// The selection rule resolves overlapping bands by specificity. When two
/// bands are equally specific and carry the same content, the choice between
/// them costs nothing and the lowest identifier breaks the tie. When they
/// are equally specific and carry different content, the choice would be
/// arbitrary, so it is reported as an ambiguity and the laboratory resolves
/// it.
/// </para>
/// <para>
/// A band that is qualified by a physiological condition, and a band that
/// carries the pregnancy or smoking factor, applies only to a patient who
/// carries that condition, so neither of them competes with the general
/// band and neither of them can create an ambiguity with it.
/// </para>
/// </remarks>
public sealed class ReferenceRangeAmbiguityTests
{
    private static ReferenceRange Range(
        int id,
        SexScope sexScope = SexScope.All,
        decimal? from = 0m,
        decimal? to = 120m,
        AgeUnit? unit = AgeUnit.Years,
        decimal? lowLimit = 12m,
        decimal? highLimit = 16m,
        string? conditionCode = null,
        string? referenceRangeType = null,
        decimal? pregnancySmokingFactor = null) =>
        ReferenceRange.Create(
            id,
            56,
            "Hgb",
            11,
            sexScope,
            AgeBand.Create(from, to, unit),
            ReferenceInterval.Create(lowLimit, highLimit),
            referenceRangeType,
            pregnancySmokingFactor,
            conditionCode);

    [Fact]
    public void Two_equally_specific_ranges_with_different_content_are_reported_as_ambiguous()
    {
        var first = Range(1, lowLimit: 12m, highLimit: 16m);
        var second = Range(2, lowLimit: 11m, highLimit: 15m);

        var selection = ReferenceRangeSelector.SelectDetailed(
            new[] { first, second },
            56,
            Sex.Male,
            30m,
            AgeUnit.Years);

        Assert.True(selection.IsAmbiguous);
        Assert.Null(selection.Range);
        Assert.Equal(2, selection.AmbiguousCandidates.Count);
        Assert.NotNull(selection.AmbiguityMessage);
    }

    [Fact]
    public void An_ambiguous_choice_throws_when_the_range_is_selected()
    {
        var first = Range(1, lowLimit: 12m, highLimit: 16m);
        var second = Range(2, lowLimit: 11m, highLimit: 15m);

        var exception = Assert.Throws<AmbiguousReferenceRangeException>(() =>
            ReferenceRangeSelector.Select(new[] { first, second }, 56, Sex.Male, 30m, AgeUnit.Years));

        Assert.Equal(56, exception.TestCode);
        Assert.Equal(new[] { 1, 2 }, exception.CandidateIds);
    }

    [Fact]
    public void Two_equally_specific_ranges_with_the_same_content_are_resolved_deterministically()
    {
        var first = Range(1);
        var second = Range(2);

        var selection = ReferenceRangeSelector.SelectDetailed(
            new[] { first, second },
            56,
            Sex.Male,
            30m,
            AgeUnit.Years);

        Assert.False(selection.IsAmbiguous);
        Assert.Null(selection.AmbiguityMessage);
        Assert.NotNull(selection.Range);
        Assert.Equal(1, selection.Range!.Id);

        // The same patient receives the same range whatever the order the
        // catalogue rows arrive in.
        var reversed = ReferenceRangeSelector.Select(new[] { second, first }, 56, Sex.Male, 30m, AgeUnit.Years);

        Assert.NotNull(reversed);
        Assert.Equal(1, reversed!.Id);
    }

    [Fact]
    public void A_narrower_band_still_wins_over_a_wider_band()
    {
        var wide = Range(1, from: 0m, to: 120m);
        var narrow = Range(2, from: 10m, to: 20m);

        var selection = ReferenceRangeSelector.SelectDetailed(
            new[] { wide, narrow },
            56,
            Sex.Male,
            15m,
            AgeUnit.Years);

        Assert.False(selection.IsAmbiguous);
        Assert.NotNull(selection.Range);
        Assert.Equal(2, selection.Range!.Id);
    }

    [Fact]
    public void A_band_whose_age_unit_is_unresolved_never_matches_a_patient()
    {
        var unresolved = Range(1, unit: null);

        Assert.False(unresolved.AgeBand.HasResolvedUnit);

        var selection = ReferenceRangeSelector.SelectDetailed(
            new[] { unresolved },
            56,
            Sex.Male,
            30m,
            AgeUnit.Years);

        Assert.Null(selection.Range);
        Assert.Empty(selection.Candidates);
        Assert.False(selection.IsAmbiguous);

        // The same holds when the patient's age is computed from the dates.
        var age = PatientAge.FromBirthDate(new DateOnly(2016, 6, 15), new DateOnly(2026, 6, 15));

        var byDate = ReferenceRangeSelector.SelectDetailed(new[] { unresolved }, 56, Sex.Male, age);

        Assert.Null(byDate.Range);
        Assert.Empty(byDate.Candidates);
    }

    [Fact]
    public void A_patient_of_unknown_age_receives_no_age_scoped_band()
    {
        var general = Range(1, from: 0m, to: 120m);
        var infant = Range(2, from: 0m, to: 1m);

        var selected = ReferenceRangeSelector.Select(new[] { general, infant }, 56, Sex.Male, PatientAge.Unknown());

        Assert.Null(selected);

        // The bands are not at fault: the very same bands match a patient
        // whose age is known.
        var known = ReferenceRangeSelector.Select(
            new[] { general, infant },
            56,
            Sex.Male,
            PatientAge.FromBirthDate(new DateOnly(2016, 6, 15), new DateOnly(2026, 6, 15)));

        Assert.NotNull(known);
        Assert.Equal(1, known!.Id);
    }

    [Fact]
    public void A_condition_qualified_band_applies_only_to_a_patient_carrying_the_condition()
    {
        var general = Range(1);
        var conditioned = Range(2, conditionCode: "Pregnant", referenceRangeType: "1");

        var withTheCondition = ReferenceRangeSelector.Select(
            new[] { general, conditioned },
            56,
            Sex.Female,
            30m,
            AgeUnit.Years,
            "Pregnant");

        Assert.NotNull(withTheCondition);
        Assert.Equal(2, withTheCondition!.Id);

        var withoutTheCondition = ReferenceRangeSelector.Select(
            new[] { general, conditioned },
            56,
            Sex.Female,
            30m,
            AgeUnit.Years);

        Assert.NotNull(withoutTheCondition);
        Assert.Equal(1, withoutTheCondition!.Id);

        var withAnotherCondition = ReferenceRangeSelector.Select(
            new[] { general, conditioned },
            56,
            Sex.Female,
            30m,
            AgeUnit.Years,
            "Smoker");

        Assert.NotNull(withAnotherCondition);
        Assert.Equal(1, withAnotherCondition!.Id);
    }

    [Fact]
    public void A_band_carrying_a_pregnancy_smoking_factor_is_not_a_competitor_to_the_general_band()
    {
        var general = Range(1);
        var withFactor = Range(2, pregnancySmokingFactor: 1.5m);

        var selection = ReferenceRangeSelector.SelectDetailed(
            new[] { general, withFactor },
            56,
            Sex.Male,
            30m,
            AgeUnit.Years);

        Assert.False(selection.IsAmbiguous);
        Assert.NotNull(selection.Range);
        Assert.Equal(1, selection.Range!.Id);
        Assert.Single(selection.Candidates);
    }
}
