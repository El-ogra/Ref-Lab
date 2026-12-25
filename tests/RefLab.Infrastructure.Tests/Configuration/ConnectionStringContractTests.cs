using Microsoft.Data.SqlClient;
using RefLab.Infrastructure.Configuration;

namespace RefLab.Infrastructure.Tests.Configuration;

/// <summary>
/// The contract every connection string of the product must satisfy.
/// </summary>
/// <remarks>
/// <para>
/// A connection string that the builder of SQL Server cannot read is a
/// connection string the product cannot use: every name it carries — the
/// database, the server, the instance — comes back empty, and the
/// workstation is refused as not configured. The defect this file guards
/// against is not a crash but a silent emptiness, which is why it escaped:
/// the profile was written, the file was read, and nothing said that what
/// was written was not what was read.
/// </para>
/// <para>
/// Every profile the product can write is therefore read back here through
/// the same builder the application uses, and every name it carries is
/// asserted to survive the round trip.
/// </para>
/// </remarks>
public sealed class ConnectionStringContractTests
{
    /// <summary>
    /// The profile of a named instance is a connection string SQL Server can
    /// read.
    /// </summary>
    [Fact]
    public void The_profile_of_a_named_instance_is_read_by_sql_server()
    {
        var profile = WorkstationProfileWriter.ForInstance(
            "LAB-SERVER",
            "REFLAB",
            "RefLabDb");

        var builder = new SqlConnectionStringBuilder(profile.ConnectionString);

        Assert.Equal("LAB-SERVER\\REFLAB", builder.DataSource);
        Assert.Equal("RefLabDb", builder.InitialCatalog);
    }

    /// <summary>
    /// The profile of the default instance is a connection string SQL Server
    /// can read.
    /// </summary>
    [Fact]
    public void The_profile_of_the_default_instance_is_read_by_sql_server()
    {
        var profile = WorkstationProfileWriter.ForServer("LAB-SERVER", "RefLabDb");

        var builder = new SqlConnectionStringBuilder(profile.ConnectionString);

        Assert.Equal("LAB-SERVER", builder.DataSource);
        Assert.Equal("RefLabDb", builder.InitialCatalog);
    }

    /// <summary>
    /// The named instance survives the round trip through the file of the
    /// workstation.
    /// </summary>
    /// <remarks>
    /// The instance is read back from the data source, because that is where
    /// the discovery of the laboratory server and the profile of the
    /// workstation have to agree on it: the discovery pins the instance by
    /// name, and a profile that cannot be read back cannot pin anything.
    /// </remarks>
    [Fact]
    public void The_named_instance_survives_the_round_trip_through_the_file()
    {
        var directory = Path.Combine(
            Path.GetTempPath(),
            "reflab-profile-" + Guid.NewGuid().ToString("N"));

        Directory.CreateDirectory(directory);

        try
        {
            var path = Path.Combine(directory, WorkstationConfiguration.FileName);

            WorkstationProfileWriter.Write(
                WorkstationProfileWriter.ForInstance(
                    "LAB-SERVER",
                    "REFLAB",
                    "RefLabDb",
                    "The Laboratory"),
                path);

            var read = WorkstationConfiguration.Read(path);

            read.Validate(read.ConnectionString!);

            Assert.Equal("RefLabDb", read.DatabaseName);
            Assert.Equal("LAB-SERVER\\REFLAB", read.ServerName);
            Assert.Equal("REFLAB", read.InstanceName);
            Assert.Equal("The Laboratory", read.LaboratoryName);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    /// <summary>
    /// A server that already names the instance is not given a second one.
    /// </summary>
    [Fact]
    public void A_server_that_already_names_the_instance_is_left_alone()
    {
        var profile = WorkstationProfileWriter.ForInstance(
            "LAB-SERVER\\REFLAB",
            "REFLAB",
            "RefLabDb");

        var builder = new SqlConnectionStringBuilder(profile.ConnectionString);

        Assert.Equal("LAB-SERVER\\REFLAB", builder.DataSource);
    }

    /// <summary>
    /// A server that names an instance of its own is not given another one.
    /// </summary>
    /// <remarks>
    /// A server an operator named by hand names the instance it reaches. A
    /// second instance appended to it would name an instance that does not
    /// exist on that server.
    /// </remarks>
    [Fact]
    public void A_server_that_names_an_instance_of_its_own_is_left_alone()
    {
        var profile = WorkstationProfileWriter.ForInstance(
            "LAB-SERVER\\SQLEXPRESS",
            "REFLAB",
            "RefLabDb");

        var builder = new SqlConnectionStringBuilder(profile.ConnectionString);

        Assert.Equal("LAB-SERVER\\SQLEXPRESS", builder.DataSource);
    }

    /// <summary>
    /// A profile the application cannot read is refused, rather than read as
    /// an empty one.
    /// </summary>
    [Fact]
    public void A_connection_string_that_cannot_be_read_is_refused()
    {
        var configuration = new WorkstationConfiguration();

        var exception = Assert.Throws<WorkstationConfigurationException>(
            () => configuration.Validate(
                "Server=LAB-SERVER;Instance=REFLAB;Database=RefLabDb;Trusted_Connection=True"));

        Assert.Contains("cannot be read", exception.Message, StringComparison.OrdinalIgnoreCase);
    }
}
