using RefLab.Application.Common;
using RefLab.Application.Features.Worksheets;
using RefLab.Application.Tests.Fakes;

namespace RefLab.Application.Tests.Features.Worksheets;

/// <summary>
/// The period census counts the executions of every analyte in a period.
/// </summary>
public class PeriodCensusTests
{
    [Fact]
    public async Task The_census_counts_the_executions_of_every_test_in_the_period()
    {
        using var host = new ApplicationTestHost();

        var patient = TestData.CreatePatient();

        var firstOrder = TestData.CreateOrder(patient);
        var first = TestData.CreateOrderTest(firstOrder, testCode: 56, simpleName: "Hgb");
        var second = TestData.CreateOrderTest(firstOrder, testCode: 57, simpleName: "RBC");

        var secondOrder = TestData.CreateOrder(patient);
        var third = TestData.CreateOrderTest(secondOrder, testCode: 56, simpleName: "Hgb");

        host.Db.Seed(
            patient,
            firstOrder,
            first,
            second,
            secondOrder,
            third,
            TestData.CreateTestDefinition(code: 56, name: "Complete Blood Count"),
            TestData.CreateTestDefinition(code: 57, name: "Red Cell Count"));

        var result = await host.Sender.Send(
            new BuildPeriodCensusCommand(
                TestData.Now.AddDays(-1),
                TestData.Now.AddDays(1),
                @"D:\out"),
            CancellationToken.None);

        Assert.Equal(2, result.Rows.Count);
        Assert.Equal(3, result.TotalExecutions);

        // The analyte that was carried out twice is counted twice.
        Assert.Equal(56, result.Rows[0].TestCode);
        Assert.Equal(2, result.Rows[0].ExecutionCount);
        Assert.Equal("Complete Blood Count", result.Rows[0].TestName);

        // And the analyte that was carried out once is counted once.
        Assert.Equal(57, result.Rows[1].TestCode);
        Assert.Equal(1, result.Rows[1].ExecutionCount);
        Assert.Equal("Red Cell Count", result.Rows[1].TestName);
    }

    [Fact]
    public async Task A_test_outside_the_period_is_not_counted()
    {
        using var host = new ApplicationTestHost();

        var patient = TestData.CreatePatient();

        var inside = TestData.CreateOrder(patient);
        var counted = TestData.CreateOrderTest(inside, testCode: 56, simpleName: "Hgb");

        var outside = TestData.CreateOrder(patient, requestDate: TestData.Now.AddDays(-40));
        var ignored = TestData.CreateOrderTest(outside, testCode: 56, simpleName: "Hgb");

        host.Db.Seed(patient, inside, counted, outside, ignored);

        var result = await host.Sender.Send(
            new BuildPeriodCensusCommand(
                TestData.Now.AddDays(-1),
                TestData.Now.AddDays(1),
                @"D:\out"),
            CancellationToken.None);

        Assert.Equal(1, result.TotalExecutions);
        Assert.Equal(1, Assert.Single(result.Rows).ExecutionCount);
    }

    [Fact]
    public async Task A_period_that_ends_before_it_starts_is_rejected_by_validation()
    {
        using var host = new ApplicationTestHost();

        await Assert.ThrowsAsync<RequestValidationException>(() =>
            host.Sender.Send(
                new BuildPeriodCensusCommand(TestData.Now.AddDays(1), TestData.Now, @"D:\out"),
                CancellationToken.None));
    }

    [Fact]
    public async Task The_census_is_written_to_a_document()
    {
        using var host = new ApplicationTestHost();

        var patient = TestData.CreatePatient();
        var order = TestData.CreateOrder(patient);
        var orderTest = TestData.CreateOrderTest(order, testCode: 56, simpleName: "Hgb");

        host.Db.Seed(patient, order, orderTest);

        var result = await host.Sender.Send(
            new BuildPeriodCensusCommand(
                TestData.Now.AddDays(-1),
                TestData.Now.AddDays(1),
                @"D:\out"),
            CancellationToken.None);

        Assert.Equal(1, host.Pdf.CallCount);
        Assert.Equal(@"D:\out", host.Pdf.LastDestinationDirectory);
        Assert.NotNull(result.Document);
    }
}
