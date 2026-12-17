using RefLab.Domain.Exceptions;
using RefLab.Domain.Rules;

namespace RefLab.Domain.Tests.Rules;

/// <summary>
/// The closed grammar of the correction expression.
/// </summary>
public sealed class CorrectionExpressionTests
{
    [Fact]
    public void A_literal_is_evaluated()
    {
        var value = CorrectionExpression.Evaluate("1.25", new Dictionary<string, decimal>());

        Assert.Equal(1.25m, value);
    }

    [Fact]
    public void A_parameter_is_evaluated()
    {
        var value = CorrectionExpression.Evaluate(
            "value * 2",
            new Dictionary<string, decimal> { ["value"] = 21m });

        Assert.Equal(42m, value);
    }

    [Fact]
    public void An_expression_with_several_parameters_is_evaluated()
    {
        var value = CorrectionExpression.Evaluate(
            "(a + b) / c",
            new Dictionary<string, decimal> { ["a"] = 10m, ["b"] = 20m, ["c"] = 5m });

        Assert.Equal(6m, value);
    }

    [Fact]
    public void An_expression_that_refers_to_an_unknown_parameter_is_refused()
    {
        Assert.Throws<InvalidPatientOrderException>(() =>
            CorrectionExpression.Evaluate("missing + 1", new Dictionary<string, decimal>()));
    }

    [Fact]
    public void An_expression_that_is_not_a_number_is_refused()
    {
        Assert.Throws<InvalidPatientOrderException>(() =>
            CorrectionExpression.Evaluate("2 + System.IO.File", new Dictionary<string, decimal>()));
    }

    [Fact]
    public void An_expression_that_divides_by_zero_is_refused()
    {
        Assert.Throws<InvalidPatientOrderException>(() =>
            CorrectionExpression.Evaluate("1 / 0", new Dictionary<string, decimal>()));
    }

    [Fact]
    public void An_unbalanced_parenthesis_is_refused()
    {
        Assert.Throws<InvalidPatientOrderException>(() =>
            CorrectionExpression.Evaluate("(1 + 2", new Dictionary<string, decimal>()));
    }
}
