using RefLab.Domain.Enums;
using RefLab.Domain.Exceptions;

namespace RefLab.Domain.ValueObjects;

/// <summary>
/// An age window, expressed in a given unit.
/// </summary>
/// <remarks>
/// <para>
/// Legacy evidence: <c>normalrange.firstold</c> and <c>normalrange.secondold</c>
/// are nullable <c>Double</c> columns, paired with <c>normalrange.ageunit</c>.
/// The observed age windows span 0-120 years, 1-120 days and 0-24 months.
/// A band with no upper bound is expressed with a <see langword="null"/>
/// <see cref="To"/>.
/// </para>
/// <para>
/// The unit of a band is <b>nullable</b>, because the source did not establish
/// one for every row. A band whose unit is not established is carried forward
/// with no unit at all: it never matches a patient, and it is never silently
/// read as years. The laboratory has to say what the unit means before the
/// band can be used.
/// </para>
/// </remarks>
public sealed class AgeBand : IEquatable<AgeBand>
{
    private AgeBand(decimal? from, decimal? to, AgeUnit? unit)
    {
        From = from;
        To = to;
        Unit = unit;
    }

    /// <summary>The inclusive lower bound of the band.</summary>
    public decimal? From { get; }

    /// <summary>The inclusive upper bound of the band, or <see langword="null"/> when unbounded.</summary>
    public decimal? To { get; }

    /// <summary>
    /// The unit in which both bounds are expressed, when it is established.
    /// </summary>
    public AgeUnit? Unit { get; }

    /// <summary>
    /// Whether the unit of the band is established.
    /// </summary>
    /// <remarks>
    /// A band whose unit was never established cannot be compared with the age
    /// of any patient, because the unit of the patient's age is not established
    /// either.
    /// </remarks>
    public bool HasResolvedUnit => Unit.HasValue;

    /// <summary>The mean length of a calendar month, in days.</summary>
    /// <remarks>
    /// <para>
    /// A month is 28, 29, 30 or 31 days long, so two months are never the
    /// same length. The mean length of the Gregorian calendar month — the mean
    /// year divided by twelve — is used where the length of one window has to
    /// be compared with the length of another window expressed in another
    /// unit.
    /// </para>
    /// <para>
    /// The mean length is used to <b>rank</b> two bands, never to decide
    /// whether a patient falls inside one of them. The comparison of a
    /// patient's age with a band stays inside the unit of the band, and no
    /// patient's age is ever converted.
    /// </para>
    /// </remarks>
    public const decimal MeanDaysInMonth = 365.2425m / 12m;

    /// <summary>The mean length of a calendar year, in days.</summary>
    /// <remarks>
    /// The mean Gregorian year is 365.2425 days — 365 days and a quarter of a
    /// day, which is the average the leap year of the Gregorian calendar
    /// produces over four hundred years.
    /// </remarks>
    public const decimal MeanDaysInYear = 365.2425m;

    /// <summary>
    /// The length of the period of life the band covers, in days.
    /// </summary>
    /// <remarks>
    /// <para>
    /// A band is expressed in one unit, and two bands are rarely expressed in
    /// the same one: a catalogue that holds a band of the first 120 days, a
    /// band of the first 24 months and a band of the first 120 years holds
    /// three bands of <em>different</em> lengths, and their lengths cannot be
    /// compared as they stand.
    /// </para>
    /// <para>
    /// This is the length that can be compared: the window of the band
    /// measured in days. A window that cannot be measured — an unbounded one,
    /// or one whose unit was never established — has no length, and the
    /// selector treats it as the least specific window it has.
    /// </para>
    /// </remarks>
    public decimal? CoveredDays
    {
        get
        {
            if (!From.HasValue || !To.HasValue || !HasResolvedUnit)
            {
                return null;
            }

            var span = To.Value - From.Value;

            return Unit switch
            {
                AgeUnit.Days => span,
                AgeUnit.Months => span * MeanDaysInMonth,
                AgeUnit.Years => span * MeanDaysInYear,
                _ => null,
            };
        }
    }

    /// <summary>
    /// The granularity of the unit of the band.
    /// </summary>
    /// <remarks>
    /// A band expressed in days describes a shorter period of life than a band
    /// expressed in months, and a band expressed in months describes a shorter
    /// period than a band expressed in years. The granularity is what breaks a
    /// tie between two bands that cover the same number of days.
    /// </remarks>
    public int UnitWeight => Unit.HasValue ? Granularity(Unit.Value) : int.MaxValue;

    /// <summary>
    /// The granularity of an age unit: days are the finest unit and years the
    /// coarsest.
    /// </summary>
    /// <param name="unit">The unit.</param>
    /// <returns>The granularity, lowest for the finest unit.</returns>
    public static int Granularity(AgeUnit unit) => unit switch
    {
        AgeUnit.Days => 0,
        AgeUnit.Months => 1,
        AgeUnit.Years => 2,
        _ => int.MaxValue,
    };

    /// <summary>Creates an age band.</summary>
    /// <exception cref="InvalidAgeBandException">
    /// The lower bound exceeds the upper bound, or a bound is negative.
    /// </exception>
    public static AgeBand Create(decimal? from, decimal? to, AgeUnit? unit)
    {
        if (from is < 0)
        {
            throw new InvalidAgeBandException(from, to, "The lower age bound cannot be negative.");
        }

        if (to is < 0)
        {
            throw new InvalidAgeBandException(from, to, "The upper age bound cannot be negative.");
        }

        if (from.HasValue && to.HasValue && from.Value > to.Value)
        {
            throw new InvalidAgeBandException(from, to, "The lower age bound cannot exceed the upper age bound.");
        }

        return new AgeBand(from, to, unit);
    }

    /// <summary>
    /// Creates a copy of this age band.
    /// </summary>
    /// <remarks>
    /// A value object must never be shared between two aggregates. The band is
    /// captured onto the order row when a test is ordered, and two orders may
    /// capture the same catalogue range. Copying the band keeps the two
    /// aggregates independent.
    /// </remarks>
    /// <returns>An equal but independent band.</returns>
    public AgeBand Copy() => Create(From, To, Unit);

    /// <summary>
    /// Determines whether an age expressed in <paramref name="unit"/> falls inside this band.
    /// </summary>
    public bool Contains(decimal? age, AgeUnit? unit)
    {
        // A band is expressed in one unit. A patient's age expressed in
        // another unit cannot be compared with it without a conversion rule,
        // and no conversion rule has been approved, so the band does not
        // apply. A band whose own unit was never established applies to
        // nobody. A patient whose age is not recorded is in the same
        // position: an age-scoped band must not be selected for them, and
        // in particular an infant band must never be selected for a
        // patient whose age is simply unknown.
        if (age is null || unit is null || !HasResolvedUnit || unit != Unit)
        {
            return false;
        }

        if (From.HasValue && age.Value < From.Value)
        {
            return false;
        }

        return !To.HasValue || age.Value <= To.Value;
    }

    /// <inheritdoc />
    public bool Equals(AgeBand? other) =>
        other is not null &&
        Nullable.Equals(From, other.From) &&
        Nullable.Equals(To, other.To) &&
        Unit == other.Unit;

    /// <inheritdoc />
    public override bool Equals(object? obj) => Equals(obj as AgeBand);

    /// <inheritdoc />
    public override int GetHashCode() => HashCode.Combine(From, To, Unit);

    /// <inheritdoc />
    public override string ToString() =>
        $"{From?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? "-"}..{To?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? "-"} {Unit?.ToString() ?? "(no unit)"}";
}
