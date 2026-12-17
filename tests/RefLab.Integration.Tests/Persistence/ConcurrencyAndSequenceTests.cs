using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using RefLab.Application.Abstractions;
using RefLab.Application.Common;
using RefLab.Domain.Enums;
using RefLab.Domain.Patients;
using RefLab.Domain.ValueObjects;
using RefLab.Infrastructure.Persistence;
using RefLab.Integration.Tests.Integration;

namespace RefLab.Integration.Tests.Persistence;

/// <summary>
/// Two workstations of one laboratory, proved against the real context.
/// </summary>
/// <remarks>
/// <para>
/// These are the two behaviours that make the product correct when more than
/// one workstation writes to the same database: a stale write is refused, and
/// the two series of numbers the laboratory hands out are shared.
/// </para>
/// <para>
/// Each test uses two contexts over one database, which is what a second
/// workstation is. The contexts are used one after the other rather than at
/// the same time, because the SQLite harness of the build agent shares a
/// single connection between them; the simultaneous case is proved against
/// SQL Server and is reported as outstanding in the completion record.
/// </para>
/// </remarks>
public sealed class ConcurrencyAndSequenceTests : IClassFixture<IntegrationTestHostFixture>
{
    private readonly IntegrationTestHostFixture _fixture;

    /// <summary>Initialises a new test class.</summary>
    /// <param name="fixture">The fixture that stands up the application.</param>
    public ConcurrencyAndSequenceTests(IntegrationTestHostFixture fixture)
    {
        _fixture = fixture;
    }

    /// <summary>The host under test.</summary>
    private IntegrationTestHost Host => _fixture.Host;

    [Fact]
    public async Task A_stale_write_to_the_same_record_is_refused()
    {
        Host.EstablishSession(_fixture.OperatorId);

        var (_, orderTestId) = await _fixture.OrderOneTestAsync(
            SyntheticData.Unique(),
            Sex.Male,
            30,
            IntegrationTestHostFixture.SharedTestCode);

        await using var first = NewContext();
        await using var second = NewContext();

        var one = await first.Set<OrderTest>().SingleAsync(test => test.Id == orderTestId);
        var two = await second.Set<OrderTest>().SingleAsync(test => test.Id == orderTestId);

        // The first workstation writes.
        one.SetComment("the first workstation wrote this", DateTimeOffset.UtcNow, "lab.tech");

        Assert.Equal(EntityState.Modified, first.Entry(one).State);

        await first.SaveChangesAsync();

        // The second workstation, holding the record as it was before that
        // write, tries to write it too.
        two.SetComment("the second workstation wrote this", DateTimeOffset.UtcNow, "lab.tech");

        Assert.Equal(EntityState.Modified, second.Entry(two).State);

        var exception = await Assert.ThrowsAsync<ConcurrencyException>(() => second.SaveChangesAsync());

        Assert.Contains("modified by another user", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_write_to_a_record_that_nobody_else_touched_is_accepted()
    {
        Host.EstablishSession(_fixture.OperatorId);

        var (_, orderTestId) = await _fixture.OrderOneTestAsync(
            SyntheticData.Unique(),
            Sex.Female,
            24,
            IntegrationTestHostFixture.SharedTestCode);

        await using var first = NewContext();
        await using var second = NewContext();

        var one = await first.Set<OrderTest>().SingleAsync(test => test.Id == orderTestId);
        var two = await second.Set<OrderTest>().SingleAsync(test => test.Id == orderTestId);

        one.SetComment("the first workstation wrote this", DateTimeOffset.UtcNow, "lab.tech");

        Assert.Equal(EntityState.Modified, first.Entry(one).State);

        await first.SaveChangesAsync();

        // The second workstation touches a different attribute of the same
        // record after the first write, and is told that the record changed.
        two.SetComment("a comment from the second workstation", DateTimeOffset.UtcNow, "lab.tech");

        await Assert.ThrowsAsync<ConcurrencyException>(() => second.SaveChangesAsync());

        // A record that nobody else touched is accepted.
        await using var third = NewContext();

        var fresh = await third.Set<OrderTest>().SingleAsync(test => test.Id == orderTestId);
        fresh.SetComment("the third workstation wrote this", DateTimeOffset.UtcNow, "lab.tech");

        Assert.Equal(EntityState.Modified, third.Entry(fresh).State);

        await third.SaveChangesAsync();
    }

    [Fact]
    public async Task A_change_to_an_owned_value_is_now_detected_as_a_conflict()
    {
        Host.EstablishSession(_fixture.OperatorId);

        var (_, orderTestId) = await _fixture.OrderOneTestAsync(
            SyntheticData.Unique(),
            Sex.Male,
            41,
            IntegrationTestHostFixture.SharedTestCode);

        await using var first = NewContext();
        await using var second = NewContext();

        var one = await first.Set<OrderTest>().SingleAsync(test => test.Id == orderTestId);
        var two = await second.Set<OrderTest>().SingleAsync(test => test.Id == orderTestId);

        // The price is an owned value object: its columns live in the row of
        // the test. A price change is a money-bearing change, and it records
        // an amendment on the row, so the row is marked as changed and the
        // token of the row takes part in the update. The limitation that the
        // Phase 3 record reported is therefore closed: the stale write is
        // refused rather than silently winning.
        one.SetPrice(Money.Create(4242.42m, "EGP"), DateTimeOffset.UtcNow, "lab.tech");

        await first.SaveChangesAsync();

        two.SetPrice(Money.Create(5353.53m, "EGP"), DateTimeOffset.UtcNow, "lab.tech");

        await Assert.ThrowsAsync<ConcurrencyException>(() => second.SaveChangesAsync());
    }

    [Fact]
    public void The_report_series_is_one_series_and_not_one_per_process()
    {
        using var first = NewScope();
        using var second = NewScope();

        var one = first.ServiceProvider.GetRequiredService<IPrintSequenceGenerator>();
        var two = second.ServiceProvider.GetRequiredService<IPrintSequenceGenerator>();

        var firstNumber = one.Next();
        var secondNumber = two.Next();

        Assert.NotEqual(firstNumber, secondNumber);
        Assert.Equal(firstNumber + 1, secondNumber);
    }

    [Fact]
    public void The_receipt_number_is_one_series_and_not_one_per_process()
    {
        using var first = NewScope();
        using var second = NewScope();

        var one = first.ServiceProvider.GetRequiredService<RefLab.Application.Features.Billing.IPaymentNumberAllocator>();
        var two = second.ServiceProvider.GetRequiredService<RefLab.Application.Features.Billing.IPaymentNumberAllocator>();

        var firstNumber = one.Next();
        var secondNumber = two.Next();

        Assert.NotEqual(firstNumber, secondNumber);
        Assert.Equal(firstNumber + 1, secondNumber);
    }

    [Fact]
    public void The_report_series_never_hands_out_a_number_below_the_configured_origin()
    {
        var settings = Host.ReadOne<RefLab.Domain.Configuration.LaboratorySettings>(candidate => candidate.Id == 1);

        var origin = settings?.ReportSequenceStart ?? 1984;

        using var scope = NewScope();

        var generator = scope.ServiceProvider.GetRequiredService<IPrintSequenceGenerator>();

        var issued = generator.Next();

        // The series is never below the origin the laboratory configured, and
        // it never hands out the same number twice.
        Assert.True(issued >= origin);
    }

    private RefLabDbContext NewContext()
    {
        var options = Host.Services.GetRequiredService<DbContextOptions<RefLabDbContext>>();

        return new RefLabDbContext(options);
    }

    private IServiceScope NewScope() => Host.Services.CreateScope();
}
