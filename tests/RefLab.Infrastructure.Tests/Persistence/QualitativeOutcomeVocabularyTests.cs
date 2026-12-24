using Microsoft.EntityFrameworkCore;
using RefLab.Domain.ClinicalKnowledge;
using RefLab.Domain.Enums;
using RefLab.Infrastructure.Persistence.Seeding;

namespace RefLab.Infrastructure.Tests.Persistence;

/// <summary>
/// The qualitative outcome vocabulary the project owner supplied for decision
/// DEC-21.10 (option OPT-B), and the way the seeder carries it forward.
/// </summary>
/// <remarks>
/// <para>
/// The vocabulary of a qualitative test is clinical content: the wording of the
/// answer and the meaning the laboratory assigns to it belong to the laboratory
/// that runs the test. The owner supplied this mapping, and these tests pin the
/// content as it was supplied, prove that the seeder writes it exactly once,
/// prove that a row it cannot carry is reported rather than approximated, and
/// prove that a row the laboratory already holds is left alone.
/// </para>
/// <para>
/// The vocabulary is the one the classification of a textual result depends
/// on: <see cref="RefLab.Domain.Rules.ResultClassificationPolicy.ClassifyQualitative"/>
/// looks the outcome up among the outcomes of the test that was asked about.
/// </para>
/// </remarks>
public sealed class QualitativeOutcomeVocabularyTests
{
    [Fact]
    public void The_seed_carries_the_owner_supplied_vocabulary()
    {
        var seed = ClinicalCatalogueSeed.Load();

        Assert.Equal(63, seed.Outcomes.Select(outcome => outcome.TestCode).Distinct().Count());
        Assert.Equal(189, seed.Outcomes.Count);
    }

    [Fact]
    public void The_seed_states_the_decision_the_vocabulary_rests_on()
    {
        var seed = ClinicalCatalogueSeed.Load();

        Assert.NotNull(seed.OutcomeVocabulary);
        Assert.Contains("DEC-21.10", seed.OutcomeVocabulary!.Decision, StringComparison.Ordinal);
        Assert.Contains("OPT-B", seed.OutcomeVocabulary.Decision, StringComparison.Ordinal);
    }

    [Fact]
    public void Every_carried_outcome_names_a_test_of_the_catalogue()
    {
        var seed = ClinicalCatalogueSeed.Load();

        var catalogueCodes = seed.Tests.Select(test => test.Code).ToHashSet();

        Assert.All(seed.Outcomes, outcome =>
            Assert.Contains(outcome.TestCode, catalogueCodes));
    }

    [Fact]
    public void The_carried_classifications_are_the_four_the_owner_used()
    {
        var seed = ClinicalCatalogueSeed.Load();

        var classifications = seed.Outcomes
            .Select(outcome => outcome.Classification)
            .Distinct()
            .OrderBy(classification => classification, StringComparer.Ordinal)
            .ToArray();

        Assert.Equal(
            new[] { "Abnormal", "Invalid", "NeedsReview", "Normal" },
            classifications);
    }

    [Fact]
    public async Task Seeding_writes_the_whole_vocabulary()
    {
        using var database = new SqliteTestDatabase();
        using var context = database.CreateContext();

        var report = await new ClinicalCatalogueSeeder(context).SeedAsync(ClinicalCatalogueSeed.Load());

        Assert.Equal(189, report.Outcomes.Seeded);
        Assert.Equal(0, report.Outcomes.Rejected);
        Assert.Equal(189, report.Outcomes.Eligible);

        Assert.Equal(189, await context.TestOutcomes.CountAsync());
    }

    [Fact]
    public async Task A_carried_outcome_is_recorded_as_imported_and_as_approved_by_the_owner()
    {
        using var database = new SqliteTestDatabase();
        using var context = database.CreateContext();

        await new ClinicalCatalogueSeeder(context).SeedAsync(ClinicalCatalogueSeed.Load());

        var carried = await context.TestOutcomes
            .SingleAsync(outcome => outcome.TestCode == 28 && outcome.OutcomeText == "Positive");

        Assert.Equal(CatalogueDataOrigin.Imported, carried.Origin);
        Assert.Equal(CatalogueReviewState.Approved, carried.ReviewState);
        Assert.Equal(
            new DateTimeOffset(2026, 12, 10, 0, 0, 0, TimeSpan.Zero),
            carried.ApprovedAt);
        Assert.Equal("Project owner (DEC-21.10 / OPT-B)", carried.ApprovedBy);
    }

