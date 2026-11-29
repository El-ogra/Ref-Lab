using RefLab.Domain.ClinicalKnowledge;
using RefLab.Domain.Enums;
using RefLab.Domain.Rules;
using RefLab.Domain.ValueObjects;

namespace RefLab.Domain.Tests.Rules;

/// <summary>
/// The legacy selection rule among overlapping bands is not established. Ref
/// Lab applies a deterministic rule instead.
/// </summary>
public class ReferenceRangeSelectorTests
{
    private static ReferenceRange CreateRange(
        int id,
        SexScope sexScope,
        decimal? from,
        decimal? to,
        AgeUnit unit = AgeUnit.Years)
    {
        return ReferenceRange.Create(
            id,
            56,
            "Hgb",
            11,
            sexScope,
            AgeBand.Create(from, to, unit),
            ReferenceInterval.Create(lowLimit: 12m, highLimit: 16m));
    }

    [Fact]
    public void A_sex_specific_band_wins_over_a_sex_agnostic_band()
    {
        var general = CreateRange(1, SexScope.All, 0m, 120m);
        var male = CreateRange(2, SexScope.Male, 0m, 120m);

        var selected = ReferenceRangeSelector.Select(new[] { general, male }, 56, Sex.Male, 30m, AgeUnit.Years);

        Assert.Equal(2, selected!.Id);
    }

    [Fact]
    public void A_narrower_band_wins_over_a_wider_band()
    {
        var wide = CreateRange(1, SexScope.All, 0m, 120m);
        var narrow = CreateRange(2, SexScope.All, 10m, 20m);

        var selected = ReferenceRangeSelector.Select(new[] { wide, narrow }, 56, Sex.Male, 15m, AgeUnit.Years);

        Assert.Equal(2, selected!.Id);
    }

    [Fact]
    public void A_band_of_another_analyte_is_ignored()
    {
        var otherTest = ReferenceRange.Create(
            1, 57, "WBC", 11, SexScope.All, AgeBand.Create(0m, 120m, AgeUnit.Years),
            ReferenceInterval.Create(lowLimit: 4m, highLimit: 11m));

        var selected = ReferenceRangeSelector.Select(new[] { otherTest }, 56, Sex.Male, 30m, AgeUnit.Years);

        Assert.Null(selected);
    }

    [Fact]
    public void No_matching_band_yields_no_selection()
    {
        var male = CreateRange(1, SexScope.Male, 0m, 120m);

        var selected = ReferenceRangeSelector.Select(new[] { male }, 56, Sex.Female, 30m, AgeUnit.Years);

        Assert.Null(selected);
    }

    [Fact]
    public void SelectAll_returns_every_matching_band_ordered_by_specificity()
    {
        var general = CreateRange(1, SexScope.All, 0m, 120m);
        var male = CreateRange(2, SexScope.Male, 0m, 120m);
        var narrow = CreateRange(3, SexScope.Male, 10m, 20m);

        var selected = ReferenceRangeSelector.SelectAll(
            new[] { general, male, narrow }, 56, Sex.Male, 15m, AgeUnit.Years);

        Assert.Equal(3, selected.Count);
        Assert.Equal(3, selected[0].Id);
        Assert.Equal(2, selected[1].Id);
        Assert.Equal(1, selected[2].Id);
    }

    [Fact]
    public void A_condition_qualified_band_outranks_the_sex_scoped_band()
    {
        var sexScoped = CreateRange(1, SexScope.All, 0m, 120m);
        var conditioned = CreateConditionRange(2, "Pregnant");

        var selected = ReferenceRangeSelector.Select(
            new[] { sexScoped, conditioned }, 56, Sex.Female, 30m, AgeUnit.Years, "Pregnant");

        Assert.Equal(2, selected!.Id);
    }

    [Fact]
    public void A_condition_qualified_band_does_not_apply_to_a_patient_without_the_condition()
    {
        var sexScoped = CreateRange(1, SexScope.All, 0m, 120m);
        var conditioned = CreateConditionRange(2, "Pregnant");

        var selected = ReferenceRangeSelector.Select(
            new[] { sexScoped, conditioned }, 56, Sex.Female, 30m, AgeUnit.Years);

        Assert.Equal(1, selected!.Id);
    }

    [Fact]
    public void A_condition_qualified_band_does_not_apply_to_a_patient_with_another_condition()
    {
        var sexScoped = CreateRange(1, SexScope.All, 0m, 120m);
        var conditioned = CreateConditionRange(2, "Pregnant");

        var selected = ReferenceRangeSelector.Select(
            new[] { sexScoped, conditioned }, 56, Sex.Female, 30m, AgeUnit.Years, "Smoker");

        Assert.Equal(1, selected!.Id);
    }

