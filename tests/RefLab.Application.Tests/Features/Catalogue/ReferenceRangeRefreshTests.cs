using RefLab.Application.Common;
using RefLab.Application.Features.Catalogue;
using RefLab.Application.Tests.Fakes;
using RefLab.Domain.ClinicalKnowledge;
using RefLab.Domain.Enums;
using RefLab.Domain.Patients;
using RefLab.Domain.ValueObjects;

namespace RefLab.Application.Tests.Features.Catalogue;

/// <summary>
/// The refresh of the reference range that is frozen onto a requested test.
/// </summary>
public class ReferenceRangeRefreshTests
{
    [Fact]
    public async Task A_refresh_changes_the_snapshot_and_the_printed_range_and_records_the_operator()
    {
        using var host = new ApplicationTestHost();

        var (patient, orderTest) = SeedOrder(host);

        var range = await host.Sender.Send(
            new GetReferenceRangeForPatientQuery(patient.Id.Value, 56, orderTest.Id),
            CancellationToken.None);

        // The range that applies now is the one that is frozen onto the row.
        Assert.Equal(13m, range.LowLimit);
        Assert.Equal("Male 13 - 17", range.RangeText);

        Assert.NotNull(orderTest.ReferenceSnapshot);
        Assert.Equal(13m, orderTest.ReferenceSnapshot!.Interval.LowLimit);
        Assert.Equal("Male 13 - 17", orderTest.ReferenceSnapshot.Interval.RangeText);

        // The refresh is recorded against the operator who performed it and
        // against the moment it was performed.
        Assert.Equal("lab.tech", orderTest.EditedBy);
        Assert.Equal(TestData.Now, orderTest.EditedAt);
        Assert.Equal(TestData.Now, orderTest.ReferenceSnapshot.CapturedAt);
    }

