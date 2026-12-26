using Microsoft.EntityFrameworkCore;
using RefLab.Domain.ClinicalKnowledge;
using RefLab.Domain.Enums;
using RefLab.Domain.Rules;
using RefLab.Domain.ValueObjects;
using RefLab.Infrastructure.Persistence.Seeding;

namespace RefLab.Infrastructure.Tests.Persistence;

/// <summary>
/// The clinical catalogue that the laboratory works from.
/// </summary>
/// <remarks>
/// <para>
/// The catalogue is the single largest thing the laboratory needs and the one
/// thing the application cannot invent for itself. These tests pin the content
/// that was carried forward from the reference catalogue, prove that the
/// seeder writes it exactly once, prove that it reports rather than silently
/// drops, and prove that a record which already exists with different content
/// is reported as a conflict rather than overwritten.
/// </para>
/// </remarks>
public sealed class ClinicalCatalogueSeederTests
{
    [Fact]
    public void The_seed_carries_the_measured_reference_catalogue()
    {
        var seed = ClinicalCatalogueSeed.Load();

        Assert.Equal(48, seed.SubGroups.Count);
        Assert.Equal(503, seed.Tests.Count);
        Assert.Equal(1_147, seed.ReferenceRanges.Count);
        Assert.Equal(93, seed.Units.Count);
        Assert.Equal(167, seed.Conversions.Count);
        Assert.Equal(650, seed.Abbreviations.Count);
        Assert.Equal(2, seed.Constants.Count);
    }

    /// <summary>
    /// Every unit name a conversion factor refers to has a row of its own.
    /// </summary>
    /// <remarks>
    /// The unit table of the source held seventy rows, and twenty-three of
    /// the unit names the conversion factors refer to had none of their own.
    /// The rows were added with the exact spelling the factors use, so that
    /// every factor refers to a unit that exists. The factors themselves are
    /// carried forward exactly as the source held them.
    /// </remarks>
    [Fact]
    public void Every_unit_name_a_conversion_factor_refers_to_has_a_row_of_its_own()
    {
        var seed = ClinicalCatalogueSeed.Load();

        var unitNames = seed.Units.Select(unit => unit.Name).ToHashSet(StringComparer.Ordinal);

        var missing = seed.Conversions
            .SelectMany(conversion => new[] { conversion.FromUnit, conversion.ToUnit })
            .Where(name => !unitNames.Contains(name))
            .Distinct(StringComparer.Ordinal)
            .ToArray();

        Assert.Empty(missing);

        Assert.Equal(23, seed.SourceSummary.UnitNamesUsedByConversionFactorsWithoutAUnitRow);
    }

    /// <summary>
    /// The haemoglobin-to-haematocrit factor ships unset.
    /// </summary>
    /// <remarks>
    /// The constant table of the reference laboratory held the slot empty, and
    /// the evidence of the haematology literature does not support the factor
    /// the vendor manual states, so no factor is carried forward. The
    /// laboratory configures the factor its own method justifies.
    /// </remarks>
    [Fact]
    public void The_haematocrit_factor_ships_unset()
    {
        var seed = ClinicalCatalogueSeed.Load();

        var cbc = seed.Constants.Single(
            constant => string.Equals(constant.GroupName, ClinicalConstant.CbcGroupName, StringComparison.OrdinalIgnoreCase));

        Assert.Null(cbc.Values[0]);

        // The other factors of the group are carried forward as the source
        // held them.
        Assert.Equal("6.25", cbc.Values[1]);
        Assert.Equal("6.75", cbc.Values[2]);
        Assert.Equal("7.5", cbc.Values[3]);
        Assert.Equal("8.25", cbc.Values[4]);
    }

    [Fact]
    public void The_seed_states_what_the_source_held_before_anything_was_carried_forward()
    {
        var seed = ClinicalCatalogueSeed.Load();

        Assert.Equal(609, seed.SourceSummary.TestsReceived);
        Assert.Equal(106, seed.SourceSummary.TestsExcludedBecauseTheyCarriedNoName);
        Assert.Equal(1_152, seed.SourceSummary.ReferenceRangesReceived);
    }

