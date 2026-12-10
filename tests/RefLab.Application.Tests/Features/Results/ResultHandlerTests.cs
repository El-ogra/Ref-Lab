using RefLab.Application.Common;
using RefLab.Application.Features.Billing;
using RefLab.Application.Features.Catalogue;
using RefLab.Application.Features.Results;
using RefLab.Application.Tests.Fakes;
using RefLab.Domain.Auditing;
using RefLab.Domain.Billing;
using RefLab.Domain.Enums;
using RefLab.Domain.Patients;
using RefLab.Domain.ValueObjects;

namespace RefLab.Application.Tests.Features.Results;

public class OrderTestsHandlerTests
{
    [Fact]
    public async Task A_requested_test_freezes_the_applicable_reference_range()
    {
        using var host = new ApplicationTestHost();
        var patient = TestData.CreatePatient(sex: Sex.Male, age: 30m);
        var order = TestData.CreateOrder(patient);

        host.Db.Seed(patient, order, TestData.CreateTestDefinition(), TestData.CreateReferenceRange());

        var result = await host.Sender.Send(
            new OrderTestsCommand(order.Id, new[] { 56 }),
            CancellationToken.None);

        Assert.Single(result);
        Assert.Equal(56, result[0].TestCode);
        Assert.NotNull(host.Db.Items<OrderTest>().Single().ReferenceSnapshot);
    }

    [Fact]
    public async Task A_condition_qualified_range_is_frozen_for_a_patient_who_carries_the_condition()
    {
        using var host = new ApplicationTestHost();
        var patient = TestData.CreatePatient(sex: Sex.Female, age: 30m, conditionCode: "Pregnant");
        var order = TestData.CreateOrder(patient);

        host.Db.Seed(
            patient,
            order,
            TestData.CreateTestDefinition(),
            TestData.CreateReferenceRange(id: 1, low: 12m, high: 16m),
            TestData.CreateReferenceRange(id: 2, low: 10m, high: 14m, referenceRangeType: "1", conditionCode: "Pregnant"));

        await host.Sender.Send(
            new OrderTestsCommand(order.Id, new[] { 56 }),
            CancellationToken.None);

        var snapshot = host.Db.Items<OrderTest>().Single().ReferenceSnapshot;

        Assert.NotNull(snapshot);
        Assert.Equal(10m, snapshot!.Interval.LowLimit);
        Assert.Equal("Pregnant", snapshot.ConditionCode);
    }

    [Fact]
    public async Task A_condition_qualified_range_does_not_apply_to_a_patient_without_the_condition()
    {
        using var host = new ApplicationTestHost();
        var patient = TestData.CreatePatient(sex: Sex.Female, age: 30m);
        var order = TestData.CreateOrder(patient);

        host.Db.Seed(
            patient,
            order,
            TestData.CreateTestDefinition(),
            TestData.CreateReferenceRange(id: 1, low: 12m, high: 16m),
            TestData.CreateReferenceRange(id: 2, low: 10m, high: 14m, referenceRangeType: "1", conditionCode: "Pregnant"));

        await host.Sender.Send(
            new OrderTestsCommand(order.Id, new[] { 56 }),
            CancellationToken.None);

        var snapshot = host.Db.Items<OrderTest>().Single().ReferenceSnapshot;

        Assert.NotNull(snapshot);
        Assert.Equal(12m, snapshot!.Interval.LowLimit);
    }

    [Fact]
    public async Task The_catalogue_price_is_attached_to_the_requested_test()
    {
        using var host = new ApplicationTestHost();
        var patient = TestData.CreatePatient();
        var order = TestData.CreateOrder(patient);

        host.Db.Seed(patient, order, TestData.CreateTestDefinition(patientPrice: 150m));

        var result = await host.Sender.Send(
            new OrderTestsCommand(order.Id, new[] { 56 }),
            CancellationToken.None);

        Assert.Equal(150m, result[0].Price);
    }

    [Fact]
    public async Task An_empty_request_is_rejected_by_validation()
    {
        using var host = new ApplicationTestHost();
        var patient = TestData.CreatePatient();
        var order = TestData.CreateOrder(patient);
        host.Db.Seed(patient, order);

        await Assert.ThrowsAsync<RequestValidationException>(() =>
            host.Sender.Send(new OrderTestsCommand(order.Id, Array.Empty<int>()), CancellationToken.None));
    }

