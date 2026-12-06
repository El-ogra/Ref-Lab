namespace RefLab.Domain.ClinicalKnowledge;

/// <summary>
/// A physiological condition that qualifies the reference ranges of a
/// patient.
/// </summary>
/// <remarks>
/// <para>
/// The reference system resolves the range of an analyte with a cascade whose
/// first two steps filter on <c>normalrange.pregsmok</c>. The column is
/// populated on every shipped range row, but its meaning was never traced:
/// the evidence establishes that the condition exists and that it decides
/// which band applies, and it does not establish which conditions exist.
/// </para>
/// <para>
/// Ref Lab therefore keeps the condition as a laboratory-chosen code and
/// makes the catalogue of those codes administrable: the laboratory defines
/// which conditions exist, retires the ones it no longer uses, and the code
/// stays free text at the point of use. The vocabulary is deliberately
/// <em>not</em> a hard-coded enumeration in the application, so that a
/// laboratory can add a condition without a software change — the same
/// principle the clinical constants follow.
/// </para>
/// </remarks>
public sealed class PhysiologicalCondition
{
    private PhysiologicalCondition()
    {
    }

    /// <summary>The identity of the condition.</summary>
    public int Id { get; private set; }

    /// <summary>
    /// The code a reference range or a patient carries to name this
    /// condition.
    /// </summary>
    /// <remarks>
    /// The code is the key other records refer to, so it cannot be changed
    /// once the condition has been created.
    /// </remarks>
    public string Code { get; private set; } = string.Empty;

    /// <summary>The name the laboratory displays for the condition.</summary>
    public string DisplayName { get; private set; } = string.Empty;

    /// <summary>
    /// Whether the condition may still be assigned to a patient or a range.
    /// </summary>
    /// <remarks>
    /// A retired condition keeps its row, and keeps its meaning for the
    /// records that already name it; it simply stops being offered for new
    /// assignments.
    /// </remarks>
    public bool IsActive { get; private set; }

    /// <summary>The position of the condition in the laboratory's list.</summary>
    public int SortOrder { get; private set; }

    /// <summary>Creates a condition.</summary>
    /// <exception cref="Exceptions.InvalidPhysiologicalConditionException">
    /// The identifier is not positive, or the code or the name is empty.
    /// </exception>
    public static PhysiologicalCondition Create(
        int id,
        string code,
        string displayName,
        bool isActive = true,
        int sortOrder = 0)
    {
        if (id <= 0)
        {
            throw new Exceptions.InvalidPhysiologicalConditionException(
                "A physiological condition identifier must be a positive integer.");
        }

        if (string.IsNullOrWhiteSpace(code))
        {
            throw new Exceptions.InvalidPhysiologicalConditionException(
                "A physiological condition must carry a code.");
        }

        if (string.IsNullOrWhiteSpace(displayName))
        {
            throw new Exceptions.InvalidPhysiologicalConditionException(
                "A physiological condition must carry a name.");
        }

        return new PhysiologicalCondition
        {
            Id = id,
            Code = code.Trim(),
            DisplayName = displayName.Trim(),
            IsActive = isActive,
            SortOrder = sortOrder,
        };
    }

    /// <summary>Renames the condition.</summary>
    /// <exception cref="Exceptions.InvalidPhysiologicalConditionException">
    /// The name is empty.
    /// </exception>
    public void Rename(string displayName)
    {
        if (string.IsNullOrWhiteSpace(displayName))
        {
            throw new Exceptions.InvalidPhysiologicalConditionException(
                "A physiological condition must carry a name.");
        }

        DisplayName = displayName.Trim();
    }

    /// <summary>Retires the condition, or returns it to active use.</summary>
    public void SetActive(bool isActive) => IsActive = isActive;

    /// <summary>Moves the condition in the laboratory's list.</summary>
    public void SetSortOrder(int sortOrder) => SortOrder = sortOrder;
}
