using RefLab.Application.Common;
using RefLab.Application.Features.Patients;
using RefLab.Application.Tests.Fakes;
using RefLab.Domain.Enums;
using RefLab.Domain.Patients;
using RefLab.Domain.ValueObjects;

namespace RefLab.Application.Tests.Features.Patients;

/// <summary>
/// The work-control criteria added to the patient search by P7-01.
/// </summary>
public class PatientSearchCriteriaTests
{
    [Fact]
    public async Task The_original_name_search_still_works()
    {
        using var host = new ApplicationTestHost();
        host.Db.Seed(
            TestData.CreatePatient("Ahmad Ali"),
            TestData.CreatePatient("Other Name"));

        var result = await host.Sender.Send(
            new SearchPatientsQuery("Ahmad", null, PageRequest.First()),
            CancellationToken.None);

        Assert.Equal(1, result.TotalCount);
        Assert.Equal("Ahmad Ali", result.Items[0].Name);
    }

    [Fact]
    public async Task The_physician_criterion_selects_only_his_patients()
    {
        using var host = new ApplicationTestHost();
        var wanted = TestData.CreatePatient("Wanted");
        wanted.SetReferringPhysician("DR-1");
        var other = TestData.CreatePatient("Other");
        other.SetReferringPhysician("DR-2");
        host.Db.Seed(wanted, other);

        var result = await host.Sender.Send(
            new SearchPatientsQuery(null, null, PageRequest.First(), PhysicianCode: "DR-1"),
            CancellationToken.None);

        Assert.Equal(1, result.TotalCount);
        Assert.Equal("Wanted", result.Items[0].Name);
    }

    [Fact]
    public async Task The_sex_and_age_criteria_select_the_expected_patients()
    {
        using var host = new ApplicationTestHost();
        var male = TestData.CreatePatient("Male", Sex.Male, 30m, AgeUnit.Years);
        var female = TestData.CreatePatient("Female", Sex.Female, 45m, AgeUnit.Years);
        var child = TestData.CreatePatient("Child", Sex.Male, 5m, AgeUnit.Years);
        host.Db.Seed(male, female, child);

        var adults = await host.Sender.Send(
            new SearchPatientsQuery(
                null, null, PageRequest.First(),
                SexFilter: Sex.Male, AgeFrom: 18m, AgeTo: 60m, AgeUnitFilter: AgeUnit.Years),
            CancellationToken.None);

        Assert.Equal(1, adults.TotalCount);
        Assert.Equal("Male", adults.Items[0].Name);
    }

    [Fact]
    public async Task The_card_number_criterion_finds_the_patient_of_the_order()
    {
        using var host = new ApplicationTestHost();
        var wanted = TestData.CreatePatient("Card Holder");
        var order = TestData.CreateOrder(wanted);
        order.AttachLegacyIdentifier(OrderIdentifier.Create("AA12BB333CC9X"));
        var other = TestData.CreatePatient("No Card");
        host.Db.Seed(wanted, order, other);

        var result = await host.Sender.Send(
            new SearchPatientsQuery(null, null, PageRequest.First(), CardNumber: "BB333"),
            CancellationToken.None);

        Assert.Equal(1, result.TotalCount);
        Assert.Equal("Card Holder", result.Items[0].Name);
    }

    [Fact]
    public async Task The_test_code_criterion_finds_patients_who_ordered_it()
    {
        using var host = new ApplicationTestHost();
        var wanted = TestData.CreatePatient("Test Ordered");
        var order = TestData.CreateOrder(wanted);
        var test = TestData.CreateOrderTest(order, testCode: 77);
        var other = TestData.CreatePatient("No Test");
        host.Db.Seed(wanted, order, test, other);

        var result = await host.Sender.Send(
            new SearchPatientsQuery(null, null, PageRequest.First(), TestCode: 77),
            CancellationToken.None);

        Assert.Equal(1, result.TotalCount);
        Assert.Equal("Test Ordered", result.Items[0].Name);
    }