    [Fact]
    public async Task An_unknown_test_is_rejected()
    {
        using var host = new ApplicationTestHost();
        var patient = TestData.CreatePatient();
        var order = TestData.CreateOrder(patient);
        host.Db.Seed(patient, order);

        await Assert.ThrowsAsync<NotFoundException>(() =>
            host.Sender.Send(new OrderTestsCommand(order.Id, new[] { 999 }), CancellationToken.None));
    }

    [Fact]
    public async Task An_unknown_order_is_rejected()
    {
        using var host = new ApplicationTestHost();

        await Assert.ThrowsAsync<NotFoundException>(() =>
            host.Sender.Send(new OrderTestsCommand(Guid.NewGuid(), new[] { 56 }), CancellationToken.None));
    }
}

public class EnterResultHandlerTests
{
    [Fact]
    public async Task A_entered_result_is_classified_against_the_frozen_range()
    {
        using var host = new ApplicationTestHost();
        var patient = TestData.CreatePatient();
        var order = TestData.CreateOrder(patient);
        var orderTest = TestData.CreateOrderTest(order);

        orderTest.AttachReferenceSnapshot(ReferenceSnapshot.Capture(
            TestData.CreateReferenceRange(),
            DateTimeOffset.UtcNow));

        host.Db.Seed(patient, order, orderTest);

        var result = await host.Sender.Send(
            new EnterResultCommand(orderTest.Id, "18.5"),
            CancellationToken.None);

        Assert.Equal("18.5", result.ResultText);
        Assert.Equal(18.5m, result.ResultValue);
        Assert.Equal("High", result.Classification);
    }

    [Fact]
    public async Task A_qualitative_result_the_laboratory_never_configured_is_unclassified()
    {
        using var host = new ApplicationTestHost();
        var patient = TestData.CreatePatient();
        var order = TestData.CreateOrder(patient);
        var orderTest = TestData.CreateOrderTest(order);

        host.Db.Seed(patient, order, orderTest);

        var result = await host.Sender.Send(
            new EnterResultCommand(orderTest.Id, "Positive"),
            CancellationToken.None);

        Assert.Equal("Positive", result.ResultText);
        Assert.Null(result.ResultValue);

        // The wording is reported exactly as it was entered, and it carries no
        // interpretation: the laboratory never said what it means.
        Assert.Equal("Unclassified", result.Classification);
    }

    [Fact]
    public async Task A_qualitative_result_carries_the_interpretation_the_laboratory_configured()
    {
        using var host = new ApplicationTestHost();
        var patient = TestData.CreatePatient();
        var order = TestData.CreateOrder(patient);
        var orderTest = TestData.CreateOrderTest(order);

        host.Db.Seed(patient, order, orderTest);

        await host.Sender.Send(
            new ManageTestOutcomesCommand(
                orderTest.TestCode,
                OutcomeText: "Positive",
                Classification: OutcomeClassification.Abnormal),
            CancellationToken.None);

        var result = await host.Sender.Send(
            new EnterResultCommand(orderTest.Id, "Positive"),
            CancellationToken.None);

        Assert.Equal("Abnormal", result.Classification);
    }

    [Fact]
    public async Task An_empty_result_value_is_rejected_by_validation()
    {
        using var host = new ApplicationTestHost();

        await Assert.ThrowsAsync<RequestValidationException>(() =>
            host.Sender.Send(new EnterResultCommand(Guid.NewGuid(), "  "), CancellationToken.None));
    }

    [Fact]
    public async Task An_unknown_requested_test_is_rejected()
    {
        using var host = new ApplicationTestHost();

        await Assert.ThrowsAsync<NotFoundException>(() =>
            host.Sender.Send(new EnterResultCommand(Guid.NewGuid(), "12"), CancellationToken.None));
    }
}

public class ReviewResultHandlerTests
{
    [Fact]
    public async Task A_result_is_confirmed_as_reviewed()
    {
        using var host = new ApplicationTestHost();
        var patient = TestData.CreatePatient();
        var order = TestData.CreateOrder(patient);
        var orderTest = TestData.CreateOrderTest(order);
        orderTest.EnterResult(ResultValue.FromNumber(13.4m), DateTimeOffset.UtcNow, "lab.tech");

        host.Db.Seed(patient, order, orderTest);

        var result = await host.Sender.Send(
            new ReviewResultCommand(orderTest.Id),
            CancellationToken.None);

        Assert.True(result.IsReviewed);
        Assert.Equal("Reviewed", result.State.ToString());
    }

