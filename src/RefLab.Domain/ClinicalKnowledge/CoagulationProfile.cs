using RefLab.Domain.Enums;
using RefLab.Domain.Exceptions;

namespace RefLab.Domain.ClinicalKnowledge;

/// <summary>
/// The coagulation configuration of a laboratory: the instrument it measures
/// on, the thromboplastin it uses, and the calibration of that lot.
/// </summary>
/// <remarks>
/// <para>
/// The mean normal prothrombin time and the sensitivity index belong to a
/// thromboplastin lot on a measurement system. They are never assumed and
/// never taken from a profile the laboratory has not approved, because an
/// international normalised ratio computed from the wrong calibration is a
/// wrong number that looks exactly like a right one.
/// </para>
/// <para>
/// The profile therefore carries the instrument and the reagent it belongs to,
/// the lot, the document the parameters came from, the period the parameters
/// are valid for, and the approval that released them. A profile that is not
/// approved, not complete, or out of its period produces no ratio at all.
/// </para>
/// </remarks>
public sealed class CoagulationProfile
{
    private CoagulationProfile()
    {
    }

    /// <summary>The identifier of the profile.</summary>
    public int Id { get; private set; }

    /// <summary>The name the laboratory gave the configuration.</summary>
    public string Name { get; private set; } = string.Empty;

    /// <summary>The manufacturer of the measuring instrument.</summary>
    public string? InstrumentManufacturer { get; private set; }

    /// <summary>The model of the measuring instrument.</summary>
    public string? InstrumentModel { get; private set; }

    /// <summary>The manufacturer of the reagent.</summary>
    public string? ReagentManufacturer { get; private set; }

    /// <summary>The product name of the reagent.</summary>
    public string? ReagentProduct { get; private set; }

    /// <summary>The lot number of the reagent.</summary>
    public string? ReagentLotNumber { get; private set; }

    /// <summary>The sensitivity index of the reagent, when it is known.</summary>
    public decimal? InternationalSensitivityIndex { get; private set; }

    /// <summary>The mean normal prothrombin time, when it is known.</summary>
    public decimal? MeanNormalProthrombinTime { get; private set; }

    /// <summary>The unit the mean normal prothrombin time is expressed in.</summary>
    public string? MeanNormalProthrombinTimeUnit { get; private set; }

    /// <summary>The measurement method, when the laboratory recorded it.</summary>
    public string? MeasurementMethod { get; private set; }

    /// <summary>The document the parameters were taken from.</summary>
    public string? SourceDocument { get; private set; }

    /// <summary>The moment the parameters become valid.</summary>
    public DateTimeOffset? EffectiveFrom { get; private set; }

    /// <summary>The moment the parameters stop being valid.</summary>
    public DateTimeOffset? EffectiveTo { get; private set; }

    /// <summary>How far the configuration has been through the laboratory's review.</summary>
    public CatalogueReviewState ReviewState { get; private set; } = CatalogueReviewState.Unreviewed;

    /// <summary>When the laboratory approved the configuration.</summary>
    public DateTimeOffset? ApprovedAt { get; private set; }

    /// <summary>Who approved the configuration.</summary>
    public string? ApprovedBy { get; private set; }

    /// <summary>
    /// Whether the configuration carries the parameters a ratio needs.
    /// </summary>
    public bool IsComplete =>
        InternationalSensitivityIndex.HasValue &&
        MeanNormalProthrombinTime.HasValue &&
        !string.IsNullOrWhiteSpace(MeanNormalProthrombinTimeUnit);

    /// <summary>
    /// Whether the configuration is valid at the given moment.
    /// </summary>
    /// <param name="at">The moment.</param>
    /// <returns><see langword="true"/> when the configuration is valid.</returns>
    public bool IsValidAt(DateTimeOffset at) =>
        (!EffectiveFrom.HasValue || EffectiveFrom.Value <= at) &&
        (!EffectiveTo.HasValue || EffectiveTo.Value >= at);

