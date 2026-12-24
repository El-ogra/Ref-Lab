using RefLab.Domain.ClinicalKnowledge;
using RefLab.Domain.Enums;
using RefLab.Domain.Exceptions;
using RefLab.Domain.Rules;
using RefLab.Domain.ValueObjects;

namespace RefLab.Domain.Tests.ClinicalKnowledge;

/// <summary>
/// A reference range is scoped by sex, by an age window and by an age unit.
/// </summary>
public class ReferenceRangeTests
{
    private static ReferenceRange CreateRange(
        int id = 1,
        int testCode = 56,
        SexScope sexScope = SexScope.Male,
        decimal? from = 0m,
        decimal? to = 120m,
        AgeUnit unit = AgeUnit.Years)
    {
        return ReferenceRange.Create(
            id,
            testCode,
            "Hgb",
            11,
            sexScope,
            AgeBand.Create(from, to, unit),
            ReferenceInterval.Create(lowLimit: 12m, highLimit: 16m));
    }

    [Fact]
    public void Matches_is_true_for_a_patient_inside_the_band()
    {
        var range = CreateRange();

        Assert.True(range.Matches(Sex.Male, 30m, AgeUnit.Years));
    }

    [Fact]
    public void Matches_is_false_for_a_patient_of_the_other_sex()
    {
        var range = CreateRange(sexScope: SexScope.Male);

        Assert.False(range.Matches(Sex.Female, 30m, AgeUnit.Years));
    }

    [Fact]
    public void Matches_is_true_for_a_sex_agnostic_band()
    {
        var range = CreateRange(sexScope: SexScope.All);

        Assert.True(range.Matches(Sex.Male, 30m, AgeUnit.Years));
        Assert.True(range.Matches(Sex.Female, 30m, AgeUnit.Years));
    }

    [Fact]
    public void Matches_is_false_for_a_patient_outside_the_age_band()
    {
        var range = CreateRange(from: 0m, to: 12m);

        Assert.False(range.Matches(Sex.Male, 30m, AgeUnit.Years));
    }

    [Fact]
    public void A_sex_specific_range_is_more_specific_than_a_sex_agnostic_one()
    {
        var specific = CreateRange(id: 1, sexScope: SexScope.Male);
        var general = CreateRange(id: 2, sexScope: SexScope.All);

        Assert.True(specific.SexSpecificity > general.SexSpecificity);
    }

    [Fact]
    public void A_narrow_age_band_reports_a_smaller_span()
    {
        var narrow = CreateRange(id: 1, from: 0m, to: 1m);
        var wide = CreateRange(id: 2, from: 0m, to: 120m);

        Assert.True(narrow.AgeSpan < wide.AgeSpan);
    }

    [Fact]
    public void Create_rejects_a_non_positive_identifier()
    {
        Assert.Throws<InvalidTestDefinitionException>(() => ReferenceRange.Create(
            0, 56, "Hgb", 11, SexScope.All, AgeBand.Create(0m, 120m, AgeUnit.Years),
            ReferenceInterval.Create()));
    }

    [Fact]
    public void A_male_scoped_range_does_not_match_a_patient_of_unknown_sex()
    {
        var range = CreateRange(sexScope: SexScope.Male);

        Assert.False(range.Matches(Sex.Unknown, 30m, AgeUnit.Years));
    }

    [Fact]
    public void A_female_scoped_range_does_not_match_a_patient_of_unknown_sex()
    {
        var range = CreateRange(sexScope: SexScope.Female);

        Assert.False(range.Matches(Sex.Unknown, 30m, AgeUnit.Years));
    }

    [Fact]
    public void A_sex_agnostic_range_matches_a_patient_of_unknown_sex()
    {
        var range = CreateRange(sexScope: SexScope.All);

        Assert.True(range.Matches(Sex.Unknown, 30m, AgeUnit.Years));
    }

