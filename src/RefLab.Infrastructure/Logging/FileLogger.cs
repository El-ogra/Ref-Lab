using Microsoft.Extensions.Logging;

namespace RefLab.Infrastructure.Logging;

/// <summary>
/// The logger that writes to the diagnostic file of the workstation.
/// </summary>
public sealed class FileLogger : ILogger
{
    private readonly FileLoggerProvider _provider;
    private readonly string _category;

    /// <summary>Initialises a new logger.</summary>
    /// <param name="provider">The provider that owns the file.</param>
    /// <param name="category">The category of the records.</param>
    public FileLogger(FileLoggerProvider provider, string category)
    {
        _provider = provider;
        _category = category;
    }

    /// <inheritdoc />
    public IDisposable? BeginScope<TState>(TState state)
        where TState : notnull => null;

    /// <inheritdoc />
    public bool IsEnabled(LogLevel logLevel) =>
        logLevel != LogLevel.None && (!IsFromEntityFramework || logLevel >= LogLevel.Warning);

    // Entity Framework messages can carry record values and exception texts.
    // The rule is the shared one, so that every sink of the workstation
    // obeys the same privacy decision.
    private bool IsFromEntityFramework => LogPrivacy.IsSensitiveCategory(_category);

    /// <inheritdoc />
    public void Log<TState>(
        LogLevel logLevel,
        EventId eventId,
        TState state,
        Exception? exception,
        Func<TState, Exception?, string> formatter)
    {
        if (!IsEnabled(logLevel))
        {
            return;
        }

        var message = formatter is null
            ? Convert.ToString(state, System.Globalization.CultureInfo.InvariantCulture) ?? string.Empty
            : formatter(state, exception) ?? string.Empty;

        if (IsFromEntityFramework)
        {
            message = LogPrivacy.Withhold(_category, eventId);
        }

        if (string.IsNullOrWhiteSpace(message) && exception is null)
        {
            return;
        }

        _provider.Write(_category, logLevel, message ?? string.Empty, exception);
    }
}
