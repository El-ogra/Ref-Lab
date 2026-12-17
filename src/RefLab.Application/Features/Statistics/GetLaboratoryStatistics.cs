using MediatR;
using RefLab.Application.Abstractions;
using RefLab.Application.Behaviors;
using RefLab.Application.Common;
using RefLab.Domain.Billing;
using RefLab.Domain.Identity;
using RefLab.Domain.Patients;

namespace RefLab.Application.Features.Statistics;

/// <summary>
/// Computes the laboratory statistics over a period: the patient counts, the order count and the request rate of each clinical sub-group.
/// </summary>
/// <remarks>
/// Legacy evidence: the vendor guide documents the patient count by year sorted by month and by sex, the patient count by month, the request rate of a test group and the sample count for the year. The statistics are computed from the transactional tables; the legacy system keeps no aggregate store.
/// </remarks>
public sealed record GetLaboratoryStatisticsQuery(
    DateTimeOffset From,
    DateTimeOffset To,
    int? SubGroupCode = null,
    int? Year = null) : IRequest<LaboratoryStatisticsDto>, IRequirePermission
{
    /// <inheritdoc />
    public Permission Permission => Permission.ViewStatistics;
}


/// <summary>
/// Handles the GetLaboratoryStatistics use case.
/// </summary>
public sealed class GetLaboratoryStatisticsHandler : IRequestHandler<GetLaboratoryStatisticsQuery, LaboratoryStatisticsDto>
{
    /// <summary>The label used when the sex of a patient cannot be read.</summary>
    private const string SexUnknown = "Unknown";

    private readonly IAppDbContext _db;