    [Fact]
    public async Task The_vocabulary_is_carried_forward_with_the_wording_and_the_interpretation_the_owner_gave_it()
    {
        using var database = new SqliteTestDatabase();
        using var context = database.CreateContext();

        await new ClinicalCatalogueSeeder(context).SeedAsync(ClinicalCatalogueSeed.Load());

        var outcomes = await context.TestOutcomes
            .Where(outcome => outcome.TestCode == 28)
            .OrderBy(outcome => outcome.DisplayOrder)
            .ToArrayAsync();

        Assert.Equal(3, outcomes.Length);
        Assert.Equal("Negative", outcomes[0].OutcomeText);
        Assert.Equal(OutcomeClassification.Normal, outcomes[0].Classification);
        Assert.Equal("Positive", outcomes[1].OutcomeText);
        Assert.Equal(OutcomeClassification.Abnormal, outcomes[1].Classification);
        Assert.Equal("Invalid", outcomes[2].OutcomeText);
        Assert.Equal(OutcomeClassification.Invalid, outcomes[2].Classification);
    }

    [Fact]
    public async Task Seeding_twice_changes_nothing()
    {
        using var database = new SqliteTestDatabase();
        using var context = database.CreateContext();

        var seeder = new ClinicalCatalogueSeeder(context);

        await seeder.SeedAsync(ClinicalCatalogueSeed.Load());
        var second = await seeder.SeedAsync(ClinicalCatalogueSeed.Load());

        Assert.Equal(0, second.Outcomes.Seeded);
        Assert.Equal(189, second.Outcomes.AlreadyPresent);
        Assert.Equal(189, await context.TestOutcomes.CountAsync());
    }

    [Fact]
    public async Task A_dry_run_writes_no_outcome_but_reports_what_it_would_do()
    {
        using var database = new SqliteTestDatabase();
        using var context = database.CreateContext();

        var report = await new ClinicalCatalogueSeeder(context)
            .SeedAsync(ClinicalCatalogueSeed.Load(), dryRun: true);

        Assert.Equal(189, report.Outcomes.Seeded);
        Assert.Equal(0, await context.TestOutcomes.CountAsync());
        Assert.Empty(context.ChangeTracker.Entries());
    }

    [Fact]
    public async Task An_outcome_the_laboratory_already_holds_is_left_alone()
    {
        using var database = new SqliteTestDatabase();
        using var context = database.CreateContext();

        var held = TestOutcome.Create(1, 28, "Positive", OutcomeClassification.Normal, 1);
        held.Approve(new DateTimeOffset(2026, 1, 2, 0, 0, 0, TimeSpan.Zero), "The laboratory");

        context.TestOutcomes.Add(held);
        await context.SaveChangesAsync();

        var report = await new ClinicalCatalogueSeeder(context).SeedAsync(ClinicalCatalogueSeed.Load());

        Assert.Equal(1, report.Outcomes.AlreadyPresent);
        Assert.Equal(188, report.Outcomes.Seeded);

        var after = await context.TestOutcomes
            .SingleAsync(outcome => outcome.TestCode == 28 && outcome.OutcomeText == "Positive");

        // The laboratory's own interpretation is not overwritten by the
        // carried one; the difference is reported as a conflict instead.
        Assert.Equal(OutcomeClassification.Normal, after.Classification);
        Assert.Equal("The laboratory", after.ApprovedBy);

        var conflict = Assert.Single(
            report.Conflicts,
            item => item.Catalogue == "Test outcomes" && item.Key == "28: Positive");

        Assert.Contains("Classification", conflict.Fields);
    }

