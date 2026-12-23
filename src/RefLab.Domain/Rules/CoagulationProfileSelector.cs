using RefLab.Domain.ClinicalKnowledge;

namespace RefLab.Domain.Rules;

/// <summary>
/// What the selection of a coagulation configuration produced.
/// </summary>
public sealed record CoagulationProfileSelection
{
    /// <summary>The configuration that applies, when there was exactly one.</summary>
    public CoagulationProfile? Profile { get; init; }

    /// <summary>The configurations that were considered.</summary>
    public IReadOnlyList<CoagulationProfile> Candidates { get; init; } = Array.Empty<CoagulationProfile>();

    /// <summary>
    /// Whether two configurations that both apply disagree about the
    /// parameters.
    /// </summary>
    public bool IsAmbiguous { get; init; }

    /// <summary>
    /// Why no configuration could be chosen, in plain words.
    /// </summary>
    public string? ConfigurationProblem { get; init; }
}

/// <summary>
/// Chooses the coagulation configuration that applies to a result.
/// </summary>
/// <remarks>
/// <para>
/// A configuration applies when the laboratory approved it, when it carries
/// the parameters a ratio needs, and when the moment of the result falls inside
/// the period the parameters are valid for. The reagent lot narrows the choice
/// further when the laboratory recorded which lot produced the result.
/// </para>
/// <para>
/// Two configurations that both apply and that disagree about the parameters
/// cannot be resolved without the laboratory: the ratio would be one of two
/// numbers, and neither is wrong. The choice is reported as ambiguous rather
/// than made.
/// </para>
/// </remarks>
public static class CoagulationProfileSelector
{
    /// <summary>Reported when no approved configuration applies.</summary>
    public const string NoApprovedConfiguration =
        "No approved coagulation configuration of this laboratory applies to the result. The laboratory has to approve a configuration that carries the sensitivity index and the mean normal prothrombin time.";

    /// <summary>Follows the number of configurations that disagree.</summary>
    public const string ConflictingConfigurationsSuffix =
        " approved coagulation configurations apply to the result and they disagree about the sensitivity index or the mean normal prothrombin time. The laboratory has to say which lot produced the result.";

    /// <summary>
    /// Chooses the configuration that applies at the given moment.
    /// </summary>
    /// <param name="profiles">The configurations of the laboratory.</param>
    /// <param name="at">The moment of the result.</param>
    /// <param name="reagentLotNumber">The lot that produced the result, when it is known.</param>
    /// <returns>The selection, with the reason it was or was not made.</returns>
    public static CoagulationProfileSelection Select(
        IEnumerable<CoagulationProfile> profiles,
        DateTimeOffset at,
        string? reagentLotNumber = null)
    {
        ArgumentNullException.ThrowIfNull(profiles);

        var applicable = profiles
            .Where(profile => profile.ReviewState == Domain.Enums.CatalogueReviewState.Approved)
            .Where(profile => profile.IsComplete)
            .Where(profile => profile.IsValidAt(at))
            .ToArray();

        if (!string.IsNullOrWhiteSpace(reagentLotNumber))
        {
            applicable = applicable
                .Where(profile => string.Equals(
                    profile.ReagentLotNumber,
                    reagentLotNumber.Trim(),
                    StringComparison.OrdinalIgnoreCase))
                .ToArray();
        }

        if (applicable.Length == 0)
        {
            return new CoagulationProfileSelection
            {
                ConfigurationProblem =
                    NoApprovedConfiguration,
            };
        }

        if (applicable.Length == 1)
        {
            return new CoagulationProfileSelection
            {
                Profile = applicable[0],
                Candidates = applicable,
            };
        }

        var agree = applicable
            .Select(profile => (profile.InternationalSensitivityIndex, profile.MeanNormalProthrombinTime))
            .Distinct()
            .Count() == 1;

        if (agree)
        {
            var chosen = applicable.OrderBy(profile => profile.Id).First();

            return new CoagulationProfileSelection
            {
                Profile = chosen,
                Candidates = applicable,
            };
        }

        return new CoagulationProfileSelection
        {
            Candidates = applicable.OrderBy(profile => profile.Id).ToArray(),
            IsAmbiguous = true,
            ConfigurationProblem =
                $"{applicable.Length}{ConflictingConfigurationsSuffix}",
        };
    }
}
