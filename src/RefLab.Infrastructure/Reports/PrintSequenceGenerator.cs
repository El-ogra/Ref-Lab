using Microsoft.EntityFrameworkCore;
using RefLab.Application.Abstractions;
using RefLab.Domain.Configuration;
using RefLab.Infrastructure.Persistence;

namespace RefLab.Infrastructure.Reports;

/// <summary>
/// Allocates the report sequence numbers.
/// </summary>
/// <remarks>
/// <para>
/// Legacy evidence: the sequence origin is the absolute value
/// <c>SETTING.ini [setup] reportstart=1984</c>.
/// </para>
/// <para>
/// The counter is no longer held in the memory of one process. It is persisted
/// in the laboratory's own settings, beside the configured origin, and it is
/// allocated atomically, so that two workstations of the same laboratory issue
/// distinct and consecutive report numbers. The number makes every issued
/// report attributable and reveals a missing report when a number is absent.
/// </para>
/// </remarks>
public sealed class PrintSequenceGenerator : IPrintSequenceGenerator
{
    private readonly RefLabDbContext _db;
    private readonly DatabaseSequenceAllocator _allocator;

    /// <summary>Initialises the generator.</summary>
    /// <param name="db">The store the series lives in.</param>
    /// <param name="allocator">The allocator of the series.</param>
    public PrintSequenceGenerator(RefLabDbContext db, DatabaseSequenceAllocator allocator)
    {
        ArgumentNullException.ThrowIfNull(db);
        ArgumentNullException.ThrowIfNull(allocator);

        _db = db;
        _allocator = allocator;
    }

    /// <inheritdoc />
    public long Next()
    {
        var origin = _db.Set<LaboratorySettings>()
            .AsNoTracking()
            .Select(settings => (int?)settings.ReportSequenceStart)
            .FirstOrDefault() ?? 1984;

        return _allocator.Next(LaboratorySequence.ReportKind, origin);
    }
}
