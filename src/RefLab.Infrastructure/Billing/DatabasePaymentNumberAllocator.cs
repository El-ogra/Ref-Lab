using RefLab.Application.Features.Billing;
using RefLab.Domain.Configuration;
using RefLab.Infrastructure.Persistence;

namespace RefLab.Infrastructure.Billing;

/// <summary>
/// Allocates the receipt numbers from the persisted series.
/// </summary>
/// <remarks>
/// <para>
/// This is the Phase 3 implementation of <see cref="IPaymentNumberAllocator"/>:
/// the number is reserved atomically in the database, so that two cash desks
/// of the same laboratory cannot hand out the same receipt number. The
/// reservation is committed with the payment that carries it.
/// </para>
/// </remarks>
public sealed class DatabasePaymentNumberAllocator : IPaymentNumberAllocator
{
    private readonly DatabaseSequenceAllocator _allocator;

    /// <summary>Initialises the allocator.</summary>
    /// <param name="allocator">The allocator of the series.</param>
    public DatabasePaymentNumberAllocator(DatabaseSequenceAllocator allocator)
    {
        ArgumentNullException.ThrowIfNull(allocator);

        _allocator = allocator;
    }

    /// <inheritdoc />
    public long Next() => _allocator.Next(LaboratorySequence.PaymentKind, 1);
}
