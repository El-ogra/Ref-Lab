using RefLab.Domain.Enums;
using RefLab.Domain.Exceptions;

namespace RefLab.Domain.ValueObjects;

/// <summary>
/// The age of a patient, in the unit it was recorded in or in every unit the
/// catalogue uses.
/// </summary>
/// <remarks>
/// <para>
/// An age has two sources. It may be <b>recorded</b> by the operator, with the
/// unit it was recorded in, or it may be <b>derived</b> from the date of birth.
/// The two are kept apart, because they answer different questions.
/// </para>
/// <para>
/// A recorded age is used only against a band expressed in the same unit. No
/// conversion between days, months and years has ever been approved, so a
/// recorded age of 3 in months is never compared with a band expressed in
/// years. The unit is preserved exactly as it was recorded.
/// </para>
/// <para>
/// An age derived from the date of birth is a different matter: the calendar
/// itself converts the dates into days, months and years, and a month is
/// completed when the calendar day of the birth has been reached. That is not
/// a conversion between two recorded ages; it is the reading of one date. The
/// derived age can therefore be stated in every unit the catalogue uses.
/// </para>
/// </remarks>
public sealed class PatientAge
{
    private PatientAge(
        decimal? ageInDays,
        decimal? ageInMonths,
        decimal? ageInYears,
        decimal? recordedAge,
        AgeUnit? recordedAgeUnit)
    {
        AgeInDays = ageInDays;
        AgeInMonths = ageInMonths;
        AgeInYears = ageInYears;
        RecordedAge = recordedAge;
        RecordedAgeUnit = recordedAgeUnit;
    }

    /// <summary>The age in days, when it is known.</summary>
    public decimal? AgeInDays { get; }

    /// <summary>The age in complete calendar months, when it is known.</summary>
    public decimal? AgeInMonths { get; }

    /// <summary>The age in complete calendar years, when it is known.</summary>
    public decimal? AgeInYears { get; }

    /// <summary>The age the operator recorded, when there was one.</summary>
    public decimal? RecordedAge { get; }

    /// <summary>The unit the operator recorded the age in, when there was one.</summary>
    public AgeUnit? RecordedAgeUnit { get; }

    /// <summary>Whether the age is known at all.</summary>
    public bool IsKnown => AgeInDays.HasValue || RecordedAge.HasValue;

    /// <summary>
    /// Whether the age can be stated in every unit the catalogue uses.
    /// </summary>
    /// <remarks>
    /// Only an age read from the dates of birth can. A recorded age is known in
    /// one unit and in no other.
    /// </remarks>
    public bool HasExactAge => AgeInDays.HasValue;

    /// <summary>An age that was never established.</summary>
    /// <returns>The unknown age.</returns>
    public static PatientAge Unknown() =>
        new(null, null, null, null, null);

    /// <summary>
    /// The age of a patient on a date, advanced from the age the operator
    /// recorded on the day the operator recorded it.
    /// </summary>
    /// <param name="age">The age the operator recorded.</param>
    /// <param name="unit">The unit the operator recorded it in.</param>
    /// <param name="recordedOn">The day the age was recorded.</param>
    /// <param name="asOfDate">
    /// The day the age is wanted on — the registration date or the date of the
    /// visit.
    /// </param>
    /// <returns>The age of the patient on the day.</returns>
    /// <exception cref="InvalidPatientOrderException">
    /// The age is negative, the unit is not one the product knows, or the day
    /// wanted is before the day the age was recorded.
    /// </exception>
    /// <remarks>
    /// <para>
    /// The age an operator records is an age <em>on a day</em>, and the day
    /// matters: a patient recorded as one month old on the fifteenth may be
    /// two months old on the fifteenth of the next month. The rule therefore
    /// reads the recorded age as an <b>anchor date</b> — the day on which the
    /// patient had that age — and advances that date to the day wanted with
    /// calendar arithmetic.
    /// </para>
    /// <para>
    /// The arithmetic is the calendar's own: a month is added by month-end
    /// clamping and a year by the leap-year rule, and no month is ever
    /// assumed to be thirty days long and no year to be three hundred and
    /// sixty-five. The anchor date is <em>not</em> a date of birth: the
    /// product never invents one, and the recorded age and its unit are
    /// preserved beside the age they produce.
    /// </para>
    /// <para>
    /// <b>The known limit of the anchor.</b> The anchor is the date the
    /// calendar produces when the recorded age is taken back from the day it
    /// was recorded, and the calendar clamps it: the thirty-first of January
    /// two months back is the thirtieth of November, and the twenty-ninth of
    /// February five years back is the twenty-eighth of February of a common
    /// year. A patient whose age in years was recorded on a leap day is
    /// therefore one day older than the calendar would say, and a patient
    /// whose age in months was recorded on the last day of a month is one
    /// day older in the same way. The limit is one day, it only reaches an
    /// age recorded in months or years on a clamped day, and it errs towards
    /// the patient being older rather than younger.
    /// </para>
    /// </remarks>
    public static PatientAge FromRecordedAgeOn(
        decimal age,
        AgeUnit unit,
        DateOnly recordedOn,
        DateOnly asOfDate)
    {
        if (age < 0m)
        {
            throw new InvalidPatientOrderException("A patient's age cannot be negative.");
        }

        if (asOfDate < recordedOn)
        {
            throw new InvalidPatientOrderException(
                "The age cannot be stated on a day that is before the day it was recorded.");
        }

        var wholeUnits = decimal.Truncate(age);

        var anchor = unit switch
        {
            AgeUnit.Days => recordedOn.AddDays(-(int)wholeUnits),
            AgeUnit.Months => recordedOn.AddMonths(-(int)wholeUnits),
            AgeUnit.Years => recordedOn.AddYears(-(int)wholeUnits),
            _ => throw new InvalidPatientOrderException(
                "The age was recorded in a unit the product does not know."),
        };

        var advanced = FromBirthDate(anchor, asOfDate);

        return new PatientAge(
            advanced.AgeInDays,
            advanced.AgeInMonths,
            advanced.AgeInYears,
            age,
            unit);
    }

