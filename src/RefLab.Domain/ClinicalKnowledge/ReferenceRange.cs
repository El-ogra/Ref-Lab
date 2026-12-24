using RefLab.Domain.Enums;
using RefLab.Domain.Exceptions;
using RefLab.Domain.ValueObjects;

namespace RefLab.Domain.ClinicalKnowledge;

/// <summary>
/// A reference range for one analyte, scoped by sex and by age.
/// </summary>
/// <remarks>
/// <para>
/// Legacy evidence: <c>normalrange</c> carries 18 columns and 1,152 shipped
/// rows spanning 319 analytes. The distribution by sex is <c>Male</c> 570,
/// <c>Female</c> 568, <c>All</c> 10 and empty 4; by age unit <c>Years</c> 821,
/// <c>Days</c> 156, <c>Mons.</c> 161 and empty 14. The figure of 852 that
/// appears in the earlier stage of the analysis was a schema-sample count and
/// was withdrawn by the analysis itself; the shipped store holds 1,152 rows,
/// which the extracted row payloads confirm.
/// </para>
/// <para>
/// The selection rule among overlapping bands is <em>not established</em> in the
/// legacy system. Ref Lab applies a deterministic rule: the most specific band
/// wins — a band scoped to a single sex beats a band scoped to both sexes, and
/// among equally specific bands the narrowest age band wins.
/// </para>
/// </remarks>
public sealed class ReferenceRange
{
    private ReferenceRange()
    {
    }

    /// <summary>The range identifier.</summary>
    public int Id { get; private set; }

    /// <summary>The analyte the range applies to.</summary>
    public int TestCode { get; private set; }

    /// <summary>The simplified name of the analyte, denormalised for reporting.</summary>
    public string TestSimpleName { get; private set; } = string.Empty;

    /// <summary>The clinical sub-group the range belongs to.</summary>
    public int SubGroupCode { get; private set; }

    /// <summary>The sexes the range applies to.</summary>
    public SexScope SexScope { get; private set; }

    /// <summary>The age window the range applies to.</summary>
    public AgeBand AgeBand { get; private set; } = null!;

    /// <summary>
    /// The pregnancy and smoking factor carried by every shipped range row.
    /// </summary>
    /// <remarks>
    /// The column is populated on every shipped row but its role was never traced.
    /// It is carried for fidelity and is deliberately <em>not</em> used when
    /// selecting a range.
    /// </remarks>
    public decimal? PregnancySmokingFactor { get; private set; }

    /// <summary>
    /// The physiological condition that qualifies this band.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Legacy evidence: the reference system resolves a range with a cascade
    /// whose first two steps filter on <c>normalrange.pregsmok</c> — a band
    /// qualified by the patient's physiological condition outranks the band
    /// scoped by an age window and the band scoped by the sex. The value that
    /// the runtime compares against is supplied by the caller, so the
    /// vocabulary of the condition is not established by the evidence.
    /// </para>
    /// <para>
    /// Ref Lab therefore carries the condition as a code chosen by the
    /// laboratory, and compares codes without regard to case. A row whose
    /// <see cref="BandKind"/> is <see cref="ReferenceBandKind.Condition"/> and
    /// whose condition is empty never qualifies, because a condition band
    /// without a condition cannot be matched against a patient.
    /// </para>
    /// </remarks>
    public string? ConditionCode { get; private set; }

    /// <summary>The limits, texts and the human-readable range of this row.</summary>
    public ReferenceInterval Interval { get; private set; } = null!;

    /// <summary>The reference-range type code shared with the test catalogue.</summary>
    public string? ReferenceRangeType { get; private set; }

    /// <summary>
    /// The kind of band this row represents, read from <see cref="ReferenceRangeType"/>.
    /// </summary>
    /// <remarks>
    /// A row whose <c>REFRANGE</c> is empty, <c>'0'</c> or unrecognised is a
    /// sex-scoped band, which is how the shipped rows behave.
    /// </remarks>
    public ReferenceBandKind BandKind => BandKindOf(ReferenceRangeType);

