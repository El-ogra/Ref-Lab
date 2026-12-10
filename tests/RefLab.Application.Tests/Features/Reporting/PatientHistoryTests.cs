using RefLab.Application.Common;
using RefLab.Application.Features.Reporting;
using RefLab.Application.Features.Results;
using RefLab.Application.Tests.Fakes;
using RefLab.Domain.Configuration;
using RefLab.Domain.Enums;
using RefLab.Domain.Patients;
using RefLab.Domain.ValueObjects;

namespace RefLab.Application.Tests.Features.Reporting;

/// <summary>
/// The history of a patient: what the laboratory records when a repeated
/// analyte is measured, what the report carries of it, and what the history
/// document shows.
/// </summary>
public class PatientHistoryTests
{
    private const int TestCode = 56;

    [Fact]
    public async Task A_first_occurrence_writes_no_previous_result()
    {
        using var host = new ApplicationTestHost();

        var patient = TestData.CreatePatient();
        var order = TestData.CreateOrder(patient);
        var orderTest = TestData.CreateOrderTest(order, testCode: TestCode, simpleName: "Hgb");

        host.Db.Seed(patient, order, orderTest);

        await host.Sender.Send(
            new EnterResultCommand(orderTest.Id, "13.4"),
            CancellationToken.None);

        // There is no previous result to carry, so the history of the patient
        // stays empty.
        Assert.Empty(host.Db.Items<PatientHistory>());
    }

    [Fact]
    public async Task A_repeat_carries_the_previous_value()
    {
        using var host = new ApplicationTestHost();

        var (patient, _, secondOrder, secondTest) = SeedTwoVisits(host);

        await host.Sender.Send(
            new EnterResultCommand(secondTest.Id, "12.1"),
            CancellationToken.None);

        var sheet = Assert.Single(host.Db.Items<PatientHistory>());

        Assert.Equal(patient.Id, sheet.PatientId);

        var recorded = PatientHistorySheet.ReadPreviousResult(sheet);

        Assert.NotNull(recorded);
        Assert.Equal(TestCode, recorded!.TestCode);
        Assert.Equal("Hgb", recorded.TestName);
        Assert.Equal("13.4", recorded.Value);
    }

    [Fact]
    public async Task A_repeated_test_carries_the_previous_result_on_the_report()
    {
        using var host = new ApplicationTestHost();

        var (_, _, secondOrder, secondTest) = SeedTwoVisits(host);

        await host.Sender.Send(
            new EnterResultCommand(secondTest.Id, "12.1"),
            CancellationToken.None);

        await host.Sender.Send(
            new ProducePatientReportCommand(
                secondOrder.Id,
                new[] { TestCode },
                ReportCategory.Individual,
                @"D:\out"),
            CancellationToken.None);

        var previous = host.Renderer.LastRequest!.Sections
            .Single(section => section.Name == "PREVIOUS RESULT");

        Assert.Equal("13.4", previous.Rows[0].Cells[1]);

        // The previous result is printed with the date of the visit it was
        // reported on.
        Assert.Equal("2026-01-30", previous.Rows[0].Cells[3]);
    }

    [Fact]
    public async Task The_setting_suppresses_the_previous_result()
    {
        using var host = new ApplicationTestHost();

        var (_, _, secondOrder, secondTest) = SeedTwoVisits(host);

        var settings = TestData.Settings();

        // The laboratory switches the history off.
        settings.SetHistoryDisplayMode(1);

        host.Db.Seed(settings);

        await host.Sender.Send(
            new EnterResultCommand(secondTest.Id, "12.1"),
            CancellationToken.None);

        await host.Sender.Send(
            new ProducePatientReportCommand(
                secondOrder.Id,
                new[] { TestCode },
                ReportCategory.Individual,
                @"D:\out"),
            CancellationToken.None);

        Assert.DoesNotContain(
            host.Renderer.LastRequest!.Sections,
            section => section.Name == "PREVIOUS RESULT");
    }

    [Fact]
    public async Task The_history_report_lists_the_visits_with_their_dates_and_results()
    {
        using var host = new ApplicationTestHost();

        var (patient, firstOrder, secondOrder, secondTest) = SeedTwoVisits(host);

        await host.Sender.Send(
            new EnterResultCommand(secondTest.Id, "12.1"),
            CancellationToken.None);

        var result = await host.Sender.Send(
            new ProducePatientHistoryReportCommand(
                TestData.Now.AddDays(-60),
                TestData.Now.AddDays(1),
                new[] { patient.Id.Value },
                @"D:\out"),
            CancellationToken.None);

        // Both visits are listed, with their dates and their results.
        Assert.Equal(2, result.VisitCount);
        Assert.Equal(1, result.PatientCount);

        Assert.Equal("13.4", result.Visits[0].Value);
        Assert.Equal(firstOrder.RequestDate, result.Visits[0].VisitDate);
        Assert.Equal("12.1", result.Visits[1].Value);
        Assert.Equal(secondOrder.RequestDate, result.Visits[1].VisitDate);
        Assert.Equal("Hgb", result.Visits[0].TestName);
    }

    [Fact]
    public async Task The_history_report_covers_several_patients()
    {
        using var host = new ApplicationTestHost();

        var (patient, _, _, secondTest) = SeedTwoVisits(host);

        var otherPatient = TestData.CreatePatient(name: "second patient");
        var otherOrder = TestData.CreateOrder(otherPatient);
        var otherTest = TestData.CreateOrderTest(otherOrder, testCode: TestCode, simpleName: "Hgb");

        otherTest.EnterResult(ResultValue.FromNumber(11.1m), TestData.Now, "lab.tech");

        host.Db.Seed(otherPatient, otherOrder, otherTest);

        await host.Sender.Send(
            new EnterResultCommand(secondTest.Id, "12.1"),
            CancellationToken.None);

        var result = await host.Sender.Send(
            new ProducePatientHistoryReportCommand(
                TestData.Now.AddDays(-60),
                TestData.Now.AddDays(1),
                Array.Empty<Guid>(),
                @"D:\out"),
            CancellationToken.None);

        // An empty selection is the history of every patient of the period.
        Assert.Equal(2, result.PatientCount);
        Assert.Equal(3, result.VisitCount);
    }

    private static (Patient Patient, PatientOrder FirstOrder, PatientOrder SecondOrder, OrderTest SecondTest)
        SeedTwoVisits(ApplicationTestHost host)
    {
        var patient = TestData.CreatePatient();

        var firstOrder = TestData.CreateOrder(patient, requestDate: TestData.Now.AddDays(-30));
        var firstTest = TestData.CreateOrderTest(firstOrder, testCode: TestCode, simpleName: "Hgb");

        firstTest.EnterResult(ResultValue.FromNumber(13.4m), TestData.Now.AddDays(-30), "lab.tech");

        var secondOrder = TestData.CreateOrder(patient, requestDate: TestData.Now);
        var secondTest = TestData.CreateOrderTest(secondOrder, testCode: TestCode, simpleName: "Hgb");

        host.Db.Seed(patient, firstOrder, firstTest, secondOrder, secondTest);

        return (patient, firstOrder, secondOrder, secondTest);
    }
}
