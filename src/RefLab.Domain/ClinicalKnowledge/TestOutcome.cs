using RefLab.Domain.Enums;
using RefLab.Domain.Exceptions;

namespace RefLab.Domain.ClinicalKnowledge;

/// <summary>
/// One outcome of a qualitative test, and the interpretation the laboratory
/// assigns to it.
/// </summary>
/// <remarks>
/// <para>
/// A qualitative test answers in words rather than in numbers: Positive,
/// Negative, Reactive, Equivocal, Invalid. The wording of the answer is the
/// laboratory's, and so is the meaning of it. The same word means different
/// things on different tests, which is why the interpretation is held against
/// the outcome of <b>that</b> test and is looked up among the outcomes of the
/// test that was asked about.
/// </para>
/// <para>
/// The product never decides what a word means. An outcome that the laboratory
/// has not configured is unclassified, and an unclassified result is reported
/// as the value that was entered and nothing more.
/// </para>
/// </remarks>
public sealed class TestOutcome
{
    private TestOutcome()
    {
    }

    /// <summary>The identifier of the outcome.</summary>
    public int Id { get; private set; }

    /// <summary>The test the outcome belongs to.</summary>
    public int TestCode { get; private set; }

    /// <summary>The wording of the outcome, exactly as the laboratory writes it.</summary>
    public string OutcomeText { get; private set; } = string.Empty;

    /// <summary>The interpretation the laboratory assigns to the outcome.</summary>
    public OutcomeClassification Classification { get; private set; } = OutcomeClassification.Unclassified;

    /// <summary>The order the outcome is offered in.</summary>
    public int DisplayOrder { get; private set; }

    /// <summary>Whether the outcome is offered to the operator.</summary>
    public bool IsActive { get; private set; } = true;

    /// <summary>How far the outcome has been through the laboratory's review.</summary>
    public CatalogueReviewState ReviewState { get; private set; } = CatalogueReviewState.Unreviewed;

    /// <summary>Where the outcome came from.</summary>
    public CatalogueDataOrigin Origin { get; private set; } = CatalogueDataOrigin.Configured;

    /// <summary>When the laboratory approved the outcome, when it did.</summary>
    public DateTimeOffset? ApprovedAt { get; private set; }

    /// <summary>Who approved the outcome, when somebody did.</summary>
    public string? ApprovedBy { get; private set; }

    /// <summary>Creates an outcome.</summary>
    /// <param name="id">The identifier of the outcome.</param>
    /// <param name="testCode">The test the outcome belongs to.</param>
    /// <param name="outcomeText">The wording of the outcome.</param>
    /// <param name="classification">The interpretation the laboratory assigns.</param>
    /// <param name="displayOrder">The order the outcome is offered in.</param>
    /// <exception cref="InvalidTestDefinitionException">
    /// The test code is not positive, or the wording of the outcome is empty.
    /// </exception>
    public static TestOutcome Create(
        int id,
        int testCode,
        string outcomeText,
        OutcomeClassification classification = OutcomeClassification.Unclassified,
        int displayOrder = 0)
    {
        if (id <= 0)
        {
            throw new InvalidTestDefinitionException("A test outcome identifier must be a positive integer.");
        }

        if (testCode <= 0)
        {
            throw new InvalidTestDefinitionException("A test outcome must reference a positive test code.");
        }

        if (string.IsNullOrWhiteSpace(outcomeText))
        {
            throw new InvalidTestDefinitionException("A test outcome must carry the wording it is entered under.");
        }

        return new TestOutcome
        {
            Id = id,
            TestCode = testCode,
            OutcomeText = outcomeText.Trim(),
            Classification = classification,
            DisplayOrder = displayOrder,
            IsActive = true,
            ReviewState = CatalogueReviewState.Unreviewed,
            Origin = CatalogueDataOrigin.Configured,
        };
    }

    /// <summary>
    /// Sets the interpretation the laboratory assigns to the outcome.
    /// </summary>
    /// <param name="classification">The interpretation.</param>
    public void SetClassification(OutcomeClassification classification) =>
        Classification = classification;

    /// <summary>
    /// Sets the order the outcome is offered in.
    /// </summary>
    /// <param name="displayOrder">The order.</param>
    public void SetDisplayOrder(int displayOrder) => DisplayOrder = displayOrder;

    /// <summary>
    /// Offers the outcome to the operator, or withdraws it.
    /// </summary>
    /// <param name="isActive">Whether the outcome is offered.</param>
    public void SetActive(bool isActive) => IsActive = isActive;

    /// <summary>
    /// Records the laboratory's approval of the outcome.
    /// </summary>
    /// <param name="at">When the outcome was approved.</param>
    /// <param name="approvedBy">Who approved it.</param>
    public void Approve(DateTimeOffset at, string approvedBy)
    {
        if (string.IsNullOrWhiteSpace(approvedBy))
        {
            throw new InvalidTestDefinitionException("An approved outcome must record who approved it.");
        }

        ReviewState = CatalogueReviewState.Approved;
        ApprovedAt = at;
        ApprovedBy = approvedBy.Trim();
    }

    /// <summary>
    /// Withdraws the outcome.
    /// </summary>
    public void Withdraw()
    {
        ReviewState = CatalogueReviewState.Withdrawn;
        IsActive = false;
    }
}
