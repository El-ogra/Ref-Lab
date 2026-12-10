using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;

namespace RefLab.Integration.Tests.Integration;

/// <summary>
/// A logger provider that keeps the entries written to it, so that a test can
/// assert on what the running application recorded.
/// </summary>
/// <remarks>
/// The provider is added to the logger factory of the host under test, which
/// is the factory the production composition root builds. The entries
/// therefore carry what the laboratory would really write to its log.
/// </remarks>
public sealed class CapturingLoggerProvider : ILoggerProvider
{
    private readonly ConcurrentQueue<CapturedLogEntry> _entries = new();

    /// <summary>The entries captured so far, oldest first.</summary>
    public IReadOnlyList<CapturedLogEntry> Entries => _entries.ToArray();

    /// <inheritdoc />
    public ILogger CreateLogger(string categoryName) => new CapturingLogger(categoryName, _entries);

    /// <inheritdoc />
    public void Dispose()
    {
        GC.SuppressFinalize(this);
    }
}

/// <summary>One captured log entry.</summary>
/// <param name="Category">The category the entry was written under.</param>
/// <param name="Level">The level the entry was written at.</param>
/// <param name="Message">The formatted message.</param>
/// <param name="Exception">The exception that was logged, when there was one.</param>
public sealed record CapturedLogEntry(
    string Category,
    LogLevel Level,
    string Message,
    Exception? Exception);

/// <summary>The logger that writes into a capture queue.</summary>
internal sealed class CapturingLogger : ILogger
{
    private readonly string _category;
    private readonly ConcurrentQueue<CapturedLogEntry> _entries;

    /// <summary>Initialises a new logger.</summary>
    public CapturingLogger(string category, ConcurrentQueue<CapturedLogEntry> entries)
    {
        _category = category;
        _entries = entries;
    }

    /// <inheritdoc />
    public IDisposable? BeginScope<TState>(TState state)
        where TState : notnull => null;

    /// <inheritdoc />
    public bool IsEnabled(LogLevel logLevel) => true;

    /// <inheritdoc />
    public void Log<TState>(
        LogLevel logLevel,
        EventId eventId,
        TState state,
        Exception? exception,
        Func<TState, Exception?, string> formatter)
    {
        _entries.Enqueue(new CapturedLogEntry(
            _category,
            logLevel,
            formatter(state, exception),
            exception));
    }
}
