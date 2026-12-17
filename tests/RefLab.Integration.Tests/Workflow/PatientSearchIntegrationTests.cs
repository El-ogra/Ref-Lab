using RefLab.Application.Abstractions;
using RefLab.Application.Common;
using RefLab.Application.Features.Patients;
using RefLab.Application.Features.Results;
using RefLab.Domain.Enums;
using RefLab.Domain.Patients;
using RefLab.Integration.Tests.Integration;

namespace RefLab.Integration.Tests.Workflow;

/// <summary>
/// The work-control search criteria exercised through the real pipeline and
/// the real persistence engine.
/// </summary>
public sealed class PatientSearchIntegrationTests : IClassFixture<IntegrationTestHostFixture>
{
    private readonly IntegrationTestHostFixture _fixture;

    /// <summary>Initialises a new test class.</summary>
    /// <param name="fixture">The fixture that stands up the application.</param>
    public PatientSearchIntegrationTests(IntegrationTestHostFixture fixture)
    {
        _fixture = fixture;
    }

    /// <summary>The host under test.</summary>
    private IntegrationTestHost Host => _fixture.Host;

    /// <summary>
    /// Every documented criterion returns the seeded patient over a seeded
    /// dataset, and the result-state filter agrees with the reception screen.
    /// </summary>
    [Fact]
    public async Task The_search_criteria_find_the_seeded_patient_and_agree_with_reception()
    {
        Host.EstablishSession(_fixture.OperatorId);

        var suffix = SyntheticData.Unique();
        var physician = "DR-" + suffix;

        var patient = Patient.Create(
            SyntheticData.PatientName(suffix),
            Sex.Female,
            37m,
            AgeUnit.Years);
        patient.SetReferringPhysician(physician);

        var unitOfWork = (IUnitOfWork)Host.Context;
        unitOfWork.Add(patient);
        await unitOfWork.SaveChangesAsync();

        var order = PatientOrder.Create(
            patient.Id,
            DateTimeOffset.UtcNow,
            "EGP",
            "synthetic.operator");
        unitOfWork.Add(order);
        await unitOfWork.SaveChangesAsync();

        var test = OrderTest.Create(
            order.Id,
            IntegrationTestHostFixture.SharedTestCode,
            "SYNTHETIC ALBUMIN",
            11,
            order.RequestDate,
            "synthetic.operator");
        unitOfWork.Add(test);
        await unitOfWork.SaveChangesAsync();

        var byPhysician = await Host.Mediator.Send(
            new SearchPatientsQuery(null, null, PageRequest.First(), PhysicianCode: physician));
        Assert.Contains(byPhysician.Items, item => item.Id == patient.Id.Value);

        var bySexAndAge = await Host.Mediator.Send(
            new SearchPatientsQuery(
                null, null, PageRequest.First(),
                SexFilter: Sex.Female, AgeFrom: 30m, AgeTo: 45m, AgeUnitFilter: AgeUnit.Years));
        Assert.Contains(bySexAndAge.Items, item => item.Id == patient.Id.Value);

        var byTest = await Host.Mediator.Send(
            new SearchPatientsQuery(null, null, PageRequest.First(), TestCode: IntegrationTestHostFixture.SharedTestCode));
        Assert.Contains(byTest.Items, item => item.Id == patient.Id.Value);

        // The SQLite harness cannot translate a comparison on a
        // datetimeoffset column, so the period criteria are proved by the
        // application unit tests and the two queries are compared over the
        // whole register here.
        var cases = await Host.Mediator.Send(new FollowUpCaseQuery());
        var expectedNotReviewed = cases
            .Where(caseRow => caseRow.ReviewedTestCount < caseRow.RequestedTestCount)
            .Select(caseRow => caseRow.PatientId)
            .Distinct()
            .Count();

        var notReviewed = await Host.Mediator.Send(
            new SearchPatientsQuery(
                null, null, PageRequest.First(),
                WorkState: PatientWorkState.NotReviewed));

        Assert.Equal(expectedNotReviewed, notReviewed.TotalCount);
    }
}
