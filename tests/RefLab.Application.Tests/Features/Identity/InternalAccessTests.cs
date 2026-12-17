using RefLab.Application.Common;
using RefLab.Application.Features.Billing;
using RefLab.Application.Features.Identity;
using RefLab.Application.Tests.Fakes;
using RefLab.Domain.Exceptions;
using RefLab.Domain.Identity;

namespace RefLab.Application.Tests.Features.Identity;

/// <summary>
/// The internal window password of the laboratory.
/// </summary>
/// <remarks>
/// The reference system protects the operator-administration window and the
/// stock-take window with a second password. Ref Lab implements it as the
/// per-operator internal password, and the gate applies to an operator who
/// carries one.
/// </remarks>
public sealed class InternalAccessTests
{
    [Fact]
    public async Task An_operator_who_carries_no_internal_password_is_not_gated()
    {
        using var host = new ApplicationTestHost();
        var patient = TestData.CreatePatient();
        var order = TestData.CreateOrder(patient);

        host.Db.Seed(patient, order);
        host.Db.Seed(TestData.CreateOperator());

        // The stock take is one of the gated operations, and the operator
        // carries no internal password, so it is allowed.
        var result = await host.Sender.Send(
            new RunPeriodStockTakeQuery(TestData.Now.AddDays(-1), TestData.Now.AddDays(1)),
            CancellationToken.None);

        Assert.Equal(1, result.OrderCount);
    }

    [Fact]
    public async Task An_operator_who_carries_an_internal_password_is_gated()
    {
        using var host = new ApplicationTestHost();
        var patient = TestData.CreatePatient();
        var order = TestData.CreateOrder(patient);

        var @operator = TestData.CreateOperator();
        @operator.SetSecurityWordHash("hash:internal");

        host.Db.Seed(patient, order, @operator);

        await Assert.ThrowsAsync<ForbiddenException>(() =>
            host.Sender.Send(
                new RunPeriodStockTakeQuery(TestData.Now.AddDays(-1), TestData.Now.AddDays(1)),
                CancellationToken.None));
    }

    [Fact]
    public async Task The_internal_password_is_verified_before_the_gated_operation_is_allowed()
    {
        using var host = new ApplicationTestHost();
        var patient = TestData.CreatePatient();
        var order = TestData.CreateOrder(patient);

        var @operator = TestData.CreateOperator();
        @operator.SetSecurityWordHash(host.PasswordHasher.Hash("internal-2026"));

        host.Db.Seed(patient, order, @operator);

        var verification = await host.Sender.Send(
            new VerifyInternalAccessCommand("internal-2026"),
            CancellationToken.None);

        Assert.True(verification.IsVerified);

        var result = await host.Sender.Send(
            new RunPeriodStockTakeQuery(TestData.Now.AddDays(-1), TestData.Now.AddDays(1)),
            CancellationToken.None);

        Assert.Equal(1, result.OrderCount);
    }

    [Fact]
    public async Task A_wrong_internal_password_is_refused()
    {
        using var host = new ApplicationTestHost();
        var @operator = TestData.CreateOperator();
        @operator.SetSecurityWordHash(host.PasswordHasher.Hash("internal-2026"));

        host.Db.Seed(@operator);

        await Assert.ThrowsAsync<ForbiddenException>(() =>
            host.Sender.Send(new VerifyInternalAccessCommand("wrong"), CancellationToken.None));
    }

    [Fact]
    public async Task The_internal_password_of_an_operator_is_stored_as_a_hash()
    {
        using var host = new ApplicationTestHost();
        var @operator = TestData.CreateOperator();

        host.Db.Seed(@operator);

        await host.Sender.Send(
            new SetOperatorSecurityWordCommand(@operator.Id, "internal-2026"),
            CancellationToken.None);

        var stored = host.Db.Items<Operator>().Single();

        // The password is stored through the hasher, never as it was typed.
        Assert.NotNull(stored.SecurityWordHash);
        Assert.Equal(host.PasswordHasher.Hash("internal-2026"), stored.SecurityWordHash);
    }
}
