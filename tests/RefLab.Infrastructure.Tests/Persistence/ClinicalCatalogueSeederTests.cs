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
        Assert.Equal(70, seed.Units.Count);
        Assert.Equal(167, seed.Conversions.Count);
        Assert.Equal(650, seed.Abbreviations.Count);
        Assert.Equal(2, seed.Constants.Count);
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
        Assert.Equal(70, report.Units.Seeded);
        Assert.Equal(167, report.Conversions.Seeded);
        Assert.Equal(650, report.Abbreviations.Seeded);
        Assert.Equal(2, report.Constants.Seeded);

        Assert.Equal(503, await context.TestDefinitions.CountAsync());
        Assert.Equal(1_147, await context.ReferenceRanges.CountAsync());
        Assert.Equal(48, await context.ClinicalSubGroups.CountAsync());
        Assert.Equal(70, await context.TestUnits.CountAsync());
        Assert.Equal(650, await context.Abbreviations.CountAsync());
        Assert.Equal(2, await context.ClinicalConstants.CountAsync());
        Assert.Equal(167, await context.ConversionFactors.CountAsync());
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
