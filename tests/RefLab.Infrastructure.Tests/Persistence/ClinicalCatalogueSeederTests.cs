using Microsoft.EntityFrameworkCore;
using RefLab.Domain.ClinicalKnowledge;
using RefLab.Domain.Enums;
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
        Assert.Equal(1_152, seed.ReferenceRanges.Count);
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
    /// The ranges the catalogue carries with no age unit are named.
    /// </summary>
    /// <remarks>
    /// Ten ranges of the catalogue carry the age window the source never
    /// recorded, and no unit at all: they match no patient, and the
    /// laboratory has to say what their window means. The report names them,
    /// so that the laboratory can act on them without a developer.
    /// </remarks>
    [Fact]
    public async Task The_ranges_that_carry_no_age_unit_are_named()
    {
        using var database = new SqliteTestDatabase();
        using var context = database.CreateContext();

        var report = await new ClinicalCatalogueSeeder(context).SeedAsync(ClinicalCatalogueSeed.Load());

        Assert.Contains(report.Warnings, warning =>
            warning.Contains("age window the source never recorded", StringComparison.Ordinal) &&
            warning.Contains("F.B.G.", StringComparison.Ordinal) &&
            warning.Contains("H pylori  IgG (Serum)", StringComparison.Ordinal) &&
            warning.Contains("Albumin/creatinine ratio", StringComparison.Ordinal));

        // The ten ranges are carried forward with no unit, and they are
        // written: they are inert, not refused.
        Assert.Equal(1_147, report.ReferenceRanges.Seeded);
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

    [Fact]
    public async Task The_five_ranges_that_name_no_catalogue_test_are_rejected_and_named()
    {
        using var database = new SqliteTestDatabase();
        using var context = database.CreateContext();

        var report = await new ClinicalCatalogueSeeder(context).SeedAsync(ClinicalCatalogueSeed.Load());

        Assert.Equal(5, report.ReferenceRanges.Rejected);
        Assert.Equal(1_147, report.ReferenceRanges.Eligible);

        Assert.Contains(report.Warnings, warning =>
            warning.Contains("151", StringComparison.Ordinal) &&
            warning.Contains("887", StringComparison.Ordinal));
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

    [Fact]
    public async Task The_seeder_reports_the_haematocrit_constant_discrepancy()
    {
        using var database = new SqliteTestDatabase();
        using var context = database.CreateContext();

        var report = await new ClinicalCatalogueSeeder(context).SeedAsync(ClinicalCatalogueSeed.Load());

        Assert.Contains(report.Warnings, warning =>
            warning.Contains("CBCCONS", StringComparison.Ordinal) &&
            warning.Contains("haematocrit", StringComparison.OrdinalIgnoreCase));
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

    [Fact]
    public async Task The_seeder_reports_the_ranges_that_cannot_be_selected_because_of_the_age_unit()
    {
        using var database = new SqliteTestDatabase();
        using var context = database.CreateContext();

        var report = await new ClinicalCatalogueSeeder(context).SeedAsync(ClinicalCatalogueSeed.Load());

        Assert.Contains(report.Warnings, warning =>
            warning.Contains("317", StringComparison.Ordinal) &&
            warning.Contains("days or months", StringComparison.Ordinal));
    }

    [Fact]
    public async Task The_seeder_reports_that_no_range_carries_the_sex_and_condition_marker()
    {
        using var database = new SqliteTestDatabase();
        using var context = database.CreateContext();

        var report = await new ClinicalCatalogueSeeder(context).SeedAsync(ClinicalCatalogueSeed.Load());

        Assert.Contains(report.Warnings, warning =>
            warning.Contains("sex-and-condition", StringComparison.Ordinal));
    }
}
