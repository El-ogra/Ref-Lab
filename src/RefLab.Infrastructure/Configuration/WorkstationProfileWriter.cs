using System.Text.Json;
using RefLab.Infrastructure.Files;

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

        // The profile is the one file of the laboratory that can carry a
        // credential, because an operator may type one into it. It is
        // therefore written with the permissions of its owner alone.
        OwnerOnlyFile.Restrict(path);
    }

    /// <summary>
    /// The profile of a workstation that reaches the default instance of a
    /// laboratory database.
    /// </summary>
    /// <param name="server">The server the database is reached at.</param>
    /// <param name="database">The name of the laboratory database.</param>
    /// <param name="laboratoryName">The name of the laboratory, as it is printed.</param>
    /// <param name="currencyCode">The ISO 4217 code of the currency the laboratory bills in.</param>
    /// <param name="logPath">
    /// The file the diagnostic log of the workstation is written to. When it
    /// is absent the application uses its own default, and the folder of
    /// that default is the folder the permissions of the laboratory have to
    /// be set on.
    /// </param>
    /// <returns>The configuration of the workstation.</returns>
    public static WorkstationConfiguration ForServer(
        string server,
        string database,
        string? laboratoryName = null,
        string currencyCode = "EGP",
        string? logPath = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(server);
        ArgumentException.ThrowIfNullOrWhiteSpace(database);

        return Profile(
            server,
            database,
            laboratoryName,
            currencyCode,
            instance: null,
            logPath);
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
    /// <param name="logPath">
    /// The file the diagnostic log of the workstation is written to. When it
    /// is absent the application uses its own default, and the folder of
    /// that default is the folder the permissions of the laboratory have to
    /// be set on.
    /// </param>
    /// <returns>The configuration of the workstation.</returns>
    public static WorkstationConfiguration ForInstance(
        string server,
        string instance,
        string database,
        string? laboratoryName = null,
        string currencyCode = "EGP",
        string? logPath = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(server);
        ArgumentException.ThrowIfNullOrWhiteSpace(instance);
        ArgumentException.ThrowIfNullOrWhiteSpace(database);

        return Profile(
            server,
            database,
            laboratoryName,
            currencyCode,
            instance,
            logPath);
    }

    /// <summary>
    /// The profile of a workstation, built from a server and an optional
    /// named instance.
    /// </summary>
    /// <param name="server">The server the database is reached at.</param>
    /// <param name="database">The name of the laboratory database.</param>
    /// <param name="laboratoryName">The name of the laboratory, as it is printed.</param>
    /// <param name="currencyCode">The ISO 4217 code of the currency the laboratory bills in.</param>
    /// <param name="instance">The named instance, or nothing for the default instance.</param>
    /// <param name="logPath">The file the diagnostic log is written to.</param>
    /// <returns>The configuration of the workstation.</returns>
    /// <remarks>
    /// <para>
    /// The named instance is part of the <b>data source</b> of the connection
    /// string, written as <c>server\instance</c>. There is no <c>Instance</c>
    /// keyword in the connection string of SQL Server: the only spellings that
    /// carry a named instance are the backslash in the data source and the
    /// <c>Instance Name</c> keyword — and the keyword itself is not accepted
    /// by <c>SqlConnectionStringBuilder</c> either. A profile that carried an
    /// <c>Instance</c> keyword was a profile the application could not read:
    /// every part of it that is read through the builder failed with "Keyword
    /// not supported", so the name of the database, the name of the server and
    /// the name of the instance all came back empty, and the profile was
    /// refused as unreadable.
    /// </para>
    /// <para>
    /// The instance is therefore written as part of the data source, which is
    /// also the form the application reads it back from, and the form the
    /// discovery of the laboratory server writes.
    /// </para>
    /// </remarks>
    private static WorkstationConfiguration Profile(
        string server,
        string database,
        string? laboratoryName,
        string currencyCode,
        string? instance,
        string? logPath = null)
    {
        var dataSource = DataSourceOf(server, instance);

        return new WorkstationConfiguration
        {
            ConnectionString =
                $"Server={dataSource};Database={database};Trusted_Connection=True;TrustServerCertificate=True",
            LaboratoryName = laboratoryName,
            CurrencyCode = currencyCode,
            LogPath = string.IsNullOrWhiteSpace(logPath) ? null : logPath,
        };
    }

    /// <summary>
    /// The data source that reaches a server, and a named instance of it.
    /// </summary>
    /// <param name="server">The server the database is reached at.</param>
    /// <param name="instance">The named instance, or nothing for the default instance.</param>
    /// <returns>The data source, as it is written into the connection string.</returns>
    /// <remarks>
    /// The rule is shared with the deployment of the laboratory server, so
    /// that the connection string the installer builds and the connection
    /// string the workstation reads back are written the same way.
    /// </remarks>
    /// <remarks>
    /// A server that already names an instance is left alone, so that a
    /// profile that was written by an earlier version of the product is not
    /// given a second instance, and so that a server an operator named by
    /// hand is not rewritten behind the operator's back.
    /// </remarks>
    public static string DataSourceOf(string server, string? instance)
    {
        var trimmed = server.Trim();

        if (string.IsNullOrWhiteSpace(instance))
        {
            return trimmed;
        }

        var named = instance.Trim();

        if (trimmed.EndsWith("\\" + named, StringComparison.OrdinalIgnoreCase))
        {
            return trimmed;
        }

        // A server that names an instance of its own — another one, named by
        // the operator or read from an existing profile — is left alone. A
        // second instance appended to it would name an instance that does not
        // exist.
        if (trimmed.Contains('\\'))
        {
            return trimmed;
        }

        return trimmed + "\\" + named;
    }
}