    [Fact]
    public async Task A_reviewed_result_refuses_a_refresh_without_the_override()
    {
        using var host = new ApplicationTestHost();

        var (patient, orderTest) = SeedOrder(host);

        orderTest.EnterResult(ResultValue.FromNumber(13.4m), TestData.Now, "lab.tech");
        orderTest.ConfirmReviewed(TestData.Now, "lab.tech");

        var exception = await Assert.ThrowsAsync<ConflictException>(() =>
            host.Sender.Send(
                new GetReferenceRangeForPatientQuery(patient.Id.Value, 56, orderTest.Id),
                CancellationToken.None));

        Assert.Contains("override", exception.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Null(orderTest.ReferenceSnapshot);
    }

    [Fact]
    public async Task A_reviewed_result_is_refreshed_with_the_explicit_override()
    {
        using var host = new ApplicationTestHost();

        var (patient, orderTest) = SeedOrder(host);

        orderTest.EnterResult(ResultValue.FromNumber(13.4m), TestData.Now, "lab.tech");
        orderTest.ConfirmReviewed(TestData.Now, "lab.tech");

        var range = await host.Sender.Send(
            new GetReferenceRangeForPatientQuery(
                patient.Id.Value,
                56,
                orderTest.Id,
                OverrideReleasedResult: true),
            CancellationToken.None);

        Assert.Equal(13m, range.LowLimit);
        Assert.Equal(13m, orderTest.ReferenceSnapshot!.Interval.LowLimit);

        // The override is on the record: the row carries the operator who
        // performed the refresh and the moment it was performed.
        Assert.Equal("lab.tech", orderTest.EditedBy);
        Assert.Equal(TestData.Now, orderTest.EditedAt);
    }

    [Fact]
    public async Task A_refresh_of_a_test_of_another_patient_is_refused()
    {
        using var host = new ApplicationTestHost();

        var patient = TestData.CreatePatient(sex: Sex.Male, age: 30m);
        var other = TestData.CreatePatient(sex: Sex.Male, age: 30m, name: "another patient");

        var order = TestData.CreateOrder(patient);
        var orderTest = TestData.CreateOrderTest(order);

        host.Db.Seed(patient, other, order, orderTest);
        host.Db.Seed(CreateRange(2));

        await Assert.ThrowsAsync<ConflictException>(() =>
            host.Sender.Send(
                new GetReferenceRangeForPatientQuery(other.Id.Value, 56, orderTest.Id),
                CancellationToken.None));
    }

    /// <summary>
    /// A refreshed range is judged against the age the patient had when the
    /// test was ordered.
    /// </summary>
    /// <remarks>
    /// A patient returns to the laboratory years after the visit whose
    /// result is being refreshed. The age of the patient on their most
    /// recent visit is not the age they had on the visit that is refreshed,
    /// and a range that was judged against it would re-point a historical
    /// result at the band of the patient's present age — an infant's
    /// haemoglobin judged against the band of an adult, and the report
    /// printing the new limits as if they had always applied.
    /// </remarks>
    [Fact]
    public async Task A_refresh_is_judged_against_the_age_of_the_visit_that_is_refreshed()
    {
        using var host = new ApplicationTestHost();

        var patient = Patient.Create(
            "A patient of two visits",
            Sex.Female,
            birthDate: new DateOnly(2025, 9, 1));

        var firstVisit = TestData.CreateOrder(
            patient,
            requestDate: new DateTimeOffset(2026, 1, 15, 9, 0, 0, TimeSpan.Zero));

        var firstTest = TestData.CreateOrderTest(firstVisit);

        var secondVisit = TestData.CreateOrder(
            patient,
            requestDate: new DateTimeOffset(2045, 9, 1, 9, 0, 0, TimeSpan.Zero));

        var secondTest = TestData.CreateOrderTest(secondVisit);

        host.Db.Seed(patient, firstVisit, firstTest, secondVisit, secondTest);
        host.Db.Seed(CreateInfantBand(2), CreateAdultBand(3));

        // The first visit: the patient is four months old, and the band of
        // the infant applies.
        var infant = await host.Sender.Send(
            new GetReferenceRangeForPatientQuery(patient.Id.Value, 56, firstTest.Id),
            CancellationToken.None);

        Assert.Equal("Female 2 - 4 months", infant.RangeText);
        Assert.Equal("Female 2 - 4 months", firstTest.ReferenceSnapshot!.Interval.RangeText);

        // The second visit: the patient is twenty years old, and the band of
        // the adult applies.
        var adult = await host.Sender.Send(
            new GetReferenceRangeForPatientQuery(patient.Id.Value, 56, secondTest.Id),
            CancellationToken.None);

        Assert.Equal("Female 18 - 45 years", adult.RangeText);
        Assert.Equal("Female 18 - 45 years", secondTest.ReferenceSnapshot!.Interval.RangeText);
    }

    private static (Patient Patient, OrderTest OrderTest) SeedOrder(
        ApplicationTestHost host)
    {
        var patient = TestData.CreatePatient(sex: Sex.Male, age: 30m);
        var order = TestData.CreateOrder(patient);
        var orderTest = TestData.CreateOrderTest(order);

        host.Db.Seed(patient, order, orderTest);
        host.Db.Seed(CreateRange(2));

        return (patient, orderTest);
    }

    private static ReferenceRange CreateInfantBand(int id) =>
        ReferenceRange.Create(
            id,
            56,
            "Hgb",
            11,
            SexScope.Female,
            AgeBand.Create(0m, 4m, AgeUnit.Months),
            ReferenceInterval.Create(
                lowLimit: 11m,
                highLimit: 13m,
                rangeText: "Female 2 - 4 months"));

    private static ReferenceRange CreateAdultBand(int id) =>
        ReferenceRange.Create(
            id,
            56,
            "Hgb",
            11,
            SexScope.Female,
            AgeBand.Create(18m, 45m, AgeUnit.Years),
            ReferenceInterval.Create(
                lowLimit: 12m,
                highLimit: 15.5m,
                rangeText: "Female 18 - 45 years"));

    private static ReferenceRange CreateRange(int id) =>
        ReferenceRange.Create(
            id,
            56,
            "Hgb",
            11,
            SexScope.Male,
            AgeBand.Create(0m, 120m, AgeUnit.Years),
            ReferenceInterval.Create(
                lowLimit: 13m,
                highLimit: 17m,
                rangeText: "Male 13 - 17"));
}
