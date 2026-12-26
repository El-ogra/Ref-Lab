using System.Globalization;
using RefLab.Domain.Exceptions;

namespace RefLab.Domain.ClinicalKnowledge;

/// <summary>
/// A named group of clinical computation constants.
/// </summary>
/// <remarks>
/// <para>
/// Legacy evidence: <c>constanttable</c> carries <c>constantdiscrp</c> (text 50)
/// and <c>constant1</c> to <c>constant7</c> (each text 50). The shipped table
/// holds two groups — <c>CBCCONS</c> and <c>PTCONS</c>.
/// </para>
/// <para>
/// The values are stored as <em>text</em> so that a non-numeric token such as
/// <c>2CVJW</c> can coexist with the numbers. Ref Lab preserves that capability:
/// a constant is either numeric or free text, and the caller decides which.
/// </para>
/// </remarks>
public sealed class ClinicalConstant
{
    /// <summary>The number of constant slots a group provides.</summary>
    public const int SlotCount = 7;

    /// <summary>
    /// The styles a numeric constant slot is read with.
    /// </summary>
    /// <remarks>
    /// <para>
    /// A group separator is <b>not</b> one of them. The style that carries
    /// <see cref="NumberStyles.AllowThousands"/> reads "3,3" as thirty-three
    /// and "6,25" as six hundred and twenty-five, so an operator who types a
    /// decimal comma — the way half the world writes a decimal — would store
    /// a factor a hundred times too large, and every derived haematocrit of
    /// the laboratory would be wrong without an error and without a warning.
    /// </para>
    /// <para>
    /// A slot therefore holds a number written with a decimal point, and the
    /// laboratory is told so when it writes a value that is not one.
    /// </para>
    /// </remarks>
    public const NumberStyles NumericStyles = NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign;

    private ClinicalConstant()
    {
    }

    /// <summary>The group name, for example <c>CBCCONS</c>.</summary>
    public string GroupName { get; private set; } = string.Empty;

    /// <summary>The constant values, indexed from 1 to <see cref="SlotCount"/>.</summary>
    public IReadOnlyList<string?> Values { get; private set; } = Array.Empty<string?>();

    /// <summary>The constant slot holding the haemoglobin to haematocrit factor.</summary>
    public const string CbcGroupName = "CBCCONS";

    /// <summary>The constant slot holding the prothrombin time control factors.</summary>
    public const string PtGroupName = "PTCONS";

    /// <summary>Creates a constant group.</summary>
    /// <exception cref="InvalidTestDefinitionException">
    /// The group name is empty or more than <see cref="SlotCount"/> values are supplied.
    /// </exception>
    public static ClinicalConstant Create(string groupName, params string?[] values)
    {
        if (string.IsNullOrWhiteSpace(groupName))
        {
            throw new InvalidTestDefinitionException("A clinical constant group must have a name.");
        }

        if (values.Length > SlotCount)
        {
            throw new InvalidTestDefinitionException(
                $"A clinical constant group provides at most {SlotCount} slots.");
        }

        var normalized = new string?[SlotCount];

        for (var index = 0; index < values.Length; index++)
        {
            var value = values[index];
            normalized[index] = string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }

        return new ClinicalConstant { GroupName = groupName.Trim(), Values = normalized };
    }

    /// <summary>Returns the raw text held in a constant slot.</summary>
    public string? GetText(int slot)
    {
        ValidateSlot(slot);
        return Values[slot - 1];
    }

    /// <summary>
    /// Returns the numeric value held in a constant slot.
    /// </summary>
    /// <exception cref="InvalidClinicalConstantException">
    /// The slot is empty or does not hold a number.
    /// </exception>
    public decimal GetNumber(int slot)
    {
        ValidateSlot(slot);

        var text = Values[slot - 1];

        if (text is null ||
            !decimal.TryParse(text, NumericStyles, CultureInfo.InvariantCulture, out var value))
        {
            throw new InvalidClinicalConstantException(GroupName, slot);
        }

        return value;
    }

    /// <summary>Attempts to read the numeric value held in a constant slot.</summary>
    public bool TryGetNumber(int slot, out decimal value)
    {
        ValidateSlot(slot);

        var text = Values[slot - 1];
        value = default;

        return text is not null &&
               decimal.TryParse(text, NumericStyles, CultureInfo.InvariantCulture, out value);
    }

    /// <summary>
    /// Sets the value of a constant slot.
    /// </summary>
    /// <remarks>
    /// <para>
    /// A laboratory may correct a factor without a software change, and the
    /// slot the haemoglobin to haematocrit factor lives in is the one it
    /// corrects most often. The value is kept exactly as it was written, so
    /// that a slot that holds a token rather than a number — the legacy
    /// <c>2CVJW</c>, for instance — can still be carried.
    /// </para>
    /// <para>
    /// The slot is validated, and the value is trimmed. A slot may be
    /// emptied: an empty slot holds no factor, and a derivation that reads
    /// it refuses to run rather than deriving from a factor nobody approved.
    /// </para>
    /// </remarks>
    /// <param name="slot">The slot to write.</param>
    /// <param name="value">The value to write, or <see langword="null"/> to empty the slot.</param>
    /// <exception cref="ArgumentOutOfRangeException">
    /// The slot is outside the range of slots the group provides.
    /// </exception>
    public void SetValue(int slot, string? value)
    {
        ValidateSlot(slot);

        var values = Values.ToArray();

        values[slot - 1] = string.IsNullOrWhiteSpace(value) ? null : value.Trim();

        Values = values;
    }

    /// <summary>
    /// Whether a slot holds a number greater than zero.
    /// </summary>
    /// <param name="slot">The slot to read.</param>
    /// <returns><see langword="true"/> when the slot holds a positive number.</returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// The slot is outside the range of slots the group provides.
    /// </exception>
    public bool HoldsPositiveNumber(int slot)
    {
        ValidateSlot(slot);

        return TryGetNumber(slot, out var value) && value > 0m;
    }

    private static void ValidateSlot(int slot)
    {
        if (slot < 1 || slot > SlotCount)
        {
            throw new ArgumentOutOfRangeException(
                nameof(slot),
                slot,
                $"A constant slot must be between 1 and {SlotCount}.");
        }
    }
}
