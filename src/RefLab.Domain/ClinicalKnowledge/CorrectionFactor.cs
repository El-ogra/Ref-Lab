using RefLab.Domain.Exceptions;

namespace RefLab.Domain.ClinicalKnowledge;

/// <summary>
/// A correction the laboratory applies to a result.
/// </summary>
/// <remarks>
/// <para>
/// The correction is either a literal factor — the result is multiplied by a
/// fixed number — or an expression over the other parameters of the test.
/// </para>
/// <para>
/// The correction is clinical content: the laboratory owns the factor and the
/// expression. The product owns the mechanism that applies it and the closed
/// grammar that evaluates the expression.
/// </para>
/// </remarks>
public sealed class CorrectionFactor
{
    private CorrectionFactor()
    {
    }

    /// <summary>The identifier of the correction.</summary>
    public int Id { get; private set; }

    /// <summary>The code of the analyte the correction applies to.</summary>
    public int TestCode { get; private set; }

    /// <summary>The name of the correction, as the laboratory records it.</summary>
    public string Name { get; private set; } = string.Empty;

    /// <summary>The expression that produces the factor.</summary>
    public string Expression { get; private set; } = string.Empty;

    /// <summary>Whether the correction is applied to every result of the test.</summary>
    public bool IsActive { get; private set; } = true;

    /// <summary>Creates a correction.</summary>
    public static CorrectionFactor Create(int id, int testCode, string name, string expression)
    {
        if (id <= 0)
        {
            throw new InvalidPatientOrderException("A correction factor identifier must be a positive integer.");
        }

        if (testCode <= 0)
        {
            throw new InvalidPatientOrderException("A correction factor must reference a positive test code.");
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            throw new InvalidPatientOrderException("A correction factor must carry a name.");
        }

        if (string.IsNullOrWhiteSpace(expression))
        {
            throw new InvalidPatientOrderException("A correction factor must carry an expression.");
        }

        return new CorrectionFactor
        {
            Id = id,
            TestCode = testCode,
            Name = name.Trim(),
            Expression = expression.Trim(),
        };
    }

    /// <summary>Amends the expression of the correction.</summary>
    public void SetExpression(string expression)
    {
        if (string.IsNullOrWhiteSpace(expression))
        {
            throw new InvalidPatientOrderException("A correction factor must carry an expression.");
        }

        Expression = expression.Trim();
    }

    /// <summary>Applies the correction, or withdraws it.</summary>
    public void SetActive(bool isActive) => IsActive = isActive;
}