    [Fact]
    public async Task The_period_criterion_excludes_orders_outside_it()
    {
        using var host = new ApplicationTestHost();
        var inside = TestData.CreatePatient("Inside");
        host.Db.Seed(inside, TestData.CreateOrder(inside, requestDate: TestData.Now));
        var outside = TestData.CreatePatient("Outside");
        host.Db.Seed(outside, TestData.CreateOrder(outside, requestDate: TestData.Now.AddDays(-10)));

        var result = await host.Sender.Send(
            new SearchPatientsQuery(
                null, null, PageRequest.First(),
                From: TestData.Now.AddDays(-1), To: TestData.Now.AddDays(1)),
            CancellationToken.None);

        Assert.Equal(1, result.TotalCount);
        Assert.Equal("Inside", result.Items[0].Name);
    }

    [Fact]
    public async Task The_not_entered_state_finds_the_patient_whose_result_is_missing()
    {
        using var host = new ApplicationTestHost();
        var unfinished = TestData.CreatePatient("Unfinished");
        var unfinishedOrder = TestData.CreateOrder(unfinished);
        var unfinishedTest = TestData.CreateOrderTest(unfinishedOrder);
        var finished = TestData.CreatePatient("Finished");
        var finishedOrder = TestData.CreateOrder(finished);
        var entered = TestData.CreateOrderTest(finishedOrder);
        entered.EnterResult(ResultValue.FromNumber(13m), TestData.Now, "lab.tech");
        host.Db.Seed(unfinished, unfinishedOrder, unfinishedTest, finished, finishedOrder, entered);

        var result = await host.Sender.Send(
            new SearchPatientsQuery(null, null, PageRequest.First(), WorkState: PatientWorkState.NotEntered),
            CancellationToken.None);

        Assert.Equal(1, result.TotalCount);
        Assert.Equal("Unfinished", result.Items[0].Name);
    }

    [Fact]
    public async Task Each_result_state_selects_the_expected_patient()
    {
        using var host = new ApplicationTestHost();
        var entered = TestData.CreatePatient("Entered");
        var enteredOrder = TestData.CreateOrder(entered);
        var enteredTest = TestData.CreateOrderTest(enteredOrder);
        enteredTest.EnterResult(ResultValue.FromNumber(13m), TestData.Now, "lab.tech");
        host.Db.Seed(entered, enteredOrder, enteredTest);

        var reviewed = TestData.CreatePatient("Reviewed");
        var reviewedOrder = TestData.CreateOrder(reviewed);
        var reviewedTest = TestData.CreateReviewedOrderTest(reviewedOrder);
        host.Db.Seed(reviewed, reviewedOrder, reviewedTest);

        var notReviewed = await host.Sender.Send(
            new SearchPatientsQuery(null, null, PageRequest.First(), WorkState: PatientWorkState.NotReviewed),
            CancellationToken.None);
        Assert.Equal(1, notReviewed.TotalCount);
        Assert.Equal("Entered", notReviewed.Items[0].Name);

        var notPrinted = await host.Sender.Send(
            new SearchPatientsQuery(null, null, PageRequest.First(), WorkState: PatientWorkState.NotPrinted),
            CancellationToken.None);
        Assert.Equal(2, notPrinted.TotalCount);

        var notHandedOver = await host.Sender.Send(
            new SearchPatientsQuery(null, null, PageRequest.First(), WorkState: PatientWorkState.NotHandedOver),
            CancellationToken.None);
        Assert.Equal(2, notHandedOver.TotalCount);
    }

    [Fact]
    public async Task Combined_criteria_are_conjoined()
    {
        using var host = new ApplicationTestHost();
        var wanted = TestData.CreatePatient("Wanted", Sex.Female, 30m, AgeUnit.Years);
        wanted.SetReferringPhysician("DR-1");
        var other = TestData.CreatePatient("Other", Sex.Male, 30m, AgeUnit.Years);
        other.SetReferringPhysician("DR-1");
        host.Db.Seed(wanted, other);

        var result = await host.Sender.Send(
            new SearchPatientsQuery(
                null, null, PageRequest.First(),
                PhysicianCode: "DR-1", SexFilter: Sex.Female, AgeFrom: 20m, AgeTo: 40m),
            CancellationToken.None);

        Assert.Equal(1, result.TotalCount);
        Assert.Equal("Wanted", result.Items[0].Name);
    }
}
