using Microsoft.EntityFrameworkCore;
using RefLab.Domain.ClinicalKnowledge;
using RefLab.Domain.Enums;
using RefLab.Domain.ValueObjects;
using RefLab.Infrastructure.Persistence.Seeding;

namespace RefLab.Infrastructure.Tests.Persistence;

/// <summary>
/// The reconciliation the seeder performs when it meets content the laboratory
/// already holds, and the guarantees a run has to give whatever it meets.
/// </summary>
/// <remarks>
/// <para>
/// The seeder writes the clinical catalogue of the reference laboratory into
/// the database of a laboratory that owns its own catalogue. Three things can
/// happen to a record: it is written, the laboratory already holds its key, or
/// the laboratory holds the key with different content. The third case is a
/// conflict: the laboratory's own value wins, the carried content is not
/// written over it, and the laboratory is told which fields differ.
/// </para>
/// <para>
/// The counts of a run have to account for every record the seeder was given.
/// A record that is neither written, nor found, nor refused is a record the
/// seeder lost, and a seeder that loses records cannot be repeated.
/// </para>
/// </remarks>
public sealed class ClinicalCatalogueReconciliationTests
{
    [Fact]
    public async Task A_dry_run_leaves_no_pending_entity_change_behind()
    {
        using var database = new SqliteTestDatabase();
        using var context = database.CreateContext();

        var report = await new ClinicalCatalogueSeeder(context)
            .SeedAsync(ClinicalCatalogueSeed.Load(), dryRun: true);

        Assert.Equal(503, report.Tests.Seeded);

        // A dry run must not register a single entity with the change tracker.
        // An entity that stayed registered could be committed by a later save
        // that the operator never intended to make.
        Assert.Empty(context.ChangeTracker.Entries());
    }

    [Fact]
    public async Task A_save_after_a_dry_run_writes_nothing()
    {
        using var database = new SqliteTestDatabase();
        using var context = database.CreateContext();

        await new ClinicalCatalogueSeeder(context)
            .SeedAsync(ClinicalCatalogueSeed.Load(), dryRun: true);

        await context.SaveChangesAsync();

        Assert.Equal(0, await context.TestDefinitions.CountAsync());
        Assert.Equal(0, await context.ReferenceRanges.CountAsync());
        Assert.Equal(0, await context.ClinicalSubGroups.CountAsync());
        Assert.Equal(0, await context.Abbreviations.CountAsync());
        Assert.Equal(0, await context.ConversionFactors.CountAsync());
        Assert.Equal(0, await context.ClinicalConstants.CountAsync());
        Assert.Equal(0, await context.TestUnits.CountAsync());
    }

    [Fact]
    public async Task A_dry_run_and_the_run_that_follows_it_agree_on_every_count()
    {
        using var database = new SqliteTestDatabase();
        using var context = database.CreateContext();

        var seeder = new ClinicalCatalogueSeeder(context);

        var dry = await seeder.SeedAsync(ClinicalCatalogueSeed.Load(), dryRun: true);
        var actual = await seeder.SeedAsync(ClinicalCatalogueSeed.Load());

        Assert.Equal(dry.Tests, actual.Tests);
        Assert.Equal(dry.ReferenceRanges, actual.ReferenceRanges);
        Assert.Equal(dry.SubGroups, actual.SubGroups);
        Assert.Equal(dry.Units, actual.Units);
        Assert.Equal(dry.Conversions, actual.Conversions);
        Assert.Equal(dry.Abbreviations, actual.Abbreviations);
        Assert.Equal(dry.Constants, actual.Constants);
    }

    [Fact]
    public async Task Every_received_record_is_accounted_for()
    {
        using var database = new SqliteTestDatabase();
        using var context = database.CreateContext();

        var report = await new ClinicalCatalogueSeeder(context)
            .SeedAsync(ClinicalCatalogueSeed.Load());

        foreach (var counts in new[]
                 {
                     report.SubGroups,
                     report.Tests,
                     report.ReferenceRanges,
                     report.Units,
                     report.Conversions,
                     report.Abbreviations,
                     report.Constants,
                 })
        {
            Assert.Equal(counts.Seeded + counts.AlreadyPresent + counts.Rejected, counts.Received);
            Assert.Equal(counts.Received - counts.Rejected, counts.Eligible);
            Assert.Equal(counts.Seeded + counts.AlreadyPresent, counts.Eligible);
        }
    }

