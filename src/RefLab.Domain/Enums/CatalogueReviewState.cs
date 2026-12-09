namespace RefLab.Domain.Enums;

/// <summary>
/// How far a piece of clinical configuration has been through the laboratory's
/// own review.
/// </summary>
/// <remarks>
/// <para>
/// A clinically significant configuration — a reference range, an outcome
/// vocabulary, a calibration factor — is entered by the laboratory and then
/// approved by it. The review state says where it is in that process, and a
/// configuration that was never approved is never used to produce a clinical
/// result.
/// </para>
/// </remarks>
public enum CatalogueReviewState
{
    /// <summary>The configuration has been entered and not yet reviewed.</summary>
    Unreviewed = 1,

    /// <summary>The configuration has been approved by the laboratory.</summary>
    Approved = 2,

    /// <summary>The configuration was withdrawn by the laboratory.</summary>
    Withdrawn = 3,
}
