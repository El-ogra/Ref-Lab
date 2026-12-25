using System.Text.Json;

namespace RefLab.Infrastructure.Configuration;

/// <summary>
/// Writes the connection profile of a workstation.
/// </summary>
/// <remarks>
/// <para>
/// The profile is the file the customer edits: it names the laboratory
/// database, the folder the documents are written to and the laboratory
/// itself. The installer writes it, and the application reads it — the same
/// file, read by <see cref="WorkstationConfiguration"/>.
/// </para>
/// <para>
/// <b>The profile holds no credential.</b> It carries a server and a database
/// name; the credential of the database is held by SQL Server itself and is
/// never written to a file of the laboratory. The file therefore holds no
/// secret, and it is written with the permissions of the operator who owns
/// the machine.
/// </para>
/// </remarks>
public static class WorkstationProfileWriter
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
    };

    /// <summary>
    /// Writes the profile of a workstation.
    /// </summary>
    /// <param name="configuration">The configuration of the workstation.</param>
    /// <param name="path">The path of the profile.</param>
    public static void Write(WorkstationConfiguration configuration, string path)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        var folder = Path.GetDirectoryName(Path.GetFullPath(path));

        if (!string.IsNullOrEmpty(folder))
        {
            Directory.CreateDirectory(folder);
        }

        File.WriteAllText(path, JsonSerializer.Serialize(configuration, Options));
    }

    /// <summary>
    /// The profile of a workstation that reaches a laboratory database.
    /// </summary>
    /// <param name="server">The server the database is reached at.</param>
    /// <param name="database">The name of the laboratory database.</param>
    /// <param name="laboratoryName">The name of the laboratory, as it is printed.</param>
    /// <param name="currencyCode">The ISO 4217 code of the currency the laboratory bills in.</param>
    /// <returns>The configuration of the workstation.</returns>
    public static WorkstationConfiguration ForServer(
        string server,
        string database,
        string? laboratoryName = null,
        string currencyCode = "EGP")
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(server);
        ArgumentException.ThrowIfNullOrWhiteSpace(database);

        return new WorkstationConfiguration
        {
            ConnectionString =
                $"Server={server};Database={database};Trusted_Connection=True;TrustServerCertificate=True",
            LaboratoryName = laboratoryName,
            CurrencyCode = currencyCode,
        };
    }

    /// <summary>
    /// The profile of a workstation that reaches a laboratory database held by
    /// a named instance.
    /// </summary>
    /// <param name="server">The server the database is reached at.</param>
    /// <param name="instance">
    /// The name of the instance. The instance of the laboratory is named
    /// <c>REFLAB</c> (decision 21.15), and it is named in the connection
    /// string of every workstation rather than only in the mind of the
    /// installer, so that the discovery of the laboratory and the profile of
    /// the workstation agree on it.
    /// </param>
    /// <param name="database">The name of the laboratory database.</param>
    /// <param name="laboratoryName">The name of the laboratory, as it is printed.</param>
    /// <param name="currencyCode">The ISO 4217 code of the currency the laboratory bills in.</param>
    /// <returns>The configuration of the workstation.</returns>
    public static WorkstationConfiguration ForInstance(
        string server,
        string instance,
        string database,
        string? laboratoryName = null,
        string currencyCode = "EGP")
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(server);
        ArgumentException.ThrowIfNullOrWhiteSpace(instance);
        ArgumentException.ThrowIfNullOrWhiteSpace(database);

        return new WorkstationConfiguration
        {
            ConnectionString =
                $"Server={server};Instance={instance};Database={database};Trusted_Connection=True;TrustServerCertificate=True",
            LaboratoryName = laboratoryName,
            CurrencyCode = currencyCode,
        };
    }
}
