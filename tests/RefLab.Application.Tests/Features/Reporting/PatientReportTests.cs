using RefLab.Application.Common;
using RefLab.Application.Features.Reporting;
using RefLab.Application.Tests.Fakes;
using RefLab.Domain.Enums;
using RefLab.Domain.Patients;
using RefLab.Domain.ValueObjects;

namespace RefLab.Application.Tests.Features.Reporting;

/// <summary>
/// The per-patient report carries exactly the tests the operator selected, in
/// the order the operator selected them.
/// </summary>
/// <remarks>
/// The period-wide consolidated report is a different document and keeps its
/// own name: this operation is the one that builds the report of a single
/// patient.
/// </remarks>
public class PatientReportTests
{
    private const int FirstTestCode = 56;
    private const int SecondTestCode = 57;
    private const int ThirdTestCode = 58;

    [Fact]
    public async Task The_document_carries_exactly_the_selected_tests_in_the_selected_order()
    {
        using var host = new ApplicationTestHost();

        var (patient, order, _) = SeedOrder(host);

        var result = await host.Sender.Send(
            new ProducePatientReportCommand(
                order.Id,
                new[] { ThirdTestCode, FirstTestCode },
                ReportCategory.Individual,
                @"D:\out"),
            CancellationToken.None);

        Assert.Equal(2, result.Rows.Count);
        Assert.Equal(ThirdTestCode, result.Rows[0].TestCode);
        Assert.Equal(FirstTestCode, result.Rows[1].TestCode);

        var request = host.Renderer.LastRequest!;

        // The document carries the identity block and one section per
        // selected test, in the selected order, and nothing else.
        Assert.Equal(
            new[] { "PATIENT", "WBC", "Hgb" },
            request.Sections.Select(section => section.Name).ToArray());

        Assert.Equal(patient.Name, request.PatientName);
    }

    [Fact]
    public async Task The_patient_identity_block_is_correct()
    {
        using var host = new ApplicationTestHost();

        var (patient, order, _) = SeedOrder(host);

        await host.Sender.Send(
            new ProducePatientReportCommand(
                order.Id,
                new[] { FirstTestCode },
                ReportCategory.Individual,
                @"D:\out"),
            CancellationToken.None);

        var request = host.Renderer.LastRequest!;

        var identity = request.Sections[0].Rows.Select(row => row.Cells[1]).ToArray();

        Assert.Equal(patient.Name, identity[0]);
        Assert.Equal("Male", identity[1]);
        Assert.Equal("30", identity[2]);

        // The patient's own line of the document carries the same identity.
        Assert.Equal(patient.Name, request.PatientName);
        Assert.Equal("Male", request.PatientSex);
        Assert.Equal("30", request.PatientAge);
    }

    [Fact]
    public async Task The_report_carries_the_result_of_the_selected_test()
    {
        using var host = new ApplicationTestHost();

        var (patient, order, first) = SeedOrder(host);

        first.EnterResult(ResultValue.FromNumber(13.4m), TestData.Now, "lab.tech");

        var result = await host.Sender.Send(
            new ProducePatientReportCommand(
                order.Id,
                new[] { FirstTestCode },
                ReportCategory.Individual,
                @"D:\out"),
            CancellationToken.None);

        Assert.Equal("13.4", Assert.Single(result.Rows).Value);
        Assert.Equal("13.4", host.Renderer.LastRequest!.Sections[1].Rows[0].Cells[1]);
    }

    [Fact]
    public async Task A_test_that_is_not_on_the_order_is_rejected()
    {
        using var host = new ApplicationTestHost();

        var (_, order, _) = SeedOrder(host);

        await Assert.ThrowsAsync<NotFoundException>(() =>
            host.Sender.Send(
                new ProducePatientReportCommand(
                    order.Id,
                    new[] { 999 },
                    ReportCategory.Individual,
                    @"D:\out"),
                CancellationToken.None));
    }

    [Fact]
    public async Task A_report_without_a_selected_test_is_rejected_by_validation()
    {
        using var host = new ApplicationTestHost();

        var (_, order, _) = SeedOrder(host);

        await Assert.ThrowsAsync<RequestValidationException>(() =>
            host.Sender.Send(
                new ProducePatientReportCommand(
                    order.Id,
                    Array.Empty<int>(),
                    ReportCategory.Individual,
                    @"D:\out"),
                CancellationToken.None));
    }

    private static (Patient Patient, PatientOrder Order, OrderTest First) SeedOrder(
        ApplicationTestHost host)
    {
        var patient = TestData.CreatePatient();
        var order = TestData.CreateOrder(patient);

        var first = TestData.CreateOrderTest(order, testCode: FirstTestCode, simpleName: "Hgb");
        var second = TestData.CreateOrderTest(order, testCode: SecondTestCode, simpleName: "RBC");
        var third = TestData.CreateOrderTest(order, testCode: ThirdTestCode, simpleName: "WBC");

        host.Db.Seed(patient, order, first, second, third);

        return (patient, order, first);
    }
}
