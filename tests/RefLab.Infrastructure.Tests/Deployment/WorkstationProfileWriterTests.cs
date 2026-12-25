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

    /// <summary>
    /// The profile of the laboratory names the instance of the laboratory,
    /// and names it in the form the application reads it back from.
    /// </summary>
    /// <remarks>
    /// The named instance is part of the data source of the connection
    /// string. The 'Instance' keyword of the earlier version of this writer
    /// was not a keyword of SQL Server at all, so the profile it wrote was a
    /// profile no part of the product could read.
    /// </remarks>
    [Fact]
    public void The_profile_of_the_installer_names_the_instance_of_the_laboratory()
    {
        var directory = Scratch.Folder();
        var path = Path.Combine(directory, WorkstationConfiguration.FileName);

        WorkstationProfileWriter.Write(
            WorkstationProfileWriter.ForInstance("LAB-SERVER", "REFLAB", "RefLabDb", "The Laboratory"),
            path);

        var read = WorkstationConfiguration.Read(path);

        Assert.Equal(
            "Server=LAB-SERVER\\REFLAB;Database=RefLabDb;Trusted_Connection=True;TrustServerCertificate=True",
            read.ConnectionString);
        Assert.Equal("LAB-SERVER\\REFLAB", read.ServerName);
        Assert.Equal("REFLAB", read.InstanceName);
        Assert.Equal("RefLabDb", read.DatabaseName);
    }
}
