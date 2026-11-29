using RefLab.Domain.Enums;
using RefLab.Domain.ValueObjects;

namespace RefLab.Domain.Patients;

/// <summary>
/// The reference interval that was in force for an analyte when a test was
/// ordered.
/// </summary>
/// <remarks>
/// <para>
/// Legacy evidence: <c>patienttest</c> carries a frozen copy of the reference
/// range on the order row itself — <c>normalrang</c>, <c>lowlimit</c>,
/// <c>highlimit</c>, <c>nolowexe</c> and <c>nohighexe</c> — so that the
/// printed report shows the policy that applied at the time of measurement and
/// is unaffected by a later change to the range table.
/// </para>
/// <para>
/// 112 of the 222 shipped <c>patienttest</c> rows carry a frozen
/// <c>normalrang</c>.
/// </para>
/// </remarks>
public sealed class ReferenceSnapshot
{
    private ReferenceSnapshot()
    {
    }

    /// <summary>The analyte the snapshot belongs to.</summary>
    public int TestCode { get; private set; }

    /// <summary>The simplified analyte name, denormalised for reporting.</summary>
    public string TestSimpleName { get; private set; } = string.Empty;

    /// <summary>The sexes the snapshot was scoped to.</summary>
    public SexScope SexScope { get; private set; }

    /// <summary>The age band the snapshot was scoped to.</summary>
    public AgeBand AgeBand { get; private set; } = null!;

    /// <summary>
    /// The physiological condition the snapshot was qualified by, when the
    /// applied band is a condition-qualified band.
    /// </summary>
    public string? ConditionCode { get; private set; }

    /// <summary>
    /// The kind of band the snapshot was taken from.
    /// </summary>
    public ReferenceBandKind BandKind { get; private set; }

    /// <summary>The frozen limits, texts and human-readable range.</summary>
    public ReferenceInterval Interval { get; private set; } = null!;

    /// <summary>The moment the snapshot was taken.</summary>
    public DateTimeOffset CapturedAt { get; private set; }

    /// <summary>Creates a reference snapshot.</summary>
    public static ReferenceSnapshot Capture(
        int testCode,
        string testSimpleName,
        SexScope sexScope,
        AgeBand ageBand,
        ReferenceInterval interval,
        DateTimeOffset capturedAt,
        string? conditionCode = null,
        ReferenceBandKind bandKind = ReferenceBandKind.Sex)
    {
        ArgumentNullException.ThrowIfNull(ageBand);
        ArgumentNullException.ThrowIfNull(interval);

        return new ReferenceSnapshot
        {
            TestCode = testCode,
            TestSimpleName = testSimpleName.Trim(),
            SexScope = sexScope,

            // The band and the interval are copied, never shared. Two orders
            // may capture the same catalogue range, and a value object that
            // belongs to two aggregates cannot be tracked independently: the
            // persistence layer would have to re-key the very same instance
            // from one owner to the other.
            AgeBand = ageBand.Copy(),
            Interval = interval.Copy(),
            CapturedAt = capturedAt,
            ConditionCode = string.IsNullOrWhiteSpace(conditionCode) ? null : conditionCode.Trim(),
            BandKind = bandKind,
        };
    }

    /// <summary>
    /// Creates a snapshot from a catalogue reference range.
    /// </summary>
    public static ReferenceSnapshot Capture(
        ClinicalKnowledge.ReferenceRange range,
        DateTimeOffset capturedAt)
    {
        ArgumentNullException.ThrowIfNull(range);

        return Capture(
            range.TestCode,
            range.TestSimpleName,
            range.SexScope,
            range.AgeBand,
            range.Interval,
            capturedAt,
            range.ConditionCode,
            range.BandKind);
    }
}
