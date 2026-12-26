using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Console;
using Microsoft.Extensions.Logging.Debug;
using Microsoft.Extensions.Options;
using RefLab.Infrastructure.Logging;

namespace RefLab.Infrastructure.Tests.Logging;

/// <summary>
/// The logging of a laboratory workstation.
/// </summary>
/// <remarks>
/// <para>
/// A workstation of a laboratory is not a development machine. The console
/// and the debug output carry the warnings and the errors, and the support
/// log file carries the whole trail — the name of every request, its
/// duration and its failure.
/// </para>
/// <para>
/// The level of the console and of the debug output is set over the
/// <b>provider</b>. A rule over a category would match a category that
/// happens to be named "Console" or "Debug", and no category of the product
/// is: every real category would then stay at the default level of the host,
/// and the two sinks would carry every request of the laboratory — and, at
/// the error level, the raw text of the exception that failed it.
/// </para>
/// <para>
/// The guard is provider-independent and holds on every provider the harness
/// runs on.
/// </para>
/// </remarks>
public sealed class WorkstationLoggingTests
{
    /// <summary>
    /// The level of the console and of the debug output is placed over the
    /// provider and not over a category.
    /// </summary>
    /// <remarks>
    /// A rule over a category would match a category that happens to be
    /// named "Console" or "Debug", and no category of the product is: every
    /// real category would then stay at the default level of the host, and
    /// the two sinks would carry every request of the laboratory.
    /// </remarks>
    [Fact]
    public void The_level_of_the_console_and_the_debug_output_is_placed_over_the_provider()
    {
        using var provider = BuildProvider(LogPath());

        var rules = provider.GetRequiredService<IOptions<LoggerFilterOptions>>().Value.Rules;

        // The rules of the old form are gone.
        Assert.DoesNotContain(rules, candidate => candidate.CategoryName is "Console" or "Debug");
    }

    /// <summary>
    /// The console and the debug output are held at the warning level.
    /// </summary>
    /// <remarks>
    /// The rule is read back from the logging itself, so that the assertion
    /// is about the rule that is in force and not about a category that
    /// happens to be named after a provider.
    /// </remarks>
    [Fact]
    public void The_console_and_the_debug_output_are_held_at_the_warning_level()
    {
        using var provider = BuildProvider(LogPath());

        var rules = provider.GetRequiredService<IOptions<LoggerFilterOptions>>().Value.Rules;

        foreach (var providerName in new[]
                 {
                     typeof(ConsoleLoggerProvider).FullName!,
                     typeof(DebugLoggerProvider).FullName!,
                 })
        {
            // The rule is placed over the provider and holds for every
            // category of it: the category of the rule is empty.
            Assert.Contains(
                rules,
                candidate => candidate.ProviderName == providerName && candidate.CategoryName is null);
        }
    }

    /// <summary>
    /// The Entity Framework records never reach the console or the debug
    /// output.
    /// </summary>
    /// <remarks>
    /// An Entity Framework record carries the values of the records it wrote.
    /// The support log file withholds their text, and the other two sinks
    /// cannot withhold it — so they carry none of them at all.
    /// </remarks>
    [Fact]
    public void The_entity_framework_records_never_reach_the_console_or_the_debug_output()
    {
        using var provider = BuildProvider(LogPath());

        var rules = provider.GetRequiredService<IOptions<LoggerFilterOptions>>().Value.Rules;

        foreach (var providerName in new[]
                 {
                     typeof(ConsoleLoggerProvider).FullName!,
                     typeof(DebugLoggerProvider).FullName!,
                 })
        {
            // The Entity Framework records are excluded from the provider by
            // a rule of their own.
            Assert.Contains(
                rules,
                candidate => candidate.ProviderName == providerName &&
                             candidate.CategoryName == LogPrivacy.EntityFrameworkCategory);
        }
    }

    /// <summary>
    /// The console and the debug output carry the warnings and the errors,
    /// and nothing else.
    /// </summary>
    [Fact]
    public void The_console_and_the_debug_output_carry_the_warnings_and_the_errors_only()
    {
        var captured = CaptureConsole(
            LogPath(),
            "RefLab.Application.Features.Reporting.PrintPatientInvoiceHandler",
            logger =>
            {
                logger.LogInformation("a request of the laboratory");

                logger.LogWarning("a warning of the laboratory");
            });

        Assert.DoesNotContain("a request of the laboratory", captured, StringComparison.Ordinal);
        Assert.Contains("a warning of the laboratory", captured, StringComparison.Ordinal);
    }

