using RefLab.Application.Abstractions;
using RefLab.Application.Features.Patients;
using RefLab.Application.Features.Results;
using RefLab.Application.Features.Worksheets;
using RefLab.Domain.Enums;
using RefLab.Domain.Patients;
using RefLab.Integration.Tests.Integration;

namespace RefLab.Integration.Tests.Workflow;

/// <summary>
/// The period census, exercised against the real application and the real
/// database.
/// </summary>
/// <remarks>
/// The census is aggregated by the database, so the test proves that the
/// aggregation is translated by the persistence engine and not only by the
/// in-memory store of the application test project.
/// </remarks>
public sealed class PeriodCensusIntegrationTests : IClassFixture<IntegrationTestHostFixture>
{
    private readonly IntegrationTestHostFixture _fixture;

    /// <summary>Initialises a new test class.</summary>
    /// <param name="fixture">The fixture that stands up the application.</param>
    public PeriodCensusIntegrationTests(IntegrationTestHostFixture fixture)
    {
        _fixture = fixture;
    }

    /// <summary>The host under test.</summary>
    private IntegrationTestHost Host => _fixture.Host;

    /// <summary>
    /// The census counts the executions of every analyte in the period.
    /// </summary>
    [Fact]
    public async Task The_census_counts_the_executions_of_every_test_in_the_period()
    {
        if (!ProviderCapabilities.SupportsDateTimeOffsetComparisons(Host))
        {
            // The provider of the SQLite test harness cannot express the
            // comparison on the period that the census selects its visits
            // with. The census therefore cannot run on that provider; its
            // behaviour is proved by the unit test of the application suite,
            // and the operation is proved against SQL Server, where the
            // laboratory runs it.
            return;
        }

        Host.EstablishSession(_fixture.OperatorId);

        var suffix = SyntheticData.Unique();

        await SeedOrderAsync(suffix + "a", IntegrationTestHostFixture.SharedTestCode, IntegrationTestHostFixture.CriticalTestCode);
        await SeedOrderAsync(suffix + "b", IntegrationTestHostFixture.SharedTestCode);

        var census = await Host.Mediator.Send(new BuildPeriodCensusCommand(
            DateTimeOffset.UtcNow.AddDays(-1),
            DateTimeOffset.UtcNow.AddDays(1),
            Path.Combine(Path.GetTempPath(), "RefLab-Phase6", suffix)));

        var shared = census.Rows.Single(row => row.TestCode == IntegrationTestHostFixture.SharedTestCode);
        var critical = census.Rows.Single(row => row.TestCode == IntegrationTestHostFixture.CriticalTestCode);

        Assert.Equal(2, shared.ExecutionCount);
        Assert.Equal(1, critical.ExecutionCount);
        Assert.Equal("SYNTHETIC ALBUMIN", shared.TestName);
    }

    private async Task SeedOrderAsync(string suffix, params int[] testCodes)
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

        await Host.Mediator.Send(new OrderTestsCommand(order.Id, testCodes));
    }
}
