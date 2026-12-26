using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Data.SqlClient;

namespace RefLab.Infrastructure.Configuration;

/// <summary>
/// The configuration of one workstation.
/// </summary>
/// <remarks>
/// <para>
/// The laboratory installs the product on more than one workstation, and
/// every workstation of the same laboratory reads the same laboratory
/// database. The settings that say which database that is — and where the
/// documents and the diagnostic log are written — therefore belong to a file
/// that the customer edits, not to the source of the product.
/// </para>
/// <para>
/// The file carries no credential of any kind: the connection string is the
/// only secret it can hold, and the file that ships with the product is a
/// template without one.
/// </para>
/// <para>
/// The environment variable <c>REFLAB_CONNECTION_STRING</c> overrides the
/// file, which is what a developer and an automated run use; a customer
/// edits the file.
/// </para>
/// </remarks>
public sealed class WorkstationConfiguration
{
    /// <summary>The name of the configuration file, next to the executable.</summary>
    public const string FileName = "reflab.workstation.json";

    /// <summary>
    /// The name of the instance of the laboratory.
    /// </summary>
    /// <remarks>
    /// The owner fixed the name of the instance (decision 21.15). It is a
    /// constant of the product and not a setting of an installation: the
    /// server role installs it, the discovery of the client looks for it, and
    /// the connection string of every workstation carries it.
    /// </remarks>
    public const string LaboratoryInstance = "REFLAB";

    /// <summary>The name of the laboratory database, when it is not named otherwise.</summary>
    public const string DefaultLaboratoryDatabase = "RefLabDb";

    /// <summary>The name of the environment variable that carries a connection string.</summary>
    public const string ConnectionStringVariable = "REFLAB_CONNECTION_STRING";

    /// <summary>The connection string of the laboratory database.</summary>
    [JsonPropertyName("connectionString")]
    public string? ConnectionString { get; init; }

    /// <summary>The folder the printed documents are written to.</summary>
    [JsonPropertyName("outputFolder")]
    public string? OutputFolder { get; init; }

    /// <summary>The file the diagnostic log is written to.</summary>
    [JsonPropertyName("logPath")]
    public string? LogPath { get; init; }

    /// <summary>The name of the laboratory, as it is printed on a document.</summary>
    [JsonPropertyName("laboratoryName")]
    public string? LaboratoryName { get; init; }

    /// <summary>The Arabic name of the laboratory.</summary>
    [JsonPropertyName("laboratoryNameArabic")]
    public string? LaboratoryNameArabic { get; init; }

    /// <summary>The strapline of the laboratory.</summary>
    [JsonPropertyName("laboratoryStrapline")]
    public string? LaboratoryStrapline { get; init; }

    /// <summary>The contact line of the laboratory.</summary>
    [JsonPropertyName("laboratoryContact")]
    public string? LaboratoryContact { get; init; }

    /// <summary>The ISO 4217 code of the currency the laboratory bills in.</summary>
    [JsonPropertyName("currencyCode")]
    public string? CurrencyCode { get; init; }

