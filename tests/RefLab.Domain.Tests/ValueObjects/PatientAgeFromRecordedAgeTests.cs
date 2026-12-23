using RefLab.Domain.Enums;
using RefLab.Domain.Exceptions;
using RefLab.Domain.ValueObjects;

namespace RefLab.Domain.Tests.ValueObjects;

/// <summary>
/// The age of a patient who is registered with a recorded age and the day it
/// was recorded on.
/// </summary>
/// <remarks>
/// <para>
/// The operator records an age on a day, and the day matters. The recorded
/// age and the day it was recorded on are read as an <b>anchor date</b> — the
/// day on which the patient had that age — and the anchor is advanced to the
/// day the laboratory asks about, with the calendar's own arithmetic.
/// </para>
/// <para>
/// The arithmetic is the same one the age of a known date of birth uses, so
/// that the two paths of the product cannot disagree: a month is completed
/// when the calendar day of the anchor has been reached, a year is completed
/// when the calendar day of the anchor has been reached, and neither a month
/// nor a year is ever a fixed number of days.
/// </para>
/// </remarks>
public sealed class PatientAgeFromRecordedAgeTests
{
    [Fact]
    public void The_recorded_age_and_its_unit_are_preserved()
    {
        var age = PatientAge.FromRecordedAgeOn(
            30m,
            AgeUnit.Years,
            new DateOnly(2026, 1, 15),
            new DateOnly(2026, 3, 1));

        Assert.Equal(30m, age.RecordedAge);
        Assert.Equal(AgeUnit.Years, age.RecordedAgeUnit);
    }

    [Fact]
    public void A_recorded_age_in_years_is_advanced_by_calendar_years()
    {
        var age = PatientAge.FromRecordedAgeOn(
            30m,
            AgeUnit.Years,
            new DateOnly(2026, 1, 15),
            new DateOnly(2026, 3, 1));

        Assert.Equal(30m, age.AgeInYears);
        Assert.Equal(361m, age.AgeInMonths);
        Assert.Equal(AgeUnit.Years, age.PresentationUnit);
        Assert.Equal(30m, age.PresentedAge);
    }

    [Fact]
    public void A_recorded_age_in_months_is_advanced_by_calendar_months()
    {
        var age = PatientAge.FromRecordedAgeOn(
            1m,
            AgeUnit.Months,
            new DateOnly(2026, 2, 15),
            new DateOnly(2026, 3, 20));

        Assert.Equal(2m, age.AgeInMonths);
        Assert.Equal(0m, age.AgeInYears);
        Assert.Equal(AgeUnit.Months, age.PresentationUnit);
        Assert.Equal(2m, age.PresentedAge);
    }

    [Fact]
    public void A_recorded_age_in_days_is_advanced_by_days()
    {
        var age = PatientAge.FromRecordedAgeOn(
            10m,
            AgeUnit.Days,
            new DateOnly(2026, 3, 1),
            new DateOnly(2026, 3, 11));

        Assert.Equal(20m, age.AgeInDays);
        Assert.Equal(0m, age.AgeInMonths);
        Assert.Equal(AgeUnit.Days, age.PresentationUnit);
        Assert.Equal(20m, age.PresentedAge);
    }

    [Fact]
    public void A_month_is_never_thirty_days()
    {
        // Five weeks after the first of March is the middle of February: the
        // age is a month and a half, not a month and a week.
        var age = PatientAge.FromRecordedAgeOn(
            35m,
            AgeUnit.Days,
            new DateOnly(2026, 3, 1),
            new DateOnly(2026, 3, 15));

        Assert.Equal(49m, age.AgeInDays);
        Assert.Equal(1m, age.AgeInMonths);
    }

    [Fact]
    public void The_end_of_a_month_does_not_lose_a_day()
    {
        // Two months before the thirty-first of January is the thirtieth of
        // November: the calendar clamps the day, and the age of the child is
        // two months and twenty-nine days on the twenty-eighth of February.
        var age = PatientAge.FromRecordedAgeOn(
            2m,
            AgeUnit.Months,
            new DateOnly(2026, 1, 31),
            new DateOnly(2026, 2, 28));

        Assert.Equal(90m, age.AgeInDays);
        Assert.Equal(2m, age.AgeInMonths);
        Assert.Equal(AgeUnit.Months, age.PresentationUnit);
        Assert.Equal(2m, age.PresentedAge);
    }

    [Fact]
    public void A_leap_day_is_a_calendar_day_like_any_other()
    {
        // A child born on the twenty-ninth of February is four years and
        // eleven months old on the twenty-eighth of February of the following
        // year: the anniversary falls on the last day of the month when the
        // month has no twenty-ninth.
        var age = PatientAge.FromRecordedAgeOn(
            4m,
            AgeUnit.Years,
            new DateOnly(2024, 2, 29),
            new DateOnly(2025, 2, 28));

        Assert.Equal(59m, age.AgeInMonths);
        Assert.Equal(4m, age.AgeInYears);
        Assert.Equal(AgeUnit.Years, age.PresentationUnit);
        Assert.Equal(4m, age.PresentedAge);
    }

    [Fact]
    public void A_leap_day_that_has_grown_into_a_year_is_counted()
    {
        // The same child, a year later: the sixth birthday falls on the
        // twenty-eighth of February, because February has no twenty-ninth.
        var age = PatientAge.FromRecordedAgeOn(
            5m,
            AgeUnit.Years,
            new DateOnly(2024, 2, 29),
            new DateOnly(2025, 2, 28));

        Assert.Equal(72m, age.AgeInMonths);
        Assert.Equal(6m, age.AgeInYears);
        Assert.Equal(AgeUnit.Years, age.PresentationUnit);
        Assert.Equal(6m, age.PresentedAge);
    }

    [Fact]
    public void The_unit_of_the_presented_age_follows_the_age()
    {
        // Below one month the age is presented in days.
        var days = PatientAge.FromRecordedAgeOn(
            10m,
            AgeUnit.Days,
            new DateOnly(2026, 3, 1),
            new DateOnly(2026, 3, 11));

        Assert.Equal(AgeUnit.Days, days.PresentationUnit);

        // Below one year it is presented in months.
        var months = PatientAge.FromRecordedAgeOn(
            6m,
            AgeUnit.Months,
            new DateOnly(2026, 1, 15),
            new DateOnly(2026, 6, 20));

        Assert.Equal(AgeUnit.Months, months.PresentationUnit);

        // From one year it is presented in years.
        var years = PatientAge.FromRecordedAgeOn(
            30m,
            AgeUnit.Years,
            new DateOnly(2026, 1, 15),
            new DateOnly(2026, 3, 1));

        Assert.Equal(AgeUnit.Years, years.PresentationUnit);
    }

    [Fact]
    public void An_age_that_cannot_be_stated_before_the_day_it_was_recorded_is_refused()
    {
        var exception = Assert.Throws<InvalidPatientOrderException>(() =>
            PatientAge.FromRecordedAgeOn(
                30m,
                AgeUnit.Years,
                new DateOnly(2026, 3, 1),
                new DateOnly(2026, 1, 15)));

        Assert.Contains("before the day it was recorded", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void A_negative_age_is_refused()
    {
        Assert.Throws<InvalidPatientOrderException>(() =>
            PatientAge.FromRecordedAgeOn(
                -1m,
                AgeUnit.Years,
                new DateOnly(2026, 1, 15),
                new DateOnly(2026, 3, 1)));
    }
}
