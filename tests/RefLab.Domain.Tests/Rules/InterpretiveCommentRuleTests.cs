using RefLab.Domain.ClinicalKnowledge;
using RefLab.Domain.Enums;
using RefLab.Domain.Rules;

namespace RefLab.Domain.Tests.Rules;

/// <summary>
/// The automatic interpretive comment.
/// </summary>
public sealed class InterpretiveCommentRuleTests
{
    [Fact]
    public void The_wording_of_the_outcome_is_the_interpretation()
    {
        var outcomes = new[]
        {
            TestOutcome.Create(1, 56, "Positive", OutcomeClassification.Abnormal, 1),
            TestOutcome.Create(2, 56, "Negative", OutcomeClassification.Normal, 2),
        };

        var comment = InterpretiveCommentRule.Interpret(OutcomeClassification.Abnormal, outcomes);

        Assert.Equal("Positive", comment);
    }

    [Fact]
    public void A_result_the_laboratory_configured_no_outcome_for_has_no_interpretation()
    {
        var outcomes = new[]
        {
            TestOutcome.Create(1, 56, "Positive", OutcomeClassification.Abnormal, 1),
        };

        Assert.Null(InterpretiveCommentRule.Interpret(OutcomeClassification.Critical, outcomes));
    }

    [Fact]
    public void A_withdrawn_outcome_is_not_offered()
    {
        var outcome = TestOutcome.Create(1, 56, "Positive", OutcomeClassification.Abnormal, 1);
        outcome.Withdraw();

        Assert.Null(InterpretiveCommentRule.Interpret(OutcomeClassification.Abnormal, new[] { outcome }));
    }
}
