using RefLab.Domain.ClinicalKnowledge;
using RefLab.Domain.Enums;

namespace RefLab.Domain.Rules;

/// <summary>
/// Selects the reference range that applies to an analyte for a given patient.
/// </summary>
/// <remarks>
/// <para>
/// Legacy evidence: each range row is scoped by sex, by an age window and by
/// an age unit, and the selection rule among overlapping bands is
/// <em>not established</em> in the legacy system.
/// </para>
/// <para>
/// Ref Lab applies a deterministic rule so that the same patient always receives
/// the same range: a band scoped to a single sex wins over a band scoped to
/// both sexes; among equally specific bands the narrowest age window wins; and
/// the lowest range identifier breaks any remaining tie.
/// </para>
/// <para>
/// <b>Physiological condition.</b> The reference system resolves the range of
/// an analyte with a cascade whose first two steps filter on the patient's
/// physiological condition, so a condition-qualified band outranks the
/// age-scoped band and the sex-scoped band. A band that carries the legacy
/// <c>REFRANGE</c> marker <c>'1'</c> or <c>'3'</c> is therefore a
/// condition-qualified band, and it is matched against the condition recorded
/// on the patient.
/// </para>
/// <para>
/// The condition-qualified band is an <em>override</em>, not a replacement: when
/// no condition-qualified band matches, the selection falls through to the
/// sex-and-age rule, so a patient who carries no condition receives exactly the
/// range that was selected before the condition was modelled, and no band of an
/// analyte is ever lost.
/// </para>
/// </remarks>
public static class ReferenceRangeSelector
{
    /// <summary>
    /// Selects the applicable reference range.
    /// </summary>
    /// <param name="ranges">The catalogue rows of every analyte.</param>
    /// <param name="testCode">The analyte the range applies to.</param>
    /// <param name="sex">The sex of the patient.</param>
    /// <param name="age">The age of the patient.</param>
    /// <param name="ageUnit">The unit in which the age is expressed.</param>
    /// <param name="conditionCode">
    /// The physiological condition recorded on the patient, when there is one.
    /// </param>
    /// <returns>
    /// The most specific matching range, or <see langword="null"/> when no range
    /// applies.
    /// </returns>
    public static ReferenceRange? Select(
        IEnumerable<ReferenceRange> ranges,
        int testCode,
        Sex sex,
        decimal age,
        AgeUnit ageUnit,
        string? conditionCode = null)
    {
        ArgumentNullException.ThrowIfNull(ranges);

        var candidates = ranges
            .Where(range => range.TestCode == testCode)
            .ToArray();

        var conditioned = SelectConditionBand(candidates, sex, conditionCode);
        if (conditioned is not null)
        {
            return conditioned;
        }

        return candidates
            .Where(range => range.Matches(sex, age, ageUnit))
            .OrderByDescending(range => range.SexSpecificity)
            .ThenBy(range => range.AgeSpan ?? decimal.MaxValue)
            .ThenBy(range => range.Id)
            .FirstOrDefault();
    }

    /// <summary>
    /// Selects every range that applies, ordered from the most specific to the
    /// least specific.
    /// </summary>
    /// <param name="ranges">The catalogue rows of every analyte.</param>
    /// <param name="testCode">The analyte the ranges apply to.</param>
    /// <param name="sex">The sex of the patient.</param>
    /// <param name="age">The age of the patient.</param>
    /// <param name="ageUnit">The unit in which the age is expressed.</param>
    /// <param name="conditionCode">
    /// The physiological condition recorded on the patient, when there is one.
    /// </param>
    public static IReadOnlyList<ReferenceRange> SelectAll(
        IEnumerable<ReferenceRange> ranges,
        int testCode,
        Sex sex,
        decimal age,
        AgeUnit ageUnit,
        string? conditionCode = null)
    {
        ArgumentNullException.ThrowIfNull(ranges);

        var candidates = ranges
            .Where(range => range.TestCode == testCode)
            .ToArray();

        var conditioned = SelectConditionBand(candidates, sex, conditionCode);
        if (conditioned is not null)
        {
            return new[] { conditioned };
        }

        return candidates
            .Where(range => range.Matches(sex, age, ageUnit))
            .OrderByDescending(range => range.SexSpecificity)
            .ThenBy(range => range.AgeSpan ?? decimal.MaxValue)
            .ThenBy(range => range.Id)
            .ToArray();
    }

    /// <summary>
    /// Selects the condition-qualified band that applies to the patient.
    /// </summary>
    /// <remarks>
    /// <para>
    /// A band qualifies when it carries the condition marker
    /// (<c>REFRANGE</c> of <c>'1'</c> or <c>'3'</c>) and its condition equals
    /// the condition of the patient. When several qualify, the band whose sex
    /// scope covers the patient is preferred; the reference system filtered the
    /// condition-qualified band on the condition alone, and the preference is
    /// the translation of that rule into a deterministic order.
    /// </para>
    /// </remarks>
    private static ReferenceRange? SelectConditionBand(
        IEnumerable<ReferenceRange> candidates,
        Sex sex,
        string? conditionCode)
    {
        if (string.IsNullOrWhiteSpace(conditionCode))
        {
            return null;
        }

        // A band that is scoped by the sex as well as by the condition — the
        // legacy '3' band — is answered on the sex and the condition together,
        // so it applies only to a patient of the sex it was written for. A
        // band that is scoped by the condition alone — the legacy '1' band —
        // is answered on the condition alone.
        var conditioned = candidates
            .Where(range => range.BandKind == ReferenceBandKind.Condition
                         || (range.BandKind == ReferenceBandKind.SexCondition && range.SexScopeMatches(sex)))
            .Where(range => range.MatchesCondition(conditionCode))
            .ToArray();

        if (conditioned.Length == 0)
        {
            return null;
        }

        // Among the bands that qualify, the one whose sex scope covers the
        // patient is the most applicable, and is therefore chosen first. The
        // reference system returned every qualifying band and left the order
        // to the database engine; Ref Lab applies a deterministic order.
        return conditioned
            .OrderByDescending(range => range.SexScopeMatches(sex) ? 1 : 0)
            .ThenByDescending(range => range.SexSpecificity)
            .ThenBy(range => range.AgeSpan ?? decimal.MaxValue)
            .ThenBy(range => range.Id)
            .First();
    }
}