    [Fact]
    public void The_selector_chooses_the_sex_agnostic_range_for_a_patient_of_unknown_sex()
    {
        var male = CreateRange(id: 1, sexScope: SexScope.Male);
        var female = CreateRange(id: 2, sexScope: SexScope.Female);
        var all = CreateRange(id: 3, sexScope: SexScope.All);

        var selected = ReferenceRangeSelector.Select(
            new[] { male, female, all }, 56, Sex.Unknown, 30m, AgeUnit.Years);

        Assert.NotNull(selected);
        Assert.Equal(3, selected!.Id);
    }

    [Fact]
    public void The_selector_chooses_nothing_for_a_patient_of_unknown_sex_when_only_sex_specific_ranges_exist()
    {
        var male = CreateRange(id: 1, sexScope: SexScope.Male);
        var female = CreateRange(id: 2, sexScope: SexScope.Female);

        var selected = ReferenceRangeSelector.Select(
            new[] { male, female }, 56, Sex.Unknown, 30m, AgeUnit.Years);

        Assert.Null(selected);
    }

    [Fact]
    public void A_range_records_the_condition_that_qualifies_it()
    {
        var range = ReferenceRange.Create(
            1, 56, "Hgb", 11, SexScope.All,
            AgeBand.Create(0m, 120m, AgeUnit.Years),
            ReferenceInterval.Create(lowLimit: 12m, highLimit: 16m),
            referenceRangeType: "1",
            conditionCode: "  Pregnant  ");

        Assert.Equal("Pregnant", range.ConditionCode);
        Assert.Equal(ReferenceBandKind.Condition, range.BandKind);
    }

    [Fact]
    public void Clearing_the_condition_of_a_condition_qualified_range_clears_the_marker()
    {
        var range = ReferenceRange.Create(
            1, 56, "Hgb", 11, SexScope.All,
            AgeBand.Create(0m, 120m, AgeUnit.Years),
            ReferenceInterval.Create(lowLimit: 12m, highLimit: 16m),
            referenceRangeType: "1",
            conditionCode: "Pregnant");

        range.SetCondition(null);

        Assert.Null(range.ConditionCode);
        Assert.Equal(ReferenceBandKind.Sex, range.BandKind);
    }

    [Fact]
    public void A_range_without_a_condition_code_never_matches_a_condition()
    {
        var range = ReferenceRange.Create(
            1, 56, "Hgb", 11, SexScope.All,
            AgeBand.Create(0m, 120m, AgeUnit.Years),
            ReferenceInterval.Create(lowLimit: 12m, highLimit: 16m));

        Assert.False(range.MatchesCondition("Pregnant"));
        Assert.False(range.MatchesCondition(null));
    }

    /// <summary>
    /// The laboratory may give a range the window it applies to.
    /// </summary>
    [Fact]
    public void The_sexes_a_range_applies_to_may_be_amended()
    {
        var range = CreateRange(sexScope: SexScope.All);

        range.SetSexScope(SexScope.Male);

        Assert.Equal(SexScope.Male, range.SexScope);
        Assert.True(range.SexScopeMatches(Sex.Male));
        Assert.False(range.SexScopeMatches(Sex.Female));
    }

    [Fact]
    public void The_age_window_of_a_range_may_be_amended()
    {
        var range = CreateRange(from: 0m, to: 120m, unit: AgeUnit.Years);

        range.SetAgeBand(AgeBand.Create(1m, 120m, AgeUnit.Days));

        Assert.Equal(AgeUnit.Days, range.AgeBand.Unit);
        Assert.Equal(1m, range.AgeBand.From);
        Assert.Equal(120m, range.AgeBand.To);
    }

    [Fact]
    public void A_window_without_a_unit_may_be_given_to_a_range()
    {
        var range = CreateRange();

        range.SetAgeBand(AgeBand.Create(0m, 0m, null));

        Assert.Null(range.AgeBand.Unit);
        Assert.False(range.AgeBand.HasResolvedUnit);
    }

    [Fact]
    public void The_window_of_a_range_is_copied_when_it_is_amended()
    {
        var range = CreateRange();
        var band = AgeBand.Create(1m, 120m, AgeUnit.Days);

        range.SetAgeBand(band);

        // The band of a range is captured onto the order row when a test is
        // ordered, so the two must not share one instance.
        Assert.NotSame(band, range.AgeBand);
        Assert.Equal(band, range.AgeBand);
    }
}
