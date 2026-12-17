namespace RefLab.Domain.Enums;

/// <summary>
/// The two forms in which the patient's receipt is printed at the cash desk.
/// </summary>
/// <remarks>
/// The reference carries a compact form, in which the per-test lines are
/// suppressed, and an itemised form, in which they are printed. The variant
/// changes the composition of the document only; the money it shows is the
/// money of the order in both forms.
/// </remarks>
public enum ReceiptVariant
{
    /// <summary>The receipt carries the totals and no per-test lines.</summary>
    Compact = 1,

    /// <summary>The receipt carries the per-test lines as well as the totals.</summary>
    Itemised = 2,
}
