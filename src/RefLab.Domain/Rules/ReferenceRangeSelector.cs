using RefLab.Domain.ClinicalKnowledge;
using RefLab.Domain.Enums;
using RefLab.Domain.Exceptions;
using RefLab.Domain.ValueObjects;

namespace RefLab.Domain.Rules;

/// <summary>
/// What the selection of a reference range produced.
/// </summary>
/// <remarks>
/// <para>
/// A selection that could not be made is not the same as a selection that was
/// made and produced nothing. The first is reported with its reason, the second
/// with the candidates that competed.
/// </para>
/// </remarks>
public sealed record ReferenceRangeSelection
{
    /// <summary>
    /// The range that applies, when the choice was unambiguous.
    /// </summary>
    public ReferenceRange? Range { get; init; }

    /// <summary>
    /// The ranges that applied, from the most specific to the least.
    /// </summary>
    public IReadOnlyList<ReferenceRange> Candidates { get; init; } = Array.Empty<ReferenceRange>();

    /// <summary>
    /// The ranges that compete with one another for the same patient.
    /// </summary>
    public IReadOnlyList<ReferenceRange> AmbiguousCandidates { get; init; } = Array.Empty<ReferenceRange>();

    /// <summary>
    /// Whether the choice between the candidates is ambiguous.
    /// </summary>
    public bool IsAmbiguous { get; init; }

