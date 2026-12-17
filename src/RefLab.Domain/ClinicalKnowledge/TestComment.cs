using RefLab.Domain.Exceptions;

namespace RefLab.Domain.ClinicalKnowledge;

/// <summary>
/// A comment the laboratory registers once against an analyte and reuses.
/// </summary>
/// <remarks>
/// <para>
/// The reference system lets the operator register a comment against a test,
/// and offers the registered comments in a drop-down under the report so that
/// the bench does not retype the same sentence every day. Several comments
/// may be registered for the same analyte.
/// </para>
/// <para>
/// The comment is clinical content: the laboratory owns it. The product owns
/// only the register that holds it.
/// </para>
/// </remarks>
public sealed class TestComment
{
    private TestComment()
    {
    }

    /// <summary>The identifier of the comment.</summary>
    public int Id { get; private set; }

    /// <summary>The code of the analyte the comment belongs to.</summary>
    public int TestCode { get; private set; }

    /// <summary>The text of the comment.</summary>
    public string Text { get; private set; } = string.Empty;

    /// <summary>Creates a comment.</summary>
    /// <param name="id">The identifier of the comment.</param>
    /// <param name="testCode">The code of the analyte.</param>
    /// <param name="text">The text of the comment.</param>
    /// <returns>The comment.</returns>
    public static TestComment Create(int id, int testCode, string text)
    {
        if (id <= 0)
        {
            throw new InvalidPatientOrderException("A test comment identifier must be a positive integer.");
        }

        if (testCode <= 0)
        {
            throw new InvalidPatientOrderException("A test comment must reference a positive test code.");
        }

        if (string.IsNullOrWhiteSpace(text))
        {
            throw new InvalidPatientOrderException("A test comment must carry a text.");
        }

        return new TestComment
        {
            Id = id,
            TestCode = testCode,
            Text = text.Trim(),
        };
    }

    /// <summary>
    /// Amends the text of the comment.
    /// </summary>
    /// <param name="text">The amended text.</param>
    /// <exception cref="InvalidPatientOrderException">The text is empty.</exception>
    public void SetText(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            throw new InvalidPatientOrderException("A test comment must carry a text.");
        }

        Text = text.Trim();
    }
}
