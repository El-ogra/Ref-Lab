using RefLab.Infrastructure.Deployment;

namespace RefLab.Infrastructure.Tests.Deployment;

/// <summary>
/// The log of an installation.
/// </summary>
public sealed class InstallationLogTests
{
    [Fact]
    public void Every_step_is_written_to_the_log()
    {
        var directory = Scratch.Folder();
        var path = Path.Combine(directory, "reflab-install.log");

        using (var log = new InstallationLog(path))
        {
            log.Step("role", "the machine is the server");
            log.Failure("database", "the database could not be created");
        }

        var text = File.ReadAllText(path);

        Assert.Contains("the machine is the server", text, StringComparison.Ordinal);
        Assert.Contains("the database could not be created", text, StringComparison.Ordinal);
    }

    [Fact]
    public void A_credential_is_never_written_to_the_log()
    {
        var directory = Scratch.Folder();
        var path = Path.Combine(directory, "reflab-install.log");

        using (var log = new InstallationLog(path))
        {
            log.Step(
                "sql-express",
                "/Q /ACTION=Install /SQLSYSADMINACCOUNT=sa /SQLPASSWORD=Sup3rSecret!");
        }

        var text = File.ReadAllText(path);

        Assert.DoesNotContain("Sup3rSecret", text, StringComparison.Ordinal);
        Assert.Contains("SQLPASSWORD=***", text, StringComparison.Ordinal);
    }

    [Fact]
    public void The_masking_of_a_credential_is_a_property_of_the_line()
    {
        var line = InstallationLog.Mask("step", "sql", "password=hunter2 token=abc");

        Assert.DoesNotContain("hunter2", line, StringComparison.Ordinal);
        Assert.DoesNotContain("abc", line, StringComparison.Ordinal);
    }
}
