using RefLab.Domain.ClinicalKnowledge;
using RefLab.Domain.Enums;

namespace RefLab.Domain.Rules;

/// <summary>
/// The outcome of an attempt to derive a haematocrit.
/// </summary>
/// <remarks>
/// <para>
/// A derivation that cannot be made is reported with the reason. The reason is
/// what tells the laboratory whether it has to enter a measurement, approve a
/// configuration, or accept that the haematocrit of this patient is measured
/// and entered by hand.
/// </para>
/// </remarks>
public sealed record HaematocritDerivationResult
{
    /// <summary>The derived haematocrit, when it could be derived.</summary>
    public decimal? Value { get; init; }

    /// <summary>Whether a haematocrit could be derived.</summary>
    public bool HasValue => Value.HasValue;

    /// <summary>Why no haematocrit could be derived.</summary>
    public string? Reason { get; init; }

    /// <summary>The configuration the derivation was attempted with.</summary>
    public HaematocritProfile? Profile { get; init; }
}

/// <summary>
/// Decides whether a haematocrit can be derived, and derives it when it can.
/// </summary>
/// <remarks>
/// <para>
/// The product carries no factor of its own. A haematocrit is derived only when
/// the laboratory has configured how it obtains one, has approved that
/// configuration, and the configuration is valid at the moment of the result.
/// Everything else produces no value and an explanation.
/// </para>
/// </remarks>
public static class HaematocritDerivationPolicy
{
    /// <summary>The laboratory has not configured how the haematocrit is obtained.</summary>
    public const string NoProfileConfiguredReason =
        "This laboratory has not configured how the haematocrit is obtained, so no haematocrit is derived.";

    /// <summary>The haematocrit configuration of the laboratory is not approved.</summary>
    public const string ProfileNotApprovedReason =
        "The haematocrit configuration of this laboratory has not been approved, so no haematocrit is derived.";

    /// <summary>The haematocrit configuration of the laboratory is not valid at the moment of the result.</summary>
    public const string ProfileNotValidAtReason =
        "The haematocrit configuration of this laboratory is not valid at the moment of the result, so no haematocrit is derived.";

    /// <summary>The analyser of the laboratory measures the haematocrit and the technologist enters it.</summary>
    public const string AnalyserReportedReason =
        "The analyser of this laboratory measures the haematocrit and the technologist enters it, so no haematocrit is derived.";

    /// <summary>The laboratory measures the haematocrit and enters it by hand.</summary>
    public const string ManualEntryReason =
        "This laboratory measures the haematocrit and enters it by hand, so no haematocrit is derived.";

    /// <summary>The haematocrit is derived from the red cell count and the mean corpuscular volume.</summary>
    public const string RedCellMeasurementsRequiredReason =
        "The haematocrit of this laboratory is derived from the red cell count and the mean corpuscular volume, so both measurements have to be entered.";

    /// <summary>The haematocrit is derived from the haemoglobin.</summary>
    public const string HaemoglobinRequiredReason =
        "The haematocrit of this laboratory is derived from the haemoglobin, so the haemoglobin has to be entered.";

    /// <summary>The haematocrit configuration of the laboratory carries no multiplier.</summary>
    public const string NoMultiplierReason =
        "The haematocrit configuration of this laboratory carries no multiplier, so no haematocrit is derived.";

    /// <summary>The way the laboratory obtains the haematocrit is not known.</summary>
    public const string UnknownMethodReason =
        "The way this laboratory obtains the haematocrit is not known, so no haematocrit is derived.";

    /// <summary>
    /// Derives the haematocrit of a patient, when the laboratory's
    /// configuration allows it.
    /// </summary>
    /// <param name="profile">The configuration of the laboratory.</param>
    /// <param name="at">The moment of the result.</param>
    /// <param name="redCellCount">The red cell count, when it was measured.</param>
    /// <param name="meanCorpuscularVolume">The mean corpuscular volume, when it was measured.</param>
    /// <param name="haemoglobin">The haemoglobin, when it was measured.</param>
    /// <returns>The derived value, or the reason there is none.</returns>
    public static HaematocritDerivationResult Derive(
        HaematocritProfile? profile,
        DateTimeOffset at,
        decimal? redCellCount = null,
        decimal? meanCorpuscularVolume = null,
        decimal? haemoglobin = null)
    {
        if (profile is null)
        {
            return new HaematocritDerivationResult
            {
                Reason = NoProfileConfiguredReason,
            };
        }

        if (profile.ReviewState != CatalogueReviewState.Approved)
        {
            return new HaematocritDerivationResult
            {
                Profile = profile,
                Reason = ProfileNotApprovedReason,
            };
        }

        if (!profile.IsValidAt(at))
        {
            return new HaematocritDerivationResult
            {
                Profile = profile,
                Reason = ProfileNotValidAtReason,
            };
        }

        switch (profile.Method)
        {
            case HaematocritMethodKind.AnalyserReported:
                return new HaematocritDerivationResult
                {
                    Profile = profile,
                    Reason = AnalyserReportedReason,
                };

            case HaematocritMethodKind.ManualEntry:
                return new HaematocritDerivationResult
                {
                    Profile = profile,
                    Reason = ManualEntryReason,
                };

            case HaematocritMethodKind.DerivedFromRedCells:
                if (!redCellCount.HasValue || !meanCorpuscularVolume.HasValue)
                {
                    return new HaematocritDerivationResult
                    {
                        Profile = profile,
                        Reason = RedCellMeasurementsRequiredReason,
                    };
                }

                return new HaematocritDerivationResult
                {
                    Value = HaematocritDerivation.FromRedCells(redCellCount.Value, meanCorpuscularVolume.Value),
                    Profile = profile,
                };

            case HaematocritMethodKind.DerivedFromHaemoglobin:
                if (!haemoglobin.HasValue)
                {
                    return new HaematocritDerivationResult
                    {
                        Profile = profile,
                        Reason = HaemoglobinRequiredReason,
                    };
                }

                if (!profile.HaemoglobinMultiplier.HasValue)
                {
                    return new HaematocritDerivationResult
                    {
                        Profile = profile,
                        Reason = NoMultiplierReason,
                    };
                }

                return new HaematocritDerivationResult
                {
                    Value = HaematocritDerivation.FromHaemoglobin(haemoglobin.Value, profile.HaemoglobinMultiplier.Value),
                    Profile = profile,
                };

            default:
                return new HaematocritDerivationResult
                {
                    Profile = profile,
                    Reason = UnknownMethodReason,
                };
        }
    }
}
