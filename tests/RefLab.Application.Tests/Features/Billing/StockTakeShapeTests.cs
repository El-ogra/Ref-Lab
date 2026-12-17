using RefLab.Application.Features.Billing;
using RefLab.Application.Tests.Fakes;
using RefLab.Domain.Billing;
using RefLab.Domain.Patients;
using RefLab.Domain.SendOut;
using RefLab.Domain.ValueObjects;

namespace RefLab.Application.Tests.Features.Billing;

/// <summary>
/// The four shapes of the stock take.
/// </summary>
public sealed class StockTakeShapeTests
{
    [Fact]
    public async Task The_stock_take_of_the_production_of_one_operator_covers_only_its_orders()
    {
        using var host = new ApplicationTestHost();
        var patient = TestData.CreatePatient();
        var order = TestData.CreateOrder(patient);

        // A second order, raised by another operator.
        var other = PatientOrder.Create(patient.Id, TestData.Now, "EGP", "lab.other");

        host.Db.Seed(patient, order, other);

        var result = await host.Sender.Send(
            new RunStockTakeByOperatorQuery(
                TestData.Now.AddDays(-1),
                TestData.Now.AddDays(1),
                "lab.tech"),
            CancellationToken.None);

        Assert.Equal(1, result.OrderCount);
        Assert.Equal(StockTakeShape.ByOperator, result.Shape);
        Assert.Equal("lab.tech", result.OperatorName);
    }

    [Fact]
    public async Task The_stock_take_of_the_sent_out_samples_reports_the_cost_and_the_charge()
    {
        using var host = new ApplicationTestHost();
        var patient = TestData.CreatePatient();
        var order = TestData.CreateOrder(patient);
        var test = TestData.CreateOrderTest(order);

        test.SetPrice(Money.Create(200m, "EGP"), TestData.Now, "lab.tech");

        host.Db.Seed(patient, order, test);
        host.Db.Seed(SendOutRequest.Create(test.Id, "Central Lab", 120m, 150m));

        var result = await host.Sender.Send(
            new RunStockTakeForSentOutSamplesQuery(
                TestData.Now.AddDays(-1),
                TestData.Now.AddDays(1)),
            CancellationToken.None);

        Assert.Equal(StockTakeShape.BySentOutSamples, result.Shape);
        Assert.Equal(1, result.SendOutCount);
        Assert.Equal(120m, result.SendOutCostAmount);
        Assert.Equal(200m, result.SendOutChargedAmount);
    }

    [Fact]
    public async Task The_stock_take_of_a_referring_party_reports_the_party_shape()
    {
        using var host = new ApplicationTestHost();
        var patient = TestData.CreatePatient();
        var party = TestData.CreateReferringParty();
        var order = TestData.CreateOrder(patient);

        order.SetReferringParty(party.Id);

        host.Db.Seed(patient, party, order);

        var result = await host.Sender.Send(
            new RunStockTakeByPhysicianOrPartyQuery(
                TestData.Now.AddDays(-1),
                TestData.Now.AddDays(1),
                null,
                "CL-01",
                null),
            CancellationToken.None);

        Assert.Equal(StockTakeShape.ByReferringParty, result.Shape);
    }

    [Fact]
    public async Task The_stock_take_of_a_treating_physician_reports_the_physician_shape()
    {
        using var host = new ApplicationTestHost();
        var patient = TestData.CreatePatient();
        var order = TestData.CreateOrder(patient);

        order.SetTreatingPhysician("PW-9");

        host.Db.Seed(patient, order);

        var result = await host.Sender.Send(
            new RunStockTakeByPhysicianOrPartyQuery(
                TestData.Now.AddDays(-1),
                TestData.Now.AddDays(1),
                null,
                null,
                "PW-9"),
            CancellationToken.None);

        Assert.Equal(StockTakeShape.ByTreatingPhysician, result.Shape);
        Assert.Equal(1, result.OrderCount);
    }
}