    [Fact]
    public async Task A_result_that_was_never_entered_cannot_be_reviewed()
    {
        using var host = new ApplicationTestHost();
        var patient = TestData.CreatePatient();
        var order = TestData.CreateOrder(patient);
        var orderTest = TestData.CreateOrderTest(order);

        host.Db.Seed(patient, order, orderTest);

        await Assert.ThrowsAsync<ConflictException>(() =>
            host.Sender.Send(new ReviewResultCommand(orderTest.Id), CancellationToken.None));
    }
}

public class PrintResultReportHandlerTests
{
    private static (PatientOrder Order, OrderTest OrderTest, Patient Patient) SeedReviewed(ApplicationTestHost host)
    {
        var patient = TestData.CreatePatient();
        var order = TestData.CreateOrder(patient);
        var orderTest = TestData.CreateOrderTest(order);
        orderTest.EnterResult(ResultValue.FromNumber(13.4m), DateTimeOffset.UtcNow, "lab.tech");
        orderTest.ConfirmReviewed(DateTimeOffset.UtcNow, "lab.tech");

        host.Db.Seed(patient, order, orderTest);

        return (order, orderTest, patient);
    }

    [Fact]
    public async Task A_reviewed_result_is_rendered_exported_and_audited()
    {
        using var host = new ApplicationTestHost();
        var (_, orderTest, _) = SeedReviewed(host);

        var result = await host.Sender.Send(
            new PrintResultReportCommand(orderTest.Id, ReportCategory.Individual, @"D:\PDF\Individual"),
            CancellationToken.None);

        Assert.Equal(1, host.Renderer.CallCount);
        Assert.Equal(1, host.Pdf.CallCount);
        Assert.Equal(@"D:\PDF\Individual", host.Pdf.LastDestinationDirectory);
        Assert.Equal(1984, result.SequenceNumber);
        Assert.Single(host.Db.Items<PrintAudit>());
    }

    [Fact]
    public async Task An_unreviewed_result_cannot_be_printed()
    {
        using var host = new ApplicationTestHost();
        var patient = TestData.CreatePatient();
        var order = TestData.CreateOrder(patient);
        var orderTest = TestData.CreateOrderTest(order);
        host.Db.Seed(patient, order, orderTest);

        await Assert.ThrowsAsync<ConflictException>(() =>
            host.Sender.Send(
                new PrintResultReportCommand(orderTest.Id, ReportCategory.Individual, @"D:\PDF"),
                CancellationToken.None));

        Assert.Equal(0, host.Renderer.CallCount);
    }

    [Fact]
    public async Task The_patient_result_report_carries_every_result_of_the_order_grouped_by_sub_group()
    {
        using var host = new ApplicationTestHost();
        var patient = TestData.CreatePatient();
        var order = TestData.CreateOrder(patient);

        var first = TestData.CreateOrderTest(order, 56, "Hgb", 11);
        first.EnterResult(ResultValue.FromNumber(13.4m), DateTimeOffset.UtcNow, "lab.tech");
        first.ConfirmReviewed(DateTimeOffset.UtcNow, "lab.tech");

        var second = TestData.CreateOrderTest(order, 12, "Glucose", 13);
        second.EnterResult(ResultValue.FromNumber(95m), DateTimeOffset.UtcNow, "lab.tech");
        second.ConfirmReviewed(DateTimeOffset.UtcNow, "lab.tech");

        host.Db.Seed(patient, order, first, second);

        var result = await host.Sender.Send(
            new PrintPatientResultReportCommand(order.Id, ReportCategory.Individual, @"D:\PDF\Individual"),
            CancellationToken.None);

        Assert.Equal(1, host.Renderer.CallCount);
        Assert.Equal(2, result.Sections.Count);
        Assert.Equal("Hgb", result.Sections[0].Rows[0].TestName);
        Assert.Equal("Glucose", result.Sections[1].Rows[0].TestName);
        Assert.Equal(2, host.Db.Items<PrintAudit>().Count());
    }

    [Fact]
    public async Task An_unreviewed_result_cannot_be_printed_on_the_patient_report()
    {
        using var host = new ApplicationTestHost();
        var patient = TestData.CreatePatient();
        var order = TestData.CreateOrder(patient);
        var orderTest = TestData.CreateOrderTest(order);
        orderTest.EnterResult(ResultValue.FromNumber(13.4m), DateTimeOffset.UtcNow, "lab.tech");

        host.Db.Seed(patient, order, orderTest);

        await Assert.ThrowsAsync<ConflictException>(() =>
            host.Sender.Send(
                new PrintPatientResultReportCommand(order.Id, ReportCategory.Individual, @"D:\PDF"),
                CancellationToken.None));

        Assert.Equal(0, host.Renderer.CallCount);
    }