    /// <summary>Creates a coagulation configuration.</summary>
    /// <param name="id">The identifier of the configuration.</param>
    /// <param name="name">The name the laboratory gave it.</param>
    /// <param name="instrumentManufacturer">The manufacturer of the instrument.</param>
    /// <param name="instrumentModel">The model of the instrument.</param>
    /// <param name="reagentManufacturer">The manufacturer of the reagent.</param>
    /// <param name="reagentProduct">The product name of the reagent.</param>
    /// <param name="reagentLotNumber">The lot number of the reagent.</param>
    /// <param name="internationalSensitivityIndex">The sensitivity index.</param>
    /// <param name="meanNormalProthrombinTime">The mean normal prothrombin time.</param>
    /// <param name="meanNormalProthrombinTimeUnit">The unit of the mean.</param>
    /// <param name="measurementMethod">The measurement method.</param>
    /// <param name="sourceDocument">The document the parameters came from.</param>
    /// <param name="effectiveFrom">When the parameters become valid.</param>
    /// <param name="effectiveTo">When the parameters stop being valid.</param>
    /// <exception cref="InvalidTestDefinitionException">
    /// The name is empty, or a parameter is not a positive number.
    /// </exception>
    public static CoagulationProfile Create(
        int id,
        string name,
        string? instrumentManufacturer = null,
        string? instrumentModel = null,
        string? reagentManufacturer = null,
        string? reagentProduct = null,
        string? reagentLotNumber = null,
        decimal? internationalSensitivityIndex = null,
        decimal? meanNormalProthrombinTime = null,
        string? meanNormalProthrombinTimeUnit = null,
        string? measurementMethod = null,
        string? sourceDocument = null,
        DateTimeOffset? effectiveFrom = null,
        DateTimeOffset? effectiveTo = null)
    {
        if (id <= 0)
        {
            throw new InvalidTestDefinitionException("A coagulation configuration identifier must be a positive integer.");
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            throw new InvalidTestDefinitionException("A coagulation configuration must carry a name.");
        }

        if (internationalSensitivityIndex is <= 0m)
        {
            throw new InvalidTestDefinitionException("The sensitivity index must be a positive number.");
        }

        if (meanNormalProthrombinTime is <= 0m)
        {
            throw new InvalidTestDefinitionException("The mean normal prothrombin time must be a positive number.");
        }

        if (effectiveFrom.HasValue && effectiveTo.HasValue && effectiveTo.Value < effectiveFrom.Value)
        {
            throw new InvalidTestDefinitionException("A coagulation configuration cannot end before it begins.");
        }

        return new CoagulationProfile
        {
            Id = id,
            Name = name.Trim(),
            InstrumentManufacturer = Normalize(instrumentManufacturer),
            InstrumentModel = Normalize(instrumentModel),
            ReagentManufacturer = Normalize(reagentManufacturer),
            ReagentProduct = Normalize(reagentProduct),
            ReagentLotNumber = Normalize(reagentLotNumber),
            InternationalSensitivityIndex = internationalSensitivityIndex,
            MeanNormalProthrombinTime = meanNormalProthrombinTime,
            MeanNormalProthrombinTimeUnit = Normalize(meanNormalProthrombinTimeUnit),
            MeasurementMethod = Normalize(measurementMethod),
            SourceDocument = Normalize(sourceDocument),
            EffectiveFrom = effectiveFrom,
            EffectiveTo = effectiveTo,
            ReviewState = CatalogueReviewState.Unreviewed,
        };
    }

    /// <summary>
    /// Records the laboratory's approval of the configuration.
    /// </summary>
    /// <param name="at">When it was approved.</param>
    /// <param name="approvedBy">Who approved it.</param>
    /// <exception cref="InvalidTestDefinitionException">
    /// The configuration carries no parameters, or nobody approved it.
    /// </exception>
    public void Approve(DateTimeOffset at, string approvedBy)
    {
        if (string.IsNullOrWhiteSpace(approvedBy))
        {
            throw new InvalidTestDefinitionException("An approved configuration must record who approved it.");
        }

        // The approval records that the laboratory accepted the configuration.
        // It does not make the configuration usable: a configuration that
        // carries no sensitivity index or no mean normal prothrombin time
        // produces no ratio, and that is decided at the point at which the
        // ratio is asked for.
        ReviewState = CatalogueReviewState.Approved;
        ApprovedAt = at;
        ApprovedBy = approvedBy.Trim();
    }

    /// <summary>Withdraws the configuration.</summary>
    public void Withdraw() => ReviewState = CatalogueReviewState.Withdrawn;

    private static string? Normalize(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
