using RefLab.Domain.ClinicalKnowledge;
using RefLab.Domain.Enums;
using RefLab.Domain.Patients;
using RefLab.Domain.ValueObjects;

namespace RefLab.Domain.Rules;

/// <summary>
/// Classifies an entered result against the reference interval that was frozen
/// onto the order row.
/// </summary>
/// <remarks>
/// <para>
/// Legacy evidence: the classification is three-valued and ordered — normal,
/// then abnormal, then <em>critical</em>. A value that breaches a critical limit
/// is presented as critical whatever its abnormal classification would be.
/// The legacy system compares the entered value against the limits frozen on
/// the test row (<c>lowlimit</c>, <c>highlimit</c>), not against the live range
/// table.
/// </para>
/// <para>
/// The comparison against the normal interval is <em>inclusive</em>: a value
/// equal to a limit lies inside the interval. The comparison against a critical
/// limit is <em>strict</em>, because the method sheets state the thresholds in
/// the form <c>Hgb &lt; 5</c> and <c>&gt; 20 g/dL</c>.
/// </para>
/// <para>
/// A classification is impossible — and <see langword="null"/> is returned —
/// when the result is not numeric, when no reference snapshot was frozen, or
/// when the snapshot defines no limits at all.
/// </para>
/// </remarks>
public static class ResultClassificationPolicy
{
    /// <summary>
    /// Classifies a result value against a frozen reference snapshot.
    /// </summary>
    /// <returns>
    /// The classification, or <see langword="null"/> when no classification can
    /// be made.
    /// </returns>
    public static ResultClassification? Classify(ResultValue? result, ReferenceSnapshot? snapshot)
    {
        if (result is null || !result.IsNumeric || snapshot is null)
        {
            return null;
        }

        var value = result.NumericValue!.Value;
        var interval = snapshot.Interval;
        var critical = interval.CriticalInterval;

        if (critical.LowCriticalLimit.HasValue && value < critical.LowCriticalLimit.Value)
        {
            return ResultClassification.Critical;
        }

        if (critical.HighCriticalLimit.HasValue && value > critical.HighCriticalLimit.Value)
        {
            return ResultClassification.Critical;
        }

        if (!interval.HasLimits)
        {
            return null;
        }

        if (interval.LowLimit.HasValue && value < interval.LowLimit.Value)
        {
            return ResultClassification.Low;
        }

        if (interval.HighLimit.HasValue && value > interval.HighLimit.Value)
        {
            return ResultClassification.High;
        }

        return ResultClassification.Normal;
    }


    /// <summary>
    /// Classifies a textual result against the outcome vocabulary of its test.
    /// </summary>
    /// <remarks>
    /// <para>
    /// A qualitative result is classified by the interpretation the laboratory
    /// assigned to the wording, looked up among the outcomes of the test that
    /// was asked about. The wording itself never decides anything: the same
    /// word can be an unexpected result on one test and an expected one on
    /// another.
    /// </para>
    /// <para>
    /// A wording that the laboratory never configured carries no
    /// interpretation, and the result is reported as unclassified rather than
    /// being read as normal or as abnormal.
    /// </para>
    /// </remarks>
    /// <param name="result">The entered result.</param>
    /// <param name="outcomes">The outcomes of the test that was asked about.</param>
    /// <returns>The classification of the result.</returns>
    public static ResultClassification ClassifyQualitative(
        ResultValue? result,
        IReadOnlyCollection<TestOutcome> outcomes)
    {
        ArgumentNullException.ThrowIfNull(outcomes);

        if (result is null)
        {
            return ResultClassification.Unclassified;
        }

        var text = result.Text?.Trim();

        if (string.IsNullOrWhiteSpace(text))
        {
            return ResultClassification.Unclassified;
        }

        var outcome = outcomes.FirstOrDefault(candidate =>
            candidate.IsActive &&
            string.Equals(candidate.OutcomeText, text, StringComparison.OrdinalIgnoreCase));

        if (outcome is null)
        {
            return ResultClassification.Unclassified;
        }

        return outcome.Classification switch
        {
            OutcomeClassification.Normal => ResultClassification.Normal,
            OutcomeClassification.Abnormal => ResultClassification.Abnormal,
            OutcomeClassification.Critical => ResultClassification.Critical,
            OutcomeClassification.Invalid => ResultClassification.Invalid,
            OutcomeClassification.NeedsReview => ResultClassification.NeedsReview,
            _ => ResultClassification.Unclassified,
        };
    }
}
