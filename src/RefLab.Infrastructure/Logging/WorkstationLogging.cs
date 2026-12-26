using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Console;
using Microsoft.Extensions.Logging.Debug;

namespace RefLab.Infrastructure.Logging;

/// <summary>
/// The logging of a laboratory workstation.
/// </summary>
/// <remarks>
/// <para>
/// A workstation is not a development machine. The default host of the
/// framework registers the console, the debug output, the event source and
/// the Windows event log, and every one of them writes at the Information
/// level of the default configuration. The operator of a laboratory reads
/// none of that, the console of a windowed application goes nowhere, and the
/// Windows event log is not the support log of this product.
/// </para>
/// <para>
/// The providers of the workstation are therefore declared here, one by one:
/// the console and the debug output carry the <b>warnings and the errors</b>,
/// and the support log file carries the whole trail — the name of every
/// request, its duration and its failure.
/// </para>
/// <para>
/// The Entity Framework records below Warning are not written to the file, and
/// the text of the ones that are is withheld from it: an Entity Framework
/// message can carry the values of the records it wrote.
/// </para>
/// </remarks>
public static class WorkstationLogging
{
    /// <summary>
    /// The level the console and the debug output of the workstation write
    /// at: the warnings and the errors, and nothing else.
    /// </summary>
    public const LogLevel ConsoleAndDebugLevel = LogLevel.Warning;

    /// <summary>
    /// The level the support log file writes at: the whole trail.
    /// </summary>
    public const LogLevel SupportFileLevel = LogLevel.Information;

    /// <summary>
    /// Configures the logging of a laboratory workstation.
    /// </summary>
    /// <param name="builder">The logging of the host.</param>
    /// <param name="logPath">The file the support log is written to.</param>
    /// <returns>The logging of the host.</returns>
    /// <remarks>
    /// <para>
    /// The providers of the default host are removed first, so that the
    /// workstation writes to exactly three places: the console, the debug
    /// output and the support log file.
    /// </para>
    /// <para>
    /// The level of the console and of the debug output is placed as a rule
    /// <b>over the provider itself</b>, not over a category. A category rule
    /// would match a category that happens to be named "Console" or "Debug",
    /// and no category of the product is: every real category would then stay
    /// at the default level of the host, and the console and the debug output
    /// would carry every request the laboratory makes — and, at the error
    /// level, the raw text of the exception that failed it.
    /// </para>
    /// <para>
    /// The Entity Framework records are excluded from those two sinks
    /// altogether. They carry the values of the records they wrote, and the
    /// console and the debug output cannot withhold the text of a record the
    /// way the support log file does.
    /// </para>
    /// </remarks>
    public static ILoggingBuilder AddWorkstationLogging(
        this ILoggingBuilder builder,
        string logPath)
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentException.ThrowIfNullOrWhiteSpace(logPath);

        builder.ClearProviders();

        builder.AddConsole();
        builder.AddDebug();

        // The rule is placed over the provider: it holds for every category
        // the provider writes, and it leaves the support log file the whole
        // trail.
        builder.AddFilter<ConsoleLoggerProvider>(category: null, ConsoleAndDebugLevel);
        builder.AddFilter<DebugLoggerProvider>(category: null, ConsoleAndDebugLevel);

        // The Entity Framework records carry the values of the records they
        // wrote. The support log file withholds their text, and the console
        // and the debug output carry none of them at all.
        builder.AddFilter<ConsoleLoggerProvider>(LogPrivacy.EntityFrameworkCategory, LogLevel.None);
        builder.AddFilter<DebugLoggerProvider>(LogPrivacy.EntityFrameworkCategory, LogLevel.None);

        builder.AddProvider(new FileLoggerProvider(logPath));

        return builder;
    }
}
