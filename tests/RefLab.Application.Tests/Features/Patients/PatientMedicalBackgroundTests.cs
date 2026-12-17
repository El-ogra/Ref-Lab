using RefLab.Application.Features.Patients;
using RefLab.Application.Features.Results;
using RefLab.Application.Tests.Fakes;
using RefLab.Domain.Patients;

namespace RefLab.Application.Tests.Features.Patients;

/// <summary>
/// The medical background of the patient and the removal of a requested test.
/// </summary>
public sealed class PatientMedicalBackgroundTests
{
    [Fact]
    public async Task A_treatment_is_recorded_for_the_patient()
    {
        using var host = new ApplicationTestHost();
        var patient = TestData.CreatePatient();

        host.Db.Seed(patient);

        var result = await host.Sender.Send(
            new RecordPatientTreatmentCommand(patient.Id.Value, "Metformin"),
            CancellationToken.None);

        Assert.Equal("Metformin", result.Name);
        Assert.Single(host.Db.Items<PatientTreatment>());
    }

    [Fact]
    public async Task The_background_of_the_patient_is_read_back()
    {
        using var host = new ApplicationTestHost();
        var patient = TestData.CreatePatient();

        host.Db.Seed(patient);

        await host.Sender.Send(
            new RecordPatientTreatmentCommand(patient.Id.Value, "Metformin"),
            CancellationToken.None);

        await host.Sender.Send(
            new RecordPatientImagingCommand(patient.Id.Value, "Ultrasound", DateOnly.FromDateTime(TestData.Now.UtcDateTime)),
            CancellationToken.None);

        var background = await host.Sender.Send(
            new GetPatientMedicalBackgroundQuery(patient.Id.Value, DateOnly.FromDateTime(TestData.Now.UtcDateTime)),
            CancellationToken.None);

        Assert.Single(background.Treatments);
        Assert.Single(background.Imaging);
        Assert.Single(background.RecentImaging);
    }

    [Fact]
    public async Task A_removed_test_takes_its_result_with_it()
    {
        using var host = new ApplicationTestHost();
        var patient = TestData.CreatePatient();
        var order = TestData.CreateOrder(patient);
        var test = TestData.CreateReviewedOrderTest(order);

        host.Db.Seed(patient, order, test);

        var removed = await host.Sender.Send(
            new RemoveOrderTestCommand(test.Id),
            CancellationToken.None);

        Assert.True(removed.HadResult);
        Assert.Empty(host.Db.Items<OrderTest>());
        Assert.Empty(order.Tests);
    }
}
