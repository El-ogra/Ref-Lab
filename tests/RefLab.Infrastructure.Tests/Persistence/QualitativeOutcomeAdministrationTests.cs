using MediatR;
using Microsoft.EntityFrameworkCore;
using RefLab.Application.Abstractions;
using RefLab.Application.Features.Catalogue;
using RefLab.Domain.ClinicalKnowledge;
using RefLab.Domain.Enums;
using RefLab.Domain.Rules;
using RefLab.Domain.ValueObjects;
using RefLab.Infrastructure.Persistence.Seeding;

namespace RefLab.Infrastructure.Tests.Persistence;

/// <summary>
/// The administration surface of the qualitative outcome vocabulary, and the
/// rule that depends on it.
/// </summary>
/// <remarks>
/// <para>
/// The vocabulary of a qualitative test and the classification of a textual
/// result are two halves of one thing. The laboratory configures the wording
/// and the interpretation of every outcome of a test, and the classification of
/// a result reads the interpretation back — <b>for the test that was asked
/// about</b> and for no other. These tests write through the real Entity
/// Framework context, because the operation that maintains the vocabulary and
/// the rule that consumes it are only connected if the row really reaches the
/// database.
/// </para>
/// <para>
/// The application test project carries a fake context that cannot model the
/// entity state machine of Entity Framework Core, and a write proved against
/// that fake proves nothing about what the laboratory database holds.
/// </para>
/// </remarks>
public sealed class QualitativeOutcomeAdministrationTests
{
    [Fact]
    public async Task An_outcome_configured_through_the_operation_classifies_a_matching_textual_result_as_abnormal()
    {
        using var database = new SqliteTestDatabase();
        using var context = database.CreateContext();

        await AddTestAsync(context, 28, "Bence jones protein (Urine)");

        var handler = new ManageTestOutcomesHandler(
            (IAppDbContext)context,
            (IUnitOfWork)context,
            new FixedClock());

        await handler.Handle(
            new ManageTestOutcomesCommand(28, "Positive", OutcomeClassification.Abnormal, 1),
            CancellationToken.None);

        var outcomes = await context.TestOutcomes
            .Where(outcome => outcome.TestCode == 28)
            .ToArrayAsync();

        var classification = ResultClassificationPolicy.ClassifyQualitative(
            ResultValue.Create("Positive"),
            outcomes);

        Assert.Equal(ResultClassification.Abnormal, classification);
    }

    [Fact]
    public async Task The_wording_of_one_test_is_not_carried_into_the_classification_of_another()
    {
        // The same word means different things on different tests, and the
        // laboratory decides which is which.
        //
        // The two tests are configured in two databases on purpose. The
        // operation that maintains the vocabulary allocates the identifier of an
        // outcome from the outcomes of the test alone, while the identifier of
        // an outcome is the key of the whole table; two tests that hold no
        // outcome yet are therefore both given identifier 1, and the second of
        // them cannot be written. That defect belongs to the application layer
        // and is reported separately; this test is about the rule, not about
        // the allocation of the identifier.
        using var firstDatabase = new SqliteTestDatabase();
        using var firstContext = firstDatabase.CreateContext();

        await AddTestAsync(firstContext, 28, "Bence jones protein (Urine)");

        await new ManageTestOutcomesHandler(
                (IAppDbContext)firstContext,
                (IUnitOfWork)firstContext,
                new FixedClock())
            .Handle(
                new ManageTestOutcomesCommand(28, "Positive", OutcomeClassification.Abnormal, 1),
                CancellationToken.None);

        var forTest28 = await firstContext.TestOutcomes
            .Where(outcome => outcome.TestCode == 28)
            .ToArrayAsync();

        using var secondDatabase = new SqliteTestDatabase();
        using var secondContext = secondDatabase.CreateContext();

        await AddTestAsync(secondContext, 69, "Bilharzias Antigen (serum)");

        await new ManageTestOutcomesHandler(
                (IAppDbContext)secondContext,
                (IUnitOfWork)secondContext,
                new FixedClock())
            .Handle(
                new ManageTestOutcomesCommand(69, "Positive", OutcomeClassification.Normal, 1),
                CancellationToken.None);

        var forTest69 = await secondContext.TestOutcomes
            .Where(outcome => outcome.TestCode == 69)
            .ToArrayAsync();

        Assert.Equal(
            ResultClassification.Abnormal,
            ResultClassificationPolicy.ClassifyQualitative(ResultValue.Create("Positive"), forTest28));

        Assert.Equal(
            ResultClassification.Normal,
            ResultClassificationPolicy.ClassifyQualitative(ResultValue.Create("Positive"), forTest69));
    }