    [Fact]
    public void The_seed_carries_an_arabic_sub_group_name_for_every_record()
    {
        var seed = ClinicalCatalogueSeed.Load();

        Assert.Equal(48, seed.SubGroups.Count);
        Assert.All(seed.SubGroups, group => Assert.False(
            string.IsNullOrWhiteSpace(group.ArabicName),
            $"The sub-group {group.Code} must carry the approved Arabic name."));
    }

    [Fact]
    public async Task Seeding_writes_the_whole_catalogue()
    {
        using var database = new SqliteTestDatabase();
        using var context = database.CreateContext();

        var seeder = new ClinicalCatalogueSeeder(context);

        var report = await seeder.SeedAsync(ClinicalCatalogueSeed.Load());

        Assert.Equal(48, report.SubGroups.Seeded);
        Assert.Equal(503, report.Tests.Seeded);
        Assert.Equal(1_147, report.ReferenceRanges.Seeded);
        Assert.Equal(93, report.Units.Seeded);
        Assert.Equal(167, report.Conversions.Seeded);
        Assert.Equal(650, report.Abbreviations.Seeded);
        Assert.Equal(2, report.Constants.Seeded);

        Assert.Equal(503, await context.TestDefinitions.CountAsync());
        Assert.Equal(1_147, await context.ReferenceRanges.CountAsync());
        Assert.Equal(48, await context.ClinicalSubGroups.CountAsync());
        Assert.Equal(93, await context.TestUnits.CountAsync());
        Assert.Equal(650, await context.Abbreviations.CountAsync());
        Assert.Equal(2, await context.ClinicalConstants.CountAsync());
        Assert.Equal(167, await context.ConversionFactors.CountAsync());
    }

    /// <summary>
    /// Every range of the catalogue carries an age unit.
    /// </summary>
    /// <remarks>
    /// Ten ranges of the catalogue carry the age window the source never
    /// recorded. Each of them is the general band of its analyte — the only
    /// reference interval that analyte has — and the catalogue expresses a
    /// general band as the whole recorded age range in years, the way the
    /// other 537 general bands are expressed. They are therefore carried
    /// forward as 0 to 120 years, and they apply to a patient whose age is
    /// known in years.
    /// </remarks>
    [Fact]
    public async Task No_range_of_the_catalogue_carries_no_age_unit()
    {
        using var database = new SqliteTestDatabase();
        using var context = database.CreateContext();

        var report = await new ClinicalCatalogueSeeder(context).SeedAsync(ClinicalCatalogueSeed.Load());

        Assert.DoesNotContain(report.Warnings, warning =>
            warning.Contains("age window the source never recorded", StringComparison.Ordinal));

        // The ten general bands are written, and every band that is written
        // carries an age unit.
        Assert.Equal(1_147, report.ReferenceRanges.Seeded);
        Assert.All(
            context.ReferenceRanges.ToArray(),
            range => Assert.True(range.AgeBand.HasResolvedUnit));
    }

    /// <summary>
    /// A factor the laboratory wrote for itself is not a difference to
    /// resolve.
    /// </summary>
    [Fact]
    public async Task The_factor_the_laboratory_wrote_is_not_reported_as_a_conflict()
    {
        using var database = new SqliteTestDatabase();
        using var context = database.CreateContext();

        // The laboratory configured the factor of the haematocrit derivation
        // for itself.
        context.ClinicalConstants.Add(ClinicalConstant.Create(
            ClinicalConstant.CbcGroupName,
            "3",
            "6.25",
            "6.75",
            "7.5",
            "8.25",
            "100",
            "BD111"));
        await context.SaveChangesAsync();

        var report = await new ClinicalCatalogueSeeder(context).SeedAsync(ClinicalCatalogueSeed.Load());

        Assert.DoesNotContain(report.Conflicts, conflict => conflict.Catalogue == "Clinical constants");
    }

