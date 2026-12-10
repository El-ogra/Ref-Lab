using Microsoft.EntityFrameworkCore;
using RefLab.Application.Common;
using RefLab.Application.Features.Billing;
using RefLab.Application.Features.Catalogue;
using RefLab.Application.Features.Results;
using RefLab.Domain.Billing;
using RefLab.Domain.ClinicalKnowledge;
using RefLab.Domain.Enums;
using RefLab.Domain.Patients;
using RefLab.Integration.Tests.Integration;

namespace RefLab.Integration.Tests.Billing;

/// <summary>
/// The account of an order is settled before its results are handed over, and
/// the payment is written through the real persistence layer.
/// </summary>
/// <remarks>
/// The application test suite runs over an in-memory store, which cannot model
/// the entity-state machine of Entity Framework Core. These tests therefore
/// write through the real context and read the rows back.
/// </remarks>
public sealed class PaymentSettlementTests : IClassFixture<IntegrationTestHostFixture>
{
    private readonly IntegrationTestHostFixture _fixture;

    /// <summary>Initialises a new test class.</summary>
    /// <param name="fixture">The fixture that stands up the application.</param>
    public PaymentSettlementTests(IntegrationTestHostFixture fixture)
    {
        _fixture = fixture;
    }

    /// <summary>The host under test.</summary>
    private IntegrationTestHost Host => _fixture.Host;

    [Fact]
    public async Task The_hand_over_is_refused_until_the_payment_is_recorded()
    {
        Host.EstablishSession(_fixture.OperatorId);

        var suffix = SyntheticData.Unique();

        var (orderId, orderTestId) = await _fixture.OrderOneTestAsync(
            suffix,
            Sex.Male,
            30,
            IntegrationTestHostFixture.SharedTestCode);

        await Host.Mediator.Send(new EnterResultCommand(orderTestId, "5.0", "u"));
        await Host.Mediator.Send(new ReviewResultCommand(orderTestId));

        var order = Host.ReadOne<PatientOrder>(candidate => candidate.Id == orderId);

        Assert.NotNull(order);
        Assert.Equal(150m, order!.TotalPriceAfterDiscount!.Amount);

        // The account still owes the price of the visit, so the hand-over is
        // refused and the operator is told what is outstanding.
        var exception = await Assert.ThrowsAsync<ConflictException>(() =>
            Host.Mediator.Send(new HandOverResultsCommand(orderId)));

        Assert.Contains("150", exception.Message, StringComparison.Ordinal);

        Assert.DoesNotContain(Host.ReadAll<Payment>(), payment => payment.OrderId == orderId);

        // The payment settles the account, and the hand-over then goes through.
        var payment = await Host.Mediator.Send(new RecordPaymentCommand(orderId, 150m));

        Assert.Equal(150m, payment.Amount);

        var handedOver = await Host.Mediator.Send(new HandOverResultsCommand(orderId));

        Assert.Single(handedOver);
        Assert.True(handedOver[0].IsGiven);

        var stored = Host.ReadOne<PatientOrder>(candidate => candidate.Id == orderId);

        Assert.NotNull(stored);
        Assert.True(stored!.IsComplete);
        Assert.NotNull(stored.OutDate);
    }

    [Fact]
    public async Task The_payment_is_written_through_the_real_context()
    {
        Host.EstablishSession(_fixture.OperatorId);

        var suffix = SyntheticData.Unique();

        var (orderId, _) = await _fixture.OrderOneTestAsync(
            suffix,
            Sex.Female,
            44,
            IntegrationTestHostFixture.SharedTestCode);

        var recorded = await Host.Mediator.Send(new RecordPaymentCommand(orderId, 150m));

        Host.Context.ChangeTracker.Clear();

        var stored = Host.ReadAll<Payment>().Single(payment => payment.OrderId == orderId);

        Assert.Equal(150m, stored.Amount.Amount);
        Assert.Equal("EGP", stored.Amount.CurrencyCode);
        Assert.Equal(recorded.Number, stored.Number);

        // The operator is carried by the payment itself. The columns that
        // will hold it are added in Phase 3 (P3-04), so the row read back
        // from the database cannot carry them yet.
        Assert.Equal(_fixture.OperatorId, recorded.OperatorId);
        Assert.Equal(_fixture.OperatorName, recorded.OperatorName);
    }

    [Fact]
    public async Task A_payment_that_exceeds_the_balance_is_refused_by_the_real_pipeline()
    {
        Host.EstablishSession(_fixture.OperatorId);

        var suffix = SyntheticData.Unique();

        var (orderId, _) = await _fixture.OrderOneTestAsync(
            suffix,
            Sex.Male,
            30,
            IntegrationTestHostFixture.SharedTestCode);

        await Assert.ThrowsAsync<ConflictException>(() =>
            Host.Mediator.Send(new RecordPaymentCommand(orderId, 150.01m)));

        Assert.DoesNotContain(Host.ReadAll<Payment>(), payment => payment.OrderId == orderId);
    }

    [Fact]
    public async Task The_text_of_an_abbreviation_is_persisted_through_the_real_context()
    {
        Host.EstablishSession(_fixture.OperatorId);

        var id = SyntheticData.NextCatalogueId();

        await Host.Mediator.Send(new ManageAbbreviationsCommand(id, "SYN", "Synthetic abbreviation"));

        await Host.Mediator.Send(
            new ManageAbbreviationsCommand(id, "SYN-AMENDED", "Synthetic abbreviation"));

        Host.Context.ChangeTracker.Clear();

        var stored = Host.ReadAll<Abbreviation>().Single(abbreviation => abbreviation.Id == id);

        Assert.Equal("SYN-AMENDED", stored.Text);
        Assert.Equal("Synthetic abbreviation", stored.Meaning);
    }

    /// <summary>
    /// Phase 1 makes no schema change: the columns that will carry the
    /// operator of a payment and of an audit trail are mapped in Phase 3
    /// (P3-04): the stable reference of the operator sits beside the readable
    /// name, so that a rename cannot break the historical audit chain.
    /// </summary>
    [Fact]
    public void The_model_carries_the_operator_identity_of_the_audit_trail()
    {
        var payment = Host.Context.Model.FindEntityType(typeof(Payment));

        Assert.NotNull(payment);
        Assert.NotNull(payment!.FindProperty("OperatorId"));
        Assert.NotNull(payment.FindProperty("OperatorName"));

        var orderTest = Host.Context.Model.FindEntityType(typeof(OrderTest));

        Assert.NotNull(orderTest);
        Assert.NotNull(orderTest!.FindProperty("CreatedByOperatorId"));
        Assert.NotNull(orderTest.FindProperty("EditedByOperatorId"));
        Assert.NotNull(orderTest.FindProperty("PreviousUserOperatorId"));
        Assert.NotNull(orderTest.FindProperty("PrintedByOperatorId"));
        Assert.NotNull(orderTest.FindProperty("HandedOverByOperatorId"));

        var order = Host.Context.Model.FindEntityType(typeof(PatientOrder));

        Assert.NotNull(order);
        Assert.NotNull(order!.FindProperty("CreatedByOperatorId"));
    }
}
