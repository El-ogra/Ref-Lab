using RefLab.Infrastructure.Configuration;

namespace RefLab.Infrastructure.Tests.Configuration;

/// <summary>
/// The configuration of a workstation.
/// </summary>
/// <remarks>
/// <para>
/// The configuration file of the workstation says which laboratory the
/// workstation works with, where its documents are written and where its
/// diagnostic log is kept. The environment variable overrides the file, and
/// a workstation that is configured with neither fails with a message the
/// operator can act on.
/// </para>
/// </remarks>
public sealed class WorkstationConfigurationTests
{
    private static string TemporaryFile() =>
        Path.Combine(Path.GetTempPath(), "reflab-config-" + Guid.NewGuid().ToString("N") + ".json");

    [Fact]
    public void The_configuration_of_the_workstation_is_read_from_its_file()
    {
        var path = TemporaryFile();

        try
        {
            File.WriteAllText(path, """
                {
                  "connectionString": "Server=.;Database=RefLabDb;Trusted_Connection=True",
                  "outputFolder": "C:\\out",
                  "logPath": "C:\\logs\\reflab.log",
                  "laboratoryName": "Reference Laboratory",
                  "currencyCode": "EGP"
                }
                """);

            var configuration = WorkstationConfiguration.Read(path);

            Assert.Equal("Server=.;Database=RefLabDb;Trusted_Connection=True", configuration.ConnectionString);
            Assert.Equal("C:\\out", configuration.OutputFolder);
            Assert.Equal("C:\\logs\\reflab.log", configuration.LogPath);
            Assert.Equal("Reference Laboratory", configuration.LaboratoryName);
            Assert.Equal("EGP", configuration.CurrencyCode);
        }
        finally
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    [Fact]
    public void A_workstation_without_a_configuration_file_has_an_empty_configuration()
    {
        var configuration = WorkstationConfiguration.Read(TemporaryFile());

        Assert.Null(configuration.ConnectionString);
        Assert.Null(configuration.OutputFolder);
        Assert.Null(configuration.LogPath);
    }

    [Fact]
    public void A_configuration_file_that_cannot_be_read_fails_with_a_readable_message()
    {
        var path = TemporaryFile();

        try
        {
            File.WriteAllText(path, "{ this is not json ");

            var exception = Assert.Throws<WorkstationConfigurationException>(
                () => WorkstationConfiguration.Read(path));

            Assert.Contains(path, exception.Message, StringComparison.Ordinal);
        }
        finally
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    [Fact]
    public void The_environment_variable_overrides_the_configuration_file()
    {
        var configuration = new WorkstationConfiguration
        {
            ConnectionString = "Server=.;Database=FromFile;Trusted_Connection=True"
        };

        Assert.Equal(
            "Server=.;Database=FromEnvironment;Trusted_Connection=True",
            configuration.ResolveConnectionString("Server=.;Database=FromEnvironment;Trusted_Connection=True"));

        Assert.Equal(
            "Server=.;Database=FromFile;Trusted_Connection=True",
            configuration.ResolveConnectionString(null));
    }

    [Fact]
    public void A_workstation_without_a_database_is_refused_with_a_readable_message()
    {
        var configuration = new WorkstationConfiguration();

        var exception = Assert.Throws<WorkstationConfigurationException>(
            () => configuration.Validate(string.Empty));

        Assert.Contains(WorkstationConfiguration.FileName, exception.Message, StringComparison.Ordinal);
        Assert.Contains(
            WorkstationConfiguration.ConnectionStringVariable,
            exception.Message,
            StringComparison.Ordinal);
    }

    [Fact]
    public void A_connection_string_that_cannot_be_read_is_refused_with_a_readable_message()
    {
        var configuration = new WorkstationConfiguration();

        var exception = Assert.Throws<WorkstationConfigurationException>(
            () => configuration.Validate("this is not a connection string"));

        Assert.Contains("connection string", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void The_laboratory_database_is_named_in_the_status_strip()
    {
        Assert.Equal(
            "RefLabDb",
            WorkstationConfiguration.DatabaseNameOf("Server=.;Database=RefLabDb;Trusted_Connection=True"));

        Assert.Equal(
            string.Empty,
            WorkstationConfiguration.DatabaseNameOf("this is not a connection string"));

        Assert.Equal(
            string.Empty,
            WorkstationConfiguration.DatabaseNameOf(string.Empty));
    }
}