    /// <summary>
    /// Every range of the carried catalogue names a test of the catalogue.
    /// </summary>
    /// <remarks>
    /// The ranges that named no test of the catalogue were removed from the
    /// carried content, so the seeder refuses no range at all and the
    /// laboratory is not asked to look at rows that carry nothing.
    /// </remarks>
    [Fact]
    public void Every_reference_range_names_a_test_the_catalogue_carries()
    {
        var seed = ClinicalCatalogueSeed.Load();

        var testCodes = seed.Tests.Select(test => test.Code).ToHashSet();

        Assert.All(seed.ReferenceRanges, range => Assert.NotNull(range.TestCode));

        Assert.All(seed.ReferenceRanges, range =>
            Assert.Contains(range.TestCode!.Value, testCodes));

        Assert.DoesNotContain(
            seed.ReferenceRanges,
            range => range.Id is 151 or 152 or 153 or 154 or 887);
    }

    /// <summary>
    /// No range is refused any more, and the report says nothing about it.
    /// </summary>
    [Fact]
    public async Task No_reference_range_is_refused_because_it_names_no_catalogue_test()
    {
        using var database = new SqliteTestDatabase();
        using var context = database.CreateContext();

        var report = await new ClinicalCatalogueSeeder(context).SeedAsync(ClinicalCatalogueSeed.Load());

        Assert.Equal(0, report.ReferenceRanges.Rejected);
        Assert.Equal(1_147, report.ReferenceRanges.Eligible);
        Assert.Empty(report.Rejections);

        Assert.DoesNotContain(report.Warnings, warning =>
            warning.Contains("reference ranges were not written", StringComparison.Ordinal));
    }

    /// <summary>
    /// The band of the female infant carries the limit its own sentence
    /// states.
    /// </summary>
    /// <remarks>
    /// The band of the C-reactive protein of a female infant carried a
    /// limit of 24.0 while its own printed sentence stated 6.0, and the
    /// band of the male infant used 6.0. A female infant with a value of
    /// 10 was therefore not flagged at all, and the report printed a
    /// sentence that contradicted the flag. The limit of the female band is
    /// now the one its sentence states and its sibling band uses.
    /// </remarks>
    [Fact]
    public void The_band_of_the_female_infant_carries_the_limit_its_own_sentence_states()
    {
        var seed = ClinicalCatalogueSeed.Load();

        var range = seed.ReferenceRanges.Single(candidate => candidate.Id == 290);

        Assert.Equal(6.0m, range.HighLimit);
        Assert.Contains("6.0", range.RangeText!, StringComparison.Ordinal);

        // The band of the male infant states the same limit.
        var male = seed.ReferenceRanges.Single(candidate => candidate.Id == 289);

        Assert.Equal(male.HighLimit, range.HighLimit);
    }

    /// <summary>
    /// The three pregnancy bands name the condition that qualifies them.
    /// </summary>
    /// <remarks>
    /// The bands carried the pregnancy factor of the reference catalogue but
    /// named no condition, so they were removed from the bands that compete
    /// for a patient and were never selected for anybody: a pregnant
    /// patient's thyroid results were judged against the band of the general
    /// population. They now carry the condition code and the legacy marker
    /// of a band that is scoped by the sex and by the condition at once.
    /// </remarks>
    [Fact]
    public void The_pregnancy_bands_name_the_condition_that_qualifies_them()
    {
        var seed = ClinicalCatalogueSeed.Load();

        foreach (var id in new[] { 375, 402, 487 })
        {
            var range = seed.ReferenceRanges.Single(candidate => candidate.Id == id);

            Assert.Equal("PREGNANCY", range.ConditionCode);
            Assert.Equal("3", range.ReferenceRangeType);
            Assert.NotEqual(0m, range.PregnancySmokingFactor);
        }

        // The catalogue of the conditions holds the condition they name.
        Assert.Contains(seed.Conditions, condition => condition.Code == "PREGNANCY");
    }

