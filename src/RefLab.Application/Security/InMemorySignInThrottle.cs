using System.Collections.Concurrent;
using RefLab.Application.Abstractions;

namespace RefLab.Application.Security;

/// <summary>
/// The in-memory sign-in throttle.
/// </summary>
/// <remarks>
/// <para>
/// The throttle counts the failed attempts made against one operator name
/// from one source. Once the count reaches the threshold, the operator is
/// refused for a short interval; when the interval ends, the operator is
/// released and the count starts again.
/// </para>
/// <para>
/// The lockout is deliberately short. The requirement is to slow a guesser
/// down, not to lock a legitimate operator out of the laboratory: a busy
/// bench must not be left unusable because an operator mistyped a password
/// a few times. The lockout is therefore measured in seconds, and it is not
/// extended while it runs — an operator who keeps trying is released when
/// the interval ends rather than being locked out for ever.
/// </para>
/// </remarks>
public sealed class InMemorySignInThrottle : ISignInThrottle
{
    /// <summary>The number of failed attempts that starts a lockout.</summary>
    public const int DefaultMaxFailedAttempts = 5;

    /// <summary>The length of the lockout.</summary>
    public static readonly TimeSpan DefaultLockoutInterval = TimeSpan.FromSeconds(15);

    /// <summary>
    /// The number of tracked names beyond which the stale records are pruned.
    /// </summary>
    /// <remarks>
    /// The throttle must not grow without bound in a process that stays open
    /// for months. A source that walks the roster creates one record per
    /// name it tries, and the records that are older than the retention
    /// period are dropped once the tracked count grows past the threshold.
    /// </remarks>
    private const int PruneThreshold = 256;

    private readonly ConcurrentDictionary<string, AttemptRecord> _attempts = new(StringComparer.Ordinal);
    private readonly IClock _clock;
    private readonly int _maxFailedAttempts;
    private readonly TimeSpan _lockoutInterval;

    /// <summary>Initialises a new throttle.</summary>
    /// <param name="clock">The source of the current time.</param>
    /// <param name="maxFailedAttempts">The number of failures that starts a lockout.</param>
    /// <param name="lockoutInterval">The length of the lockout.</param>
    /// <param name="source">The source the attempts are counted for.</param>
    public InMemorySignInThrottle(
        IClock clock,
        int maxFailedAttempts,
        TimeSpan lockoutInterval,
        string source)
    {
        _clock = clock ?? throw new ArgumentNullException(nameof(clock));

        if (maxFailedAttempts < 1)
        {
            throw new ArgumentOutOfRangeException(
                nameof(maxFailedAttempts),
                maxFailedAttempts,
                "The throttle must allow at least one attempt.");
        }

        if (lockoutInterval <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(
                nameof(lockoutInterval),
                lockoutInterval,
                "The lockout must be longer than nothing.");
        }

        if (string.IsNullOrWhiteSpace(source))
        {
            throw new ArgumentException("A source is required.", nameof(source));
        }

        _maxFailedAttempts = maxFailedAttempts;
        _lockoutInterval = lockoutInterval;
        Source = source.Trim();
    }

    /// <inheritdoc />
    public string Source { get; }

    /// <inheritdoc />
    public bool IsBlocked(string operatorName)
    {
        if (!_attempts.TryGetValue(BuildKey(operatorName), out var record))
        {
            return false;
        }

        lock (record)
        {
            if (record.BlockedUntil is null)
            {
                return false;
            }

            if (_clock.UtcNow >= record.BlockedUntil.Value)
            {
                // The lockout has run its course. The operator is released
                // and the count starts again, so that a legitimate operator
                // is not left locked out by the interval that has already
                // been served.
                record.BlockedUntil = null;
                record.Failures = 0;

                return false;
            }

            return true;
        }
    }

    /// <inheritdoc />
    public bool RecordFailure(string operatorName)
    {
        var key = BuildKey(operatorName);

        var record = _attempts.GetOrAdd(key, _ => new AttemptRecord());

        lock (record)
        {
            var now = _clock.UtcNow;

            if (record.BlockedUntil is not null)
            {
                // The lockout is already running. It is deliberately not
                // extended, so that an operator who keeps trying is
                // released when the interval ends rather than being locked
                // out for ever.
                return now < record.BlockedUntil.Value;
            }

            record.Failures++;
            record.LastFailureAt = now;

            if (record.Failures < _maxFailedAttempts)
            {
                Prune(now);

                return false;
            }

            record.Failures = 0;
            record.BlockedUntil = now + _lockoutInterval;

            Prune(now);

            return true;
        }
    }

    /// <inheritdoc />
    public void RecordSuccess(string operatorName)
    {
        _attempts.TryRemove(BuildKey(operatorName), out _);
    }

    /// <summary>
    /// Builds the key a name is counted under.
    /// </summary>
    /// <param name="operatorName">The name the attempt is made with.</param>
    /// <returns>The key.</returns>
    /// <remarks>
    /// The name is normalised, so that <c>Lab.Tech</c> and <c>lab.tech</c>
    /// are counted as one operator, and the source is part of the key, so
    /// that the count of one source never slows down another one.
    /// </remarks>
    private string BuildKey(string operatorName)
    {
        var normalized = (operatorName ?? string.Empty).Trim().ToUpperInvariant();

        return Source + "|" + normalized;
    }

    /// <summary>
    /// Drops the records that are older than the retention period.
    /// </summary>
    /// <param name="now">The current instant.</param>
    private void Prune(DateTimeOffset now)
    {
        if (_attempts.Count <= PruneThreshold)
        {
            return;
        }

        var retention = TimeSpan.FromTicks(_lockoutInterval.Ticks * 4);

        foreach (var entry in _attempts)
        {
            if (now - entry.Value.LastFailureAt > retention)
            {
                _attempts.TryRemove(entry.Key, out _);
            }
        }
    }

    /// <summary>
    /// The failed attempts recorded against one operator name and source.
    /// </summary>
    private sealed class AttemptRecord
    {
        /// <summary>The number of failures since the last success.</summary>
        public int Failures { get; set; }

        /// <summary>The moment the lockout ends, when one is running.</summary>
        public DateTimeOffset? BlockedUntil { get; set; }

        /// <summary>The moment of the last failure.</summary>
        public DateTimeOffset LastFailureAt { get; set; }
    }
}
