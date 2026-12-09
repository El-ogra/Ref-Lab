using RefLab.Domain.ClinicalKnowledge;
using RefLab.Domain.Enums;
using RefLab.Domain.Rules;
using RefLab.Domain.ValueObjects;

namespace RefLab.Domain.Tests.ClinicalKnowledge;

/// <summary>
/// The interpretation of a textual result belongs to the outcome the
/// laboratory configured for the test, and never to the word itself.
/// </summary>
/// <remarks>
/// <para>
/// A positive hepatitis marker and a positive pregnancy test are both written
/// "Positive", and they are not the same thing clinically. The outcome
/// vocabulary is the laboratory's own, and the lookup is made against the
/// outcomes of the test that was asked about.
/// </para>
/// </remarks>
public sealed class TestOutcomeTests
{
    [Fact]
    public void An_outcome_starts_unclassified()
    {
        var outcome = TestOutcome.Create(1, 10, "Positive");

        Assert.Equal(OutcomeClassification.Unclassified, outcome.Classification);
        Assert.Equal(CatalogueReviewState.Unreviewed, outcome.ReviewState);
        Assert.Equal(CatalogueDataOrigin.Configured, outcome.Origin);
        Assert.Equal("Positive", outcome.OutcomeText);
        Assert.Equal(10, outcome.TestCode);
        Assert.True(outcome.IsActive);
    }

    [Fact]
    public void The_same_wording_carries_a_different_interpretation_on_a_different_test()
    {
        // "Positive" is abnormal on the hepatitis test and unremarkable on the
        // pregnancy test. The laboratory decides, the product does not.
        var hepatitis = TestOutcome.Create(1, 10, "Positive", OutcomeClassification.Abnormal);
        var pregnancy = TestOutcome.Create(2, 20, "Positive", OutcomeClassification.Normal);

        Assert.Equal(ResultClassification.Abnormal, Classify("Positive", hepatitis));
        Assert.Equal(ResultClassification.Normal, Classify("Positive", pregnancy));
    }

    [Fact]
    public void The_lookup_uses_the_outcomes_of_the_test_that_was_asked_about()
    {
        var hepatitis = TestOutcome.Create(1, 10, "Positive", OutcomeClassification.Abnormal);
        var pregnancy = TestOutcome.Create(2, 20, "Positive", OutcomeClassification.Normal);

        // The outcomes of the pregnancy test are the ones handed to the
        // classification, so the pregnancy interpretation is the one applied.
        Assert.Equal(ResultClassification.Normal, Classify("Positive", pregnancy));
        Assert.Equal(ResultClassification.Abnormal, Classify("Positive", hepatitis));
    }

    [Fact]
    public void The_wording_never_decides_the_interpretation()
    {
        // "Negative" is not automatically normal, and "Positive" is not
        // automatically abnormal.
        var negative = TestOutcome.Create(3, 30, "Negative", OutcomeClassification.Abnormal);
        var positive = TestOutcome.Create(4, 40, "Positive", OutcomeClassification.Normal);

        Assert.Equal(ResultClassification.Abnormal, Classify("Negative", negative));
        Assert.NotEqual(ResultClassification.Normal, Classify("Negative", negative));

        Assert.Equal(ResultClassification.Normal, Classify("Positive", positive));
        Assert.NotEqual(ResultClassification.Abnormal, Classify("Positive", positive));
    }

    [Fact]
    public void An_outcome_the_laboratory_did_not_configure_is_unclassified()
    {
        var configured = TestOutcome.Create(5, 50, "Positive", OutcomeClassification.Abnormal);

        Assert.Equal(ResultClassification.Unclassified, Classify("Equivocal", configured));
        Assert.Equal(ResultClassification.Unclassified, Classify("Positive"));
        Assert.Equal(ResultClassification.Unclassified, ResultClassificationPolicy.ClassifyQualitative(null, new[] { configured }));
    }

    [Fact]
    public void An_invalid_outcome_is_an_invalid_state_and_not_a_negative_result()
    {
        var invalid = TestOutcome.Create(6, 60, "Invalid", OutcomeClassification.Invalid);

        Assert.Equal(ResultClassification.Invalid, Classify("Invalid", invalid));
        Assert.NotEqual(ResultClassification.Normal, Classify("Invalid", invalid));

        // A run that did not perform is invalid, whatever the wording is.
        var negativeButInvalid = TestOutcome.Create(7, 60, "Negative", OutcomeClassification.Invalid);

        Assert.Equal(ResultClassification.Invalid, Classify("Negative", negativeButInvalid));
        Assert.NotEqual(ResultClassification.Normal, Classify("Negative", negativeButInvalid));
    }

    [Fact]
    public void The_laboratory_changes_the_interpretation_and_approves_the_outcome()
    {
        var outcome = TestOutcome.Create(8, 70, "Reactive");

        outcome.SetClassification(OutcomeClassification.NeedsReview);
        outcome.Approve(new DateTimeOffset(2026, 3, 1, 9, 0, 0, TimeSpan.Zero), "Laboratory manager");

        Assert.Equal(ResultClassification.NeedsReview, Classify("Reactive", outcome));
        Assert.Equal(CatalogueReviewState.Approved, outcome.ReviewState);
    }

    private static ResultClassification Classify(string text, params TestOutcome[] outcomes) =>
        ResultClassificationPolicy.ClassifyQualitative(ResultValue.Create(text), outcomes);
}
