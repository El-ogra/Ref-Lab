using RefLab.Infrastructure.Deployment.Server;

namespace RefLab.Infrastructure.Tests.Deployment.Server;

/// <summary>
/// The control of the instance of SQL Server on the machine.
/// </summary>
/// <remarks>
/// The service of the instance is restarted after the role has written its
/// settings, because the engine reads them at its start-up. A service that
/// cannot be stopped is therefore a refusal, and not a step that reports
/// itself as carried out.
/// </remarks>
public sealed class WindowsSqlInstanceControlTests
{
    [Fact]
    public void A_service_that_cannot_be_stopped_is_refused()
    {
        var control = new WindowsSqlInstanceControl(new ScriptedRunner
        {
            OnCommand = (fileName, arguments) =>
                arguments.Contains("stop", StringComparison.Ordinal)
                    ? new WindowsCommandResult(5, string.Empty, "access denied")
                    : new WindowsCommandResult(0, string.Empty, string.Empty),
        });

        var exception = Assert.Throws<InvalidOperationException>(() => control.RestartService("MSSQL$REFLAB"));

        Assert.Contains("could not be stopped", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void A_service_that_was_not_running_is_restarted()
    {
        var control = new WindowsSqlInstanceControl(new ScriptedRunner
        {
            OnCommand = (fileName, arguments) =>
                arguments.Contains("stop", StringComparison.Ordinal)
                    ? new WindowsCommandResult(1062, string.Empty, "the service is not started")
                    : new WindowsCommandResult(0, string.Empty, string.Empty),
        });

        control.RestartService("MSSQL$REFLAB");
    }

    [Fact]
    public void A_service_that_is_already_running_is_not_a_refusal()
    {
        var control = new WindowsSqlInstanceControl(new ScriptedRunner
        {
            OnCommand = (fileName, arguments) =>
                arguments.Contains("start", StringComparison.Ordinal)
                    ? new WindowsCommandResult(1056, string.Empty, "the service is already running")
                    : new WindowsCommandResult(0, string.Empty, string.Empty),
        });

        control.StartService("MSSQL$REFLAB");
    }

    /// <summary>
    /// A runner that answers what the test says it should.
    /// </summary>
    private sealed class ScriptedRunner : IWindowsCommandRunner
    {
        public Func<string, string, WindowsCommandResult>? OnCommand { get; set; }

        public WindowsCommandResult Run(string fileName, string arguments, TimeSpan timeout) =>
            OnCommand?.Invoke(fileName, arguments) ?? new WindowsCommandResult(0, string.Empty, string.Empty);
    }
}
