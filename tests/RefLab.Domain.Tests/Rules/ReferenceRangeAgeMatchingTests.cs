using RefLab.Domain.ClinicalKnowledge;
using RefLab.Domain.Enums;
using RefLab.Domain.Rules;
using RefLab.Domain.ValueObjects;

namespace RefLab.Domain.Tests.Rules;

/// <summary>
/// How a reference range is selected when the catalogue expresses the bands
/// of an analyte in days, in months and in years at the same time.
/// </summary>
/// <remarks>
/// <para>
/// The shipped catalogue holds, for one and the same analyte, a band of the
/// first 120 days, a band of the first 24 months and a band of the first 120
/// years. A patient of the first four months falls inside all three, and
/// only one of them may be chosen.
/// </para>
/// <para>
/// The band that is chosen has to be the narrowest one — the shortest period
/// of life — and the width of a band has to be measured in days for that
/// comparison to mean anything. When the widths were compared as the numbers
/// the bands carry, the band of 24 months was the narrower of the two and
/// the band of the days was never selected for a child under four months.
/// </para>
/// </remarks>
public sealed class ReferenceRangeAgeMatchingTests
{
    private const int TestCode = 16;

    /// <summary>
    /// The three bands the catalogue holds for one analyte: the first 120
    /// days, the first 24 months and the first 120 years.
    /// </summary>
    private static ReferenceRange[] CatalogueBands() => new[]
    {
        Band(1, AgeUnit.Days, 1m, 120m),
        Band(2, AgeUnit.Months, 0m, 24m),
        Band(3, AgeUnit.Years, 0m, 120m),
    };

    private static ReferenceRange Band(int id, AgeUnit unit, decimal? from, decimal? to) =>
        ReferenceRange.Create(
            id,
            TestCode,
            "Bilirubin Direct",
            3,
            SexScope.All,
            AgeBand.Create(from, to, unit),
            ReferenceInterval.Create(highLimit: 0.25m, rangeText: "Up To 0.25 mg/dL"));

    private static ReferenceRange? Select(DateOnly birthDate, DateOnly on) =>
        ReferenceRangeSelector.Select(
            CatalogueBands(),
            TestCode,
            Sex.Male,
            PatientAge.FromBirthDate(birthDate, on));

    [Fact]
    public void The_band_of_the_days_is_selected_for_a_child_of_the_first_days()
    {
        var selected = Select(new DateOnly(2026, 1, 1), new DateOnly(2026, 1, 6));

        Assert.NotNull(selected);
        Assert.Equal(AgeUnit.Days, selected!.AgeBand.Unit);
        Assert.Equal(1, selected.Id);
    }

    [Fact]
    public void The_band_of_the_days_is_selected_for_a_child_who_is_four_months_old()
    {
        // 92 days: the child is inside the band of 120 days, inside the band
        // of 24 months and inside the band of 120 years.
        var selected = Select(new DateOnly(2026, 1, 1), new DateOnly(2026, 4, 3));

        Assert.NotNull(selected);
        Assert.Equal(AgeUnit.Days, selected!.AgeBand.Unit);
    }

    [Fact]
    public void The_band_of_the_months_is_selected_for_a_child_who_is_six_months_old()
    {
        // 183 days: the child is past the band of 120 days.
        var selected = Select(new DateOnly(2026, 1, 1), new DateOnly(2026, 7, 3));

        Assert.NotNull(selected);
        Assert.Equal(AgeUnit.Months, selected!.AgeBand.Unit);
        Assert.Equal(2, selected.Id);
    }

    [Fact]
    public void The_band_of_the_years_is_selected_for_a_child_who_is_five_years_old()
    {
        var selected = Select(new DateOnly(2021, 6, 1), new DateOnly(2026, 6, 1));

        Assert.NotNull(selected);
        Assert.Equal(AgeUnit.Years, selected!.AgeBand.Unit);
        Assert.Equal(3, selected.Id);
    }

    [Fact]
    public void The_lower_bound_of_a_band_is_inside_it()
    {
        // The band of the days starts at the first day of life.
        var selected = Select(new DateOnly(2026, 1, 1), new DateOnly(2026, 1, 2));

        Assert.NotNull(selected);
        Assert.Equal(AgeUnit.Days, selected!.AgeBand.Unit);
    }

    [Fact]
    public void The_upper_bound_of_a_band_is_inside_it()
    {
        // The 120th day is the last day of the band of the days.
        var selected = Select(new DateOnly(2026, 1, 1), new DateOnly(2026, 5, 1));

        Assert.NotNull(selected);
        Assert.Equal(AgeUnit.Days, selected!.AgeBand.Unit);
    }

    [Fact]
    public void The_day_after_the_upper_bound_of_a_band_is_outside_it()
    {
        // The 121st day is past the band of the days.
        var selected = Select(new DateOnly(2026, 1, 1), new DateOnly(2026, 5, 2));

        Assert.NotNull(selected);
        Assert.Equal(AgeUnit.Months, selected!.AgeBand.Unit);
    }

