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
/// A haematocrit configuration of the laboratory, as presented to the
/// application layer.
/// </summary>
public sealed record HaematocritProfileDto(
    int Id,
    string Name,
    HaematocritMethodKind Method,
    decimal? HaemoglobinMultiplier,
    string? MultiplierUnit,
    string? SourceDocument,
    CatalogueReviewState ReviewState)
{
    /// <summary>Projects a configuration onto its DTO.</summary>
    public static HaematocritProfileDto FromDomain(HaematocritProfile profile) =>
        new(
            profile.Id,
            profile.Name,
            profile.Method,
            profile.HaemoglobinMultiplier,
            profile.MultiplierUnit,
            profile.SourceDocument,
            profile.ReviewState);
}

/// <summary>The haematocrit configurations of the laboratory.</summary>
public sealed record HaematocritProfileListDto(IReadOnlyList<HaematocritProfileDto> Profiles);

/// <summary>
/// A coagulation configuration of the laboratory, as presented to the
/// application layer.
/// </summary>
public sealed record CoagulationProfileDto(
    int Id,
    string Name,
    string? InstrumentManufacturer,
    string? InstrumentModel,
    string? ReagentManufacturer,
    string? ReagentProduct,
    string? ReagentLotNumber,
    decimal? InternationalSensitivityIndex,
    decimal? MeanNormalProthrombinTime,
    string? MeanNormalProthrombinTimeUnit,
    string? MeasurementMethod,
    string? SourceDocument,
    CatalogueReviewState ReviewState)
{
    /// <summary>Projects a configuration onto its DTO.</summary>
    public static CoagulationProfileDto FromDomain(CoagulationProfile profile) =>
        new(
            profile.Id,
            profile.Name,
            profile.InstrumentManufacturer,
            profile.InstrumentModel,
            profile.ReagentManufacturer,
            profile.ReagentProduct,
            profile.ReagentLotNumber,
            profile.InternationalSensitivityIndex,
            profile.MeanNormalProthrombinTime,
            profile.MeanNormalProthrombinTimeUnit,
            profile.MeasurementMethod,
            profile.SourceDocument,
            profile.ReviewState);
}

/// <summary>The coagulation configurations of the laboratory.</summary>
public sealed record CoagulationProfileListDto(IReadOnlyList<CoagulationProfileDto> Profiles);

/// <summary>
/// Creates or amends the way the laboratory obtains a haematocrit.
/// </summary>
/// <remarks>
/// <para>
/// The multiplier that the haemoglobin derivation uses belongs to the
/// laboratory that approved it, and the configuration that carries it cannot be
/// created without one. No factor is assumed by the product.
/// </para>
/// </remarks>
public sealed record ManageHaematocritProfilesCommand(
    string? Name = null,
    HaematocritMethodKind? Method = null,
    decimal? HaemoglobinMultiplier = null,
    string? MultiplierUnit = null,
    string? SourceDocument = null,
    int? ProfileId = null,
    bool? Approve = null,
    string? ApprovedBy = null) : IRequest<HaematocritProfileListDto>, IRequirePermission
{
    /// <inheritdoc />
    public Permission Permission => Permission.ManageTestCatalogue;
}

