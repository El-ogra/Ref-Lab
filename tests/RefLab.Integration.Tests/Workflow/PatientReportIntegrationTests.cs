using RefLab.Application.Abstractions;
using RefLab.Application.Features.Patients;
using RefLab.Application.Features.Reporting;
using RefLab.Application.Features.Results;
using RefLab.Domain.Enums;
using RefLab.Domain.Patients;
using RefLab.Integration.Tests.Integration;

namespace RefLab.Integration.Tests.Workflow;

/// <summary>
/// The report of one patient, carrying the tests the operator selected,
/// exercised against the real application and the real database.
/// </summary>
/// <remarks>
/// Every value used here is synthetic.
/// </remarks>
public sealed class PatientReportIntegrationTests : IClassFixture<IntegrationTestHostFixture>
{
    private readonly IntegrationTestHostFixture _fixture;

    /// <summary>Initialises a new test class.</summary>
    /// <param name="fixture">The fixture that stands up the application.</param>
    public PatientReportIntegrationTests(IntegrationTestHostFixture fixture)
    {
        _fixture = fixture;
    }

    /// <summary>The host under test.</summary>
    private IntegrationTestHost Host => _fixture.Host;

    /// <summary>
    /// An order with several tests produces a document with the selected
    /// subset, in the selected order, and nothing else.
    /// </summary>
    [Fact]
    public async Task An_order_with_several_tests_produces_a_document_with_the_selected_subset()
    {
        Host.EstablishSession(_fixture.OperatorId);

        var suffix = SyntheticData.Unique();

        var order = await SeedOrderAsync(suffix);

        var destination = Path.Combine(Path.GetTempPath(), "RefLab-Phase6", suffix);

        try
        {
            var report = await Host.Mediator.Send(new ProducePatientReportCommand(
                order.Id,
                new[]
                {
                    IntegrationTestHostFixture.CriticalTestCode,
                    IntegrationTestHostFixture.SharedTestCode,
                },
                ReportCategory.Individual,
                destination));

            Assert.Equal(2, report.Rows.Count);

            // The document carries the selected tests in the selected order.
            Assert.Equal(IntegrationTestHostFixture.CriticalTestCode, report.Rows[0].TestCode);
            Assert.Equal(IntegrationTestHostFixture.SharedTestCode, report.Rows[1].TestCode);

            Assert.NotNull(report.Document);

            var text = PdfTextReader.ExtractText(report.Document!.FullPath);

            Assert.Contains("SYNTHETIC CRITICAL ANALYTE", text, StringComparison.Ordinal);
            Assert.Contains("SYNTHETIC ALBUMIN", text, StringComparison.Ordinal);

            // And it carries nothing else.
            Assert.DoesNotContain("SYNTHETIC UNCLASSIFIED", text, StringComparison.Ordinal);
        }
        finally
        {
            if (Directory.Exists(destination))
            {
                Directory.Delete(destination, recursive: true);
            }
        }
    }

    private async Task<PatientOrder> SeedOrderAsync(string suffix)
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
            DateTimeOffset.UtcNow,
            "EGP",
            "synthetic.operator");

        unitOfWork.Add(order);

        await unitOfWork.SaveChangesAsync();

        var ordered = await Host.Mediator.Send(new OrderTestsCommand(
            order.Id,
            new[]
            {
                IntegrationTestHostFixture.SharedTestCode,
                IntegrationTestHostFixture.CriticalTestCode,
                IntegrationTestHostFixture.UnclassifiedTestCode,
            }));

        Assert.Equal(3, ordered.Count);

        foreach (var test in ordered)
        {
            await Host.Mediator.Send(new EnterResultCommand(test.Id, "5.0", "u"));
        }

        var stored = Host.ReadOne<PatientOrder>(candidate => candidate.Id == order.Id);

        Assert.NotNull(stored);

        return stored!;
    }
}
