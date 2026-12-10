using RefLab.Application.Abstractions;
using RefLab.Application.Features.Reporting;
using RefLab.Application.Features.Results;
using RefLab.Domain.Enums;
using RefLab.Domain.Patients;
using RefLab.Integration.Tests.Integration;

namespace RefLab.Integration.Tests.Workflow;

/// <summary>
/// The patient's history, exercised against the real application and the real
/// database.
/// </summary>
/// <remarks>
/// <para>
/// The capture of the history and the presentation of it are one task: a
/// history that is captured but never shown is an empty table, and a history
/// that is shown but never captured is always empty. The tests therefore
/// cover the capture, the report that carries the previous result, and the
/// history document, in one flow.
/// </para>
/// <para>
/// Every value used here is synthetic.
/// </para>
/// </remarks>
public sealed class PatientHistoryIntegrationTests : IClassFixture<IntegrationTestHostFixture>
{
    private readonly IntegrationTestHostFixture _fixture;

    /// <summary>Initialises a new test class.</summary>
    /// <param name="fixture">The fixture that stands up the application.</param>
    public PatientHistoryIntegrationTests(IntegrationTestHostFixture fixture)
    {
        _fixture = fixture;
    }

    /// <summary>The host under test.</summary>
    private IntegrationTestHost Host => _fixture.Host;

    /// <summary>
    /// A patient with two visits: the second visit's report carries the
    /// result of the first visit, and the history document lists both visits.
    /// </summary>
    [Fact]
    public async Task A_repeated_test_carries_the_previous_result_and_the_history_lists_both_visits()
    {
        Host.EstablishSession(_fixture.OperatorId);

        var suffix = SyntheticData.Unique();

        var (patientId, _, secondOrderId) = await SeedTwoVisitsAsync(suffix);

        // The history of the patient carries the previous result.
        var sheets = Host.ReadAll<PatientHistory>()
            .Where(sheet => sheet.PatientId.Value == patientId)
            .ToArray();

        var sheet = Assert.Single(sheets);

        var recorded = PatientHistorySheet.ReadPreviousResult(sheet);

        Assert.NotNull(recorded);
        Assert.Equal("4.0", recorded!.Value);
        Assert.Equal(IntegrationTestHostFixture.SharedTestCode, recorded.TestCode);

        var destination = Path.Combine(Path.GetTempPath(), "RefLab-Phase6", suffix);

        try
        {
            // The report of the second visit carries the result of the first.
            var report = await Host.Mediator.Send(new ProducePatientReportCommand(
                secondOrderId,
                new[] { IntegrationTestHostFixture.SharedTestCode },
                ReportCategory.Individual,
                destination));

            Assert.Single(report.Rows);
            Assert.NotNull(report.Document);

            var reportText = PdfTextReader.ExtractText(report.Document!.FullPath);

            Assert.Contains("PREVIOUS RESULT", reportText, StringComparison.Ordinal);
            Assert.Contains("4.0", reportText, StringComparison.Ordinal);

            // And the history document lists both visits with their results.
            var history = await Host.Mediator.Send(new ProducePatientHistoryReportCommand(
                DateTimeOffset.UtcNow.AddDays(-90),
                DateTimeOffset.UtcNow.AddDays(1),
                new[] { patientId },
                destination));

            Assert.Equal(2, history.VisitCount);
            Assert.Equal(1, history.PatientCount);
            Assert.NotNull(history.Document);

            var historyText = PdfTextReader.ExtractText(history.Document!.FullPath);

            Assert.Contains("4.0", historyText, StringComparison.Ordinal);
            Assert.Contains("3.0", historyText, StringComparison.Ordinal);
        }
        finally
        {
            if (Directory.Exists(destination))
            {
                Directory.Delete(destination, recursive: true);
            }
        }

        Assert.NotEqual(Guid.Empty, secondOrderId);
    }

    /// <summary>
    /// A first occurrence records nothing: the history of a patient who has
    /// never had the analyte measured before stays empty.
    /// </summary>
    [Fact]
    public async Task A_first_occurrence_records_no_previous_result()
    {
        Host.EstablishSession(_fixture.OperatorId);

        var suffix = SyntheticData.Unique();

        var patientId = await SeedOneVisitAsync(suffix);

        var sheets = Host.ReadAll<PatientHistory>()
            .Where(sheet => sheet.PatientId.Value == patientId)
            .ToArray();

        Assert.Empty(sheets);
    }

    /// <summary>
    /// Seeds one visit of one patient.
    /// </summary>
    /// <param name="suffix">The unique fragment of the synthetic name.</param>
    /// <returns>The identifier of the patient.</returns>
    private async Task<Guid> SeedOneVisitAsync(string suffix)
    {
        var unitOfWork = (IUnitOfWork)Host.Context;

        var patient = Patient.Create(
            SyntheticData.PatientName(suffix),
            Sex.Male,
            40m,
            AgeUnit.Years);

        unitOfWork.Add(patient);

        await unitOfWork.SaveChangesAsync();

        var order = PatientOrder.Create(
            patient.Id,
            DateTimeOffset.UtcNow.AddDays(-30),
            "EGP",
            "synthetic.operator");

        unitOfWork.Add(order);

        await unitOfWork.SaveChangesAsync();

        var ordered = Assert.Single(await Host.Mediator.Send(new OrderTestsCommand(
            order.Id,
            new[] { IntegrationTestHostFixture.SharedTestCode })));

        await Host.Mediator.Send(new EnterResultCommand(ordered.Id, "4.0", "u"));

        return patient.Id.Value;
    }

    private async Task<(Guid PatientId, Guid FirstOrderId, Guid SecondOrderId)> SeedTwoVisitsAsync(
        string suffix)
    {
        var unitOfWork = (IUnitOfWork)Host.Context;

        var patient = Patient.Create(
            SyntheticData.PatientName(suffix),
            Sex.Male,
            40m,
            AgeUnit.Years);

        unitOfWork.Add(patient);

        await unitOfWork.SaveChangesAsync();

        // The first visit, a month ago.
        var firstOrder = PatientOrder.Create(
            patient.Id,
            DateTimeOffset.UtcNow.AddDays(-30),
            "EGP",
            "synthetic.operator");

        unitOfWork.Add(firstOrder);

        await unitOfWork.SaveChangesAsync();

        var firstOrdered = Assert.Single(await Host.Mediator.Send(new OrderTestsCommand(
            firstOrder.Id,
            new[] { IntegrationTestHostFixture.SharedTestCode })));

        await Host.Mediator.Send(new EnterResultCommand(firstOrdered.Id, "4.0", "u"));

        // The second visit, today.
        var secondOrder = PatientOrder.Create(
            patient.Id,
            DateTimeOffset.UtcNow,
            "EGP",
            "synthetic.operator");

        unitOfWork.Add(secondOrder);

        await unitOfWork.SaveChangesAsync();

        var secondOrdered = Assert.Single(await Host.Mediator.Send(new OrderTestsCommand(
            secondOrder.Id,
            new[] { IntegrationTestHostFixture.SharedTestCode })));

        await Host.Mediator.Send(new EnterResultCommand(secondOrdered.Id, "3.0", "u"));

        return (patient.Id.Value, firstOrder.Id, secondOrder.Id);
    }
}
