using RefLab.Application.Features.Reporting;
using RefLab.Application.Tests.Fakes;
using RefLab.Domain.Patients;
using RefLab.Domain.ValueObjects;

namespace RefLab.Application.Tests.Features.Reporting;

public sealed class PatientHistoryUnitPrecedenceTests
{
    [Fact]
    public void The_configured_unit_wins_over_the_entered_unit()
    {
        var patient = TestData.CreatePatient();
        var order = TestData.CreateOrder(patient);
        var orderTest = TestData.CreateOrderTest(order, testCode: 56, simpleName: "Hgb");

        orderTest.SetReportingSnapshots(testUnit: "g/dL");
        orderTest.EnterResult(ResultValue.FromNumber(13.4m, "mg/L"), TestData.Now, "lab.tech");

        var sheet = PatientHistory.Create(patient.Id, 1, order.RequestDate);

        PatientHistorySheet.WritePreviousResult(sheet, orderTest);

        Assert.Equal("g/dL", PatientHistorySheet.ReadPreviousResult(sheet)!.Unit);
    }
}
