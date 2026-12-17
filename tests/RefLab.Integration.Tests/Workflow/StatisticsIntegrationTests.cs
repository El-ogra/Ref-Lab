using RefLab.Application.Abstractions;
using RefLab.Application.Common;
using RefLab.Application.Features.Statistics;
using RefLab.Domain.Billing;
using RefLab.Domain.Enums;
using RefLab.Domain.Identity;
using RefLab.Domain.Patients;
using RefLab.Integration.Tests.Integration;

namespace RefLab.Integration.Tests.Workflow;

/// <summary>
/// The P7-02 breakdowns exercised against the provider the laboratory uses.
/// </summary>
public sealed class StatisticsIntegrationTests : IClassFixture<IntegrationTestHostFixture>
{
    private readonly IntegrationTestHostFixture _fixture;

    /// <summary>Initialises a new test class.</summary>
    /// <param name="fixture">The fixture that stands up the application.</param>
    public StatisticsIntegrationTests(IntegrationTestHostFixture fixture)
    {
        _fixture = fixture;
    }

    /// <summary>
    /// Each new series reconciles with the headline figure of the same period.
    /// The period comparison needs SQL Server: the SQLite harness cannot
    /// translate a comparison on a datetimeoffset column.
    /// </summary>
    [SqlServerFact]
    public async Task Every_new_breakdown_reconciles_with_the_headline_figure()
    {
        var host = await IntegrationTestHost.CreateAsync();
        await using (host)
        {
            var @operator = Operator.Create(_fixture.OperatorId, "synthetic.operator", "hash");
            @operator.SetAdministrator(true);
            host.Context.Set<Operator>().Add(@operator);
            await host.Context.SaveChangesAsync();

            host.EstablishSession(@operator.Id);

            var suffix = SyntheticData.Unique();
            var party = ReferringParty.Create(
                SyntheticData.NextCatalogueId(),
                "P-" + suffix,
                "Synthetic Clinic " + suffix);
            var patient = Patient.Create(
                SyntheticData.PatientName(suffix),
                Sex.Male,
                40m,
                AgeUnit.Years);

            var unitOfWork = (IUnitOfWork)host.Context;
            unitOfWork.Add(party);
            unitOfWork.Add(patient);
            await unitOfWork.SaveChangesAsync();

            var order = PatientOrder.Create(
                patient.Id,
                DateTimeOffset.UtcNow,
                "EGP",
                "synthetic.operator");
            order.SetReferringParty(party.Id);
            order.SetPriceMethod("Contract");
            unitOfWork.Add(order);
            await unitOfWork.SaveChangesAsync();

            var result = await host.Mediator.Send(
                new GetLaboratoryStatisticsQuery(
                    DateTimeOffset.UtcNow.AddDays(-1),
                    DateTimeOffset.UtcNow.AddDays(1)));

            Assert.Equal(result.PatientCount, result.ByReferringParty.Sum(entry => entry.Count));
            Assert.Equal(result.PatientCount, result.ByAccountType.Sum(entry => entry.Count));
            Assert.Equal(result.PatientCount, result.ByOperator.Sum(entry => entry.Count));
            Assert.Contains(result.ByReferringParty, entry => entry.Period == "Synthetic Clinic " + suffix);
        }
    }
}
