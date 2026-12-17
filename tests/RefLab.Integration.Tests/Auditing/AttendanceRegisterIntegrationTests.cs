using RefLab.Application.Common;
using RefLab.Application.Features.Auditing;
using RefLab.Domain.Auditing;
using RefLab.Domain.Enums;
using RefLab.Domain.Identity;
using RefLab.Integration.Tests.Integration;

namespace RefLab.Integration.Tests.Auditing;

/// <summary>
/// The attendance register and its derived figures against the real pipeline
/// and the real database.
/// </summary>
public sealed class AttendanceRegisterIntegrationTests : IClassFixture<IntegrationTestHostFixture>
{
    private readonly IntegrationTestHostFixture _fixture;

    /// <summary>Initialises a new test class.</summary>
    /// <param name="fixture">The fixture that stands up the application.</param>
    public AttendanceRegisterIntegrationTests(IntegrationTestHostFixture fixture)
    {
        _fixture = fixture;
    }

    /// <summary>
    /// A recorded day appears in the register and the derived figures are
    /// produced by the configurable domain rule.
    /// </summary>
    [Fact]
    public async Task A_recorded_day_appears_in_the_register_and_in_the_derived_figures()
    {
        var host = await IntegrationTestHost.CreateAsync();
        await using (host)
        {
            var @operator = Operator.Create(_fixture.OperatorId, "synthetic.operator", "hash");
            @operator.SetAdministrator(true);
            host.Context.Set<Operator>().Add(@operator);
            await host.Context.SaveChangesAsync();

            host.EstablishSession(@operator.Id);

            // The events of one day are seeded with their real times: the
            // recording of all four event types is proved by the application
            // suite, and here the register and the derivation are proved
            // against the real store.
            var day = DateOnly.FromDateTime(DateTime.Today);
            var at = (TimeOnly time) => new DateTimeOffset(day.ToDateTime(time), TimeSpan.Zero);

            host.Context.Set<AttendanceEntry>().AddRange(
                AttendanceEntry.Create(@operator.Id, @operator.Name, AttendanceEventType.StartedWork, at(new TimeOnly(8, 15))),
                AttendanceEntry.Create(@operator.Id, @operator.Name, AttendanceEventType.StartedBreak, at(new TimeOnly(12, 0))),
                AttendanceEntry.Create(@operator.Id, @operator.Name, AttendanceEventType.EndedBreak, at(new TimeOnly(13, 0))),
                AttendanceEntry.Create(@operator.Id, @operator.Name, AttendanceEventType.EndedWork, at(new TimeOnly(17, 30))));
            await host.Context.SaveChangesAsync();

            var register = await host.Mediator.Send(
                new GetAttendanceRegisterQuery(null, null, _fixture.OperatorId, PageRequest.First()));

            Assert.Equal(4, register.TotalCount);
            Assert.Equal(4, register.Items.Count);
            Assert.Contains(register.Items, entry => entry.EventType == AttendanceEventType.EndedBreak);

            var summaries = await host.Mediator.Send(
                new GetAttendanceSummaryQuery(null, null, _fixture.OperatorId));

            var summary = Assert.Single(summaries);
            Assert.Equal(495m, summary.WorkedMinutes);
            Assert.Equal(15m, summary.OvertimeMinutes);
            Assert.Equal(5m, summary.LatenessMinutes);
        }
    }
}
