using RefLab.Domain.ClinicalKnowledge;
using RefLab.Domain.Enums;
using RefLab.Domain.Rules;
using RefLab.Domain.ValueObjects;
using RefLab.Infrastructure.Persistence.Seeding;

namespace RefLab.Infrastructure.Tests.Persistence;

/// <summary>
/// Whether the bands the catalogue expresses in days and in months can be
/// reached at all.
/// </summary>
/// <remarks>
/// <para>
/// The catalogue holds, for one and the same analyte, bands expressed in
/// days, in months and in years. A patient of the first months falls inside
/// several of them, and only one may be chosen. When the widths of the
/// windows were compared as the numbers the bands carry, the band of the
/// months was the narrower one and the band of the days was never selected:
/// of the 317 bands the catalogue expresses in days or in months, 159 could
/// not be reached.
/// </para>
/// <para>
/// The width of a window is measured in days, so that a window of 120 days
/// and a window of 24 months are compared as the short and the long period
/// of life they are.
/// </para>
/// </remarks>
public sealed class ReferenceRangeAgeUnitReachabilityTests
{
    /// <summary>
    /// Every band the catalogue expresses in days or in months is selected
    /// for a patient of the age it covers.
    /// </summary>
    [Fact]
    public void Every_band_of_the_catalogue_expressed_in_days_or_in_months_can_be_selected()
    {
        var seed = ClinicalCatalogueSeed.Load();

        var ranges = seed.ReferenceRanges
            .Where(row => row.TestCode.HasValue && row.TestCode.Value > 0)
            .Select(row => ToRange(row))
            .Where(range => range is not null)
            .Select(range => range!)
            .ToArray();

        var groups = ranges
            .GroupBy(range => (range.TestCode, range.SexScope))
            .ToArray();

        var selected = new HashSet<int>();

        foreach (var group in groups)
        {
            if (!group.Any(range => range.AgeBand.Unit is AgeUnit.Days or AgeUnit.Months))
            {
                continue;
            }

            foreach (var age in Ages())
            {
                var range = ReferenceRangeSelector.Select(
                    group,
                    group.Key.TestCode,
                    SexOf(group.Key.SexScope),
                    age);

                if (range is not null)
                {
                    selected.Add(range.Id);
                }
            }
        }

        var unreachable = ranges
            .Where(range => range.AgeBand.Unit is AgeUnit.Days or AgeUnit.Months)
            .Where(range => !selected.Contains(range.Id))
            .ToArray();

        // One band of the catalogue is a second row of the very same band:
        // the same window, the same scope and the same content, under which
        // the choice between the two costs nothing. Every other band of the
        // catalogue that is expressed in days or in months is reached.
        Assert.All(unreachable, range => Assert.True(
            HasAnIdenticalTwin(ranges, range),
            $"The band {range.Id} ({range.TestSimpleName}) cannot be selected."));

        Assert.True(
            unreachable.Length <= 1,
            $"Only a band that is a second row of the same band may be unreachable, but {unreachable.Length} are.");
    }

    /// <summary>
    /// The ages a patient is examined at: every day of the first four years,
    /// and every month after that.
    /// </summary>
    /// <summary>The sex of the patient the bands of a scope are examined for.</summary>
    private static Sex SexOf(SexScope scope) => scope == SexScope.Female ? Sex.Female : Sex.Male;

    private static IEnumerable<PatientAge> Ages()
    {
        var birth = new DateOnly(2020, 1, 15);

        for (var days = 0; days <= 1_300; days++)
        {
            yield return PatientAge.FromBirthDate(birth, birth.AddDays(days));
        }

        for (var months = 44; months <= 1_440; months++)
        {
            yield return PatientAge.FromBirthDate(birth, birth.AddMonths(months));
        }
    }

    /// <summary>Whether another row carries the same band and the same content.</summary>
    private static bool HasAnIdenticalTwin(IEnumerable<ReferenceRange> ranges, ReferenceRange range) =>
        ranges.Any(candidate =>
            candidate.Id != range.Id &&
            candidate.TestCode == range.TestCode &&
            candidate.SexScope == range.SexScope &&
            candidate.AgeBand.From == range.AgeBand.From &&
            candidate.AgeBand.To == range.AgeBand.To &&
            candidate.AgeBand.Unit == range.AgeBand.Unit &&
            candidate.Interval.LowLimit == range.Interval.LowLimit &&
            candidate.Interval.HighLimit == range.Interval.HighLimit);

    /// <summary>Builds the domain range of a carried row.</summary>
    private static ReferenceRange? ToRange(SeedReferenceRange row)
    {
        var unit = row.AgeUnit switch
        {
            "Years" => AgeUnit.Years,
            "Months" => AgeUnit.Months,
            "Days" => AgeUnit.Days,
            _ => (AgeUnit?)null,
        };

        // A window the source never recorded is carried forward with no unit
        // at all, and such a band is inert.
        if (!row.AgeFrom.HasValue || !row.AgeTo.HasValue || row.AgeFrom.Value == row.AgeTo.Value)
        {
            return null;
        }

        var sexScope = row.SexScope switch
        {
            "Male" => SexScope.Male,
            "Female" => SexScope.Female,
            _ => SexScope.All,
        };

        return ReferenceRange.Create(
            row.Id,
            row.TestCode!.Value,
            row.TestSimpleName,
            row.SubGroupCode,
            sexScope,
            AgeBand.Create(row.AgeFrom, row.AgeTo, unit),
            ReferenceInterval.Create(
                row.LowLimit,
                row.HighLimit,
                row.LowExceptionText,
                row.HighExceptionText,
                row.LowComment,
                row.HighComment,
                row.RangeText,
                row.Unit),
            row.ReferenceRangeType,
            row.PregnancySmokingFactor,
            row.ConditionCode);
    }
}