    [Fact]
    public async Task An_outcome_that_names_no_catalogue_test_is_rejected_and_named()
    {
        using var database = new SqliteTestDatabase();
        using var context = database.CreateContext();

        var seed = ClinicalCatalogueSeed.Load();

        var refused = seed with
        {
            Outcomes = seed.Outcomes
                .Append(new SeedOutcome(999_999, "A test the catalogue does not contain", "Positive", "Normal", 0))
                .ToArray(),
        };

        var report = await new ClinicalCatalogueSeeder(context).SeedAsync(refused);

        Assert.Equal(190, report.Outcomes.Received);
        Assert.Equal(1, report.Outcomes.Rejected);
        Assert.Equal(189, report.Outcomes.Seeded);

        Assert.Contains(report.Rejections, rejection =>
            rejection.Catalogue == "Test outcomes" &&
            rejection.Key == "999999: Positive" &&
            rejection.Reason.Contains("no test", StringComparison.OrdinalIgnoreCase));

        Assert.Equal(0, await context.TestOutcomes
            .CountAsync(outcome => outcome.TestCode == 999_999));
    }

    [Fact]
    public async Task A_classification_the_vocabulary_does_not_know_is_rejected_and_named()
    {
        using var database = new SqliteTestDatabase();
        using var context = database.CreateContext();

        var seed = ClinicalCatalogueSeed.Load();

        var refused = seed with
        {
            Outcomes = seed.Outcomes
                .Append(new SeedOutcome(28, "Bence jones protein (Urine)", "Doubtful", "Doubtful", 3))
                .ToArray(),
        };

        var report = await new ClinicalCatalogueSeeder(context).SeedAsync(refused);

        Assert.Equal(1, report.Outcomes.Rejected);

        Assert.Contains(report.Rejections, rejection =>
            rejection.Catalogue == "Test outcomes" &&
            rejection.Key == "28: Doubtful" &&
            rejection.Reason.Contains("Doubtful", StringComparison.Ordinal));

        Assert.Equal(0, await context.TestOutcomes
            .CountAsync(outcome => outcome.OutcomeText == "Doubtful"));
    }

    [Fact]
    public async Task A_key_the_carried_content_holds_twice_is_refused_rather_than_written_twice()
    {
        using var database = new SqliteTestDatabase();
        using var context = database.CreateContext();

        var seed = ClinicalCatalogueSeed.Load();

        var refused = seed with
        {
            Outcomes = seed.Outcomes
                .Append(new SeedOutcome(28, "Bence jones protein (Urine)", "Positive", "Abnormal", 3))
                .ToArray(),
        };

        var report = await new ClinicalCatalogueSeeder(context).SeedAsync(refused);

        Assert.Equal(1, report.Outcomes.Rejected);
        Assert.Equal(189, report.Outcomes.Seeded);

        Assert.Contains(report.Rejections, rejection =>
            rejection.Catalogue == "Test outcomes" &&
            rejection.Reason.Contains("more than once", StringComparison.Ordinal));

        Assert.Equal(3, await context.TestOutcomes
            .CountAsync(outcome => outcome.TestCode == 28));
    }

    [Fact]
    public async Task Every_received_outcome_is_accounted_for()
    {
        using var database = new SqliteTestDatabase();
        using var context = database.CreateContext();

        var report = await new ClinicalCatalogueSeeder(context).SeedAsync(ClinicalCatalogueSeed.Load());

        Assert.Equal(
            report.Outcomes.Seeded + report.Outcomes.AlreadyPresent + report.Outcomes.Rejected,
            report.Outcomes.Received);
        Assert.Equal(report.Outcomes.Received - report.Outcomes.Rejected, report.Outcomes.Eligible);
    }

