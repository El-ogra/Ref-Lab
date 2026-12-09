using RefLab.Domain.Enums;
using RefLab.Domain.Exceptions;

namespace RefLab.Domain.ClinicalKnowledge;

/// <summary>
/// How one laboratory obtains the haematocrit of a patient.
/// </summary>
/// <remarks>
/// <para>
/// The haematocrit is measured by some analysers and entered by hand by some
/// laboratories; it is derived from the red cell count and the mean corpuscular
/// volume by some, and from the haemoglobin by a multiplier the laboratory
/// configured. Which way applies is a configuration of the laboratory, and no
/// factor is assumed by the product.
/// </para>
/// <para>
/// A multiplier is only carried by the method that uses it, and the method that
/// uses it cannot be created without one. A laboratory therefore cannot end up
/// with a configuration that would silently produce a haematocrit from a
/// factor nobody approved.
/// </para>
/// </remarks>
public sealed class HaematocritProfile
{
    private HaematocritProfile()
    {
    }

    /// <summary>The identifier of the configuration.</summary>
    public int Id { get; private set; }

    /// <summary>The name the laboratory gave the configuration.</summary>
    public string Name { get; private set; } = string.Empty;

    /// <summary>The way the haematocrit is obtained.</summary>
    public HaematocritMethodKind Method { get; private set; }

    /// <summary>The multiplier of the haemoglobin, when the method uses one.</summary>
    public decimal? HaemoglobinMultiplier { get; private set; }

    /// <summary>The unit the multiplier is expressed in.</summary>
    public string? MultiplierUnit { get; private set; }

    /// <summary>The document the configuration was taken from.</summary>
    public string? SourceDocument { get; private set; }

    /// <summary>The moment the configuration becomes valid.</summary>
    public DateTimeOffset? EffectiveFrom { get; private set; }

    /// <summary>The moment the configuration stops being valid.</summary>
    public DateTimeOffset? EffectiveTo { get; private set; }

    /// <summary>How far the configuration has been through the laboratory's review.</summary>
    public CatalogueReviewState ReviewState { get; private set; } = CatalogueReviewState.Unreviewed;

    /// <summary>When the laboratory approved the configuration.</summary>
    public DateTimeOffset? ApprovedAt { get; private set; }

    /// <summary>Who approved the configuration.</summary>
    public string? ApprovedBy { get; private set; }

    /// <summary>Creates a haematocrit configuration.</summary>
    /// <param name="id">The identifier of the configuration.</param>
    /// <param name="name">The name the laboratory gave it.</param>
    /// <param name="method">The way the haematocrit is obtained.</param>
    /// <param name="haemoglobinMultiplier">The multiplier of the haemoglobin.</param>
    /// <param name="multiplierUnit">The unit of the multiplier.</param>
    /// <param name="sourceDocument">The document the configuration came from.</param>
    /// <param name="effectiveFrom">When the configuration becomes valid.</param>
    /// <param name="effectiveTo">When the configuration stops being valid.</param>
    /// <exception cref="InvalidTestDefinitionException">
    /// The name is empty, the multiplier is missing where the method needs it, or
    /// the multiplier is carried by a method that does not use it.
    /// </exception>
    public static HaematocritProfile Create(
        int id,
        string name,
        HaematocritMethodKind method,
        decimal? haemoglobinMultiplier = null,
        string? multiplierUnit = null,
        string? sourceDocument = null,
        DateTimeOffset? effectiveFrom = null,
        DateTimeOffset? effectiveTo = null)
    {
        if (id <= 0)
        {
            throw new InvalidTestDefinitionException("A haematocrit configuration identifier must be a positive integer.");
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            throw new InvalidTestDefinitionException("A haematocrit configuration must carry a name.");
        }

        if (method == HaematocritMethodKind.DerivedFromHaemoglobin && haemoglobinMultiplier is null)
        {
            throw new InvalidTestDefinitionException(
                "A haematocrit configuration derived from the haemoglobin cannot be created without the multiplier it was approved with.");
        }

        if (method != HaematocritMethodKind.DerivedFromHaemoglobin && haemoglobinMultiplier is not null)
        {
            throw new InvalidTestDefinitionException(
                "A haematocrit configuration that is not derived from the haemoglobin cannot carry a multiplier.");
        }

        if (haemoglobinMultiplier is <= 0m)
        {
            throw new InvalidTestDefinitionException("The multiplier must be a positive number.");
        }

        if (effectiveFrom.HasValue && effectiveTo.HasValue && effectiveTo.Value < effectiveFrom.Value)
        {
            throw new InvalidTestDefinitionException("A haematocrit configuration cannot end before it begins.");
        }

        return new HaematocritProfile
        {
            Id = id,
            Name = name.Trim(),
            Method = method,
            HaemoglobinMultiplier = haemoglobinMultiplier,
            MultiplierUnit = string.IsNullOrWhiteSpace(multiplierUnit) ? null : multiplierUnit.Trim(),
            SourceDocument = string.IsNullOrWhiteSpace(sourceDocument) ? null : sourceDocument.Trim(),
            EffectiveFrom = effectiveFrom,
            EffectiveTo = effectiveTo,
            ReviewState = CatalogueReviewState.Unreviewed,
        };
    }

    /// <summary>
    /// Whether the configuration is valid at the given moment.
    /// </summary>
    /// <param name="at">The moment.</param>
    /// <returns><see langword="true"/> when the configuration is valid.</returns>
    public bool IsValidAt(DateTimeOffset at) =>
        (!EffectiveFrom.HasValue || EffectiveFrom.Value <= at) &&
        (!EffectiveTo.HasValue || EffectiveTo.Value >= at);

    /// <summary>
    /// Records the laboratory's approval of the configuration.
    /// </summary>
    /// <param name="at">When it was approved.</param>
    /// <param name="approvedBy">Who approved it.</param>
    /// <exception cref="InvalidTestDefinitionException">Nobody approved it.</exception>
    public void Approve(DateTimeOffset at, string approvedBy)
    {
        if (string.IsNullOrWhiteSpace(approvedBy))
        {
            throw new InvalidTestDefinitionException("An approved configuration must record who approved it.");
        }

        ReviewState = CatalogueReviewState.Approved;
        ApprovedAt = at;
        ApprovedBy = approvedBy.Trim();
    }

    /// <summary>Withdraws the configuration.</summary>
    public void Withdraw() => ReviewState = CatalogueReviewState.Withdrawn;
}
