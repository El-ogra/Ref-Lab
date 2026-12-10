using MediatR;
using Microsoft.Extensions.DependencyInjection;
using RefLab.Application.Abstractions;
using RefLab.Application.Common;
using RefLab.Application.Features.Billing;
using RefLab.Application.Tests.Fakes;
using RefLab.Domain.Billing;
using RefLab.Domain.Patients;
using RefLab.Domain.ValueObjects;

namespace RefLab.Application.Tests.Features.Billing;

/// <summary>
/// The cash desk refuses a payment that exceeds what the order still owes.
/// </summary>
/// <remarks>
/// The refusal of an over-payment is the documented default: the laboratory
/// refuses it rather than recording it as a credit, so that the balance of an
/// order always means what it says.
/// </remarks>
public class PaymentSettlementTests
{
    private static PatientOrder SeedOrder(FakeAppDbContext db, decimal total)
    {
        var patient = TestData.CreatePatient();
        var order = TestData.CreateOrder(patient);

        order.SetAmounts(Money.Create(total, "EGP"), Money.Create(total, "EGP"));

        db.Seed(patient, order);

        return order;
    }

    [Fact]
    public async Task A_payment_that_settles_the_balance_is_recorded()
    {
        using var host = new ApplicationTestHost();
        var order = SeedOrder(host.Db, 300m);

        var result = await host.Sender.Send(
            new RecordPaymentCommand(order.Id, 300m),
            CancellationToken.None);

        Assert.Equal(300m, result.Amount);
        Assert.Single(host.Db.Items<Payment>());
    }

    [Fact]
    public async Task A_payment_that_exceeds_the_balance_is_refused()
    {
        using var host = new ApplicationTestHost();
        var order = SeedOrder(host.Db, 300m);

        var exception = await Assert.ThrowsAsync<ConflictException>(() =>
            host.Sender.Send(new RecordPaymentCommand(order.Id, 300.01m), CancellationToken.None));

        Assert.Contains("300", exception.Message, StringComparison.Ordinal);
        Assert.Empty(host.Db.Items<Payment>());
    }

    [Fact]
    public async Task A_payment_below_the_balance_leaves_the_expected_residue()
    {
        using var host = new ApplicationTestHost();
        var order = SeedOrder(host.Db, 300m);

        await host.Sender.Send(new RecordPaymentCommand(order.Id, 120m), CancellationToken.None);

        await Assert.ThrowsAsync<ConflictException>(() =>
            host.Sender.Send(new RecordPaymentCommand(order.Id, 180.01m), CancellationToken.None));

        await host.Sender.Send(new RecordPaymentCommand(order.Id, 180m), CancellationToken.None);

        Assert.Equal(2, host.Db.Items<Payment>().Count);
    }

    [Fact]
    public async Task A_negative_payment_is_refused_by_the_validator()
    {
        using var host = new ApplicationTestHost();
        var order = SeedOrder(host.Db, 300m);

        await Assert.ThrowsAsync<RequestValidationException>(() =>
            host.Sender.Send(new RecordPaymentCommand(order.Id, -50m), CancellationToken.None));

        Assert.Empty(host.Db.Items<Payment>());
    }

    [Fact]
    public async Task The_payment_records_the_operator_who_took_it()
    {
        using var host = new ApplicationTestHost();
        var order = SeedOrder(host.Db, 300m);

        host.User.OperatorId = 42;
        host.User.OperatorName = "cash.desk";

        var result = await host.Sender.Send(
            new RecordPaymentCommand(order.Id, 300m),
            CancellationToken.None);

        Assert.Equal(42, result.OperatorId);
        Assert.Equal("cash.desk", result.OperatorName);

        var stored = Assert.Single(host.Db.Items<Payment>());

        Assert.Equal(42, stored.OperatorId);
        Assert.Equal("cash.desk", stored.OperatorName);
    }

    [Fact]
    public async Task The_receipt_number_is_taken_from_the_allocation_service()
    {
        using var host = new ApplicationTestHost();
        var order = SeedOrder(host.Db, 300m);

        var handler = new RecordPaymentHandler(
            host.Db,
            host.UnitOfWork,
            host.Clock,
            host.User,
            new StubPaymentNumberAllocator(9001));

        var result = await handler.Handle(
            new RecordPaymentCommand(order.Id, 300m),
            CancellationToken.None);

        Assert.Equal(9001, result.Number);
    }

    /// <summary>
    /// The payments ledger is the laboratory's financial read, and it is
    /// refused to an operator who does not hold the accounting permission.
    /// </summary>
    [Fact]
    public async Task The_payments_ledger_is_refused_without_the_accounting_permission()
    {
        using var host = new ApplicationTestHost(grantAllPermissions: false);
        SeedOrder(host.Db, 300m);

        await Assert.ThrowsAsync<ForbiddenException>(() =>
            host.Sender.Send(new GetPaymentsQuery(), CancellationToken.None));
    }

    [Fact]
    public async Task The_payments_ledger_is_permitted_with_the_accounting_permission()
    {
        using var host = new ApplicationTestHost(grantAllPermissions: false);
        var order = SeedOrder(host.Db, 300m);

        host.User.Permissions.Add(Domain.Identity.Permission.ManageAccounting);

        await host.Sender.Send(new RecordPaymentCommand(order.Id, 300m), CancellationToken.None);

        var result = await host.Sender.Send(new GetPaymentsQuery(), CancellationToken.None);

        Assert.Single(result);
    }

    [Fact]
    public async Task The_allocator_that_the_container_supplies_is_the_one_that_is_used()
    {
        var db = new FakeAppDbContext();
        var unitOfWork = new FakeUnitOfWork(db);
        var clock = new FakeClock();
        var user = new FakeCurrentUser { GrantAllPermissions = true };

        var services = new ServiceCollection();

        services.AddLogging();
        services.AddSingleton<IAppDbContext>(db);
        services.AddSingleton<IUnitOfWork>(unitOfWork);
        services.AddSingleton<IClock>(clock);
        services.AddSingleton<ICurrentUser>(user);
        services.AddSingleton<IPaymentNumberAllocator>(new StubPaymentNumberAllocator(4242));

        services.AddApplicationLayer();

        await using var provider = services.BuildServiceProvider();

        var sender = provider.GetRequiredService<ISender>();

        var patient = TestData.CreatePatient();
        var order = TestData.CreateOrder(patient);

        order.SetAmounts(Money.Create(300m, "EGP"), Money.Create(300m, "EGP"));

        db.Seed(patient, order);

        var result = await sender.Send(
            new RecordPaymentCommand(order.Id, 300m),
            CancellationToken.None);

        Assert.Equal(4242, result.Number);
    }

    /// <summary>
    /// A receipt number that the allocation service hands out, so that the
    /// test can prove that the number comes from the service and not from the
    /// handler.
    /// </summary>
    private sealed class StubPaymentNumberAllocator : IPaymentNumberAllocator
    {
        private readonly long _number;

        public StubPaymentNumberAllocator(long number)
        {
            _number = number;
        }

        public long Next() => _number;
    }
}
