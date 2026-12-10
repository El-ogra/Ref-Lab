using RefLab.Application.Features.Catalogue;
using RefLab.Application.Features.Results;
using RefLab.Domain.ClinicalKnowledge;
using RefLab.Domain.Enums;
using RefLab.Domain.Patients;
using RefLab.Integration.Tests.Integration;

namespace RefLab.Integration.Tests.Workflow;

/// <summary>
/// The refresh of the reference range that is frozen onto a requested test,
/// exercised against the real application and the real database.
/// </summary>
/// <remarks>
/// Every value used here is synthetic, and the analyte is the one the fixture
/// amends, so that the change cannot reach the other tests.
/// </remarks>
public sealed class ReferenceRangeRefreshIntegrationTests : IClassFixture<IntegrationTestHostFixture>
{
    private readonly IntegrationTestHostFixture _fixture;

    /// <summary>Initialises a new test class.</summary>
    /// <param name="fixture">The fixture that stands up the application.</param>
    public ReferenceRangeRefreshIntegrationTests(IntegrationTestHostFixture fixture)
    {
        _fixture = fixture;
    }

    /// <summary>The host under test.</summary>
    private IntegrationTestHost Host => _fixture.Host;

    /// <summary>
    /// A repeated test shows the range it was reported against until the
    /// laboratory refreshes it, and the new range afterwards.
    /// </summary>
    [Fact]
    public async Task A_repeated_test_shows_the_old_range_until_it_is_refreshed()
    {
        Host.EstablishSession(_fixture.OperatorId);

        var suffix = SyntheticData.Unique();

        var (orderId, orderTestId) = await _fixture.OrderOneTestAsync(
            suffix,
            Sex.Male,
            30,
            IntegrationTestHostFixture.AmendableTestCode);

        // The result of the repeated test is recorded against the range that
        // was in force when it was ordered.
        await Host.Mediator.Send(new EnterResultCommand(orderTestId, "3.0", "u"));

        var before = Host.ReadOne<OrderTest>(candidate => candidate.Id == orderTestId);

        Assert.NotNull(before);
        Assert.Equal(3.5m, before!.ReferenceSnapshot!.Interval.LowLimit);
        Assert.Equal(7.5m, before.ReferenceSnapshot.Interval.HighLimit);

        // The laboratory widens its catalogue range for this analyte.
        var range = Host.ReadAll<ReferenceRange>()
            .Single(candidate =>
                candidate.TestCode == IntegrationTestHostFixture.AmendableTestCode &&
                candidate.SexScope == SexScope.Male &&
                candidate.AgeBand.From == 13m);

        await Host.Mediator.Send(new UpdateReferenceRangeCommand(
            range.Id,
            LowLimit: 1m,
            HighLimit: 20m));

        // The recorded result still carries the range it was reported
        // against: the frozen copy is not rewritten by a change of the
        // catalogue.
        var frozen = Host.ReadOne<OrderTest>(candidate => candidate.Id == orderTestId);

        Assert.Equal(3.5m, frozen!.ReferenceSnapshot!.Interval.LowLimit);
        Assert.Equal(7.5m, frozen.ReferenceSnapshot.Interval.HighLimit);

        // The refresh moves the result onto the range that applies now.
        var patientId = Host.ReadOne<PatientOrder>(candidate => candidate.Id == orderId)!.PatientId.Value;

        var refreshed = await Host.Mediator.Send(new GetReferenceRangeForPatientQuery(
            patientId,
            IntegrationTestHostFixture.AmendableTestCode,
            orderTestId));

        Assert.Equal(1m, refreshed.LowLimit);
        Assert.Equal(20m, refreshed.HighLimit);

        var stored = Host.ReadOne<OrderTest>(candidate => candidate.Id == orderTestId);

        Assert.Equal(1m, stored!.ReferenceSnapshot!.Interval.LowLimit);
        Assert.Equal(20m, stored.ReferenceSnapshot.Interval.HighLimit);

        // The refresh is recorded against the operator who performed it.
        Assert.Equal(_fixture.OperatorName, stored.EditedBy);
    }
}
