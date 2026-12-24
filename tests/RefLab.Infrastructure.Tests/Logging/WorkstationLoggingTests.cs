using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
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
/// The guard is provider-independent and holds on every provider the harness
/// runs on.
/// </para>
/// </remarks>
public sealed class WorkstationLoggingTests
{
    /// <summary>
    /// The console and the debug output carry the warnings and the errors,
    /// and nothing else.
    /// </summary>
    [Fact]
    public void The_console_and_the_debug_output_carry_the_warnings_and_the_errors_only()
    {
        using var factory = BuildFactory(LogPath());

        foreach (var category in new[] { "Console", "Debug" })
        {
            var logger = factory.CreateLogger(category);

            Assert.False(logger.IsEnabled(LogLevel.Trace));
            Assert.False(logger.IsEnabled(LogLevel.Debug));
            Assert.False(logger.IsEnabled(LogLevel.Information));
            Assert.True(logger.IsEnabled(LogLevel.Warning));
            Assert.True(logger.IsEnabled(LogLevel.Error));
            Assert.True(logger.IsEnabled(LogLevel.Critical));
        }
    }

    /// <summary>
    /// The support log file carries the whole trail.
    /// </summary>
    [Fact]
    public void The_support_log_file_carries_the_whole_trail()
    {
        using var factory = BuildFactory(LogPath());

        var logger = factory.CreateLogger("RefLab.Application.Features.Reporting.PrintPatientInvoiceHandler");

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

        using (var factory = BuildFactory(path))
        {
            factory.CreateLogger("RefLab.Test").LogInformation("a record of the trail");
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

    private static string LogPath() =>
        Path.Combine(Path.GetTempPath(), "RefLab-LoggingTests", "reflab.log");

    private static ILoggerFactory BuildFactory(string logPath)
    {
        var services = new ServiceCollection();

        services.AddLogging(builder => builder.AddWorkstationLogging(logPath));

        return services.BuildServiceProvider().GetRequiredService<ILoggerFactory>();
    }
}
