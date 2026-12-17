using RefLab.Application.Abstractions;
using RefLab.Application.Common;
using RefLab.Domain.Configuration;

namespace RefLab.Application.Features.Results;

/// <summary>
/// Reads the appearance of the laboratory from the laboratory settings.
/// </summary>
/// <remarks>
/// The provider is the single place that turns the settings of the laboratory
/// into the layout and the identity of its documents, so that every document
/// producer agrees on what the laboratory prints.
/// </remarks>
public sealed class ReportAppearanceProvider : IReportAppearanceProvider
{
    private readonly IAppDbContext _db;

    /// <summary>Initialises a new provider.</summary>
    /// <param name="db">The store the settings are read from.</param>
    public ReportAppearanceProvider(IAppDbContext db)
    {
        _db = db;
    }

    /// <inheritdoc />
    public ReportAppearance Get() =>
        ReportAppearance.Of(_db.Set<LaboratorySettings>().FirstOrDefault());
}