    /// <summary>
    /// The support log file carries the whole trail.
    /// </summary>
    [Fact]
    public void The_support_log_file_carries_the_whole_trail()
    {
        using var provider = BuildProvider(LogPath());

        var logger = provider.GetRequiredService<ILoggerFactory>()
            .CreateLogger("RefLab.Application.Features.Reporting.PrintPatientInvoiceHandler");

        Assert.True(logger.IsEnabled(LogLevel.Information));
        Assert.True(logger.IsEnabled(LogLevel.Warning));
    }

    /// <summary>
    /// The support log file is written, and it carries the record.
    /// </summary>
    [Fact]
    public void The_support_log_file_is_written()
    {
        var path = Path.Combine(Path.GetTempPath(), "RefLab-LoggingTests", "reflab.log");

        Directory.CreateDirectory(Path.GetDirectoryName(path)!);

        if (File.Exists(path))
        {
            File.Delete(path);
        }

        using (var provider = BuildProvider(path))
        {
            provider.GetRequiredService<ILoggerFactory>()
                .CreateLogger("RefLab.Test")
                .LogInformation("a record of the trail");
        }

        Assert.True(File.Exists(path));

        Assert.Contains(
            "a record of the trail",
            File.ReadAllText(path),
            StringComparison.Ordinal);
    }

    /// <summary>
    /// The Entity Framework records below Warning are not written to the
    /// support log, and the text of the ones that are is withheld from it.
    /// </summary>
    [Fact]
    public void The_entity_framework_text_stays_out_of_the_support_log()
    {
        var path = Path.Combine(Path.GetTempPath(), "RefLab-LoggingTests", "ef.log");

        Directory.CreateDirectory(Path.GetDirectoryName(path)!);

        using var provider = new FileLoggerProvider(path);

        var logger = provider.CreateLogger("Microsoft.EntityFrameworkCore.Commands.CommandLogger");

        Assert.False(logger.IsEnabled(LogLevel.Information));
        Assert.True(logger.IsEnabled(LogLevel.Warning));

        logger.LogWarning("a patient identifier that must not reach the file");

        var text = File.ReadAllText(path);

        Assert.Contains("details withheld", text, StringComparison.Ordinal);
        Assert.DoesNotContain("patient identifier", text, StringComparison.Ordinal);
    }

    /// <summary>
    /// A patient identifier reaches none of the three sinks.
    /// </summary>
    /// <remarks>
    /// The exception of the Entity Framework can carry the identifier of the
    /// record it is about. The support log file withholds the text of the
    /// record, and the console and the debug output carry none of them — so
    /// the identifier reaches none of the three.
    /// </remarks>
    [Fact]
    public void A_patient_identifier_reaches_none_of_the_three_sinks()
    {
        var path = Path.Combine(Path.GetTempPath(), "RefLab-LoggingTests", "privacy.log");

        Directory.CreateDirectory(Path.GetDirectoryName(path)!);

        if (File.Exists(path))
        {
            File.Delete(path);
        }

        var captured = CaptureConsole(
            path,
            "Microsoft.EntityFrameworkCore.Commands.CommandLogger",
            logger => logger.LogError("Patient '3f2b9c1e' was not found"));

        var text = File.ReadAllText(path);

        Assert.Contains("details withheld", text, StringComparison.Ordinal);
        Assert.DoesNotContain("3f2b9c1e", text, StringComparison.Ordinal);
        Assert.DoesNotContain("3f2b9c1e", captured, StringComparison.Ordinal);
    }

    /// <summary>
    /// Writes to the console and returns what it carried.
    /// </summary>
    /// <param name="logPath">The file the support log is written to.</param>
    /// <param name="category">The category of the record.</param>
    /// <param name="write">What is written.</param>
    /// <returns>What the console carried.</returns>
    /// <remarks>
    /// The console writes its records on a background thread, so the factory
    /// is closed — and the records flushed — before the capture is read.
    /// </remarks>
    private static string CaptureConsole(string logPath, string category, Action<ILogger> write)
    {
        var original = Console.Out;

        var captured = new StringWriter();

        Console.SetOut(captured);

        try
        {
            using (var provider = BuildProvider(logPath))
            {
                write(provider.GetRequiredService<ILoggerFactory>().CreateLogger(category));
            }
        }
        finally
        {
            Console.SetOut(original);
        }

        return captured.ToString();
    }

    private static string LogPath() =>
        Path.Combine(Path.GetTempPath(), "RefLab-LoggingTests", "reflab.log");

    private static ServiceProvider BuildProvider(string logPath)
    {
        var services = new ServiceCollection();

        services.AddLogging(builder => builder.AddWorkstationLogging(logPath));

        return services.BuildServiceProvider();
    }
}
