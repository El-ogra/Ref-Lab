using Microsoft.Extensions.Logging;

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
    /// over the category of each provider. The framework offers no setter for
    /// the level of those two providers, and the rule is the way it is set:
    /// it holds for the records the provider writes, and it leaves the
    /// support log file the whole trail.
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

        builder.AddFilter("Console", ConsoleAndDebugLevel);
        builder.AddFilter("Debug", ConsoleAndDebugLevel);

        builder.AddProvider(new FileLoggerProvider(logPath));

        return builder;
    }
}