    /// <summary>
    /// The kind of band a <c>REFRANGE</c> code denotes.
    /// </summary>
    /// <param name="referenceRangeType">The legacy <c>REFRANGE</c> code.</param>
    /// <returns>The kind of band the code denotes.</returns>
    public static ReferenceBandKind BandKindOf(string? referenceRangeType) => referenceRangeType switch
    {
        "1" => ReferenceBandKind.Condition,
        "3" => ReferenceBandKind.SexCondition,
        "2" => ReferenceBandKind.AgeBand,
        _ => ReferenceBandKind.Sex,
    };
    /// <summary>Creates a reference range.</summary>
    /// <exception cref="InvalidTestDefinitionException">
    /// The test code is not positive or the analyte name is empty.
    /// </exception>
    public static ReferenceRange Create(
        int id,
        int testCode,
        string testSimpleName,
        int subGroupCode,
        SexScope sexScope,
        AgeBand ageBand,
        ReferenceInterval interval,
        string? referenceRangeType = null,
        decimal? pregnancySmokingFactor = null,
        string? conditionCode = null)
    {
        if (id <= 0)
        {
            throw new InvalidTestDefinitionException("A reference range identifier must be a positive integer.");
        }

        if (testCode <= 0)
        {
            throw new InvalidTestDefinitionException("A reference range must reference a positive test code.");
        }

        if (string.IsNullOrWhiteSpace(testSimpleName))
        {
            throw new InvalidTestDefinitionException("A reference range must carry the analyte name.");
        }

        ArgumentNullException.ThrowIfNull(ageBand);
        ArgumentNullException.ThrowIfNull(interval);

        return new ReferenceRange
        {
            Id = id,
            TestCode = testCode,
            TestSimpleName = testSimpleName.Trim(),
            SubGroupCode = subGroupCode,
            SexScope = sexScope,
            AgeBand = ageBand,
            Interval = interval,
            ReferenceRangeType = string.IsNullOrWhiteSpace(referenceRangeType) ? null : referenceRangeType.Trim(),
            PregnancySmokingFactor = pregnancySmokingFactor,
            ConditionCode = string.IsNullOrWhiteSpace(conditionCode) ? null : conditionCode.Trim(),
        };
    }

    /// <summary>
    /// Updates the limits and the texts of the range.
    /// </summary>
    /// <exception cref="InvalidReferenceIntervalException">
    /// The lower limit exceeds the upper limit.
    /// </exception>
    public void UpdateLimits(
        decimal? lowLimit = null,
        decimal? highLimit = null,
        string? lowExceptionText = null,
        string? highExceptionText = null,
        string? lowComment = null,
        string? highComment = null,
        string? rangeText = null)
    {
        var effectiveLow = lowLimit ?? Interval.LowLimit;
        var effectiveHigh = highLimit ?? Interval.HighLimit;

        if (effectiveLow.HasValue && effectiveHigh.HasValue && effectiveLow.Value > effectiveHigh.Value)
        {
            throw new InvalidReferenceIntervalException(effectiveLow, effectiveHigh);
        }

        Interval = ReferenceInterval.Create(
            effectiveLow,
            effectiveHigh,
            lowExceptionText ?? Interval.LowExceptionText,
            highExceptionText ?? Interval.HighExceptionText,
            lowComment ?? Interval.LowComment,
            highComment ?? Interval.HighComment,
            rangeText ?? Interval.RangeText,
            Interval.Unit,

            // The new interval owns its own critical interval. Reusing the
            // instance of the interval that is being replaced would leave one
            // instance owned by two owners, and the persistence layer would
            // then take it away from one of them.
            Interval.CriticalInterval.Copy());
    }

    /// <summary>
    /// Records the physiological condition that qualifies this band.
    /// </summary>
    /// <remarks>
    /// A condition-qualified band carries the legacy <c>REFRANGE</c> marker
    /// <c>'1'</c> or <c>'3'</c>. Clearing the condition of a band therefore
    /// clears the marker as well, so that the band never claims to be
    /// condition-qualified while naming no condition.
    /// </remarks>
    public void SetCondition(string? conditionCode)
    {
        ConditionCode = string.IsNullOrWhiteSpace(conditionCode) ? null : conditionCode.Trim();

        if (ConditionCode is null && ReferenceRangeType is "1" or "3")
        {
            ReferenceRangeType = null;
        }
    }

    /// <summary>
    /// Records the legacy <c>REFRANGE</c> marker that decides how this band
    /// takes part in the selection.
    /// </summary>
    /// <remarks>
    /// The marker <c>'1'</c> or <c>'3'</c> makes the band condition-qualified.
    /// A band that carries such a marker and names no condition never matches
    /// a patient.
    /// </remarks>
    /// <summary>
    /// Changes the sexes the range applies to.
    /// </summary>
    /// <param name="sexScope">The sexes the range applies to.</param>
    public void SetSexScope(SexScope sexScope) => SexScope = sexScope;