    /// <summary>
    /// Why the choice is ambiguous, in plain words.
    /// </summary>
    public string? AmbiguityMessage { get; init; }
}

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
/// <b>Ambiguity.</b> When two bands are equally specific, occupy the same
/// scope and carry different limits, there is no clinical reason to prefer one
/// of them. The choice is then reported as an ambiguity and the laboratory
/// resolves it, rather than one of the two being chosen arbitrarily.
/// </para>
/// <para>
/// <b>Physiological condition.</b> The reference system resolves the range of
/// an analyte with a cascade whose first two steps filter on the patient's
/// physiological condition, so a condition-qualified band outranks the
/// age-scoped band and the sex-scoped band. A band that carries the legacy
/// <c>REFRANGE</c> marker <c>'1'</c> or <c>'3'</c> is therefore a
/// condition-qualified band, and it is matched against the condition recorded
/// on the patient. A band that carries the pregnancy or smoking factor is
/// condition-qualified in the same way, so it never competes with the general
/// band of its analyte.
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
    /// <exception cref="AmbiguousReferenceRangeException">
    /// Two ranges apply to the patient equally and carry different content.
    /// </exception>
    public static ReferenceRange? Select(
        IEnumerable<ReferenceRange> ranges,
        int testCode,
        Sex sex,
        decimal? age,
        AgeUnit? ageUnit,
        string? conditionCode = null)
    {
        var selection = SelectDetailed(ranges, testCode, sex, age, ageUnit, conditionCode);

        if (selection.IsAmbiguous)
        {
            throw new AmbiguousReferenceRangeException(
                testCode,
                selection.AmbiguousCandidates.Select(candidate => candidate.Id).ToArray());
        }

        return selection.Range;
    }

    /// <summary>
    /// Selects the applicable reference range for a patient whose age is known
    /// in the unit it was recorded in.
    /// </summary>
    /// <param name="ranges">The catalogue rows of every analyte.</param>
    /// <param name="testCode">The analyte the range applies to.</param>
    /// <param name="sex">The sex of the patient.</param>
    /// <param name="age">The age of the patient.</param>
    /// <param name="conditionCode">
    /// The physiological condition recorded on the patient, when there is one.
    /// </param>
    /// <returns>
    /// The most specific matching range, or <see langword="null"/> when no range
    /// applies.
    /// </returns>
    /// <exception cref="AmbiguousReferenceRangeException">
    /// Two ranges apply to the patient equally and carry different content.
    /// </exception>
    public static ReferenceRange? Select(
        IEnumerable<ReferenceRange> ranges,
        int testCode,
        Sex sex,
        PatientAge age,
        string? conditionCode = null)
    {
        ArgumentNullException.ThrowIfNull(age);

        var selection = SelectDetailed(ranges, testCode, sex, age, conditionCode);

        if (selection.IsAmbiguous)
        {
            throw new AmbiguousReferenceRangeException(
                testCode,
                selection.AmbiguousCandidates.Select(candidate => candidate.Id).ToArray());
        }

        return selection.Range;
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
        decimal? age,
        AgeUnit? ageUnit,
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
            .Where(range => !IsConditionQualified(range))
            .Where(range => range.Matches(sex, age, ageUnit))
            .OrderByDescending(range => range.SexSpecificity)
            .ThenBy(range => range.AgeSpan ?? decimal.MaxValue)
            .ThenBy(range => range.Id)
            .ToArray();
    }

    /// <summary>
    /// Selects the applicable range and says what stood in the way.
    /// </summary>
    /// <param name="ranges">The catalogue rows of every analyte.</param>
    /// <param name="testCode">The analyte the range applies to.</param>
    /// <param name="sex">The sex of the patient.</param>
    /// <param name="age">The age of the patient.</param>
    /// <param name="ageUnit">The unit in which the age is expressed.</param>
    /// <param name="conditionCode">
    /// The physiological condition recorded on the patient, when there is one.
    /// </param>
    /// <returns>The selection, with the reason it was or was not made.</returns>
    public static ReferenceRangeSelection SelectDetailed(
        IEnumerable<ReferenceRange> ranges,
        int testCode,
        Sex sex,
        decimal? age,
        AgeUnit? ageUnit,
        string? conditionCode = null)
    {
        ArgumentNullException.ThrowIfNull(ranges);

        var candidates = ranges
            .Where(range => range.TestCode == testCode)
            .ToArray();

        var conditioned = SelectConditionBand(candidates, sex, conditionCode);
        if (conditioned is not null)
        {
            return new ReferenceRangeSelection
            {
                Range = conditioned,
                Candidates = new[] { conditioned },
            };
        }

        var applicable = candidates
            .Where(range => !IsConditionQualified(range))
            .Where(range => range.Matches(sex, age, ageUnit))
            .OrderByDescending(range => range.SexSpecificity)
            .ThenBy(range => range.AgeSpan ?? decimal.MaxValue)
            .ThenBy(range => range.Id)
            .ToArray();

        return Resolve(applicable, testCode);
    }

    /// <summary>
    /// Selects the applicable range for a patient whose age is known.
    /// </summary>
    /// <param name="ranges">The catalogue rows of every analyte.</param>
    /// <param name="testCode">The analyte the range applies to.</param>
    /// <param name="sex">The sex of the patient.</param>
    /// <param name="age">The age of the patient.</param>
    /// <param name="conditionCode">
    /// The physiological condition recorded on the patient, when there is one.
    /// </param>
    /// <returns>The selection, with the reason it was or was not made.</returns>
    public static ReferenceRangeSelection SelectDetailed(
        IEnumerable<ReferenceRange> ranges,
        int testCode,
        Sex sex,
        PatientAge age,
        string? conditionCode = null)
    {
        ArgumentNullException.ThrowIfNull(ranges);
        ArgumentNullException.ThrowIfNull(age);

        var candidates = ranges
            .Where(range => range.TestCode == testCode)
            .ToArray();

        var conditioned = SelectConditionBand(candidates, sex, conditionCode);
        if (conditioned is not null)
        {
            return new ReferenceRangeSelection
            {
                Range = conditioned,
                Candidates = new[] { conditioned },
            };
        }

        var applicable = candidates
            .Where(range => !IsConditionQualified(range))
            .Where(range => Matches(range, sex, age))
            .OrderByDescending(range => range.SexSpecificity)
            .ThenBy(range => range.AgeSpan ?? decimal.MaxValue)
            .ThenBy(range => range.Id)
            .ToArray();

        return Resolve(applicable, testCode);
    }

    /// <summary>
    /// Decides between the bands that apply.
    /// </summary>
    private static ReferenceRangeSelection Resolve(IReadOnlyList<ReferenceRange> applicable, int testCode)
    {
        if (applicable.Count == 0)
        {
            return new ReferenceRangeSelection();
        }

        var mostSpecific = applicable[0];

        // The bands that are equally specific and occupy the same scope as the
        // most specific one. They are the ones that compete with one another.
        var competing = applicable
            .Where(range => range.SexSpecificity == mostSpecific.SexSpecificity)
            .Where(range => range.AgeSpan == mostSpecific.AgeSpan)
            .Where(range => OccupiesTheSameScope(range, mostSpecific))
            .ToArray();

        var distinct = competing
            .Where(range => !range.HasSameContentAs(mostSpecific))
            .ToArray();

        if (distinct.Length > 0)
        {
            var ambiguous = competing
                .OrderBy(range => range.Id)
                .ToArray();

            return new ReferenceRangeSelection
            {
                Candidates = applicable,
                AmbiguousCandidates = ambiguous,
                IsAmbiguous = true,
                AmbiguityMessage =
                    $"Test {testCode} has {ambiguous.Length} reference ranges that apply to this patient equally "
                    + "and carry different content. The laboratory has to resolve the choice.",
            };
        }

        return new ReferenceRangeSelection
        {
            Range = mostSpecific,
            Candidates = applicable,
        };
    }

    /// <summary>
    /// Whether two bands occupy the same scope: the same sex, the same age
    /// window and the same age unit.
    /// </summary>
    private static bool OccupiesTheSameScope(ReferenceRange range, ReferenceRange other) =>
        range.SexScope == other.SexScope &&
        range.AgeBand.From == other.AgeBand.From &&
        range.AgeBand.To == other.AgeBand.To &&
        range.AgeBand.Unit == other.AgeBand.Unit;

    /// <summary>
    /// Whether a band is qualified by a physiological condition.
    /// </summary>
    /// <remarks>
    /// <para>
    /// A band that carries the legacy condition marker, or that carries the
    /// pregnancy or smoking factor, applies only to a patient who carries that
    /// condition. It is therefore never a competitor to the general band of its
    /// analyte: it is an override, and it is chosen by the condition of the
    /// patient or not at all.
    /// </para>
    /// <para>
    /// A band that is condition-qualified and names no condition never matches
    /// anybody, and it is carried forward inert until the laboratory supplies
    /// the vocabulary of its conditions.
    /// </para>
    /// </remarks>
    private static bool IsConditionQualified(ReferenceRange range)
    {
        // The reference system filtered the bands of an analyte on the patient's
        // pregnancy or smoking state, so a band that carries the factor is
        // qualified by a condition and is never a competitor to the general
        // band of its analyte.
        if (range.PregnancySmokingFactor is not null and not 0m)
        {
            return true;
        }

        // A band that carries the condition marker but names no condition is
        // not qualified by anything: the reference system filtered its
        // sex-scoped query on the sex alone, without the marker, so such a band
        // answers that query and no band of an analyte is lost.
        return (range.BandKind == ReferenceBandKind.Condition ||
                range.BandKind == ReferenceBandKind.SexCondition) &&
               !string.IsNullOrWhiteSpace(range.ConditionCode);
    }

    /// <summary>
    /// Whether a band applies to a patient whose age is known.
    /// </summary>
    private static bool Matches(ReferenceRange range, Sex sex, PatientAge age)
    {
        if (!range.SexScopeMatches(sex))
        {
            return false;
        }

        var unit = range.AgeBand.Unit;

        if (unit is null)
        {
            return false;
        }

        if (age.HasExactAge)
        {
            return range.AgeBand.Contains(age.AgeIn(unit.Value), unit);
        }

        if (!age.CanCompareWith(unit.Value))
        {
            return false;
        }

        return range.AgeBand.Contains(age.RecordedAge, unit);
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