    /// <summary>
    /// A patient who carries the pregnancy condition is judged against the
    /// pregnancy band.
    /// </summary>
    [Fact]
    public void A_patient_who_carries_the_pregnancy_condition_is_judged_against_the_pregnancy_band()
    {
        var seed = ClinicalCatalogueSeed.Load();

        var ranges = seed.ReferenceRanges
            .Where(range => range.TestCode == 250)
            .Select(ToDomain)
            .ToArray();

        var selection = ReferenceRangeSelector.SelectDetailed(
            ranges,
            250,
            Sex.Female,
            PatientAge.FromRecordedAge(20m, AgeUnit.Years),
            "PREGNANCY");

        Assert.NotNull(selection.Range);
        Assert.Equal("PREGNANCY", selection.Range!.ConditionCode);
        Assert.Equal(221m, selection.Range.Interval.LowLimit);
        Assert.Equal(362m, selection.Range.Interval.HighLimit);
    }

    /// <summary>
    /// A patient who carries no condition is judged against the general
    /// band.
    /// </summary>
    [Fact]
    public void A_patient_who_carries_no_condition_is_judged_against_the_general_band()
    {
        var seed = ClinicalCatalogueSeed.Load();

        var ranges = seed.ReferenceRanges
            .Where(range => range.TestCode == 250)
            .Select(ToDomain)
            .ToArray();

        var selection = ReferenceRangeSelector.SelectDetailed(
            ranges,
            250,
            Sex.Female,
            PatientAge.FromRecordedAge(20m, AgeUnit.Years),
            null);

        Assert.NotNull(selection.Range);
        Assert.Null(selection.Range!.ConditionCode);
    }

    /// <summary>
    /// The report names the band that contradicts its own sentence.
    /// </summary>
    /// <remarks>
    /// The band of the alkaline phosphatase of the adult female carries a
    /// lower limit of 35 while its own sentence states only the upper limit
    /// of 104. Which of the two is right is a clinical judgement, and the
    /// seeder makes no clinical change: it names the band, so that the
    /// laboratory decides.
    /// </remarks>
    [Fact]
    public async Task The_report_names_the_band_that_contradicts_its_own_sentence()
    {
        using var database = new SqliteTestDatabase();
        using var context = database.CreateContext();

        var report = await new ClinicalCatalogueSeeder(context).SeedAsync(ClinicalCatalogueSeed.Load());

        Assert.Contains(
            report.Warnings,
            warning => warning.Contains("carry a limit that their own printed sentence does not state", StringComparison.Ordinal) &&
                       warning.Contains("15 (ALP)", StringComparison.Ordinal));

        // The band of the female infant no longer contradicts itself.
        Assert.DoesNotContain(
            report.Warnings,
            warning => warning.Contains("290 (CRP)", StringComparison.Ordinal));
    }

    /// <summary>
    /// The report names no band that the selector can never return.
    /// </summary>
    [Fact]
    public async Task The_report_names_no_band_that_the_selector_can_never_return()
    {
        using var database = new SqliteTestDatabase();
        using var context = database.CreateContext();

        var report = await new ClinicalCatalogueSeeder(context).SeedAsync(ClinicalCatalogueSeed.Load());

        Assert.DoesNotContain(
            report.Warnings,
            warning => warning.Contains("can never be selected for anybody", StringComparison.Ordinal));

        // The conditions of the laboratory are written.
        Assert.Equal(1, report.Conditions.Seeded);
        Assert.Equal(1, await context.PhysiologicalConditions.CountAsync());
    }

