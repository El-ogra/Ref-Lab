using System.Globalization;

namespace RefLab.Domain.Enums;

/// <summary>
/// Whether a clinical rule is only defined in the system, or is actually
/// implemented as executable behaviour.
/// </summary>
/// <remarks>
/// <para>
/// The distinction is deliberate and load-bearing. A rule that is
/// <em>defined</em> is registered, described and traceable, but nothing in
/// the system evaluates it. A rule that is <em>implemented</em> is evaluated
/// by the Domain layer and is covered by a test.
/// </para>
/// <para>
/// The Westgard <c>2 CV</c> rejection rule is the reason this enumeration
/// exists. The reference system stores the rule identifier as a constant
/// (<c>2CVJW</c> in slot 4 of the <c>PTCONS</c> group). Ref Lab registers the
/// rule and reports its status; it does not evaluate it, and it has no test
/// for it. Its status is therefore <see cref="Defined"/>, so that no
/// document, no screen and no report can imply that the laboratory rejects a
/// run on the Westgard rule.
/// </para>
/// </remarks>
public enum ClinicalRuleStatus
{
    /// <summary>
    /// The rule is registered and described, but it is not evaluated by the
    /// system and it has no test.
    /// </summary>
    Defined = 1,

    /// <summary>
    /// The rule is evaluated by the Domain layer and covered by a test.
    /// </summary>
    Implemented = 2,
}
