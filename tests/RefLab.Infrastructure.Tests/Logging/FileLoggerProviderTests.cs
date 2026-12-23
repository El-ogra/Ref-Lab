using MediatR;
using Microsoft.Extensions.Logging;
using RefLab.Application.Behaviors;
using RefLab.Infrastructure.Logging;

namespace RefLab.Infrastructure.Tests.Logging;

/// <summary>
/// The diagnostic log of the workstation.
/// </summary>
/// <remarks>
/// <para>
/// The application is launched from a shortcut and has no console to write
/// to, so the log of the workstation is a file. The test below writes a
/// failing request through the real logging behaviour and reads the file
/// back: the evidence the support engineer asks for has to be there.
/// </para>
/// </remarks>
public sealed class FileLoggerProviderTests
{
    private static string TemporaryDirectory() =>
        Path.Combine(Path.GetTempPath(), "reflab-log-" + Guid.NewGuid().ToString("N"));

    [Fact]
    public async Task A_failing_request_is_recorded_in_the_log()
    {
        var directory = TemporaryDirectory();
        var path = Path.Combine(directory, "reflab.log");

        try
        {
            using var factory = LoggerFactory.Create(builder => builder.AddProvider(new FileLoggerProvider(path)));

            var logger = factory.CreateLogger<LoggingBehavior<FailingRequest, object>>();

            var behaviour = new LoggingBehavior<FailingRequest, object>(logger);

            await Assert.ThrowsAsync<InvalidOperationException>(() => behaviour.Handle(
                new FailingRequest(),
                _ => throw new InvalidOperationException("The laboratory refused the request."),
                CancellationToken.None));

            var text = File.ReadAllText(path);

            Assert.Contains("FailingRequest", text, StringComparison.Ordinal);
            Assert.Contains("InvalidOperationException", text, StringComparison.Ordinal);
        }
        finally
        {
            if (Directory.Exists(directory))
            {
                Directory.Delete(directory, recursive: true);
            }
        }
    }

    [Fact]
    public async Task The_log_carries_the_name_of_the_request_and_not_its_payload()
    {
        var directory = TemporaryDirectory();
        var path = Path.Combine(directory, "reflab.log");

        try
        {
            using var factory = LoggerFactory.Create(builder => builder.AddProvider(new FileLoggerProvider(path)));

            var logger = factory.CreateLogger<LoggingBehavior<RequestCarryingAPatient, object>>();

            var behaviour = new LoggingBehavior<RequestCarryingAPatient, object>(logger);

            await Assert.ThrowsAsync<InvalidOperationException>(() => behaviour.Handle(
                new RequestCarryingAPatient(),
                _ => throw new InvalidOperationException("The laboratory refused the request."),
                CancellationToken.None));

            var text = File.ReadAllText(path);

            Assert.Contains("RequestCarryingAPatient", text, StringComparison.Ordinal);

            // The payload of the request carries the name of a patient. It
            // must not reach the log.
            Assert.DoesNotContain("AhmedHassan", text, StringComparison.Ordinal);
        }
        finally
        {
            if (Directory.Exists(directory))
            {
                Directory.Delete(directory, recursive: true);
            }
        }
    }

    /// <summary>
    /// The message of a failure names the record it is about.
    /// </summary>
    /// <remarks>
    /// A domain exception carries the identifier of the patient, of the
    /// operator or of the order it is about — "Patient '3f2b...' was not
    /// found" — and the durable log of the workstation must not become a
    /// second copy of the laboratory's data. The type of the failure and the
    /// stack it came from are written; the message is not.
    /// </remarks>
    [Fact]
    public async Task The_message_of_a_failure_is_not_written_to_the_log()
    {
        var directory = TemporaryDirectory();
        var path = Path.Combine(directory, "reflab.log");

        try
        {
            using var factory = LoggerFactory.Create(builder => builder.AddProvider(new FileLoggerProvider(path)));

            var logger = factory.CreateLogger<LoggingBehavior<RequestCarryingAPatient, object>>();

            var behaviour = new LoggingBehavior<RequestCarryingAPatient, object>(logger);

            await Assert.ThrowsAsync<InvalidOperationException>(() => behaviour.Handle(
                new RequestCarryingAPatient(),
                _ => throw new InvalidOperationException(
                    "Patient '3f2b8c14-5e6f-4a7b-9c0d-1e2f3a4b5c6d' was not found."),
                CancellationToken.None));

            var text = File.ReadAllText(path);

            // The type of the failure is written, so that the support
            // engineer knows what went wrong.
            Assert.Contains("InvalidOperationException", text, StringComparison.Ordinal);

            // The message is not, and neither is the identifier it carried.
            Assert.DoesNotContain("3f2b8c14-5e6f-4a7b-9c0d-1e2f3a4b5c6d", text, StringComparison.Ordinal);
            Assert.DoesNotContain("was not found", text, StringComparison.Ordinal);

            // The stack is written, so that the failure can be located.
            Assert.Contains("at ", text, StringComparison.Ordinal);
        }
        finally
        {
            if (Directory.Exists(directory))
            {
                Directory.Delete(directory, recursive: true);
            }
        }
    }

    [Fact]
    public void The_log_survives_a_restart_of_the_workstation()
    {
        var directory = TemporaryDirectory();
        var path = Path.Combine(directory, "reflab.log");

        try
        {
            using (var factory = LoggerFactory.Create(builder => builder.AddProvider(new FileLoggerProvider(path))))
            {
                factory.CreateLogger("first").LogInformation("The first run of the workstation.");
            }

            using (var factory = LoggerFactory.Create(builder => builder.AddProvider(new FileLoggerProvider(path))))
            {
                factory.CreateLogger("second").LogInformation("The second run of the workstation.");
            }

            var text = File.ReadAllText(path);

            Assert.Contains("The first run of the workstation.", text, StringComparison.Ordinal);
            Assert.Contains("The second run of the workstation.", text, StringComparison.Ordinal);
        }
        finally
        {
            if (Directory.Exists(directory))
            {
                Directory.Delete(directory, recursive: true);
            }
        }
    }

    [Fact]
    public void The_log_does_not_grow_without_bound()
    {
        var directory = TemporaryDirectory();
        var path = Path.Combine(directory, "reflab.log");

        try
        {
            using var factory = LoggerFactory.Create(builder =>
                builder.AddProvider(new FileLoggerProvider(path, maximumFileSize: 512, retainedFiles: 2)));

            var logger = factory.CreateLogger("workstation");

            for (var index = 0; index < 200; index++)
            {
                logger.LogInformation("A record of the workstation that is long enough to roll the file over.");
            }

            var files = Directory.GetFiles(directory);

            // The live file and the two rolls that are kept: three files, and
            // no more, however many records were written.
            Assert.Equal(3, files.Length);

            foreach (var file in files)
            {
                Assert.True(new FileInfo(file).Length <= 1024, file + " grew beyond its limit.");
            }
        }
        finally
        {
            if (Directory.Exists(directory))
            {
                Directory.Delete(directory, recursive: true);
            }
        }
    }

    private sealed record FailingRequest : IRequest<object>;

    private sealed record RequestCarryingAPatient : IRequest<object>
    {
        public string PatientName { get; } = "AhmedHassan";
    }
}
