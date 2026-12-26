using Microsoft.Data.SqlClient;
using RefLab.Infrastructure.Deployment.Server;

namespace RefLab.Infrastructure.Tests.Deployment.Server;

/// <summary>
/// What the server role of the installer needs to know before it starts.
/// </summary>
/// <remarks>
/// <para>
/// The connection string the laboratory database is reached at is the one
/// every step of the role that opens the laboratory database builds its
/// context with: the schema is applied through it, the catalogue is seeded
/// through it, the administrator is created through it, and the readiness of
/// the laboratory is checked through it.
/// </para>
/// <para>
/// The form of that connection string is therefore not a matter of taste.
/// The driver of SQL Server accepts a named instance in the data source —
/// the address, a backslash and the name of the instance — and refuses the
/// <c>Instance</c> keyword altogether, so a connection string that carries
/// it cannot even be constructed, and every step of the role would fail
/// after the engine was installed and the database existed.
/// </para>
/// </remarks>
public sealed class ServerInstallationOptionsTests
{
    /// <summary>
    /// The instance of the laboratory is named in the data source.
    /// </summary>
    [Fact]
    public void The_laboratory_connection_string_names_the_instance_in_the_data_source()
    {
        var options = new ServerInstallationOptions { DatabaseName = "RefLabDb" };

        var builder = new SqlConnectionStringBuilder(options.LaboratoryConnectionString("."));

        Assert.Equal(".\\" + ServerInstallationOptions.InstanceName, builder.DataSource);
        Assert.Equal("RefLabDb", builder.InitialCatalog);
    }

    /// <summary>
    /// The connection string carries no keyword the driver refuses.
    /// </summary>
    [Fact]
    public void The_laboratory_connection_string_carries_no_keyword_the_driver_refuses()
    {
        var options = new ServerInstallationOptions();

        var connectionString = options.LaboratoryConnectionString(".");

        Assert.DoesNotContain("Instance=", connectionString, StringComparison.OrdinalIgnoreCase);

        // The builder accepts it, and it is the same form the administration
        // of the instance is reached with.
        var builder = new SqlConnectionStringBuilder(connectionString);

        Assert.Equal(
            new SqlConnectionStringBuilder(options.AdministrationConnectionString).DataSource,
            builder.DataSource);
    }

    /// <summary>
    /// The database of the laboratory is named in the connection string.
    /// </summary>
    [Fact]
    public void The_laboratory_connection_string_names_the_database()
    {
        var options = new ServerInstallationOptions { DatabaseName = "TheLaboratory" };

        var builder = new SqlConnectionStringBuilder(options.LaboratoryConnectionString("."));

        Assert.Equal("TheLaboratory", builder.InitialCatalog);
    }
}
