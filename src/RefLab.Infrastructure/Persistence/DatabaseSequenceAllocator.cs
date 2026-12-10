using Microsoft.EntityFrameworkCore;
using RefLab.Domain.Configuration;

namespace RefLab.Infrastructure.Persistence;

/// <summary>
/// Hands out the numbers of a persisted series, atomically.
/// </summary>
/// <remarks>
/// <para>
/// The allocation is a compare-and-swap: the row is updated only when it
/// still carries the value the caller read, so of two callers that read the
/// same counter exactly one wins, and the other reads the new value and tries
/// again. Two workstations therefore never receive the same number, and the
/// numbers that are handed out leave no gap between them.
/// </para>
/// <para>
/// The update runs inside the transaction of the context, so that the number
/// that is reserved and the row that records it are committed together with
/// the document or the payment the number belongs to.
/// </para>
/// </remarks>
public sealed class DatabaseSequenceAllocator
{
    /// <summary>The number of attempts before the allocation gives up.</summary>
    private const int Attempts = 8;

    private readonly RefLabDbContext _db;

    /// <summary>Initialises the allocator.</summary>
    /// <param name="db">The store the series live in.</param>
    /// <summary>Initialises the allocator.</summary>
    /// <param name="db">The store the series live in.</param>
    public DatabaseSequenceAllocator(RefLabDbContext db)
    {
        ArgumentNullException.ThrowIfNull(db);

        _db = db;
    }

    /// <summary>Reserves the next number of a series.</summary>
    /// <param name="kind">The name of the series.</param>
    /// <param name="origin">The number the series starts from.</param>
    /// <returns>The reserved number.</returns>
    public long Next(string kind, int origin)
    {
        ArgumentNullException.ThrowIfNull(kind);

        for (var attempt = 0; attempt < Attempts; attempt++)
        {
            var observed = ReadLastValue(kind, origin);

            var candidate = Math.Max(observed + 1L, origin);

            var affected = _db.Database.ExecuteSqlRaw(
                "UPDATE LaboratorySequences SET LastValue = {1} WHERE Kind = {0} AND LastValue = {2}",
                kind,
                candidate,
                observed);

            if (affected == 1)
            {
                return candidate;
            }
        }

        throw new InvalidOperationException(
            $"The {kind} series could not be allocated after {Attempts} attempts; another workstation is issuing at the same time.");
    }

    /// <summary>Reads the last number the series handed out, creating the series if it is not there yet.</summary>
    /// <remarks>
    /// A laboratory whose schema migration has not been applied yet still has
    /// to be able to issue a receipt, so the series creates itself on first
    /// use, with the origin the laboratory configured. The insert is written so
    /// that two callers that arrive together cannot both create the row.
    /// </remarks>
    private long ReadLastValue(string kind, int origin)
    {
        _db.Database.ExecuteSqlRaw(
            "INSERT INTO LaboratorySequences (Kind, LastValue, Origin) " +
            "SELECT {0}, {1}, {2} WHERE NOT EXISTS (SELECT 1 FROM LaboratorySequences WHERE Kind = {0})",
            kind,
            origin - 1L,
            origin);

        var value = _db.Set<LaboratorySequence>()
            .AsNoTracking()
            .Where(sequence => sequence.Kind == kind)
            .Select(sequence => (long?)sequence.LastValue)
            .FirstOrDefault();

        if (value is null)
        {
            throw new InvalidOperationException(
                $"The {kind} series could not be read from the laboratory database.");
        }

        return value.Value;
    }
}