    [Fact]
    public void A_child_born_on_the_twenty_ninth_of_february_is_a_year_old_on_that_day()
    {
        var age = PatientAge.FromBirthDate(new DateOnly(2020, 2, 29), new DateOnly(2024, 2, 29));

        Assert.Equal(4m, age.AgeInYears);
        Assert.Equal(48m, age.AgeInMonths);
        Assert.Equal(1_461m, age.AgeInDays);
    }

    [Fact]
    public void A_child_born_on_the_twenty_ninth_of_february_is_a_year_old_on_the_first_of_march()
    {
        // 2020 was a leap year: the child is one year and one day old.
        var age = PatientAge.FromBirthDate(new DateOnly(2020, 2, 29), new DateOnly(2021, 3, 1));

        Assert.Equal(1m, age.AgeInYears);
        Assert.Equal(12m, age.AgeInMonths);
        Assert.Equal(366m, age.AgeInDays);
    }

    [Fact]
    public void A_child_born_on_the_twenty_ninth_of_february_has_not_had_its_birthday_on_the_twenty_eighth()
    {
        var age = PatientAge.FromBirthDate(new DateOnly(2020, 2, 29), new DateOnly(2021, 2, 28));

        Assert.Equal(0m, age.AgeInYears);
        Assert.Equal(11m, age.AgeInMonths);
        Assert.Equal(365m, age.AgeInDays);
    }

    [Fact]
    public void A_month_is_completed_by_the_calendar_and_not_by_the_length_of_the_month()
    {
        // A child born on the thirty-first of January has not reached the
        // calendar day of its birth on the twenty-eighth of February, so it
        // is not a month old; it is two months old on the thirty-first of
        // March.
        var inFebruary = PatientAge.FromBirthDate(new DateOnly(2026, 1, 31), new DateOnly(2026, 2, 28));
        var inMarch = PatientAge.FromBirthDate(new DateOnly(2026, 1, 31), new DateOnly(2026, 3, 31));

        Assert.Equal(0m, inFebruary.AgeInMonths);
        Assert.Equal(28m, inFebruary.AgeInDays);
        Assert.Equal(2m, inMarch.AgeInMonths);
        Assert.Equal(59m, inMarch.AgeInDays);
    }

    [Fact]
    public void A_patient_whose_age_is_recorded_in_years_only_is_told_what_is_missing()
    {
        // The catalogue holds bands of days and of months for this analyte,
        // and the age of the patient is recorded in years. The bands of the
        // days and of the months cannot be compared with an age in years, and
        // the age is not converted into their unit, because that would invent
        // a precision the record does not hold.
        var selection = ReferenceRangeSelector.SelectDetailed(
            new[] { Band(1, AgeUnit.Days, 1m, 120m), Band(2, AgeUnit.Months, 0m, 24m) },
            TestCode,
            Sex.Male,
            PatientAge.FromRecordedAge(0m, AgeUnit.Years));

        Assert.Null(selection.Range);
        Assert.Equal(ReferenceRangeNoMatchCause.AgeUnitDoesNotMatchCatalogue, selection.NoMatchCause);
        Assert.NotNull(selection.NoMatchReason);
        Assert.Contains("date of birth", selection.NoMatchReason!, StringComparison.OrdinalIgnoreCase);
        Assert.Contains(AgeUnit.Days, selection.CatalogueAgeUnits);
        Assert.Contains(AgeUnit.Months, selection.CatalogueAgeUnits);
        Assert.DoesNotContain(AgeUnit.Years, selection.CatalogueAgeUnits);
    }

    [Fact]
    public void A_patient_whose_age_is_recorded_in_the_unit_of_the_catalogue_is_selected_normally()
    {
        var selection = ReferenceRangeSelector.SelectDetailed(
            CatalogueBands(),
            TestCode,
            Sex.Male,
            PatientAge.FromRecordedAge(30m, AgeUnit.Years));

        Assert.NotNull(selection.Range);
        Assert.Equal(AgeUnit.Years, selection.Range!.AgeBand.Unit);
    }

    [Fact]
    public void The_width_of_a_band_is_measured_in_days()
    {
        var days = AgeBand.Create(1m, 120m, AgeUnit.Days);
        var months = AgeBand.Create(0m, 24m, AgeUnit.Months);
        var years = AgeBand.Create(0m, 120m, AgeUnit.Years);

        Assert.Equal(119m, days.CoveredDays);
        Assert.True(months.CoveredDays < years.CoveredDays);
        Assert.True(days.CoveredDays < months.CoveredDays);
    }

    [Fact]
    public void A_band_without_a_unit_has_no_width()
    {
        Assert.Null(AgeBand.Create(0m, 0m, null).CoveredDays);
    }
}
