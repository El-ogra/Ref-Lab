namespace RefLab.Domain.Rules;

/// <summary>
/// The clinical derivations that the laboratory has not approved.
/// </summary>
/// <remarks>
/// <para>
/// Two derived values of the laboratory depend on a formula or a constant
/// that the reference system did not carry in a form that could be recovered:
/// the <b>international sensitivity index</b> and the <b>haematocrit
/// factor</b>. The constant table of the legacy installation and the
/// documentation of the laboratory disagree about the haematocrit factor,
/// and the international normalised ratio needs the mean normal prothrombin
/// time and the sensitivity index of a reagent lot on a measurement system —
/// parameters that belong to the laboratory and that the product does not
/// have.
/// </para>
/// <para>
/// The owner decided on 2026-12-17 that these derivations are therefore
/// <b>unavailable</b> until the laboratory approves them: no value is
/// produced, and the reason is reported so that the operator is told why the
/// value is missing rather than shown a number nobody approved.
/// </para>
/// <para>
/// The structure is kept so that an approved formula and an approved constant
/// can be introduced in a later, authorized change: the marker below is the
/// single place that says which derivations are withheld.
/// </para>
/// </remarks>
public static class UnapprovedClinicalDerivations
{
    /// <summary>The derivation of the haematocrit from the haemoglobin.</summary>
    public const string Haematocrit = "haematocrit";

    /// <summary>The derivation of the international sensitivity index.</summary>
    public const string InternationalSensitivityIndex = "international sensitivity index";

    /// <summary>
    /// The reason reported when a derived value is withheld.
    /// </summary>
    public const string Reason =
        "This derived value is unavailable: the laboratory has not yet approved the formula or the " +
        "constant it depends on, and clinical approval is pending.";
}
