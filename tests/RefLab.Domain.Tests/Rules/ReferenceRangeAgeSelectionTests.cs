using RefLab.Domain.ClinicalKnowledge;
using RefLab.Domain.Enums;
using RefLab.Domain.ValueObjects;
using RefLab.Domain.Rules;

namespace RefLab.Domain.Tests.Rules;

/// <summary>
/// How a reference range behaves when the patient's age is unknown, and when
/// the patient's age is expressed in a different unit from the range.
/// </summary>
/// <remarks>
/// <para>
/// An age-scoped band must never be selected for a patient whose age is
/// simply unknown: an infant band applied to an adult of unknown age is a
/// clinical misclassification. And a band expressed in one unit cannot be
/// compared with an age expressed in another until a conversion rule has been
/// approved and documented, so it must not match either.
/// </para>
/// </remarks>
public sealed class ReferenceRangeAgeSelectionTests
{
    private static ReferenceRange Range(
        int id,
        SexScope sexScope,
        AgeUnit unit,
        decimal? from,
        decimal? to,
        string? conditionCode = null,
        string? rangeType = null) =>
        ReferenceRange.Create(
            id,
            1,
            "FBG",
            1,
            sexScope,
            AgeBand.Create(from, to, unit),
            ReferenceInterval.Create(0m, 10m, rangeText: "Adult 0 - 10"),
            rangeType,
            null,
            conditionCode);

    [Fact]
    public void A_band_does_not_match_a_patient_whose_age_is_not_recorded()
    {
        var range = Range(1, SexScope.All, AgeUnit.Years, 0m, 120m);

        Assert.False(range.Matches(Sex.Male, null, null));
        Assert.False(range.Matches(Sex.Male, null, AgeUnit.Years));
    }

    [Fact]
    public void A_band_does_not_match_a_patient_whose_age_is_in_another_unit()
    {
        var days = Range(1, SexScope.All, AgeUnit.Days, 0m, 120m);

        Assert.False(days.Matches(Sex.Male, 30m, AgeUnit.Years));
        Assert.True(days.Matches(Sex.Male, 30m, AgeUnit.Days));
    }

    [Fact]
    public void An_unknown_age_selects_no_age_scoped_band()
    {
        var years = Range(1, SexScope.All, AgeUnit.Years, 0m, 120m);
        var infant = Range(2, SexScope.All, AgeUnit.Years, 0m, 1m);

        var selected = ReferenceRangeSelector.Select(
            new[] { years, infant },
            1,
            Sex.Male,
            null,
            (AgeUnit?)null);

        Assert.Null(selected);
    }

    [Fact]
    public void A_condition_qualified_band_is_still_selected_when_the_age_is_unknown()
    {
        var conditionBand = Range(
            1,
            SexScope.All,
            AgeUnit.Years,
            0m,
            120m,
            conditionCode: "pregnancy",
            rangeType: "1");

        var selected = ReferenceRangeSelector.Select(
            new[] { conditionBand },
            1,
            Sex.Female,
            null,
            null,
            "pregnancy");

        Assert.NotNull(selected);
    }

    [Fact]
    public void A_patient_in_years_does_not_receive_a_band_expressed_in_days()
    {
        var days = Range(1, SexScope.All, AgeUnit.Days, 0m, 120m);
        var years = Range(2, SexScope.All, AgeUnit.Years, 0m, 120m);

        var selected = ReferenceRangeSelector.Select(
            new[] { days, years },
            1,
            Sex.Male,
            30m,
            AgeUnit.Years);

        Assert.NotNull(selected);
        Assert.Equal(AgeUnit.Years, selected!.AgeBand.Unit);
    }

    [Fact]
    public void The_lower_bound_of_a_band_is_inside_it()
    {
        var band = Range(1, SexScope.All, AgeUnit.Years, 1m, 12m);

        Assert.True(band.Matches(Sex.Male, 1m, AgeUnit.Years));
        Assert.False(band.Matches(Sex.Male, 0.99m, AgeUnit.Years));
    }

    [Fact]
    public void The_upper_bound_of_a_band_is_inside_it()
    {
        var band = Range(1, SexScope.All, AgeUnit.Years, 1m, 12m);

        Assert.True(band.Matches(Sex.Male, 12m, AgeUnit.Years));
        Assert.False(band.Matches(Sex.Male, 12.01m, AgeUnit.Years));
    }

    [Fact]
    public void An_unbounded_band_covers_every_age_of_its_own_unit_from_its_lower_bound()
    {
        var band = Range(1, SexScope.All, AgeUnit.Years, 1m, null);

        Assert.True(band.Matches(Sex.Male, 1m, AgeUnit.Years));
        Assert.True(band.Matches(Sex.Male, 120m, AgeUnit.Years));
        Assert.False(band.Matches(Sex.Male, 0.5m, AgeUnit.Years));
        Assert.False(band.Matches(Sex.Male, 1m, AgeUnit.Months));
    }

    [Fact]
    public void A_patient_in_days_does_not_receive_a_band_expressed_in_years()
    {
        var years = Range(1, SexScope.All, AgeUnit.Years, 0m, 120m);

        Assert.False(years.Matches(Sex.Male, 30m, AgeUnit.Days));
        Assert.False(years.Matches(Sex.Male, 30m, AgeUnit.Months));
    }

    [Fact]
    public void The_narrowest_band_wins_among_the_bands_that_cover_the_patient()
    {
        var wide = Range(1, SexScope.All, AgeUnit.Years, 0m, 120m);
        var narrow = Range(2, SexScope.All, AgeUnit.Years, 1m, 12m);

        var selected = ReferenceRangeSelector.Select(
            new[] { wide, narrow },
            1,
            Sex.Male,
            5m,
            AgeUnit.Years);

        Assert.NotNull(selected);
        Assert.Equal(2, selected!.Id);
    }

    [Fact]
    public void A_band_of_one_sex_wins_over_a_band_of_both_sexes()
    {
        var both = Range(1, SexScope.All, AgeUnit.Years, 0m, 120m);
        var male = Range(2, SexScope.Male, AgeUnit.Years, 0m, 120m);

        var selected = ReferenceRangeSelector.Select(
            new[] { both, male },
            1,
            Sex.Male,
            30m,
            AgeUnit.Years);

        Assert.NotNull(selected);
        Assert.Equal(2, selected!.Id);
    }

    [Fact]
    public void A_patient_whose_age_unit_is_unknown_receives_no_age_scoped_band()
    {
        var band = Range(1, SexScope.All, AgeUnit.Years, 0m, 120m);

        Assert.False(band.Matches(Sex.Male, 30m, null));
    }

    [Fact]
    public void Every_band_that_covers_the_patient_is_returned_in_the_order_of_specificity()
    {
        var both = Range(1, SexScope.All, AgeUnit.Years, 0m, 120m);
        var male = Range(2, SexScope.Male, AgeUnit.Years, 0m, 120m);
        var narrow = Range(3, SexScope.All, AgeUnit.Years, 1m, 12m);

        var selected = ReferenceRangeSelector.SelectAll(
            new[] { both, male, narrow },
            1,
            Sex.Male,
            5m,
            AgeUnit.Years);

        Assert.Equal(3, selected.Count);
        Assert.Equal(2, selected[0].Id);
        Assert.Equal(3, selected[1].Id);
        Assert.Equal(1, selected[2].Id);
    }
}
