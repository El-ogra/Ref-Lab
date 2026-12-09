using RefLab.Domain.Enums;
using RefLab.Domain.Exceptions;
using RefLab.Domain.ValueObjects;

namespace RefLab.Domain.Tests.ValueObjects;

/// <summary>
/// The age of a patient at the moment the specimen was collected, counted
/// with calendar-aware arithmetic.
/// </summary>
/// <remarks>
/// <para>
/// A month is never thirty days and a year is never three hundred and
/// sixty-five days: the age is counted from the calendar dates themselves,
/// and a month is completed when the calendar day of the birth has been
/// reached.
/// </para>
/// <para>
/// When the date of birth is unknown the age the operator recorded is used,
/// and it is used only against a band expressed in the same unit, because
/// the conversion between two units has never been approved.
/// </para>
/// </remarks>
public sealed class PatientAgeTests
{
    [Fact]
    public void The_age_in_days_is_the_exact_number_of_days_between_the_dates()
    {
        var birthDate = new DateOnly(2026, 1, 1);
        var asOfDate = new DateOnly(2026, 3, 1);

        var age = PatientAge.FromBirthDate(birthDate, asOfDate);

        Assert.Equal(59m, age.AgeInDays);
        Assert.Equal((decimal)(asOfDate.DayNumber - birthDate.DayNumber), age.AgeInDays);
    }

    [Fact]
    public void A_month_is_never_thirty_days()
    {
        // Thirty days have passed on the fourteenth of February and the child
        // is not a month old yet, because the fifteenth of the month has not
        // been reached. The next day is a month old, and only thirty-one days
        // have passed.
        var theDayBefore = PatientAge.FromBirthDate(new DateOnly(2026, 1, 15), new DateOnly(2026, 2, 14));
        var theDay = PatientAge.FromBirthDate(new DateOnly(2026, 1, 15), new DateOnly(2026, 2, 15));

        Assert.Equal(30m, theDayBefore.AgeInDays);
        Assert.Equal(0m, theDayBefore.AgeInMonths);

        Assert.Equal(31m, theDay.AgeInDays);
        Assert.Equal(1m, theDay.AgeInMonths);
    }

    [Fact]
    public void A_month_is_completed_by_the_calendar_and_not_by_the_length_of_the_month()
    {
        // A child born on the thirty-first of January is not a month old on
        // the twenty-eighth of February: the calendar day of the birth has
        // not been reached. On the thirty-first of March two calendar months
        // are complete, and fifty-nine days have passed.
        var inFebruary = PatientAge.FromBirthDate(new DateOnly(2026, 1, 31), new DateOnly(2026, 2, 28));
        var inMarch = PatientAge.FromBirthDate(new DateOnly(2026, 1, 31), new DateOnly(2026, 3, 31));

        Assert.Equal(28m, inFebruary.AgeInDays);
        Assert.Equal(0m, inFebruary.AgeInMonths);

        Assert.Equal(59m, inMarch.AgeInDays);
        Assert.Equal(2m, inMarch.AgeInMonths);
    }

    [Fact]
    public void A_year_is_never_three_hundred_and_sixty_five_days()
    {
        // The span from the first of July 2023 to the first of July 2024
        // contains the twenty-ninth of February, so it is three hundred and
        // sixty-six days long, and it is still one year.
        var age = PatientAge.FromBirthDate(new DateOnly(2023, 7, 1), new DateOnly(2024, 7, 1));

        Assert.Equal(366m, age.AgeInDays);
        Assert.Equal(12m, age.AgeInMonths);
        Assert.Equal(1m, age.AgeInYears);
    }

    [Fact]
    public void A_child_is_a_year_old_on_the_birthday()
    {
        var age = PatientAge.FromBirthDate(new DateOnly(2016, 6, 15), new DateOnly(2026, 6, 15));

        Assert.Equal(120m, age.AgeInMonths);
        Assert.Equal(10m, age.AgeInYears);
    }

    [Fact]
    public void A_child_is_not_a_year_old_the_day_before_the_birthday()
    {
        var age = PatientAge.FromBirthDate(new DateOnly(2016, 6, 15), new DateOnly(2026, 6, 14));

        Assert.Equal(119m, age.AgeInMonths);
        Assert.True(age.AgeInYears! < 10m);
        Assert.Equal(9m, decimal.Truncate(age.AgeInYears!.Value));
    }