    /// <summary>
    /// Changes the age window the range applies to.
    /// </summary>
    /// <param name="ageBand">The age window.</param>
    /// <remarks>
    /// The band is copied, because a value object must never be shared between
    /// two aggregates: the band of a catalogue range is captured onto the
    /// order row when a test is ordered, and two orders may capture the same
    /// catalogue range.
    /// </remarks>
    /// <exception cref="ArgumentNullException">The band is missing.</exception>
    public void SetAgeBand(AgeBand ageBand)
    {
        ArgumentNullException.ThrowIfNull(ageBand);

        AgeBand = ageBand.Copy();
    }

    public void SetReferenceRangeType(string? referenceRangeType) =>
        ReferenceRangeType = string.IsNullOrWhiteSpace(referenceRangeType) ? null : referenceRangeType.Trim();

    /// <summary>
    /// Indicates whether this range applies to a patient of the given sex and age.
    /// </summary>
    public bool Matches(Sex sex, decimal? age, AgeUnit? ageUnit)
    {
        return SexScopeMatches(sex) && AgeBand.Contains(age, ageUnit);
    }

    /// <summary>
    /// Indicates whether the sex scope of this range covers the given sex.
    /// </summary>
    public bool SexScopeMatches(Sex sex)
    {
        return SexScope switch
        {
            SexScope.All => true,
            SexScope.Male => sex == Sex.Male,
            SexScope.Female => sex == Sex.Female,
            _ => false,
        };
    }

    /// <summary>
    /// Indicates whether this range is qualified by the given physiological condition.
    /// </summary>
    /// <remarks>
    /// A condition-qualified band matches when its own condition equals the
    /// condition of the patient, compared without regard to case. A band that
    /// declares no condition never matches, and a patient who carries no
    /// condition never matches a condition-qualified band.
    /// </remarks>
    public bool MatchesCondition(string? patientConditionCode)
    {
        if (string.IsNullOrWhiteSpace(ConditionCode))
        {
            return false;
        }

        if (string.IsNullOrWhiteSpace(patientConditionCode))
        {
            return false;
        }

        return string.Equals(ConditionCode, patientConditionCode.Trim(), StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Whether this range carries the same clinical content as another one.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Two bands that apply to the same patient equally and carry the same
    /// limits are the same band in two rows, and the choice between them costs
    /// nothing. Two bands that carry different limits are not, and the choice
    /// between them is a clinical decision that the laboratory has to make.
    /// </para>
    /// </remarks>
    /// <param name="other">The other range.</param>
    /// <returns><see langword="true"/> when both carry the same content.</returns>
    public bool HasSameContentAs(ReferenceRange other)
    {
        ArgumentNullException.ThrowIfNull(other);

        return Interval.LowLimit == other.Interval.LowLimit &&
               Interval.HighLimit == other.Interval.HighLimit &&
               string.Equals(Interval.RangeText, other.Interval.RangeText, StringComparison.Ordinal) &&
               string.Equals(Interval.Unit, other.Interval.Unit, StringComparison.Ordinal) &&
               string.Equals(Interval.LowExceptionText, other.Interval.LowExceptionText, StringComparison.Ordinal) &&
               string.Equals(Interval.HighExceptionText, other.Interval.HighExceptionText, StringComparison.Ordinal);
    }

    /// <summary>
    /// Ranks how specific the sex scope of this range is. A higher value is
    /// more specific.
    /// </summary>
    public int SexSpecificity => SexScope == SexScope.All ? 0 : 1;

    /// <summary>
    /// The width of the age window, or <see langword="null"/> when the window
    /// is unbounded. A narrower window is more specific.
    /// </summary>
    public decimal? AgeSpan =>
        AgeBand.From.HasValue && AgeBand.To.HasValue ? AgeBand.To.Value - AgeBand.From.Value : null;

    /// <summary>
    /// Ranks how specific this range is, so that the selector can resolve
    /// overlapping bands deterministically. A higher value is more specific.
    /// </summary>
    public int Specificity => (SexScope == SexScope.All ? 0 : 1) + AgeSpanWeight();

    private int AgeSpanWeight()
    {
        if (!AgeBand.From.HasValue || !AgeBand.To.HasValue)
        {
            return 0;
        }

        var span = AgeBand.To.Value - AgeBand.From.Value;
        return span <= 0 ? 2 : 1;
    }
}
