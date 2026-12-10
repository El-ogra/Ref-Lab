using RefLab.Application.Features.Worksheets;
using RefLab.Application.Tests.Fakes;

namespace RefLab.Application.Tests.Features.Worksheets;

/// <summary>
/// The count headers of the work sheets.
/// </summary>
/// <remarks>
/// <para>
/// The patient work sheet states the number of patients it covers at its
/// head, and the test work sheet states the number of patients the test was
/// performed on at its foot. The two counts are the documented count headers
/// of the work sheets, and they are counted from the rows of the sheet
/// itself, so that a count and the rows it belongs to cannot disagree.
/// </para>
/// </remarks>
public class WorkSheetCountHeaderTests
{
    [Fact]
    public async Task The_patient_work_sheet_carries_the_patient_count_at_its_head()
    {
        using var host = new ApplicationTestHost();

        var first = TestData.CreatePatient("First Patient");
        var second = TestData.CreatePatient("Second Patient");

        // The first patient visits twice, so the sheet lists three visits of
        // two patients.
        var firstVisit = TestData.CreateOrder(first);
        var secondVisit = TestData.CreateOrder(first);
        var thirdVisit = TestData.CreateOrder(second);

        host.Db.Seed(
            first,
            second,
            firstVisit,
            secondVisit,
            thirdVisit,
            TestData.CreateOrderTest(firstVisit),
            TestData.CreateOrderTest(secondVisit),
            TestData.CreateOrderTest(thirdVisit));

        var sheet = await host.Sender.Send(
            new BuildPatientGroupWorkSheetCommand(
                TestData.Now.AddDays(-1),
                TestData.Now.AddDays(1),
                Array.Empty<Guid>(),
                @"D:\out"),
            CancellationToken.None);

        Assert.Equal(3, sheet.RowCount);
        Assert.Equal("Patients: 2", host.Renderer.LastRequest!.Subtitle);
    }

    [Fact]
    public async Task The_test_work_sheet_carries_the_patient_count_at_its_foot()
    {
        using var host = new ApplicationTestHost();

        var first = TestData.CreatePatient("First Patient");
        var second = TestData.CreatePatient("Second Patient");

        var firstOrder = TestData.CreateOrder(first);
        var secondOrder = TestData.CreateOrder(second);

        host.Db.Seed(
            first,
            second,
            firstOrder,
            secondOrder,
            TestData.CreateOrderTest(firstOrder),
            TestData.CreateOrderTest(secondOrder));

        var sheet = await host.Sender.Send(
            new BuildTestGroupWorkSheetCommand(
                TestData.Now.AddDays(-1),
                TestData.Now.AddDays(1),
                @"D:\out",
                TestCode: 56),
            CancellationToken.None);

        Assert.Equal(2, sheet.RowCount);
        Assert.Equal("Patients: 2", host.Renderer.LastRequest!.FooterText);
    }

    [Fact]
    public async Task The_patient_work_sheet_of_a_narrowed_group_counts_only_that_group()
    {
        using var host = new ApplicationTestHost();

        var first = TestData.CreatePatient("First Patient");
        var second = TestData.CreatePatient("Second Patient");

        var firstOrder = TestData.CreateOrder(first);
        var secondOrder = TestData.CreateOrder(second);

        host.Db.Seed(
            first,
            second,
            firstOrder,
            secondOrder,
            TestData.CreateOrderTest(firstOrder),
            TestData.CreateOrderTest(secondOrder));

        var sheet = await host.Sender.Send(
            new BuildPatientGroupWorkSheetCommand(
                TestData.Now.AddDays(-1),
                TestData.Now.AddDays(1),
                new[] { first.Id.Value },
                @"D:\out"),
            CancellationToken.None);

        Assert.Equal(1, sheet.RowCount);
        Assert.Equal("Patients: 1", host.Renderer.LastRequest!.Subtitle);
    }
}