/// <summary>
/// Handles the ManageHaematocritProfiles use case.
/// </summary>
public sealed class ManageHaematocritProfilesHandler
    : IRequestHandler<ManageHaematocritProfilesCommand, HaematocritProfileListDto>
{
    private readonly IAppDbContext _db;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IClock _clock;

    /// <summary>Initialises a new handler.</summary>
    public ManageHaematocritProfilesHandler(
        IAppDbContext db,
        IUnitOfWork unitOfWork,
        IClock clock)
    {
        _db = db;
        _unitOfWork = unitOfWork;
        _clock = clock;
    }

    /// <inheritdoc />
    public async Task<HaematocritProfileListDto> Handle(
        ManageHaematocritProfilesCommand request,
        CancellationToken cancellationToken)
    {
        var profiles = _db.Set<HaematocritProfile>().OrderBy(profile => profile.Id).ToArray();

        var profile = request.ProfileId.HasValue
            ? profiles.FirstOrDefault(candidate => candidate.Id == request.ProfileId.Value)
            : null;

        if (profile is null)
        {
            if (string.IsNullOrWhiteSpace(request.Name) || !request.Method.HasValue)
            {
                throw new RequestValidationException(new[]
                {
                    "The name and the method of the haematocrit configuration are required.",
                });
            }

            var nextId = profiles.Length == 0 ? 1 : profiles.Max(candidate => candidate.Id) + 1;

            try
            {
                profile = HaematocritProfile.Create(
                    nextId,
                    request.Name,
                    request.Method.Value,
                    request.HaemoglobinMultiplier,
                    request.MultiplierUnit,
                    request.SourceDocument);
            }
            catch (Domain.Exceptions.InvalidTestDefinitionException exception)
            {
                throw new ConflictException(exception.Message);
            }

            // A new configuration is added and never marked as modified:
            // marking an added entity as modified turns the insert into an
            // update against a row that was never written, and the save then
            // fails with a concurrency error.
            _unitOfWork.Add(profile);
        }
        else
        {
            if (request.Approve == true)
            {
                profile.Approve(
                    _clock.UtcNow,
                    request.ApprovedBy ?? throw new RequestValidationException(new[]
                    {
                        "The name of the person who approves the configuration is required.",
                    }));
            }

            // An existing configuration is marked as modified and is never
            // added, so that the two paths can never be taken together.
            _unitOfWork.Update(profile);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var refreshed = _db.Set<HaematocritProfile>()
            .OrderBy(candidate => candidate.Id)
            .Select(candidate => HaematocritProfileDto.FromDomain(candidate))
            .ToArray();

        return new HaematocritProfileListDto(refreshed);
    }
}

/// <summary>
/// Creates or amends the coagulation configuration of the laboratory.
/// </summary>
/// <remarks>
/// <para>
/// The configuration binds the instrument, the reagent and the lot to the
/// sensitivity index and the mean normal prothrombin time, so that a result
/// can be read against the calibration that produced it. It is approved
/// separately, and an unapproved configuration produces no ratio.
/// </para>
/// </remarks>
public sealed record ManageCoagulationProfilesCommand(
    string? Name = null,
    string? InstrumentManufacturer = null,
    string? InstrumentModel = null,
    string? ReagentManufacturer = null,
    string? ReagentProduct = null,
    string? ReagentLotNumber = null,
    decimal? InternationalSensitivityIndex = null,
    decimal? MeanNormalProthrombinTime = null,
    string? MeanNormalProthrombinTimeUnit = null,
    string? MeasurementMethod = null,
    string? SourceDocument = null,
    int? ProfileId = null,
    bool? Approve = null,
    string? ApprovedBy = null) : IRequest<CoagulationProfileListDto>, IRequirePermission
{
    /// <inheritdoc />
    public Permission Permission => Permission.ManageTestCatalogue;
}

/// <summary>
/// Handles the ManageCoagulationProfiles use case.
/// </summary>
public sealed class ManageCoagulationProfilesHandler
    : IRequestHandler<ManageCoagulationProfilesCommand, CoagulationProfileListDto>
{
    private readonly IAppDbContext _db;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IClock _clock;

    /// <summary>Initialises a new handler.</summary>
    public ManageCoagulationProfilesHandler(
        IAppDbContext db,
        IUnitOfWork unitOfWork,
        IClock clock)
    {
        _db = db;
        _unitOfWork = unitOfWork;
        _clock = clock;
    }

    /// <inheritdoc />
    public async Task<CoagulationProfileListDto> Handle(
        ManageCoagulationProfilesCommand request,
        CancellationToken cancellationToken)
    {
        var profiles = _db.Set<CoagulationProfile>().OrderBy(profile => profile.Id).ToArray();

        var profile = request.ProfileId.HasValue
            ? profiles.FirstOrDefault(candidate => candidate.Id == request.ProfileId.Value)
            : null;

        if (profile is null)
        {
            if (string.IsNullOrWhiteSpace(request.Name))
            {
                throw new RequestValidationException(new[]
                {
                    "The name of the coagulation configuration is required.",
                });
            }

            var nextId = profiles.Length == 0 ? 1 : profiles.Max(candidate => candidate.Id) + 1;

            try
            {
                profile = CoagulationProfile.Create(
                    nextId,
                    request.Name,
                    request.InstrumentManufacturer,
                    request.InstrumentModel,
                    request.ReagentManufacturer,
                    request.ReagentProduct,
                    request.ReagentLotNumber,
                    request.InternationalSensitivityIndex,
                    request.MeanNormalProthrombinTime,
                    request.MeanNormalProthrombinTimeUnit,
                    request.MeasurementMethod,
                    request.SourceDocument);
            }
            catch (Domain.Exceptions.InvalidTestDefinitionException exception)
            {
                throw new ConflictException(exception.Message);
            }

            // A new configuration is added and never marked as modified:
            // marking an added entity as modified turns the insert into an
            // update against a row that was never written, and the save then
            // fails with a concurrency error.
            _unitOfWork.Add(profile);
        }
        else
        {
            if (request.Approve == true)
            {
                try
                {
                    profile.Approve(
                        _clock.UtcNow,
                        request.ApprovedBy ?? throw new RequestValidationException(new[]
                        {
                            "The name of the person who approves the configuration is required.",
                        }));
                }
                catch (Domain.Exceptions.InvalidTestDefinitionException exception)
                {
                    throw new ConflictException(exception.Message);
                }
            }

            // An existing configuration is marked as modified and is never
            // added, so that the two paths can never be taken together.
            _unitOfWork.Update(profile);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var refreshed = _db.Set<CoagulationProfile>()
            .OrderBy(candidate => candidate.Id)
            .Select(candidate => CoagulationProfileDto.FromDomain(candidate))
            .ToArray();

        return new CoagulationProfileListDto(refreshed);
    }
}