    [Fact]
    public async Task An_order_without_a_result_cannot_be_printed_on_the_patient_report()
    {
        using var host = new ApplicationTestHost();
        var patient = TestData.CreatePatient();
        var order = TestData.CreateOrder(patient);
        var orderTest = TestData.CreateOrderTest(order);

        host.Db.Seed(patient, order, orderTest);

        await Assert.ThrowsAsync<NotFoundException>(() =>
            host.Sender.Send(
                new PrintPatientResultReportCommand(order.Id, ReportCategory.Individual, @"D:\PDF"),
                CancellationToken.None));

        Assert.Equal(0, host.Renderer.CallCount);
    }

    [Fact]
    public async Task The_print_sequence_advances_with_every_report()
    {
        using var host = new ApplicationTestHost();
        var (_, orderTest, _) = SeedReviewed(host);

        var first = await host.Sender.Send(
            new PrintResultReportCommand(orderTest.Id, ReportCategory.Individual, @"D:\PDF"),
            CancellationToken.None);

        var second = await host.Sender.Send(
            new PrintResultReportCommand(orderTest.Id, ReportCategory.Individual, @"D:\PDF"),
            CancellationToken.None);

        Assert.Equal(1984, first.SequenceNumber);
        Assert.Equal(1985, second.SequenceNumber);
    }
}

public class HandOverResultsHandlerTests
{
    [Fact]
    public async Task Reviewed_results_are_handed_over_and_the_account_is_settled()
    {
        using var host = new ApplicationTestHost();
        var patient = TestData.CreatePatient();
        var order = TestData.CreateOrder(patient);
        var orderTest = TestData.CreateOrderTest(order);
        orderTest.EnterResult(ResultValue.FromNumber(13.4m), DateTimeOffset.UtcNow, "lab.tech");
        orderTest.ConfirmReviewed(DateTimeOffset.UtcNow, "lab.tech");

        // The account is settled at the hand-over. The order therefore
        // carries the price of the visit, and the amount the command carries
        // settles it exactly.
        order.SetAmounts(Money.Create(150m, "EGP"), Money.Create(150m, "EGP"));

        host.Db.Seed(patient, order, orderTest);

        var result = await host.Sender.Send(
            new HandOverResultsCommand(order.Id, 150m),
            CancellationToken.None);

        Assert.True(result[0].IsGiven);
        Assert.Single(host.Db.Items<Payment>());
        Assert.True(order.IsComplete);
    }

    [Fact]
    public async Task An_unreviewed_result_cannot_be_handed_over()
    {
        using var host = new ApplicationTestHost();
        var patient = TestData.CreatePatient();
        var order = TestData.CreateOrder(patient);
        var orderTest = TestData.CreateOrderTest(order);
        host.Db.Seed(patient, order, orderTest);

        await Assert.ThrowsAsync<ConflictException>(() =>
            host.Sender.Send(new HandOverResultsCommand(order.Id), CancellationToken.None));
    }

    [Fact]
    public async Task An_order_without_a_test_cannot_be_handed_over()
    {
        using var host = new ApplicationTestHost();
        var patient = TestData.CreatePatient();
        var order = TestData.CreateOrder(patient);
        host.Db.Seed(patient, order);

        await Assert.ThrowsAsync<ConflictException>(() =>
            host.Sender.Send(new HandOverResultsCommand(order.Id), CancellationToken.None));
    }

    [Fact]
    public async Task An_account_that_is_not_settled_cannot_be_handed_over()
    {
        using var host = new ApplicationTestHost();
        var patient = TestData.CreatePatient();
        var order = TestData.CreateOrder(patient);
        var orderTest = TestData.CreateOrderTest(order);
        orderTest.EnterResult(ResultValue.FromNumber(13.4m), DateTimeOffset.UtcNow, "lab.tech");
        orderTest.ConfirmReviewed(DateTimeOffset.UtcNow, "lab.tech");

        order.SetAmounts(Money.Create(300m, "EGP"), Money.Create(300m, "EGP"));

        host.Db.Seed(patient, order, orderTest);

        var exception = await Assert.ThrowsAsync<ConflictException>(() =>
            host.Sender.Send(new HandOverResultsCommand(order.Id), CancellationToken.None));

        // The operator is told what is still outstanding.
        Assert.Contains("300", exception.Message, StringComparison.Ordinal);

        Assert.Empty(host.Db.Items<Payment>());
        Assert.False(order.IsComplete);
        Assert.False(orderTest.IsGiven);
    }

