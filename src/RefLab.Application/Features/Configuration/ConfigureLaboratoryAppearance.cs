using MediatR;
using RefLab.Application.Abstractions;
using RefLab.Application.Behaviors;
using RefLab.Application.Common;
using RefLab.Domain.Configuration;
using RefLab.Domain.Identity;
using RefLab.Domain.Microbiology;

namespace RefLab.Application.Features.Configuration;

/// <summary>
/// Sets the appearance of the laboratory: the attribute of an antibiotic the
/// culture report prints and the template of the printed documents.
/// </summary>
public sealed record ConfigureLaboratoryAppearanceCommand(
    AntibioticDisplayMode? AntibioticDisplayMode = null,
    string? ReportTemplateName = null) : IRequest<LaboratorySettingsDto>, IRequirePermission
{
    /// <inheritdoc />
    public Permission Permission => Permission.ManageSettings;
}

/// <summary>
/// Handles the ConfigureLaboratoryAppearance use case.
/// </summary>
public sealed class ConfigureLaboratoryAppearanceHandler
    : IRequestHandler<ConfigureLaboratoryAppearanceCommand, LaboratorySettingsDto>
{
    private readonly IAppDbContext _db;
    private readonly IUnitOfWork _unitOfWork;

    /// <summary>Initialises a new handler.</summary>
    public ConfigureLaboratoryAppearanceHandler(IAppDbContext db, IUnitOfWork unitOfWork)
    {
        _db = db;
        _unitOfWork = unitOfWork;
    }

    /// <inheritdoc />
    public async Task<LaboratorySettingsDto> Handle(
        ConfigureLaboratoryAppearanceCommand request,
        CancellationToken cancellationToken)
    {
        var settings = _db.Set<LaboratorySettings>().FirstOrDefault();

        if (settings is null)
        {
            settings = LaboratorySettings.Create();

            _unitOfWork.Add(settings);
        }

        if (request.AntibioticDisplayMode.HasValue)
        {
            settings.SetAntibioticDisplayMode(request.AntibioticDisplayMode.Value);
        }

        if (request.ReportTemplateName is not null)
        {
            settings.SetReportTemplateName(request.ReportTemplateName);
        }

        _unitOfWork.Update(settings);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return LaboratorySettingsDto.FromDomain(settings);
    }
}
