namespace RefLab.Domain.Enums;

/// <summary>
/// The clinical classification of an entered result value.
/// </summary>
/// <remarks>
/// <para>
/// The classification of a numeric result is three-valued and ordered: normal,
/// then abnormal (high or low), then <em>critical</em>. A value that breaches a
/// critical limit is always classified as critical, whatever its abnormal
/// classification. Legacy evidence: the shipped manual describes the flag as
/// <c>&#x0645;&#x0639;&#x0627;&#x0644;&#x064a; &#x0623;&#x0648; &#x0645;&#x0646;&#x062e;&#x0641;&#x0636;&#x0629; &#x0623;&#x0648; &#x062d;&#x0631;&#x062c;&#x0629;</c>
/// (high, low or critical). The printed report renders the flag in English as
/// <c>High</c>, <c>Low</c> or <c>Normal</c>; the display strings themselves
/// belong to the presentation layer and are sourced from
/// <c>ui-labels-verified.md</c>.
/// </para>
/// <para>
/// A qualitative result is classified by the interpretation the laboratory
/// assigned to the wording it was entered under. It is therefore neither high
/// nor low: it is abnormal, normal, critical, invalid, in need of review, or
/// unclassified because the laboratory never configured the wording.
/// </para>
/// </remarks>
public enum ResultClassification
{
    /// <summary>The value lies inside the applicable reference interval.</summary>
    Normal = 0,

    /// <summary>The value is above the applicable upper reference limit.</summary>
    High = 1,

    /// <summary>The value is below the applicable lower reference limit.</summary>
    Low = 2,

    /// <summary>The value breaches a critical limit. This overrides any abnormal classification.</summary>
    Critical = 3,

    /// <summary>
    /// A qualitative outcome the laboratory configured as an unexpected result.
    /// </summary>
    Abnormal = 4,

    /// <summary>The run did not perform, whatever the wording of the result is.</summary>
    Invalid = 5,

    /// <summary>
    /// The wording of the result is one the laboratory never configured, so it
    /// carries no interpretation.
    /// </summary>
    Unclassified = 6,

    /// <summary>The result has to be looked at before it is released.</summary>
    NeedsReview = 7,
}
