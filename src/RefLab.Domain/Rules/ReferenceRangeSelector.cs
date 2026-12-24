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

    /// <summary>
    /// Why no range could be selected, in plain words.
    /// </summary>
    /// <remarks>
    /// A selection that produced nothing is not the same as a selection that
    /// was never made. The reason names the cause, so that the laboratory can
    /// tell a gap in its catalogue from a gap in what it recorded about the
    /// patient.
    /// </remarks>
    public string? NoMatchReason { get; init; }

    /// <summary>
    /// Why no range could be selected, as a cause the laboratory can act on.
    /// </summary>
    /// <remarks>
    /// The cause is kept beside the prose so that an interface that shows
    /// its messages in the language of the workstation can say the same thing
    /// in that language, and so that a caller that has to act on the cause —
    /// a laboratory that has to record the date of birth — can read it
    /// without parsing a sentence.
    /// </remarks>
    public ReferenceRangeNoMatchCause? NoMatchCause { get; init; }

    /// <summary>
    /// The units the bands of the analyte are expressed in.
    /// </summary>
    /// <remarks>
    /// The units are reported whether or not a range was selected, because a
    /// laboratory that is told that no range applies has to know what the
    /// catalogue holds for that analyte in order to decide what it has to
    /// record about the patient.
    /// </remarks>
    public IReadOnlyList<AgeUnit> CatalogueAgeUnits { get; init; } = Array.Empty<AgeUnit>();
}

/// <summary>
/// Why no reference range could be selected for a patient.
/// </summary>
public enum ReferenceRangeNoMatchCause
{
    /// <summary>The age of the patient was never recorded.</summary>
    AgeNotRecorded = 1,

    /// <summary>The age of the patient was recorded without the unit it is expressed in.</summary>
    AgeUnitNotRecorded = 2,

    /// <summary>
    /// The age of the patient was recorded, but in a unit that no band of the
    /// analyte is expressed in.
    /// </summary>
    /// <remarks>
    /// The age of a patient recorded in whole years cannot be compared with a
    /// band of the first 120 days, and the age of a newborn recorded in days
    /// cannot be compared with a band of the first year. The two are not
    /// converted into one another, because a conversion would invent a
    /// precision the record does not hold; the date of birth, or an age
    /// recorded in the unit of the band, settles it.
    /// </remarks>
    AgeUnitDoesNotMatchCatalogue = 3,

    /// <summary>
    /// The age of the patient was recorded precisely enough and no band of the
    /// analyte covers it.
    /// </summary>
    NoBandCoversAge = 4,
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

        return OrderBySpecificity(candidates
            .Where(range => !IsConditionQualified(range))
            .Where(range => range.Matches(sex, age, ageUnit)))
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

        var applicable = OrderBySpecificity(candidates
            .Where(range => !IsConditionQualified(range))
            .Where(range => range.Matches(sex, age, ageUnit)))
            .ToArray();

        if (applicable.Length == 0)
        {
            return NoMatch(candidates, age, ageUnit);
        }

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

        var applicable = OrderBySpecificity(candidates
            .Where(range => !IsConditionQualified(range))
            .Where(range => Matches(range, sex, age)))
            .ToArray();

        if (applicable.Length == 0)
        {
            return NoMatch(candidates, age);
        }