    [Fact]
    public void An_age_from_a_date_of_birth_can_be_stated_in_every_unit()
    {
        var age = PatientAge.FromBirthDate(new DateOnly(2016, 6, 15), new DateOnly(2026, 6, 15));

        Assert.True(age.HasExactAge);
        Assert.Equal(3652m, age.AgeInDays);
        Assert.Equal(120m, age.AgeInMonths);
        Assert.Equal(10m, age.AgeInYears);
        Assert.Equal(3652m, age.AgeIn(AgeUnit.Days));
        Assert.Equal(120m, age.AgeIn(AgeUnit.Months));
        Assert.Equal(10m, age.AgeIn(AgeUnit.Years));
    }

    [Fact]
    public void A_recorded_age_is_used_only_against_a_band_of_the_same_unit()
    {
        var age = PatientAge.FromRecordedAge(30m, AgeUnit.Years);

        Assert.Equal(30m, age.AgeIn(AgeUnit.Years));
        Assert.Null(age.AgeIn(AgeUnit.Months));
        Assert.Null(age.AgeIn(AgeUnit.Days));

        Assert.True(age.CanCompareWith(AgeUnit.Years));
        Assert.False(age.CanCompareWith(AgeUnit.Months));
        Assert.False(age.CanCompareWith(AgeUnit.Days));

        var years = AgeBand.Create(0m, 120m, AgeUnit.Years);
        var days = AgeBand.Create(0m, 120m, AgeUnit.Days);

        Assert.True(years.Contains(age.AgeIn(AgeUnit.Years), AgeUnit.Years));
        Assert.False(days.Contains(age.AgeIn(AgeUnit.Days), AgeUnit.Days));
    }

    [Fact]
    public void An_unknown_age_is_never_zero()
    {
        var age = PatientAge.Unknown();

        Assert.False(age.IsKnown);
        Assert.False(age.HasExactAge);
        Assert.Null(age.AgeInDays);
        Assert.Null(age.AgeInMonths);
        Assert.Null(age.AgeInYears);
        Assert.Null(age.AgeIn(AgeUnit.Days));
        Assert.Null(age.AgeIn(AgeUnit.Months));
        Assert.Null(age.AgeIn(AgeUnit.Years));
        Assert.False(age.CanCompareWith(AgeUnit.Years));

        // A newborn really is zero days old, and that zero is not the same
        // thing as an age that was never established.
        var newborn = PatientAge.FromBirthDate(new DateOnly(2026, 3, 1), new DateOnly(2026, 3, 1));

        Assert.Equal(0m, newborn.AgeInDays);
        Assert.True(newborn.IsKnown);
    }

    [Fact]
    public void An_as_of_date_before_the_date_of_birth_is_refused()
    {
        var birthDate = new DateOnly(2026, 3, 1);
        var asOfDate = new DateOnly(2026, 2, 28);

        Assert.Throws<InvalidPatientOrderException>(() => PatientAge.FromBirthDate(birthDate, asOfDate));
        Assert.Throws<InvalidPatientOrderException>(() => PatientAge.FromBoth(birthDate, asOfDate));
    }

    [Fact]
    public void A_negative_recorded_age_is_refused()
    {
        Assert.Throws<InvalidPatientOrderException>(() => PatientAge.FromRecordedAge(-1m, AgeUnit.Years));
    }

    [Fact]
    public void A_recorded_age_is_kept_alongside_the_date_of_birth()
    {
        var age = PatientAge.FromBoth(
            new DateOnly(2016, 6, 15),
            new DateOnly(2026, 6, 15),
            recordedAge: 9m,
            recordedAgeUnit: AgeUnit.Years);

        Assert.True(age.HasExactAge);
        Assert.Equal(9m, age.RecordedAge);
        Assert.Equal(AgeUnit.Years, age.RecordedAgeUnit);

        // The date of birth is preferred, because it can be stated in every
        // unit the catalogue uses.
        Assert.Equal(10m, age.AgeIn(AgeUnit.Years));
    }
}