    /// <summary>
    /// The configuration of the workstation.
    /// </summary>
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
    };

    /// <summary>
    /// Reads the configuration file of the workstation.
    /// </summary>
    /// <param name="path">
    /// The path of the configuration file. When it is absent, the file next
    /// to the executable is read, and the file of the per-user application
    /// data folder when the first one does not exist.
    /// </param>
    /// <returns>
    /// The configuration of the workstation. A workstation that carries no
    /// configuration file has an empty configuration rather than a failure:
    /// the failure is reported by the validation, which knows what the
    /// laboratory must have configured.
    /// </returns>
    public static WorkstationConfiguration Read(string? path = null)
    {
        var file = path ?? WorkstationProfilePaths.ReadPath();

        if (file is null || !File.Exists(file))
        {
            return new WorkstationConfiguration();
        }

        try
        {
            var json = File.ReadAllText(file);

            return JsonSerializer.Deserialize<WorkstationConfiguration>(json, Options)
                   ?? new WorkstationConfiguration();
        }
        catch (JsonException exception)
        {
            throw new WorkstationConfigurationException(
                $"The configuration file '{file}' could not be read: {exception.Message}",
                exception);
        }
        catch (IOException exception)
        {
            throw new WorkstationConfigurationException(
                $"The configuration file '{file}' could not be opened: {exception.Message}",
                exception);
        }
    }

    /// <summary>
    /// The connection string the workstation works with.
    /// </summary>
    /// <param name="environmentConnectionString">
    /// The connection string of the environment, when the environment
    /// carries one.
    /// </param>
    /// <returns>
    /// The connection string of the environment when it carries one, the
    /// connection string of the configuration file otherwise.
    /// </returns>
    public string ResolveConnectionString(string? environmentConnectionString = null)
    {
        if (!string.IsNullOrWhiteSpace(environmentConnectionString))
        {
            return environmentConnectionString;
        }

        return ConnectionString ?? string.Empty;
    }

    /// <summary>
    /// The database the workstation is attached to.
    /// </summary>
    /// <remarks>
    /// The name is read from the connection string, so that the operator
    /// always sees the database the work is going into. A connection string
    /// that names no database answers with an empty name rather than
    /// failing: the status strip shows what it knows.
    /// </remarks>
    public string DatabaseName => ReadPart(builder => builder.InitialCatalog);

    /// <summary>
    /// The server the laboratory database is held on.
    /// </summary>
    public string ServerName => ReadPart(builder => builder.DataSource);

    /// <summary>
    /// The named instance the laboratory database is held on.
    /// </summary>
    /// <remarks>
    /// The instance of the laboratory is named REFLAB (decision 21.15). The
    /// name is read from the connection string, so that a workstation knows
    /// which instance it works against without a second configuration file.
    /// </remarks>
    public string InstanceName => InstanceNameOf(ConnectionString ?? string.Empty);

    /// <summary>
    /// The name of the database a connection string points at.
    /// </summary>
    /// <param name="connectionString">The connection string in use.</param>
    /// <returns>
    /// The name of the database, or an empty name when the connection string
    /// names none or cannot be read.
    /// </returns>
    public static string DatabaseNameOf(string connectionString)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            return string.Empty;
        }

        try
        {
            return new SqlConnectionStringBuilder(connectionString).InitialCatalog;
        }
        catch (ArgumentException)
        {
            return string.Empty;
        }
    }

    /// <summary>
    /// The server a connection string points at.
    /// </summary>
    /// <param name="connectionString">The connection string in use.</param>
    /// <returns>
    /// The name of the server, or an empty name when the connection string
    /// names none or cannot be read.
    /// </returns>
    public static string ServerNameOf(string connectionString)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            return string.Empty;
        }

        try
        {
            return new SqlConnectionStringBuilder(connectionString).DataSource;
        }
        catch (ArgumentException)
        {
            return string.Empty;
        }
    }

    /// <summary>
    /// The name of the instance a connection string points at.
    /// </summary>
    /// <param name="connectionString">The connection string in use.</param>
    /// <returns>
    /// The name of the instance, or an empty name when the connection string
    /// names none or cannot be read.
    /// </returns>
    public static string InstanceNameOf(string connectionString)
    {
        var server = ServerNameOf(connectionString);

        if (string.IsNullOrWhiteSpace(server))
        {
            return string.Empty;
        }

        // The instance of an engine is named in the data source of the
        // connection string, after the backslash: server\REFLAB.
        var separator = server.IndexOf('\\', StringComparison.Ordinal);

        return separator < 0 ? string.Empty : server[(separator + 1)..].Trim();
    }

    /// <summary>
    /// Checks that the workstation is configured well enough to be used.
    /// </summary>
    /// <param name="connectionString">The connection string in use.</param>
    /// <exception cref="WorkstationConfigurationException">
    /// The workstation has no connection string, or the connection string it
    /// has cannot be read.
    /// </exception>
    public void Validate(string connectionString)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new WorkstationConfigurationException(
                "No laboratory database is configured. Put the connection string of the laboratory "
                + $"database into the '{FileName}' file next to the application, or set the "
                + $"{ConnectionStringVariable} environment variable.");
        }

        try
        {
            var parts = new SqlConnectionStringBuilder(connectionString);

            if (string.IsNullOrWhiteSpace(parts.InitialCatalog) && string.IsNullOrWhiteSpace(parts.AttachDBFilename))
            {
                throw new WorkstationConfigurationException(
                    "The configured connection string names no laboratory database. Add Database=<name> to it.");
            }
        }
        catch (ArgumentException exception)
        {
            throw new WorkstationConfigurationException(
                "The configured connection string of the laboratory database cannot be read: "
                + exception.Message,
                exception);
        }
    }

    private string ReadPart(Func<SqlConnectionStringBuilder, string> read)
    {
        if (string.IsNullOrWhiteSpace(ConnectionString))
        {
            return string.Empty;
        }

        try
        {
            return read(new SqlConnectionStringBuilder(ConnectionString));
        }
        catch (ArgumentException)
        {
            return string.Empty;
        }
    }
}