    [Fact]
    public void No_withheld_mapping_is_carried_forward()
    {
        var seed = ClinicalCatalogueSeed.Load();

        var names = seed.Outcomes.Select(outcome => outcome.TestName).ToHashSet(StringComparer.Ordinal);
        var codes = seed.Outcomes.Select(outcome => outcome.TestCode).ToHashSet();

        // The owner supplied twenty further mappings that are marked as
        // requiring laboratory or medical validation and that carry no
        // production test code, and nine tests that the owner excluded as
        // ambiguous. None of them is carried forward, and none of them may be
        // approximated: the laboratory has to name the test and confirm the
        // wording before the vocabulary can say anything about it.
        var withheld = new[]
        {
            "Rubella IgM",
            "Rubella IgG",
            "CMV IgM",
            "CMV IgG",
            "ANA",
            "Anti-CCP",
            "ASO",
            "Malaria antigen",
            "Rapid Strep Antigen",
            "Stool Ova & Parasites",
            "Urine Bilirubin",
            "Urine Blood",
            "Urine Glucose",
            "Urine Ketones",
            "Urine Leukocyte Esterase",
            "Urine Nitrite",
            "Urine Protein",
            "Urine Urobilinogen",
            "VZV IgG",
            "VZV IgM",
            "Stone calculus",
            "Ambeic antibody",
            "(titre)",
            "(In blood)",
            "Sickle cell",
            "(Hepatitis C Viral RNA Genotype)",
            "(APA)",
            "Brucella A",
            "Brucella M",
        };

        Assert.All(withheld, name =>
            Assert.DoesNotContain(name, names));

        // The nine excluded tests carry a production test code, and the
        // vocabulary of those codes must be empty of the owner's content.
        var excludedCodes = new[] { 29, 83, 84, 375, 432, 454, 532, 570, 571 };

        Assert.All(excludedCodes, code =>
            Assert.DoesNotContain(code, codes));
    }

    /// <summary>
    /// The report carries where the vocabulary came from.
    /// </summary>
    /// <remarks>
    /// The vocabulary of the owner was carried forward and written. That is a
    /// successful operation and not something the laboratory has to look at,
    /// so the report carries its provenance beside the counts rather than
    /// reporting it as a warning.
    /// </remarks>
    [Fact]
    public async Task The_seeder_reports_where_the_vocabulary_came_from()
    {
        using var database = new SqliteTestDatabase();
        using var context = database.CreateContext();

        var report = await new ClinicalCatalogueSeeder(context).SeedAsync(ClinicalCatalogueSeed.Load());

        Assert.NotNull(report.OutcomeVocabulary);
        Assert.Contains("DEC-21.10", report.OutcomeVocabulary!.Decision, StringComparison.Ordinal);
        Assert.Contains(
            "project owner",
            report.OutcomeVocabulary!.Source,
            StringComparison.OrdinalIgnoreCase);

        // The vocabulary was carried and written, so it is not reported as a
        // warning.
        Assert.Equal(189, report.Outcomes.Seeded);
        Assert.DoesNotContain(report.Warnings, warning =>
            warning.Contains("189", StringComparison.Ordinal) &&
            warning.Contains("project owner", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task The_identifiers_the_vocabulary_uses_leave_room_for_the_ones_the_laboratory_allocates()
    {
        using var database = new SqliteTestDatabase();
        using var context = database.CreateContext();

        await new ClinicalCatalogueSeeder(context).SeedAsync(ClinicalCatalogueSeed.Load());

        var identifiers = await context.TestOutcomes.Select(outcome => outcome.Id).ToArrayAsync();

        // The laboratory allocates the identifier of a new outcome from the
        // outcomes the test already holds, and from one for a test that has
        // none. The carried vocabulary therefore starts above the identifiers
        // the laboratory allocates from nothing.
        Assert.All(identifiers, identifier =>
            Assert.True(identifier > 1, "A carried outcome must not take an identifier the laboratory allocates."));

        // The blocks of two tests are separated, so that an outcome the
        // laboratory adds to one test does not take the identifier of an
        // outcome of another test.
        var byTest = await context.TestOutcomes
            .Select(outcome => new { outcome.TestCode, outcome.Id })
            .ToArrayAsync();

        var blocks = byTest
            .GroupBy(row => row.TestCode)
            .Select(group => group.Max(row => row.Id) - group.Min(row => row.Id))
            .ToArray();

        Assert.All(blocks, span =>
            Assert.True(span < 100, "The outcomes of one test must not reach the block of the next test."));
    }
}