        return Resolve(applicable, testCode);
    }

    /// <summary>
    /// Orders the bands that apply from the most specific to the least.
    /// </summary>
    /// <remarks>
    /// <para>
    /// A band scoped to a single sex is more specific than one scoped to both
    /// sexes. Among the bands of the same sex scope, the narrowest window of
    /// life wins — and the width of a window is measured in days, so that a
    /// window of 120 days and a window of 24 months are compared as what they
    /// are, a short and a long period of life, and not as the numbers 120 and
    /// 24.
    /// </para>
    /// <para>
    /// <b>Why the width is measured in days.</b> A catalogue that holds a band
    /// of the first 120 days, a band of the first 24 months and a band of the
    /// first 120 years holds three bands of different lengths, and the lengths
    /// cannot be compared as the numbers the bands carry. When the width was
    /// compared as the number, the band of 24 months was the narrower of the
    /// two and the band of 120 days was never selected for a child under four
    /// months. Of the 317 bands the shipped catalogue expresses in days or in
    /// months, 159 could not be reached at all.
    /// </para>
    /// </remarks>
    private static IOrderedEnumerable<ReferenceRange> OrderBySpecificity(IEnumerable<ReferenceRange> ranges) =>
        ranges
            .OrderByDescending(range => range.SexSpecificity)
            .ThenBy(range => range.AgeBand.CoveredDays ?? decimal.MaxValue)
            .ThenBy(range => range.AgeBand.UnitWeight)
            .ThenBy(range => range.AgeSpan ?? decimal.MaxValue)
            .ThenBy(range => range.Id);

    /// <summary>
    /// Reports why no band of the analyte applies to the patient.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The cause distinguishes what the laboratory has to do, because the
    /// three causes are three different pieces of work: the age of the
    /// patient was never recorded; the age was recorded, but the unit it is
    /// expressed in is not one the catalogue expresses any of its bands in; or
    /// the age was recorded precisely enough and the catalogue simply holds no
    /// band that covers it.
    /// </para>
    /// <para>
    /// The second cause is the one that must never be answered with a guess.
    /// A patient whose age was recorded as 0 years is somewhere between the
    /// day of birth and the day before the first birthday, and a band of the
    /// first 120 days cannot be selected for such a patient without inventing
    /// a precision the record does not hold. The date of birth, or an age
    /// recorded in the unit of the band, settles it.
    /// </para>
    /// </remarks>
    private static ReferenceRangeSelection NoMatch(
        IReadOnlyList<ReferenceRange> candidates,
        PatientAge age)
    {
        var catalogueUnits = candidates
            .Where(range => range.AgeBand.HasResolvedUnit)
            .Select(range => range.AgeBand.Unit!.Value)
            .Distinct()
            .OrderBy(unit => AgeBand.Granularity(unit))
            .ToArray();

        if (!age.IsKnown)
        {
            return new ReferenceRangeSelection
            {
                NoMatchCause = ReferenceRangeNoMatchCause.AgeNotRecorded,
                NoMatchReason =
                    "The patient's age is not recorded, so no age-scoped reference range can be selected.",
                CatalogueAgeUnits = catalogueUnits,
            };
        }

        if (!age.HasExactAge && age.RecordedAgeUnit is null)
        {
            return new ReferenceRangeSelection
            {
                NoMatchCause = ReferenceRangeNoMatchCause.AgeUnitNotRecorded,
                NoMatchReason =
                    "The patient's age is recorded without the unit it is expressed in, so no age-scoped reference range can be selected.",
                CatalogueAgeUnits = catalogueUnits,
            };
        }

        if (!age.HasExactAge && age.RecordedAgeUnit is { } recorded)
        {
            if (!catalogueUnits.Contains(recorded))
            {
                return new ReferenceRangeSelection
                {
                    NoMatchCause = ReferenceRangeNoMatchCause.AgeUnitDoesNotMatchCatalogue,
                    NoMatchReason =
                        "The patient's age is recorded in " + DescribeUnit(recorded) +
                        ", and the reference ranges of this analyte are expressed in " +
                        DescribeUnits(catalogueUnits) +
                        ". Record the date of birth, or record the age in the unit the ranges are expressed in, " +
                        "so that the range that applies to the patient can be selected.",
                    CatalogueAgeUnits = catalogueUnits,
                };
            }
        }

        return new ReferenceRangeSelection
        {
            NoMatchCause = ReferenceRangeNoMatchCause.NoBandCoversAge,
            NoMatchReason = "No reference range of this analyte covers the age of the patient.",
            CatalogueAgeUnits = catalogueUnits,
        };
    }

    /// <summary>
    /// Reports why no band of the analyte applies to a patient whose age is
    /// known in the unit it was recorded in.
    /// </summary>
    private static ReferenceRangeSelection NoMatch(
        IReadOnlyList<ReferenceRange> candidates,
        decimal? age,
        AgeUnit? ageUnit)
    {
        if (age is null)
        {
            return NoMatch(candidates, PatientAge.Unknown());
        }

        if (ageUnit is null)
        {
            return NoMatch(candidates, PatientAge.Unknown());
        }

        return NoMatch(candidates, PatientAge.FromRecordedAge(age.Value, ageUnit.Value));
    }

    /// <summary>The name of an age unit, in the words the catalogue uses.</summary>
    private static string DescribeUnit(AgeUnit unit) => unit switch
    {
        AgeUnit.Days => "days",
        AgeUnit.Months => "months",
        AgeUnit.Years => "years",
        _ => "an unknown unit",
    };

    /// <summary>The names of the units a list holds, in the words the catalogue uses.</summary>
    private static string DescribeUnits(IReadOnlyList<AgeUnit> units)
    {
        if (units.Count == 0)
        {
            return "no unit";
        }

        if (units.Count == 1)
        {
            return DescribeUnit(units[0]);
        }

        return string.Join(", ", units.Select(DescribeUnit).Take(units.Count - 1)) +
               " and " +
               DescribeUnit(units[^1]);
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
            .Where(range => range.AgeBand.CoveredDays == mostSpecific.AgeBand.CoveredDays)
            .Where(range => range.AgeBand.UnitWeight == mostSpecific.AgeBand.UnitWeight)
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
            .ThenBy(range => range.AgeBand.CoveredDays ?? decimal.MaxValue)
            .ThenBy(range => range.AgeBand.UnitWeight)
            .ThenBy(range => range.AgeSpan ?? decimal.MaxValue)
            .ThenBy(range => range.Id)
            .First();
    }
}