    /// <summary>
    /// The unit the age of the patient is presented in.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The laboratory records a patient's age in days below one month, in
    /// months below one year and in years from one year. The unit is therefore
    /// not chosen by the operator but read from the age itself.
    /// </para>
    /// <para>
    /// The boundaries are calendar boundaries and not fixed ratios: a patient
    /// whose age is zero complete calendar months is presented in days, and a
    /// patient whose age is zero complete calendar years is presented in
    /// months.
    /// </para>
    /// </remarks>
    public AgeUnit? PresentationUnit
    {
        get
        {
            if (!HasExactAge)
            {
                return RecordedAgeUnit;
            }

            if (AgeInYears.GetValueOrDefault() > 0m)
            {
                return AgeUnit.Years;
            }

            if (AgeInMonths.GetValueOrDefault() > 0m)
            {
                return AgeUnit.Months;
            }

            return AgeUnit.Days;
        }
    }

    /// <summary>
    /// The age of the patient in the unit it is presented in.
    /// </summary>
    public decimal? PresentedAge
    {
        get
        {
            var unit = PresentationUnit;

            if (unit is null)
            {
                return null;
            }

            return AgeIn(unit.Value) ?? RecordedAge;
        }
    }

    /// <summary>
    /// The age of a patient on a date, read from the date of birth.
    /// </summary>
    /// <param name="birthDate">The date of birth.</param>
    /// <param name="asOfDate">The date the age is stated as of.</param>
    /// <returns>The age.</returns>
    /// <exception cref="InvalidPatientOrderException">
    /// The date the age is stated as of is before the date of birth.
    /// </exception>
    public static PatientAge FromBirthDate(DateOnly birthDate, DateOnly asOfDate)
    {
        if (asOfDate < birthDate)
        {
            throw new InvalidPatientOrderException(
                "The age cannot be stated as of a date that is before the date of birth.");
        }

        var days = asOfDate.DayNumber - birthDate.DayNumber;

        var months = (asOfDate.Year - birthDate.Year) * 12 + (asOfDate.Month - birthDate.Month);

        if (asOfDate.Day < birthDate.Day)
        {
            months -= 1;
        }

        var years = asOfDate.Year - birthDate.Year;

        if (asOfDate.Month < birthDate.Month ||
            (asOfDate.Month == birthDate.Month && asOfDate.Day < birthDate.Day))
        {
            years -= 1;
        }

        return new PatientAge(days, months, years, null, null);
    }

    /// <summary>
    /// The age the operator recorded, in the unit they recorded it in.
    /// </summary>
    /// <param name="age">The recorded age.</param>
    /// <param name="unit">The unit the age is expressed in.</param>
    /// <returns>The age.</returns>
    /// <exception cref="InvalidPatientOrderException">The age is negative.</exception>
    public static PatientAge FromRecordedAge(decimal age, AgeUnit unit)
    {
        if (age < 0m)
        {
            throw new InvalidPatientOrderException("A patient's age cannot be negative.");
        }

        return new PatientAge(null, null, null, age, unit);
    }

    /// <summary>
    /// The age of a patient, read from the date of birth and keeping the age
    /// that was recorded alongside it.
    /// </summary>
    /// <param name="birthDate">The date of birth.</param>
    /// <param name="asOfDate">The date the age is stated as of.</param>
    /// <param name="recordedAge">The age the operator recorded, when there was one.</param>
    /// <param name="recordedAgeUnit">The unit the recorded age is expressed in.</param>
    /// <returns>The age.</returns>
    /// <remarks>
    /// The date of birth is preferred, because it can be stated in every unit
    /// the catalogue uses. The recorded age is kept beside it, because it is
    /// what the operator saw and what the laboratory recorded.
    /// </remarks>
    public static PatientAge FromBoth(
        DateOnly birthDate,
        DateOnly asOfDate,
        decimal? recordedAge = null,
        AgeUnit? recordedAgeUnit = null)
    {
        var age = FromBirthDate(birthDate, asOfDate);

        if (recordedAge is null)
        {
            return age;
        }

        if (recordedAge < 0m)
        {
            throw new InvalidPatientOrderException("A patient's age cannot be negative.");
        }

        return new PatientAge(age.AgeInDays, age.AgeInMonths, age.AgeInYears, recordedAge, recordedAgeUnit);
    }

    /// <summary>
    /// The age in the given unit, when the age can be stated in it.
    /// </summary>
    /// <param name="unit">The unit.</param>
    /// <returns>The age, or <see langword="null"/> when the age cannot be stated in that unit.</returns>
    public decimal? AgeIn(AgeUnit unit)
    {
        if (HasExactAge)
        {
            return unit switch
            {
                AgeUnit.Days => AgeInDays,
                AgeUnit.Months => AgeInMonths,
                AgeUnit.Years => AgeInYears,
                _ => null,
            };
        }

        // A recorded age is known in the unit it was recorded in and in no
        // other, because no conversion between two units has been approved.
        return RecordedAgeUnit == unit ? RecordedAge : null;
    }

    /// <summary>
    /// Whether the age can be compared with a band expressed in the given unit.
    /// </summary>
    /// <param name="unit">The unit of the band.</param>
    /// <returns><see langword="true"/> when the two may be compared.</returns>
    public bool CanCompareWith(AgeUnit unit) =>
        HasExactAge || RecordedAgeUnit == unit;
}