    [Fact]
    public async Task A_conversion_whose_factor_differs_is_reported_as_a_conflict_and_is_not_overwritten()
    {
        using var database = new SqliteTestDatabase();
        using var context = database.CreateContext();

        var seed = ClinicalCatalogueSeed.Load();
        var carried = seed.Conversions.First();

        context.ConversionFactors.Add(ConversionFactor.Create(
            carried.TestSimpleName,
            carried.FromUnit,
            carried.ToUnit,
            carried.Factor + 1m,
            carried.FromDecimals,
            carried.ToDecimals));

        await context.SaveChangesAsync();

        var report = await new ClinicalCatalogueSeeder(context).SeedAsync(seed);

        var conflict = Assert.Single(
            report.Conflicts,
            item => item.Catalogue == "Conversion factors" &&
                    item.Key.Contains(carried.TestSimpleName, StringComparison.Ordinal));

        Assert.Contains("Factor", conflict.Fields);
        Assert.Contains("Factor", conflict.Difference, StringComparison.Ordinal);

        var held = await context.ConversionFactors.SingleAsync(conversion =>
            conversion.TestSimpleName == carried.TestSimpleName &&
            conversion.FromUnit == carried.FromUnit &&
            conversion.ToUnit == carried.ToUnit);

        Assert.Equal(carried.Factor + 1m, held.Factor);
    }

    [Fact]
    public async Task A_clinical_constant_whose_slot_differs_is_reported_as_a_conflict_and_is_not_overwritten()
    {
        using var database = new SqliteTestDatabase();
        using var context = database.CreateContext();

        var seed = ClinicalCatalogueSeed.Load();
        var carried = seed.Constants.First();

        var altered = carried.Values.ToArray();
        altered[0] = "9.9";

        context.ClinicalConstants.Add(ClinicalConstant.Create(carried.GroupName, altered));
        await context.SaveChangesAsync();

        var report = await new ClinicalCatalogueSeeder(context).SeedAsync(seed);

        var conflict = Assert.Single(
            report.Conflicts,
            item => item.Catalogue == "Clinical constants" && item.Key == carried.GroupName);

        Assert.Contains("Slot1", conflict.Fields);

        var held = await context.ClinicalConstants.SingleAsync(group => group.GroupName == carried.GroupName);

        Assert.Equal("9.9", held.GetText(1));
    }

