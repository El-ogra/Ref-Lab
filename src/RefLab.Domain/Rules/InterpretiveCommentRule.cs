using RefLab.Domain.ClinicalKnowledge;
using RefLab.Domain.Enums;

namespace RefLab.Domain.Rules;

/// <summary>
/// The automatic interpretive comment of a qualitative result.
/// </summary>
/// <remarks>
/// <para>
/// The reference system prints an automatic interpretation under the result of
/// a qualitative test: the wording the laboratory assigned to the outcome that
/// was entered.
/// </para>
/// <para>
/// The rule is built <b>on top of</b> the outcome vocabulary the laboratory
/// already maintains. It is not a second, parallel mechanism: the text of the
/// interpretation is the wording of the outcome, and the outcome is looked up
/// among the outcomes of the test that was asked about.
/// </para>
/// </remarks>
public static class InterpretiveCommentRule
{
    /// <summary>
    /// The interpretive comment of a classification.
    /// </summary>
    /// <param name="classification">
    /// The interpretation the laboratory assigned to the entered result.
    /// </param>
    /// <param name="outcomes">
    /// The outcomes the laboratory configured for the test.
    /// </param>
    /// <returns>
    /// The wording of the outcome that carries the interpretation, or
    /// <see langword="null"/> when the laboratory configured no outcome for
    /// that interpretation.
    /// </returns>
    public static string? Interpret(
        OutcomeClassification? classification,
        IEnumerable<TestOutcome> outcomes)
    {
        ArgumentNullException.ThrowIfNull(outcomes);

        if (classification is null)
        {
            return null;
        }

        var wanted = classification.Value;

        return outcomes
            .Where(outcome => outcome.IsActive && outcome.Classification == wanted)
            .OrderBy(outcome => outcome.DisplayOrder)
            .Select(outcome => outcome.OutcomeText)
            .FirstOrDefault();
    }
}
