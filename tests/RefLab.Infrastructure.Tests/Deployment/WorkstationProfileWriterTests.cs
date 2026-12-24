using RefLab.Infrastructure.Configuration;

namespace RefLab.Infrastructure.Tests.Deployment;

/// <summary>
/// The connection profile of a workstation.
/// </summary>
public sealed class WorkstationProfileWriterTests
{
    [Fact]
    public void The_profile_written_by_the_installer_is_read_by_the_application()
    {
        var directory = Scratch.Folder();
        var path = Path.Combine(directory, WorkstationConfiguration.FileName);

        WorkstationProfileWriter.Write(
            WorkstationProfileWriter.ForServer("LAB-SERVER", "RefLabDb", "The Laboratory"),
            path);

        var read = WorkstationConfiguration.Read(path);

        Assert.Equal(
            "Server=LAB-SERVER;Database=RefLabDb;Trusted_Connection=True;TrustServerCertificate=True",
            read.ConnectionString);
        Assert.Equal("The Laboratory", read.LaboratoryName);
        Assert.Equal("EGP", read.CurrencyCode);
    }

    [Fact]
    public void The_profile_holds_no_credential()
    {
        var directory = Scratch.Folder();
        var path = Path.Combine(directory, WorkstationConfiguration.FileName);

        WorkstationProfileWriter.Write(
            WorkstationProfileWriter.ForServer("LAB-SERVER", "RefLabDb"),
            path);

        var text = File.ReadAllText(path);

        Assert.DoesNotContain("password", text, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("pwd", text, StringComparison.OrdinalIgnoreCase);
    }
}
