using MediatR;
using RefLab.Application.Abstractions;
using RefLab.Application.Common;
using RefLab.Application.Features.Patients;
using RefLab.Domain.Enums;
using RefLab.Domain.Patients;

namespace RefLab.Application.Features.Patients;

/// <summary>
/// Searches the patient register by the criteria documented for the work desk.
/// </summary>
/// <remarks>
/// <para>
/// The first three parameters are the original signature and keep their
/// positions: every caller that sends a name, a phone number and a page is
/// unaffected. The remaining criteria are optional and are added after the
/// page, so the query stays backward compatible (P7-01).
/// </para>
/// <para>
/// The result-state criterion is a state of the ordered tests, not of the
/// patient: a patient is returned when at least one of his ordered tests is
/// still in the requested state.
/// </para>
/// </remarks>
public sealed record SearchPatientsQuery(
    string? Name,
    string? Phone,
    PageRequest Page,
    string? PhysicianCode = null,
    Sex? SexFilter = null,
    decimal? AgeFrom = null,
    decimal? AgeTo = null,
    AgeUnit? AgeUnitFilter = null,
    string? CardNumber = null,
    int? TestCode = null,
    DateTimeOffset? From = null,
    DateTimeOffset? To = null,
    PatientWorkState? WorkState = null)
    : IRequest<PagedResult<PatientDto>>;

/// <summary>
/// Handles the patient search.
/// </summary>
public sealed class SearchPatientsHandler : IRequestHandler<SearchPatientsQuery, PagedResult<PatientDto>>
{
    private readonly IAppDbContext _db;

    /// <summary>Initialises a new handler.</summary>
    public SearchPatientsHandler(IAppDbContext db)
    {
        _db = db;
    }

    /// <inheritdoc />
    public Task<PagedResult<PatientDto>> Handle(SearchPatientsQuery request, CancellationToken cancellationToken)
    {
        var query = _db.Set<Patient>().AsQueryable();
        var orders = _db.Set<PatientOrder>().AsQueryable();
        var tests = _db.Set<OrderTest>().AsQueryable();

        if (!string.IsNullOrWhiteSpace(request.Name))
        {
            var name = request.Name.Trim();
            query = query.Where(patient => patient.Name.Contains(name));
        }

        if (!string.IsNullOrWhiteSpace(request.Phone))
        {
            var phone = request.Phone.Trim();
            query = query.Where(patient =>
                (patient.Phone != null && patient.Phone.Contains(phone)) ||
                (patient.Mobile != null && patient.Mobile.Contains(phone)));
        }

        if (!string.IsNullOrWhiteSpace(request.PhysicianCode))
        {
            var physician = request.PhysicianCode.Trim();
            query = query.Where(patient =>
                patient.ReferringPhysicianCode != null &&
                patient.ReferringPhysicianCode.Contains(physician));
        }

        if (request.SexFilter.HasValue)
        {
            var sex = request.SexFilter.Value;
            query = query.Where(patient => patient.Sex == sex);
        }

        if (request.AgeFrom.HasValue)
        {
            var from = request.AgeFrom.Value;
            query = query.Where(patient => patient.Age.HasValue && patient.Age.Value >= from);
        }

        if (request.AgeTo.HasValue)
        {
            var to = request.AgeTo.Value;
            query = query.Where(patient => patient.Age.HasValue && patient.Age.Value <= to);
        }

        if (request.AgeUnitFilter.HasValue)
        {
            var unit = request.AgeUnitFilter.Value;
            query = query.Where(patient => patient.AgeUnit == unit);
        }

        if (!string.IsNullOrWhiteSpace(request.CardNumber))
        {
            var card = request.CardNumber.Trim();
            query = query.Where(patient => orders.Any(order =>
                order.PatientId == patient.Id &&
                order.LegacyIdentifier != null &&
                order.LegacyIdentifier.Value.Contains(card)));
        }

        if (request.TestCode.HasValue)
        {
            var code = request.TestCode.Value;
            query = query.Where(patient => orders.Any(order =>
                order.PatientId == patient.Id &&
                tests.Any(test => test.OrderId == order.Id && test.TestCode == code)));
        }

        if (request.From.HasValue)
        {
            var from = request.From.Value;
            query = query.Where(patient => orders.Any(order =>
                order.PatientId == patient.Id && order.RequestDate >= from));
        }

        if (request.To.HasValue)
        {
            var to = request.To.Value;
            query = query.Where(patient => orders.Any(order =>
                order.PatientId == patient.Id && order.RequestDate <= to));
        }

        // Each branch is an inline predicate: a helper method called from the
        // query would not translate to SQL on either provider.
        if (request.WorkState == PatientWorkState.NotEntered)
        {
            query = query.Where(patient => orders.Any(order =>
                order.PatientId == patient.Id &&
                tests.Any(test => test.OrderId == order.Id && !test.IsResultFinished)));
        }
        else if (request.WorkState == PatientWorkState.NotReviewed)
        {
            query = query.Where(patient => orders.Any(order =>
                order.PatientId == patient.Id &&
                tests.Any(test => test.OrderId == order.Id && !test.IsResultReviewed)));
        }
        else if (request.WorkState == PatientWorkState.NotPrinted)
        {
            query = query.Where(patient => orders.Any(order =>
                order.PatientId == patient.Id &&
                tests.Any(test => test.OrderId == order.Id && !test.IsResultPrinted)));
        }
        else if (request.WorkState == PatientWorkState.NotHandedOver)
        {
            query = query.Where(patient => orders.Any(order =>
                order.PatientId == patient.Id &&
                tests.Any(test => test.OrderId == order.Id && !test.IsGiven)));
        }

        var totalCount = query.Count();

        var items = query
            .OrderBy(patient => patient.Name)
            .Skip(request.Page.Skip)
            .Take(request.Page.Take)
            .Select(patient => PatientDto.FromDomain(patient))
            .ToArray();

        return Task.FromResult(new PagedResult<PatientDto>(
            items,
            totalCount,
            request.Page.PageNumber,
            request.Page.PageSize));
    }

}
