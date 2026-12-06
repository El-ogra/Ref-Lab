using RefLab.Application.Common;
using RefLab.Application.Features.Results;
using RefLab.Application.Tests.Fakes;
using RefLab.Domain.Enums;
using RefLab.Domain.Identity;

namespace RefLab.Application.Tests.Features.Results;

/// <summary>
/// Entering a result and issuing the report that carries it is one action,
/// and it is persisted as one transaction.
/// </summary>
public class EnterResultAndIssueReportTests
{
    [Fact]
    public async Task The_result_is_entered_confirmed_and_the_report_is_issued_in_one_action()
    {
        using var host = new ApplicationTestHost();
        var patient = TestData.CreatePatient();
        var order = TestData.CreateOrder(patient);
        var orderTest = TestData.CreateOrderTest(order);
        host.Db.Seed(patient, order, orderTest);

        var result = await host.Sender.Send(
            new EnterResultAndIssueReportCommand(
                orderTest.Id,
                "13.4",
                Unit: "g/dL",
                DestinationDirectory: "C:\reports"),
            CancellationToken.None);

        Assert.Equal(orderTest.Id, result.OrderTestId);
        Assert.True(orderTest.IsResultFinished);
        Assert.True(orderTest.IsResultReviewed);
        Assert.True(orderTest.IsResultPrinted);
        Assert.Equal(1, host.Pdf.CallCount);
        Assert.Single(host.Db.Items<Domain.Auditing.PrintAudit>());
    }

    [Fact]
    public async Task The_entered_value_is_the_value_of_the_result()
    {
        using var host = new ApplicationTestHost();
        var patient = TestData.CreatePatient();
        var order = TestData.CreateOrder(patient);
        var orderTest = TestData.CreateOrderTest(order);
        host.Db.Seed(patient, order, orderTest);

        await host.Sender.Send(
            new EnterResultAndIssueReportCommand(orderTest.Id, "13.4"),
            CancellationToken.None);

        Assert.Equal("13.4", orderTest.Result?.Text);
    }

    [Fact]
    public async Task An_operator_without_the_report_permission_may_not_issue_a_report()
    {
        using var host = new ApplicationTestHost(grantAllPermissions: false);
        host.User.Permissions.Add(Permission.EnterResults);

        var patient = TestData.CreatePatient();
        var order = TestData.CreateOrder(patient);
        var orderTest = TestData.CreateOrderTest(order);
        host.Db.Seed(patient, order, orderTest);

        await Assert.ThrowsAsync<ForbiddenException>(() =>
            host.Sender.Send(
                new EnterResultAndIssueReportCommand(orderTest.Id, "13.4"),
                CancellationToken.None));

        Assert.False(orderTest.IsResultFinished);
        Assert.Equal(0, host.Pdf.CallCount);
    }

    [Fact]
    public async Task An_unknown_requested_test_is_rejected()
    {
        using var host = new ApplicationTestHost();

        await Assert.ThrowsAsync<NotFoundException>(() =>
            host.Sender.Send(
                new EnterResultAndIssueReportCommand(Guid.NewGuid(), "13.4"),
                CancellationToken.None));
    }

    [Fact]
    public async Task A_result_without_a_value_is_rejected_by_validation()
    {
        using var host = new ApplicationTestHost();

        await Assert.ThrowsAsync<RequestValidationException>(() =>
            host.Sender.Send(
                new EnterResultAndIssueReportCommand(Guid.NewGuid(), " "),
                CancellationToken.None));
    }
}