    [Fact]
    public async Task The_hand_over_with_the_exact_amount_settles_the_account()
    {
        using var host = new ApplicationTestHost();
        var patient = TestData.CreatePatient();
        var order = TestData.CreateOrder(patient);
        var orderTest = TestData.CreateOrderTest(order);
        orderTest.EnterResult(ResultValue.FromNumber(13.4m), DateTimeOffset.UtcNow, "lab.tech");
        orderTest.ConfirmReviewed(DateTimeOffset.UtcNow, "lab.tech");

        order.SetAmounts(Money.Create(300m, "EGP"), Money.Create(300m, "EGP"));

        host.Db.Seed(patient, order, orderTest);

        var result = await host.Sender.Send(
            new HandOverResultsCommand(order.Id, 300m),
            CancellationToken.None);

        Assert.True(result[0].IsGiven);
        Assert.True(order.IsComplete);

        var payment = Assert.Single(host.Db.Items<Payment>());

        Assert.Equal(300m, payment.Amount.Amount);
    }

    [Fact]
    public async Task The_hand_over_with_more_than_the_balance_is_refused()
    {
        using var host = new ApplicationTestHost();
        var patient = TestData.CreatePatient();
        var order = TestData.CreateOrder(patient);
        var orderTest = TestData.CreateOrderTest(order);
        orderTest.EnterResult(ResultValue.FromNumber(13.4m), DateTimeOffset.UtcNow, "lab.tech");
        orderTest.ConfirmReviewed(DateTimeOffset.UtcNow, "lab.tech");

        order.SetAmounts(Money.Create(300m, "EGP"), Money.Create(300m, "EGP"));

        host.Db.Seed(patient, order, orderTest);

        await Assert.ThrowsAsync<ConflictException>(() =>
            host.Sender.Send(new HandOverResultsCommand(order.Id, 350m), CancellationToken.None));

        Assert.Empty(host.Db.Items<Payment>());
        Assert.False(order.IsComplete);
        Assert.False(orderTest.IsGiven);
    }

    [Fact]
    public async Task An_order_that_is_already_paid_is_handed_over_without_an_amount()
    {
        using var host = new ApplicationTestHost();
        var patient = TestData.CreatePatient();
        var order = TestData.CreateOrder(patient);
        var orderTest = TestData.CreateOrderTest(order);
        orderTest.EnterResult(ResultValue.FromNumber(13.4m), DateTimeOffset.UtcNow, "lab.tech");
        orderTest.ConfirmReviewed(DateTimeOffset.UtcNow, "lab.tech");

        order.SetAmounts(Money.Create(300m, "EGP"), Money.Create(300m, "EGP"));

        host.Db.Seed(patient, order, orderTest);

        await host.Sender.Send(new RecordPaymentCommand(order.Id, 300m), CancellationToken.None);

        var result = await host.Sender.Send(
            new HandOverResultsCommand(order.Id),
            CancellationToken.None);

        Assert.True(result[0].IsGiven);
        Assert.True(order.IsComplete);
        Assert.Single(host.Db.Items<Payment>());
    }

    [Fact]
    public async Task The_hand_over_payment_records_the_operator_who_took_it()
    {
        using var host = new ApplicationTestHost();
        var patient = TestData.CreatePatient();
        var order = TestData.CreateOrder(patient);
        var orderTest = TestData.CreateOrderTest(order);
        orderTest.EnterResult(ResultValue.FromNumber(13.4m), DateTimeOffset.UtcNow, "lab.tech");
        orderTest.ConfirmReviewed(DateTimeOffset.UtcNow, "lab.tech");

        order.SetAmounts(Money.Create(300m, "EGP"), Money.Create(300m, "EGP"));

        host.Db.Seed(patient, order, orderTest);

        host.User.OperatorId = 42;
        host.User.OperatorName = "reception.desk";

        await host.Sender.Send(new HandOverResultsCommand(order.Id, 300m), CancellationToken.None);

        var payment = Assert.Single(host.Db.Items<Payment>());

        Assert.Equal(42, payment.OperatorId);
        Assert.Equal("reception.desk", payment.OperatorName);
    }
}
