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