    [Fact]
    public async Task A_conflict_names_the_field_that_differs()
    {
        using var database = new SqliteTestDatabase();
        using var context = database.CreateContext();

        var seed = ClinicalCatalogueSeed.Load();
        var carried = seed.Tests.First();

        // The laboratory holds the test under the same code but with another
        // simple name. The conflict has to name the simple name, not merely say
        // that the record differs.
        context.TestDefinitions.Add(TestDefinition.Create(
            carried.Code,
            carried.Name,
            carried.SimpleName + "-lab",
            carried.SubGroupCode,
            carried.ArrangementNumber));

        await context.SaveChangesAsync();

        var report = await new ClinicalCatalogueSeeder(context).SeedAsync(seed);

        var conflict = Assert.Single(
            report.Conflicts,
            item => item.Catalogue == "Tests" &&
                    item.Key == carried.Code.ToString(System.Globalization.CultureInfo.InvariantCulture));

        Assert.Contains("SimpleName", conflict.Fields);
        Assert.DoesNotContain("Name", conflict.Fields);
        Assert.Contains("SimpleName", conflict.Difference, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_key_that_the_carried_content_holds_twice_is_refused_rather_than_written_twice()
    {
        using var database = new SqliteTestDatabase();
        using var context = database.CreateContext();

        var seed = SmallSeed(
            tests: new[]
            {
                Test(code: 1, name: "Glucose", simpleName: "GLU"),
                Test(code: 1, name: "Glucose again", simpleName: "GLU2"),
            });

        var report = await new ClinicalCatalogueSeeder(context).SeedAsync(seed);

        Assert.Equal(2, report.Tests.Received);
        Assert.Equal(1, report.Tests.Rejected);
        Assert.Equal(1, report.Tests.Eligible);
        Assert.Equal(1, report.Tests.Seeded);

        Assert.Contains(report.Rejections, rejection =>
            rejection.Catalogue == "Tests" &&
            rejection.Key == "1" &&
            rejection.Reason.Contains("more than once", StringComparison.Ordinal));

        Assert.Equal(1, await context.TestDefinitions.CountAsync());
    }

    [Fact]
    public async Task The_refused_identifiers_are_reported_as_ranges()
    {
        using var database = new SqliteTestDatabase();
        using var context = database.CreateContext();

        var seed = SmallSeed(
            referenceRanges: new[]
            {
                Range(id: 10, testCode: 99),
                Range(id: 11, testCode: 99),
                Range(id: 12, testCode: 99),
                Range(id: 20, testCode: 99),
            });

        // The ranges name a test the carried catalogue does not contain, so
        // they are refused. The identifiers 10, 11 and 12 are consecutive and
        // have to be reported as one range.
        var report = await new ClinicalCatalogueSeeder(context).SeedAsync(seed);

        Assert.Equal(4, report.ReferenceRanges.Rejected);

        Assert.Contains(report.Warnings, warning =>
            warning.Contains("10-12, 20", StringComparison.Ordinal));
    }

    [Fact]
    public async Task A_range_whose_age_unit_is_unknown_is_refused_rather_than_read_as_years()
    {
        using var database = new SqliteTestDatabase();
        using var context = database.CreateContext();

        var seed = SmallSeed(
            referenceRanges: new[]
            {
                Range(id: 30, testCode: 1, ageUnit: "Years"),
                Range(id: 31, testCode: 1, ageUnit: string.Empty),
                Range(id: 32, testCode: 1, ageUnit: "Weeks"),
            });

        var report = await new ClinicalCatalogueSeeder(context).SeedAsync(seed);

        Assert.Equal(3, report.ReferenceRanges.Received);
        Assert.Equal(2, report.ReferenceRanges.Rejected);
        Assert.Equal(1, report.ReferenceRanges.Seeded);

        Assert.Contains(report.Rejections, rejection =>
            rejection.Key == "31" &&
            rejection.Reason.Contains("age unit", StringComparison.OrdinalIgnoreCase));

        Assert.Contains(report.Rejections, rejection =>
            rejection.Key == "32" &&
            rejection.Reason.Contains("Weeks", StringComparison.Ordinal));

        // The range that does carry a unit is written, and it carries the unit
        // it was given.
        var written = await context.ReferenceRanges.SingleAsync();

        Assert.Equal(AgeUnit.Years, written.AgeBand.Unit);
    }

    [Fact]
    public async Task The_extraction_statistics_are_reported_apart_from_the_counts_of_the_run()
    {
        using var database = new SqliteTestDatabase();
        using var context = database.CreateContext();

        var report = await new ClinicalCatalogueSeeder(context)
            .SeedAsync(ClinicalCatalogueSeed.Load());

        // The source held 609 test records; 503 of them were carried forward.
        // The two numbers must not be confused with one another.
        Assert.NotNull(report.Source);
        Assert.Equal(609, report.Source!.TestsReceived);
        Assert.Equal(106, report.Source.TestsExcludedBecauseTheyCarriedNoName);

        Assert.Equal(503, report.Tests.Received);
        Assert.Equal(503, report.Tests.Seeded);

        Assert.DoesNotContain(report.Warnings, warning =>
            warning.Contains("609", StringComparison.Ordinal) &&
            warning.Contains("test records", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task Running_the_seeder_twice_leaves_the_laboratory_content_untouched()
    {
        using var database = new SqliteTestDatabase();
        using var context = database.CreateContext();

        var seeder = new ClinicalCatalogueSeeder(context);
        var seed = ClinicalCatalogueSeed.Load();

        await seeder.SeedAsync(seed);
        var second = await seeder.SeedAsync(seed);

        Assert.Equal(0, second.Tests.Seeded);
        Assert.Equal(0, second.ReferenceRanges.Seeded);
        Assert.Equal(0, second.Conversions.Seeded);
        Assert.Equal(0, second.Constants.Seeded);

        Assert.Equal(503, second.Tests.AlreadyPresent);
        Assert.Equal(1_147, second.ReferenceRanges.AlreadyPresent);
        Assert.Equal(167, second.Conversions.AlreadyPresent);
        Assert.Equal(2, second.Constants.AlreadyPresent);

        Assert.Equal(503, await context.TestDefinitions.CountAsync());
        Assert.Equal(1_147, await context.ReferenceRanges.CountAsync());
        Assert.Equal(167, await context.ConversionFactors.CountAsync());
    }

    [Fact]
    public async Task A_second_run_reports_no_conflict_with_what_the_first_run_wrote()
    {
        using var database = new SqliteTestDatabase();
        using var context = database.CreateContext();

        var seeder = new ClinicalCatalogueSeeder(context);
        var seed = ClinicalCatalogueSeed.Load();

        await seeder.SeedAsync(seed);
        var second = await seeder.SeedAsync(seed);

        Assert.True(
            second.Conflicts.Count == 0,
            "second run conflicts: " + string.Join(" | ", second.Conflicts.Select(c => c.Catalogue + "/" + c.Key + ": " + c.Difference)));

        // No range of the carried content names a test the catalogue does
        // not carry, so no range is refused on any run. A refusal is a
        // property of the carried content and not of the state of the
        // database, so a second run refuses exactly what the first run
        // refused: here, nothing at all.
        Assert.Empty(second.Rejections);
    }

    private static ClinicalCatalogueSeed SmallSeed(
        IReadOnlyList<SeedTest>? tests = null,
        IReadOnlyList<SeedReferenceRange>? referenceRanges = null)
    {
        var effectiveTests = tests ?? new[] { Test(code: 1, name: "Glucose", simpleName: "GLU") };

        return new ClinicalCatalogueSeed(
            1,
            "test",
            "test",
            new ClinicalCatalogueSourceSummary(
                "test",
                effectiveTests.Count,
                0,
                referenceRanges?.Count ?? 0,
                1,
                0,
                0,
                0,
                0),
            Array.Empty<SeedSubGroup>(),
            effectiveTests,
            referenceRanges ?? Array.Empty<SeedReferenceRange>(),
            Array.Empty<SeedUnit>(),
            Array.Empty<SeedConversion>(),
            Array.Empty<SeedAbbreviation>(),
            Array.Empty<SeedConstant>());
    }

    private static SeedTest Test(int code, string name, string simpleName) =>
        new(
            code,
            name,
            simpleName,
            true,
            1,
            1,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            0m,
            0m,
            0m,
            true,
            false,
            null,
            null);

    private static SeedReferenceRange Range(int id, int testCode, string ageUnit = "Years") =>
        new(
            id,
            testCode,
            "GLU",
            1,
            "All",
            0m,
            120m,
            ageUnit,
            0m,
            10m,
            null,
            null,
            null,
            null,
            "0 - 10",
            "mmol/L",
            null,
            null,
            null);

    [Fact]
    public void The_seed_states_how_many_ranges_the_source_never_gave_an_age_window()
    {
        var seed = ClinicalCatalogueSeed.Load();

        // The extraction wrote a unit into every range, but fourteen of them
        // carry an age window the source never recorded. The unit of those
        // ranges is therefore not established either.
        Assert.Equal(14, seed.SourceSummary.ReferenceRangesWithNoAgeUnit);

        // Four of those fourteen were the rows that named no test of the
        // catalogue and were removed from the carried content, and the ten
        // that are left are the general band of their analyte. The catalogue
        // expresses a general band as the whole recorded age range in years,
        // so the carried content holds no range without an age window any
        // more, and every one of them answers a patient whose age is known
        // in years.
        var withoutWindow = seed.ReferenceRanges
            .Where(range => !range.AgeFrom.HasValue || !range.AgeTo.HasValue || range.AgeFrom == range.AgeTo)
            .ToArray();

        Assert.Empty(withoutWindow);
    }

    /// <summary>
    /// The general band of an analyte is carried forward with an age unit.
    /// </summary>
    /// <remarks>
    /// The ten ranges whose window the source never recorded are the general
    /// band of their analyte, and the catalogue expresses a general band as
    /// the whole recorded age range in years. They are therefore written with
    /// that band, and they apply to a patient whose age is known in years
    /// instead of matching nobody.
    /// </remarks>
    [Fact]
    public async Task A_general_band_is_carried_forward_with_an_age_unit()
    {
        using var database = new SqliteTestDatabase();
        using var context = database.CreateContext();

        var report = await new ClinicalCatalogueSeeder(context).SeedAsync(ClinicalCatalogueSeed.Load());

        var withoutUnit = context.ReferenceRanges
            .ToArray()
            .Where(range => !range.AgeBand.HasResolvedUnit)
            .ToArray();

        Assert.Empty(withoutUnit);

        Assert.DoesNotContain(report.Warnings, warning =>
            warning.Contains("age window the source never recorded", StringComparison.Ordinal));

        // The general band of the fasting blood glucose applies to an adult
        // whose age is known in years.
        var fastingGlucose = context.ReferenceRanges
            .Single(range => range.TestCode == 1);

        Assert.True(fastingGlucose.Matches(Sex.Male, 30m, AgeUnit.Years));
        Assert.True(fastingGlucose.Matches(Sex.Female, 30m, AgeUnit.Years));
    }

    /// <summary>
    /// A band whose unit was never established matches no patient.
    /// </summary>
    /// <remarks>
    /// The rule is a property of the age band and not of the catalogue: a
    /// band whose unit the source never established cannot be compared with
    /// the age of a patient, because the unit of the patient's age is not
    /// established either. The shipped catalogue holds no such band any
    /// more, so the rule is proved on a band that is built for the purpose,
    /// and the catalogue is proved to hold none.
    /// </remarks>
    [Fact]
    public async Task A_band_with_no_age_unit_matches_no_patient()
    {
        using var database = new SqliteTestDatabase();
        using var context = database.CreateContext();

        await new ClinicalCatalogueSeeder(context).SeedAsync(ClinicalCatalogueSeed.Load());

        var unresolved = context.ReferenceRanges
            .ToArray()
            .Where(range => !range.AgeBand.HasResolvedUnit)
            .ToArray();

        Assert.Empty(unresolved);

        var band = AgeBand.Create(0m, 120m, null);

        Assert.False(band.HasResolvedUnit);
        Assert.False(band.Contains(30m, AgeUnit.Years));
        Assert.False(band.Contains(30m, AgeUnit.Days));
        Assert.False(band.Contains(30m, null));
    }

    [Fact]
    public async Task A_price_the_laboratory_changed_is_reported_as_a_conflict_and_is_not_overwritten()
    {
        using var database = new SqliteTestDatabase();
        using var context = database.CreateContext();

        var seed = ClinicalCatalogueSeed.Load();
        var carried = seed.Tests.First();

        context.TestDefinitions.Add(TestDefinition.Create(
            carried.Code,
            carried.Name,
            carried.SimpleName,
            carried.SubGroupCode,
            carried.ArrangementNumber));

        await context.SaveChangesAsync();

        var stored = await context.TestDefinitions.SingleAsync(row => row.Code == carried.Code);
        stored.UpdatePrices(carried.PatientPrice + 1m, carried.LabPrice, carried.OtherLabPrice);
        await context.SaveChangesAsync();

        var report = await new ClinicalCatalogueSeeder(context).SeedAsync(seed);

        var conflict = Assert.Single(
            report.Conflicts,
            item => item.Catalogue == "Tests" &&
                    item.Key == carried.Code.ToString(System.Globalization.CultureInfo.InvariantCulture));

        Assert.Contains("PatientPrice", conflict.Fields);
        Assert.Contains("PatientPrice", conflict.Difference, StringComparison.Ordinal);

        // The laboratory's own price is never overwritten.
        var after = await context.TestDefinitions.AsNoTracking().SingleAsync(row => row.Code == carried.Code);
        Assert.Equal(carried.PatientPrice + 1m, after.PatientPrice);
    }
}
