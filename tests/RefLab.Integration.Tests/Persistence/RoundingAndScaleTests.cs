using Microsoft.EntityFrameworkCore;
using RefLab.Domain.Billing;
using RefLab.Domain.ValueObjects;
using RefLab.Integration.Tests.Integration;

namespace RefLab.Integration.Tests.Persistence;

/// <summary>
/// What the harness does with a monetary amount that carries more decimals than the schema declares.
/// </summary>
/// <remarks>
/// <para>
/// The observation is made against the harness of the build agent, because the
/// harness has no decimal type and no scale to round to. It is therefore not
/// the answer about the laboratory's database: that answer is established by
/// the commands of the rounding evidence note, which the owner runs against
/// SQL Server. What the fact proves is that the harness cannot answer the
/// question, so that no rule is written from it by mistake.
/// </para>
/// </remarks>
public sealed class RoundingAndScaleTests : IClassFixture<IntegrationTestHostFixture>
{
    private readonly IntegrationTestHostFixture _fixture;

    /// <summary>Initialises a new test class.</summary>
    /// <param name="fixture">The fixture that stands up the application.</param>
    public RoundingAndScaleTests(IntegrationTestHostFixture fixture)
    {
        _fixture = fixture;
    }

    /// <summary>The host under test.</summary>
    private IntegrationTestHost Host => _fixture.Host;

    [SqliteFact]
    public async Task The_harness_stores_a_money_value_that_carries_more_decimals_than_the_schema_declares()
    {
        Host.EstablishSession(_fixture.OperatorId);

        var (orderId, _) = await _fixture.OrderOneTestAsync(
            SyntheticData.Unique(),
            RefLab.Domain.Enums.Sex.Male,
            30,
            IntegrationTestHostFixture.SharedTestCode);

        var context = Host.Context;

        var number = 770000L + Math.Abs(Guid.NewGuid().GetHashCode() % 20000L);

        context.Set<Payment>().Add(Payment.Create(
            orderId,
            DateTimeOffset.UtcNow,
            Money.Create(10.123456m, "EGP"),
            number));

        await context.SaveChangesAsync();

        var stored = await context.Set<Payment>()
            .Where(payment => payment.Number == number)
            .Select(payment => payment.Amount!.Amount)
            .SingleAsync();

        // The declared scale of the money column is four decimals, and the
        // harness neither rounds to it nor refuses the value: it stores the
        // number as it was written.
        Assert.Equal(10.123456m, stored);

        // The declared precision and scale of the money column are asserted by
        // the persistence mapping tests of the infrastructure suite; what
        // matters here is that the harness does not apply them.
    }
}