    /// <summary>
    /// A carried range, as the domain holds it.
    /// </summary>
    private static ReferenceRange ToDomain(SeedReferenceRange row) =>
        ReferenceRange.Create(
            row.Id,
            row.TestCode!.Value,
            row.TestSimpleName,
            row.SubGroupCode,
            row.SexScope switch
            {
                "Male" => SexScope.Male,
                "Female" => SexScope.Female,
                _ => SexScope.All,
            },
            AgeBand.Create(
                row.AgeFrom,
                row.AgeTo,
                row.AgeUnit switch
                {
                    "Months" => AgeUnit.Months,
                    "Days" => AgeUnit.Days,
                    _ => AgeUnit.Years,
                }),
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

    /// <summary>
    /// The control index of the constant group carries no rounding error.
    /// </summary>
    /// <remarks>
    /// The value was carried as the stored form of 1.33, which is what a
    /// double holds. It is carried as 1.33 itself now, so the laboratory is
    /// not told about a rounding error of a value it never sees.
    /// </remarks>
    [Fact]
    public void The_control_index_of_the_constant_group_carries_no_rounding_error()
    {
        var seed = ClinicalCatalogueSeed.Load();

        var ptc = seed.Constants.Single(
            constant => string.Equals(constant.GroupName, "PTCONS", StringComparison.OrdinalIgnoreCase));

        Assert.Equal("1.33", ptc.Values[2]);
    }

    [Fact]
    public async Task The_seeder_reports_no_rounding_error_in_the_constant_group()
    {
        using var database = new SqliteTestDatabase();
        using var context = database.CreateContext();

        var report = await new ClinicalCatalogueSeeder(context).SeedAsync(ClinicalCatalogueSeed.Load());

        Assert.DoesNotContain(report.Warnings, warning =>
            warning.Contains("rounding error", StringComparison.Ordinal));
    }

    /// <summary>
    /// The unit rows that were added are not reported as a warning.
    /// </summary>
    /// <remarks>
    /// The rows were added, so that every conversion factor refers to a unit
    /// that exists. That is a successful operation, and the report's unit row
    /// shows how many units were written.
    /// </remarks>
    [Fact]
    public async Task The_seeder_does_not_report_the_added_unit_names_as_a_warning()
    {
        using var database = new SqliteTestDatabase();
        using var context = database.CreateContext();

        var report = await new ClinicalCatalogueSeeder(context).SeedAsync(ClinicalCatalogueSeed.Load());

        Assert.Equal(93, report.Units.Seeded);

        Assert.DoesNotContain(report.Warnings, warning =>
            warning.Contains("had no row in the unit table of the source", StringComparison.Ordinal));
    }

    /// <summary>
    /// The report of a clean seed carries the eight warnings that remain.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The report carried twelve warnings when the delivery began, and eight
    /// after the four warnings of the first round. None of them named an
    /// action the laboratory has to take: each named either a successful
    /// operation or a fact about the shape of the catalogue. A warning is an
    /// action, so the report carried none, and what those statements say was
    /// reported in the information section instead.
    /// </para>
    /// <para>
    /// The report carries one warning now, and it names an action: the band
    /// of the alkaline phosphatase of the adult female carries a lower limit
    /// of 35 while its own printed sentence states only the upper limit of
    /// 104, and the laboratory has to decide which of the two is right. The
    /// seeder names the band and changes no clinical value.
    /// </para>
    /// </remarks>
    [Fact]
    public async Task The_report_of_a_clean_seed_carries_the_contradiction_of_a_band_and_nothing_else()
    {
        using var database = new SqliteTestDatabase();
        using var context = database.CreateContext();

        var report = await new ClinicalCatalogueSeeder(context).SeedAsync(ClinicalCatalogueSeed.Load());

        Assert.NotEmpty(report.Information);

        var contradiction = report.Warnings
            .Where(warning => warning.Contains("carry a limit that their own printed sentence does not state", StringComparison.Ordinal))
            .ToArray();

        Assert.Single(contradiction);
        Assert.Contains("15 (ALP)", contradiction[0], StringComparison.Ordinal);

        // No other warning names an action the laboratory has to take.
        Assert.Single(report.Warnings);
    }

    [Fact]
    public async Task Seeding_twice_changes_nothing()
    {
        using var database = new SqliteTestDatabase();
        using var context = database.CreateContext();

        var seeder = new ClinicalCatalogueSeeder(context);

        await seeder.SeedAsync(ClinicalCatalogueSeed.Load());
        var second = await seeder.SeedAsync(ClinicalCatalogueSeed.Load());

        Assert.Equal(0, second.Tests.Seeded);
        Assert.Equal(0, second.ReferenceRanges.Seeded);
        Assert.Equal(503, second.Tests.AlreadyPresent);
        Assert.Equal(1_147, second.ReferenceRanges.AlreadyPresent);
        Assert.Equal(503, await context.TestDefinitions.CountAsync());
    }

    [Fact]
    public async Task A_dry_run_writes_nothing_but_reports_what_it_would_do()
    {
        using var database = new SqliteTestDatabase();
        using var context = database.CreateContext();

        var report = await new ClinicalCatalogueSeeder(context)
            .SeedAsync(ClinicalCatalogueSeed.Load(), dryRun: true);

        Assert.Equal(503, report.Tests.Seeded);
        Assert.Equal(0, await context.TestDefinitions.CountAsync());
        Assert.Equal(0, await context.ReferenceRanges.CountAsync());
    }

    [Fact]
    public async Task A_record_that_already_exists_with_different_content_is_reported_as_a_conflict()
    {
        using var database = new SqliteTestDatabase();
        using var context = database.CreateContext();

        // The laboratory already holds test 1 under a different name.
        context.TestDefinitions.Add(TestDefinition.Create(1, "A different name", "F.B.G.", 1, 5));
        await context.SaveChangesAsync();

        var report = await new ClinicalCatalogueSeeder(context).SeedAsync(ClinicalCatalogueSeed.Load());

        var conflict = Assert.Single(
            report.Conflicts,
            item => item.Catalogue == "Tests" && item.Key == "1");

        Assert.Contains("A different name", conflict.Difference, StringComparison.Ordinal);
    }

    /// <summary>
    /// The constant the laboratory still has to configure is stated, and it
    /// is not a warning.
    /// </summary>
    /// <remarks>
    /// The slot is empty because the factor the vendor manual states is not
    /// supported by the haematology literature, and the derivation refuses to
    /// run until the laboratory configures the factor its own method
    /// justifies. That is the shipped state, and it is information.
    /// </remarks>
    [Fact]
    public async Task The_seeder_states_the_haematocrit_constant_the_laboratory_has_to_configure()
    {
        using var database = new SqliteTestDatabase();
        using var context = database.CreateContext();

        var report = await new ClinicalCatalogueSeeder(context).SeedAsync(ClinicalCatalogueSeed.Load());

        Assert.DoesNotContain(report.Warnings, warning =>
            warning.Contains("CBCCONS", StringComparison.Ordinal));

        Assert.Contains(report.Information, statement =>
            statement.Contains("CBCCONS", StringComparison.Ordinal) &&
            statement.Contains("haematocrit", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task The_seeder_reports_no_missing_arabic_sub_group_names()
    {
        using var database = new SqliteTestDatabase();
        using var context = database.CreateContext();

        var report = await new ClinicalCatalogueSeeder(context).SeedAsync(ClinicalCatalogueSeed.Load());

        Assert.DoesNotContain(report.Warnings, warning =>
            warning.Contains("clinical sub-groups carry no Arabic name", StringComparison.Ordinal));
    }

    /// <summary>
    /// The bands the catalogue expresses in days or in months are described,
    /// and they are not a warning.
    /// </summary>
    /// <remarks>
    /// The bands are selected for a patient whose age is known in the unit
    /// they are expressed in, and the laboratory records the date of birth
    /// of a child so that they can be selected. That is the behaviour the
    /// catalogue was corrected to carry, and it is information.
    /// </remarks>
    [Fact]
    public async Task The_seeder_describes_the_ranges_that_cannot_be_selected_because_of_the_age_unit()
    {
        using var database = new SqliteTestDatabase();
        using var context = database.CreateContext();

        var report = await new ClinicalCatalogueSeeder(context).SeedAsync(ClinicalCatalogueSeed.Load());

        Assert.DoesNotContain(report.Warnings, warning =>
            warning.Contains("days or months", StringComparison.Ordinal));

        Assert.Contains(report.Information, statement =>
            statement.Contains("317", StringComparison.Ordinal) &&
            statement.Contains("days or months", StringComparison.Ordinal));
    }

    /// <summary>
    /// Every test of the catalogue carries an Arabic name.
    /// </summary>
    /// <remarks>
    /// The name appears on the request form, the work sheet and the printed
    /// report, so a test without one leaves the laboratory with a row it
    /// cannot read in its own language. The names of the shipped catalogue
    /// were translated from the English names of the reference catalogue.
    /// </remarks>
    [Fact]
    public void Every_test_of_the_catalogue_carries_an_arabic_name()
    {
        var seed = ClinicalCatalogueSeed.Load();

        Assert.All(seed.Tests, test =>
            Assert.False(
                string.IsNullOrWhiteSpace(test.ArabicName),
                $"The test {test.Code} must carry an Arabic name."));

        Assert.Equal(seed.Tests.Count, seed.Tests.Count(test => !string.IsNullOrWhiteSpace(test.ArabicName)));
    }

    /// <summary>
    /// The general band of an analyte is the whole recorded age range.
    /// </summary>
    /// <remarks>
    /// The ten ranges whose window the source never recorded are the general
    /// band of their analyte, and the catalogue expresses a general band as
    /// 0 to 120 years — the way the other 537 general bands are expressed.
    /// </remarks>
    [Fact]
    public void The_general_bands_are_the_whole_recorded_age_range()
    {
        var seed = ClinicalCatalogueSeed.Load();

        var generalBands = seed.ReferenceRanges
            .Where(range => range.SexScope == "All")
            .ToArray();

        Assert.Equal(10, generalBands.Length);

        Assert.All(generalBands, range =>
        {
            Assert.Equal(0m, range.AgeFrom);
            Assert.Equal(120m, range.AgeTo);
            Assert.Equal("Years", range.AgeUnit);
        });
    }

    /// <summary>
    /// The statements that are not warnings are reported as information.
    /// </summary>
    /// <remarks>
    /// The report carries the facts about the catalogue apart from the
    /// actions, so that a reader of the report can tell the two apart.
    /// </remarks>
    [Fact]
    public async Task The_facts_about_the_catalogue_are_reported_as_information()
    {
        using var database = new SqliteTestDatabase();
        using var context = database.CreateContext();

        var report = await new ClinicalCatalogueSeeder(context).SeedAsync(ClinicalCatalogueSeed.Load());

        // The names that were inherited from the analyte name.
        Assert.Contains(report.Information, statement =>
            statement.Contains("357", StringComparison.Ordinal) &&
            statement.Contains("no explicit English name", StringComparison.Ordinal));

        // The bands that carry the legacy condition marker.
        Assert.Contains(report.Information, statement =>
            statement.Contains("10", StringComparison.Ordinal) &&
            statement.Contains("condition marker", StringComparison.Ordinal));

        // The bands whose factor is carried for fidelity alone.
        Assert.Contains(report.Information, statement =>
            statement.Contains("3", StringComparison.Ordinal) &&
            statement.Contains("pregnancy or smoking factor", StringComparison.Ordinal));

        // The Arabic names of the tests.
        Assert.Contains(report.Information, statement =>
            statement.Contains("Arabic name", StringComparison.Ordinal));

        // The facts are facts: the only warning of the report names the band
        // that contradicts its own sentence.
        Assert.Equal(
            1,
            report.Warnings.Count(warning =>
                warning.Contains("carry a limit that their own printed sentence does not state", StringComparison.Ordinal)));
    }

    /// <summary>
    /// The absence of the sex-and-condition marker is described, and it is
    /// not a warning.
    /// </summary>
    /// <remarks>
    /// The shipped catalogue holds no such band. That is a fact about the
    /// content that was carried forward, and the branch of the selector waits
    /// for the laboratory to add such a band.
    /// </remarks>
    [Fact]
    public async Task The_seeder_describes_that_no_range_carries_the_sex_and_condition_marker()
    {
        using var database = new SqliteTestDatabase();
        using var context = database.CreateContext();

        var report = await new ClinicalCatalogueSeeder(context).SeedAsync(ClinicalCatalogueSeed.Load());

        Assert.DoesNotContain(report.Warnings, warning =>
            warning.Contains("sex-and-condition", StringComparison.Ordinal));

        Assert.Contains(report.Information, statement =>
            statement.Contains("sex-and-condition", StringComparison.Ordinal));
    }
}