    [Fact]
    public async Task A_wording_the_laboratory_has_not_configured_is_reported_as_unclassified()
    {
        using var database = new SqliteTestDatabase();
        using var context = database.CreateContext();

        await AddTestAsync(context, 28, "Bence jones protein (Urine)");

        var handler = new ManageTestOutcomesHandler(
            (IAppDbContext)context,
            (IUnitOfWork)context,
            new FixedClock());

        await handler.Handle(
            new ManageTestOutcomesCommand(28, "Positive", OutcomeClassification.Abnormal, 1),
            CancellationToken.None);

        var outcomes = await context.TestOutcomes
            .Where(outcome => outcome.TestCode == 28)
            .ToArrayAsync();

        var classification = ResultClassificationPolicy.ClassifyQualitative(
            ResultValue.Create("Equivocal"),
            outcomes);

        Assert.Equal(ResultClassification.Unclassified, classification);
    }

    [Fact]
    public async Task The_vocabulary_the_operation_amends_is_the_vocabulary_the_rule_reads()
    {
        using var database = new SqliteTestDatabase();
        using var context = database.CreateContext();

        await AddTestAsync(context, 28, "Bence jones protein (Urine)");

        var handler = new ManageTestOutcomesHandler(
            (IAppDbContext)context,
            (IUnitOfWork)context,
            new FixedClock());

        var created = await handler.Handle(
            new ManageTestOutcomesCommand(28, "Positive", OutcomeClassification.Normal, 1),
            CancellationToken.None);

        Assert.Single(created.Outcomes);

        var outcomes = await context.TestOutcomes
            .Where(outcome => outcome.TestCode == 28)
            .ToArrayAsync();

        Assert.Equal(
            ResultClassification.Normal,
            ResultClassificationPolicy.ClassifyQualitative(ResultValue.Create("Positive"), outcomes));

        // The laboratory amends the interpretation of the wording it already
        // uses, and the rule follows the amendment.
        await handler.Handle(
            new ManageTestOutcomesCommand(28, "Positive", OutcomeClassification.Abnormal, 1),
            CancellationToken.None);

        var amended = await context.TestOutcomes
            .Where(outcome => outcome.TestCode == 28)
            .ToArrayAsync();

        Assert.Equal(
            ResultClassification.Abnormal,
            ResultClassificationPolicy.ClassifyQualitative(ResultValue.Create("Positive"), amended));
    }

    [Fact]
    public async Task An_outcome_the_laboratory_configures_never_takes_the_identifier_of_a_carried_one()
    {
        using var database = new SqliteTestDatabase();
        using var context = database.CreateContext();

        await new ClinicalCatalogueSeeder(context).SeedAsync(ClinicalCatalogueSeed.Load());

        var handler = new ManageTestOutcomesHandler(
            (IAppDbContext)context,
            (IUnitOfWork)context,
            new FixedClock());

        // The laboratory adds a wording the owner did not supply, to a test the
        // owner did supply. The operation allocates the identifier of the new
        // outcome from the outcomes the test already holds, so the carried
        // vocabulary has to leave room for it.
        await handler.Handle(
            new ManageTestOutcomesCommand(28, "Equivocal", OutcomeClassification.NeedsReview, 3),
            CancellationToken.None);

        var outcomes = await context.TestOutcomes
            .Where(outcome => outcome.TestCode == 28)
            .OrderBy(outcome => outcome.DisplayOrder)
            .ToArrayAsync();

        Assert.Equal(4, outcomes.Length);
        Assert.Equal("Equivocal", outcomes[3].OutcomeText);

        // The laboratory configures a test the owner did not supply at all.
        await AddTestAsync(context, 9_999, "A test the owner did not supply");

        await handler.Handle(
            new ManageTestOutcomesCommand(9_999, "Positive", OutcomeClassification.Abnormal, 1),
            CancellationToken.None);

        var identifiers = await context.TestOutcomes.Select(outcome => outcome.Id).ToArrayAsync();

        Assert.Equal(identifiers.Length, identifiers.Distinct().Count());
    }

    private static async Task AddTestAsync(
        RefLab.Infrastructure.Persistence.RefLabDbContext context,
        int code,
        string name)
    {
        context.TestDefinitions.Add(TestDefinition.Create(code, name, name, 1, code));
        await context.SaveChangesAsync();
    }

    /// <summary>
    /// A clock that stands still, so that a recorded moment is the same in
    /// every run.
    /// </summary>
    private sealed class FixedClock : IClock
    {
        /// <inheritdoc />
        public DateTimeOffset UtcNow => new(2026, 12, 10, 0, 0, 0, TimeSpan.Zero);
    }
}