    [Fact]
    public void A_condition_is_matched_without_regard_to_case()
    {
        var conditioned = CreateConditionRange(2, "Pregnant");

        var selected = ReferenceRangeSelector.Select(
            new[] { conditioned }, 56, Sex.Female, 30m, AgeUnit.Years, "pregnant");

        Assert.Equal(2, selected!.Id);
    }

    [Fact]
    public void A_condition_qualified_band_whose_sex_covers_the_patient_is_preferred()
    {
        var maleConditioned = CreateConditionRange(2, "Pregnant", SexScope.Male);
        var femaleConditioned = CreateConditionRange(3, "Pregnant", SexScope.Female);

        var selected = ReferenceRangeSelector.Select(
            new[] { maleConditioned, femaleConditioned }, 56, Sex.Female, 30m, AgeUnit.Years, "Pregnant");

        Assert.Equal(3, selected!.Id);
    }

    [Fact]
    public void A_condition_qualified_band_that_names_no_condition_falls_back_to_the_base_rule()
    {
        // The reference system filters its sex-scoped query on the sex alone,
        // without the range marker, so a band that names no condition still
        // answers that query. Ref Lab keeps that behaviour, so no band of an
        // analyte is ever lost.
        var unconditioned = ReferenceRange.Create(
            2, 56, "Hgb", 11, SexScope.All, AgeBand.Create(0m, 120m, AgeUnit.Years),
            ReferenceInterval.Create(lowLimit: 12m, highLimit: 16m),
            referenceRangeType: "1");

        var selected = ReferenceRangeSelector.Select(
            new[] { unconditioned }, 56, Sex.Female, 30m, AgeUnit.Years, "Pregnant");

        Assert.Equal(2, selected!.Id);
    }

    [Fact]
    public void A_sex_scoped_condition_band_does_not_apply_to_a_patient_of_the_other_sex()
    {
        // The legacy '3' band is answered on the sex and the condition
        // together, so it applies only to a patient of the sex it was written
        // for.
        var maleConditioned = ReferenceRange.Create(
            2, 56, "Hgb", 11, SexScope.Male,
            AgeBand.Create(0m, 120m, AgeUnit.Years),
            ReferenceInterval.Create(lowLimit: 11m, highLimit: 15m),
            referenceRangeType: "3",
            conditionCode: "Pregnant");

        var selected = ReferenceRangeSelector.Select(
            new[] { maleConditioned }, 56, Sex.Female, 30m, AgeUnit.Years, "Pregnant");

        Assert.Null(selected);
    }

    [Fact]
    public void A_sex_scoped_condition_band_applies_to_a_patient_of_that_sex()
    {
        var maleConditioned = ReferenceRange.Create(
            2, 56, "Hgb", 11, SexScope.Male,
            AgeBand.Create(0m, 120m, AgeUnit.Years),
            ReferenceInterval.Create(lowLimit: 11m, highLimit: 15m),
            referenceRangeType: "3",
            conditionCode: "Pregnant");

        var selected = ReferenceRangeSelector.Select(
            new[] { maleConditioned }, 56, Sex.Male, 30m, AgeUnit.Years, "Pregnant");

        Assert.Equal(2, selected!.Id);
    }

    [Fact]
    public void The_legacy_range_marker_decides_the_kind_of_band()
    {
        Assert.Equal(ReferenceBandKind.Condition, ReferenceRange.BandKindOf("1"));
        Assert.Equal(ReferenceBandKind.SexCondition, ReferenceRange.BandKindOf("3"));
        Assert.Equal(ReferenceBandKind.AgeBand, ReferenceRange.BandKindOf("2"));
        Assert.Equal(ReferenceBandKind.Sex, ReferenceRange.BandKindOf("0"));
        Assert.Equal(ReferenceBandKind.Sex, ReferenceRange.BandKindOf(null));
    }

    private static ReferenceRange CreateConditionRange(
        int id,
        string conditionCode,
        SexScope sexScope = SexScope.All)
    {
        return ReferenceRange.Create(
            id,
            56,
            "Hgb",
            11,
            sexScope,
            AgeBand.Create(0m, 120m, AgeUnit.Years),
            ReferenceInterval.Create(lowLimit: 11m, highLimit: 15m),
            referenceRangeType: "1",
            conditionCode: conditionCode);
    }
}
