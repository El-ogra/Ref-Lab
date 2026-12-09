using MediatR;
using RefLab.Application.Abstractions;
using RefLab.Application.Common;
using RefLab.Domain.Configuration;

namespace RefLab.Application.Features.Configuration;

/// <summary>
/// Reads the operating settings of the laboratory.
/// </summary>
/// <remarks>
/// <para>
/// The settings are read on their own so that the shell can show the currency
/// the laboratory bills in, and the new order can take it, without the
/// administrator having to open the settings screen first.
/// </para>
/// </remarks>
public sealed record GetLaboratorySettingsQuery : IRequest<LaboratorySettingsDto>
{
    /// <summary>
    /// The settings of the laboratory, or the defaults when the laboratory has
    /// never configured any.
    /// </summary>
    /// <remarks>
    /// An installation that has not opened the settings screen still has a
    /// currency, because the orders it already holds are in one.
    /// </remarks>
}

/// <summary>
/// Handles the GetLaboratorySettings use case.
/// </summary>
public sealed class GetLaboratorySettingsHandler
    : IRequestHandler<GetLaboratorySettingsQuery, LaboratorySettingsDto>
{
    private readonly IAppDbContext _db;

    /// <summary>Initialises a new handler.</summary>
    public GetLaboratorySettingsHandler(IAppDbContext db)
    {
        _db = db;
    }

    /// <inheritdoc />
    public Task<LaboratorySettingsDto> Handle(
        GetLaboratorySettingsQuery request,
        CancellationToken cancellationToken)
    {
        var settings = _db.Set<LaboratorySettings>().FirstOrDefault() ?? LaboratorySettings.Create();

        return Task.FromResult(LaboratorySettingsDto.FromDomain(settings));
    }
}
