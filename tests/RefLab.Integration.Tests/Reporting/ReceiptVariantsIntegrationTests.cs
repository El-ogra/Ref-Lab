using RefLab.Application.Features.Reporting;
using RefLab.Domain.Enums;
using RefLab.Domain.Patients;
using RefLab.Domain.ValueObjects;
using RefLab.Integration.Tests.Integration;

namespace RefLab.Integration.Tests.Reporting;

/// <summary>
/// The two receipt variants produced from one settled order against the real
/// application and the real database.
/// </summary>
public sealed class ReceiptVariantsIntegrationTests : IClassFixture<IntegrationTestHostFixture>
{
    private readonly IntegrationTestHostFixture _fixture;

    /// <summary>Initialises a new test class.</summary>
    /// <param name="fixture">The fixture that stands up the application.</param>
    public ReceiptVariantsIntegrationTests(IntegrationTestHostFixture fixture)
    {
        _fixture = fixture;
    }

    /// <summary>The host under test.</summary>
    private IntegrationTestHost Host => _fixture.Host;

    /// <summary>
    /// Both variants are produced from the same order; the compact variant
    /// suppresses the per-test lines while the money stays the same.
    /// </summary>
    [Fact]
    public async Task Both_variants_are_produced_from_a_settled_order()
    {
        Host.EstablishSession(_fixture.OperatorId);

        var suffix = SyntheticData.Unique();
        var (orderId, orderTestId) = await _fixture.OrderOneTestAsync(
            suffix,
            Sex.Male,
            30,
            IntegrationTestHostFixture.SharedTestCode);

        var order = Host.ReadOne<PatientOrder>(candidate => candidate.Id == orderId);
        var orderTest = Host.ReadOne<OrderTest>(candidate => candidate.Id == orderTestId);
        Assert.NotNull(order);
        Assert.NotNull(orderTest);

        orderTest!.SetPrice(Money.Create(150m, "EGP"), DateTimeOffset.UtcNow, "lab.tech");
        order!.SetAmounts(Money.Create(150m, "EGP"), Money.Create(120m, "EGP"));
        await Host.Context.SaveChangesAsync();

        var destination = Path.Combine(Path.GetTempPath(), "RefLab-Phase7", suffix);

        try
        {
            var itemised = await Host.Mediator.Send(
                new PrintPatientInvoiceCommand(orderId, destination, ReceiptVariant.Itemised));
            var compact = await Host.Mediator.Send(
                new PrintPatientInvoiceCommand(orderId, destination, ReceiptVariant.Compact));

            Assert.NotEmpty(itemised.Lines);
            Assert.Empty(compact.Lines);
            Assert.Equal(itemised.TotalPrice, compact.TotalPrice);
            Assert.Equal(itemised.AmountDue, compact.AmountDue);
            Assert.NotEmpty(Directory.GetFiles(destination, "*.pdf"));
        }
        finally
        {
            if (Directory.Exists(destination))
            {
                Directory.Delete(destination, recursive: true);
            }
        }
    }
}
