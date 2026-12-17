using MediatR;
using RefLab.Application.Abstractions;
using RefLab.Application.Common;
using RefLab.Application.Features.Billing;
using RefLab.Domain.Billing;

namespace RefLab.Application.Features.Parties;

/// <summary>
/// Returns the treating physicians of the laboratory.
/// </summary>
/// <remarks>
/// The physician register holds the codes that the referring parties point
/// at, and the stock take by treating physician filters on them.
/// </remarks>
public sealed record GetTreatingPhysiciansQuery(string? Name = null)
    : IRequest<IReadOnlyList<TreatingPhysicianDto>>;

/// <summary>
/// Handles the treating-physician listing.
/// </summary>
public sealed class GetTreatingPhysiciansHandler
    : IRequestHandler<GetTreatingPhysiciansQuery, IReadOnlyList<TreatingPhysicianDto>>
{
    private readonly IAppDbContext _db;

    /// <summary>Initialises a new handler.</summary>
    public GetTreatingPhysiciansHandler(IAppDbContext db)
    {
        _db = db;
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<TreatingPhysicianDto>> Handle(
        GetTreatingPhysiciansQuery request,
        CancellationToken cancellationToken)
    {
        var query = _db.Set<TreatingPhysician>().AsQueryable();

        if (!string.IsNullOrWhiteSpace(request.Name))
        {
            var name = request.Name.Trim();

            query = query.Where(physician => physician.Name.Contains(name) || physician.Code.Contains(name));
        }

        var physicians = query
            .OrderBy(physician => physician.Name)
            .Select(physician => TreatingPhysicianDto.FromDomain(physician))
            .ToArray();

        return Task.FromResult<IReadOnlyList<TreatingPhysicianDto>>(physicians);
    }
}

/// <summary>
/// Returns the price lists of the laboratory.
/// </summary>
/// <remarks>
/// The price lists are the contracted prices the laboratory charges. They are
/// read by the screen that maintains them and by the pricing rule that
/// resolves the price of a test.
/// </remarks>
public sealed record GetPriceListsQuery(string? PriceListName = null)
    : IRequest<IReadOnlyList<PriceListDto>>;

/// <summary>
/// Handles the price-list listing.
/// </summary>
public sealed class GetPriceListsHandler : IRequestHandler<GetPriceListsQuery, IReadOnlyList<PriceListDto>>
{
    private readonly IAppDbContext _db;

    /// <summary>Initialises a new handler.</summary>
    public GetPriceListsHandler(IAppDbContext db)
    {
        _db = db;
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<PriceListDto>> Handle(
        GetPriceListsQuery request,
        CancellationToken cancellationToken)
    {
        var query = _db.Set<PriceList>().AsQueryable();

        if (!string.IsNullOrWhiteSpace(request.PriceListName))
        {
            var name = request.PriceListName.Trim();

            query = query.Where(priceList => priceList.PriceListName == name);
        }

        var priceLists = query
            .OrderBy(priceList => priceList.PriceListName)
            .ThenBy(priceList => priceList.TestSimpleName)
            .Select(priceList => PriceListDto.FromDomain(priceList))
            .ToArray();

        return Task.FromResult<IReadOnlyList<PriceListDto>>(priceLists);
    }
}
