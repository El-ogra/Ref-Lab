using RefLab.Application.Features.Worksheets;
using RefLab.Domain.Enums;
using RefLab.Domain.Patients;
using RefLab.Integration.Tests.Integration;

namespace RefLab.Integration.Tests.WorkSheets;

/// <summary>
/// The patient work sheet, produced by the real application against a real
/// database.
/// </summary>
/// <remarks>
/// <para>
/// The test proves that the sheet the laboratory receives carries the rows
/// of the period and the patient count at its head. The document is written
/// by the real PDF exporter and read back with a PDF reader, so the assertion
/// is on what the document actually says.
/// </para>
/// <para>
/// The class has a database of its own, so the sheet of the period holds the
/// one patient this test registers.
/// </para>
/// </remarks>
public sealed class PatientWorkSheetDocumentTests : IClassFixture<IntegrationTestHostFixture>
{
    private readonly IntegrationTestHostFixture _fixture;

    /// <summary>Initialises a new test class.</summary>
    /// <param name="fixture">The fixture that stands up the application.</param>
    public PatientWorkSheetDocumentTests(IntegrationTestHostFixture fixture)
    {
        _fixture = fixture;
    }

    /// <summary>The host under test.</summary>
    private IntegrationTestHost Host => _fixture.Host;

    [SqlServerFact]
    public async Task The_patient_work_sheet_lists_the_patients_of_the_period_and_counts_them_at_its_head()
    {
        var suffix = SyntheticData.Unique();

        Host.EstablishSession(_fixture.OperatorId);

        await _fixture.OrderOneTestAsync(suffix, Sex.Male, 30, IntegrationTestHostFixture.SharedTestCode);

        var destination = Path.Combine(Path.GetTempPath(), "RefLab-Phase2", suffix);

        try
        {
            var sheet = await Host.Mediator.Send(new BuildPatientGroupWorkSheetCommand(
                DateTimeOffset.UtcNow.AddDays(-1),
                DateTimeOffset.UtcNow.AddDays(1),
                Array.Empty<Guid>(),
                destination));

            Assert.Equal(1, sheet.RowCount);
            Assert.Equal(SyntheticData.PatientName(suffix), sheet.Rows[0].Label);

            var file = Assert.Single(Directory.GetFiles(destination, "*.pdf"));

            var text = PdfTextReader.ExtractText(file);

            Assert.Contains("Patients: 1", text, StringComparison.Ordinal);
        }
        finally
        {
            TryDeleteDirectory(destination);
        }
    }

    private static void TryDeleteDirectory(string path)
    {
        try
        {
            if (Directory.Exists(path))
            {
                Directory.Delete(path, recursive: true);
            }
        }
        catch (IOException)
        {
            // The temporary directory is left behind; it carries no real data.
        }
        catch (UnauthorizedAccessException)
        {
            // The temporary directory is left behind; it carries no real data.
        }
    }
}