    /// <summary>Initialises a new handler.</summary>
    public GetLaboratoryStatisticsHandler(
        IAppDbContext db)
    {
        _db = db;
    }
    /// <inheritdoc />
    public Task<LaboratoryStatisticsDto> Handle(GetLaboratoryStatisticsQuery request, CancellationToken cancellationToken)
    {
        var orders = _db.Set<PatientOrder>()
            .Where(order => order.RequestDate >= request.From && order.RequestDate <= request.To)
            .ToArray();

        var orderIds = orders.Select(order => order.Id).ToArray();

        var tests = _db.Set<OrderTest>()
            .Where(test => orderIds.Contains(test.OrderId))
            .ToArray();

        var patients = _db.Set<Patient>().ToArray();

        var byMonth = orders
            .GroupBy(order => order.RequestDate.ToString("yyyy-MM", System.Globalization.CultureInfo.InvariantCulture))
            .OrderBy(group => group.Key)
            .Select(group => new PatientCountDto(group.Key, group.Count()))
            .ToArray();

        var bySex = patients
            .Where(patient => orders.Any(order => order.PatientId == patient.Id))
            .GroupBy(patient => patient.Sex.ToString())
            .OrderBy(group => group.Key)
            .Select(group => new PatientCountDto(group.Key, group.Count()))
            .ToArray();

        var bySubGroup = tests
            .GroupBy(test => test.SubGroupCode)
            .OrderBy(group => group.Key)
            .Select(group => new PatientCountDto(group.Key.ToString(System.Globalization.CultureInfo.InvariantCulture), group.Count()))
            .ToArray();

        // The patient count for a year, and the same count sorted by month and
        // by sex.
        var byYear = orders
            .GroupBy(order => order.RequestDate.Year)
            .OrderBy(group => group.Key)
            .Select(group => new PatientCountDto(
                group.Key.ToString(System.Globalization.CultureInfo.InvariantCulture),
                group.Select(order => order.PatientId).Distinct().Count()))
            .ToArray();

        var sexByPatient = patients.ToDictionary(patient => patient.Id, patient => patient.Sex.ToString());

        var byMonthAndSex = orders
            .GroupBy(order => (
                Month: order.RequestDate.ToString("yyyy-MM", System.Globalization.CultureInfo.InvariantCulture),
                Sex: sexByPatient.GetValueOrDefault(order.PatientId, SexUnknown)))
            .OrderBy(group => group.Key.Month, StringComparer.Ordinal)
            .ThenBy(group => group.Key.Sex, StringComparer.Ordinal)
            .Select(group => new PatientCountDto(
                group.Key.Month + " " + group.Key.Sex,
                group.Select(order => order.PatientId).Distinct().Count()))
            .ToArray();

        // The request rate of a test group: how many requests the group
        // received against how many patients asked for them.
        var groupTests = request.SubGroupCode.HasValue
            ? tests.Where(test => test.SubGroupCode == request.SubGroupCode.Value).ToArray()
            : tests;

        var requestRates = groupTests
            .GroupBy(test => test.SubGroupCode)
            .OrderBy(group => group.Key)
            .Select(group =>
            {
                var patients_ = group.Select(test => test.OrderId).Distinct().Count();

                var rate = patients_ == 0
                    ? 0m
                    : decimal.Round((decimal)group.Count() / patients_, 2, MidpointRounding.AwayFromZero);

                return new TestGroupRateDto(
                    group.Key.ToString(System.Globalization.CultureInfo.InvariantCulture),
                    group.Count(),
                    patients_,
                    rate);
            })
            .ToArray();

        // The number of samples the laboratory received in each year. A sample
        // is a requested test, so the year's samples are the tests of the
        // orders of that year.
        var testsByOrder = tests
            .GroupBy(test => test.OrderId)
            .ToDictionary(group => group.Key, group => group.Count());

        var samplesByYear = orders
            .GroupBy(order => order.RequestDate.Year)
            .OrderBy(group => group.Key)
            .Select(group => new SampleCountDto(
                group.Key.ToString(System.Globalization.CultureInfo.InvariantCulture),
                group.Sum(order => testsByOrder.GetValueOrDefault(order.Id, 0))))
            .ToArray();

        // P7-02 adds the three breakdowns the reference reports beside the
        // existing ones: the referring party, the account type and the
        // production of each operator. Each breakdown counts every patient of
        // the period once, so each series sums to the headline PatientCount.
        // Under DEC-21.3 = OPT-A these are tables only: no chart, no export
        // and no charting dependency.
        var patientsOfPeriod = orders
            .Select(order => order.PatientId)
            .Distinct()
            .ToArray();

        var ordersByPatient = patientsOfPeriod.ToDictionary(
            patientId => patientId,
            patientId => orders.Where(order => order.PatientId == patientId).ToArray());

        var partyNames = _db.Set<ReferringParty>()
            .ToDictionary(party => party.Id, party => party.Name);

        var byReferringParty = patientsOfPeriod
            .GroupBy(patientId => PartyOf(ordersByPatient[patientId], partyNames))
            .OrderBy(group => group.Key, StringComparer.Ordinal)
            .Select(group => new PatientCountDto(group.Key, group.Count()))
            .ToArray();

        var byAccountType = patientsOfPeriod
            .GroupBy(patientId => AccountTypeOf(ordersByPatient[patientId]))
            .OrderBy(group => group.Key, StringComparer.Ordinal)
            .Select(group => new PatientCountDto(group.Key, group.Count()))
            .ToArray();

        var byOperator = patientsOfPeriod
            .GroupBy(patientId => OperatorOf(ordersByPatient[patientId]))
            .OrderBy(group => group.Key, StringComparer.Ordinal)
            .Select(group => new PatientCountDto(group.Key, group.Count()))
            .ToArray();

        return Task.FromResult<LaboratoryStatisticsDto>(new LaboratoryStatisticsDto(
            request.From,
            request.To,
            patientsOfPeriod.Length,
            orders.Length,
            tests.Length,
            byMonth,
            bySex,
            bySubGroup,
            byYear,
            byMonthAndSex,
            requestRates,
            samplesByYear,
            byReferringParty,
            byAccountType,
            byOperator));
    }

    /// <summary>The referring party of a patient's period, as a readable name.</summary>
    private static string PartyOf(
        IReadOnlyList<PatientOrder> patientOrders,
        IReadOnlyDictionary<int, string> partyNames)
    {
        var partyId = patientOrders
            .Select(order => order.ReferringPartyId)
            .FirstOrDefault(value => value.HasValue);

        if (partyId.HasValue &&
            partyNames.TryGetValue(partyId.Value, out var name) &&
            !string.IsNullOrWhiteSpace(name))
        {
            return name;
        }

        return "No referring party";
    }

    /// <summary>The account type applied to a patient's period.</summary>
    private static string AccountTypeOf(IReadOnlyList<PatientOrder> patientOrders) =>
        patientOrders
            .Select(order => order.PriceMethod)
            .FirstOrDefault(value => !string.IsNullOrWhiteSpace(value)) ?? "Standard";

    /// <summary>The operator who registered the patient's period.</summary>
    private static string OperatorOf(IReadOnlyList<PatientOrder> patientOrders) =>
        patientOrders
            .Select(order => order.CreatedBy)
            .FirstOrDefault(value => !string.IsNullOrWhiteSpace(value)) ?? "Unknown";
}
