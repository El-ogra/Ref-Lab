using MediatR;
using RefLab.Application.Abstractions;
using RefLab.Application.Behaviors;
using RefLab.Application.Common;
using RefLab.Domain.ClinicalKnowledge;
using RefLab.Domain.Enums;
using RefLab.Domain.Identity;
using RefLab.Domain.Rules;

namespace RefLab.Application.Features.Catalogue;

/// <summary>
/// The international normalised ratio of a prothrombin time, and the
/// configuration it was read from.
/// </summary>
public sealed record InternationalNormalisedRatioDto(
    decimal? Value,
    int? ProfileId,
    string? ProfileName,
    string? Problem);

/// <summary>
/// Computes the international normalised ratio of a prothrombin time.
/// </summary>
/// <remarks>
/// <para>
/// The ratio is computed with the standard equation and from the laboratory's
/// own approved coagulation configuration. When the laboratory has not approved
/// a configuration that carries the sensitivity index and the mean normal
/// prothrombin time, no ratio is produced and the reason is reported: the
/// parameters belong to a reagent lot on a measurement system, and the product
/// does not have them.
/// </para>
/// </remarks>
public sealed record CalculateInternationalNormalisedRatioQuery(
    decimal PatientProthrombinTime,
    DateTimeOffset At,
    string? ReagentLotNumber = null) : IRequest<InternationalNormalisedRatioDto>, IRequirePermission
{
    /// <inheritdoc />
    public Permission Permission => Permission.EnterResults;
}

/// <summary>
/// Handles the CalculateInternationalNormalisedRatio use case.
/// </summary>
public sealed class CalculateInternationalNormalisedRatioHandler
    : IRequestHandler<CalculateInternationalNormalisedRatioQuery, InternationalNormalisedRatioDto>
{
    /// <summary>Reported when the selector gives no reason of its own.</summary>
    public const string NoApplicableConfiguration =
        "No approved coagulation configuration of this laboratory applies to the result, and the formula and the constant the ratio depends on are pending clinical approval.";

    private readonly IAppDbContext _db;

    /// <summary>Initialises a new handler.</summary>
    public CalculateInternationalNormalisedRatioHandler(IAppDbContext db)
    {
        _db = db;
    }

    /// <inheritdoc />
    public Task<InternationalNormalisedRatioDto> Handle(
        CalculateInternationalNormalisedRatioQuery request,
        CancellationToken cancellationToken)
    {
        var profiles = _db.Set<CoagulationProfile>().ToArray();

        var selection = CoagulationProfileSelector.Select(profiles, request.At, request.ReagentLotNumber);

        if (selection.Profile is null)
        {
            return Task.FromResult(new InternationalNormalisedRatioDto(
                null,
                null,
                null,
                selection.ConfigurationProblem ??
                NoApplicableConfiguration));
        }

        var profile = selection.Profile;

        var value = InternationalNormalisedRatio.Calculate(
            request.PatientProthrombinTime,
            profile.MeanNormalProthrombinTime!.Value,
            profile.InternationalSensitivityIndex!.Value);

        return Task.FromResult(new InternationalNormalisedRatioDto(
            value,
            profile.Id,
            profile.Name,
            null));
    }
}
