using System.Text.Json;
using System.Text.Json.Serialization;

namespace RefLab.Infrastructure.Deployment;

/// <summary>
/// What an installation of the laboratory is: the role of the machine, the
/// build that was installed and the laboratory it belongs to.
/// </summary>
/// <remarks>
/// <para>
/// The record is written beside the application and holds no credential of any
/// kind: it says which machine this is and which laboratory it belongs to, and
/// nothing that a stranger could use to reach the database.
/// </para>
/// <para>
/// The role can be changed without reinstalling the application, because the
/// record is data and not part of the built files.
/// </para>
/// </remarks>
public sealed record InstallationRecord
{
    /// <summary>The name of the installation record.</summary>
    public const string FileName = "reflab-install.json";

    /// <summary>The role of the machine.</summary>
    [JsonPropertyName("role")]
    public InstallationRole Role { get; init; }

    /// <summary>The build that was installed.</summary>
    [JsonPropertyName("productVersion")]
    public string ProductVersion { get; init; } = string.Empty;

    /// <summary>The folder the application was installed into.</summary>
    [JsonPropertyName("installDirectory")]
    public string InstallDirectory { get; init; } = string.Empty;

    /// <summary>
    /// The server the laboratory database is reached at, when the machine is
    /// a client.
    /// </summary>
    [JsonPropertyName("serverAddress")]
    public string? ServerAddress { get; init; }

    /// <summary>The name of the laboratory database.</summary>
    [JsonPropertyName("databaseName")]
    public string? DatabaseName { get; init; }

    /// <summary>When the installation was recorded.</summary>
    [JsonPropertyName("createdOn")]
    public DateTimeOffset CreatedOn { get; init; }

    /// <summary>When the record was last changed.</summary>
    [JsonPropertyName("updatedOn")]
    public DateTimeOffset? UpdatedOn { get; init; }

    /// <summary>
    /// Creates a record of an installation.
    /// </summary>
    /// <param name="role">The role of the machine.</param>
    /// <param name="productVersion">The build that was installed.</param>
    /// <param name="installDirectory">The folder the application was installed into.</param>
    /// <param name="createdOn">When the installation was recorded.</param>
    /// <returns>The record.</returns>
    public static InstallationRecord Create(
        InstallationRole role,
        string productVersion,
        string installDirectory,
        DateTimeOffset createdOn) =>
        new()
        {
            Role = role,
            ProductVersion = productVersion ?? string.Empty,
            InstallDirectory = installDirectory ?? string.Empty,
            CreatedOn = createdOn,
        };

    /// <summary>
    /// The same installation, with another role.
    /// </summary>
    /// <param name="role">The new role of the machine.</param>
    /// <param name="changedOn">When the role was changed.</param>
    /// <returns>The record of the same installation.</returns>
    public InstallationRecord WithRole(InstallationRole role, DateTimeOffset changedOn) =>
        this with { Role = role, UpdatedOn = changedOn };
}

/// <summary>
/// Reads and writes the installation record.
/// </summary>
public static class InstallationRecordStore
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
    };

    /// <summary>
    /// The path of the record beside an installation.
    /// </summary>
    /// <param name="installDirectory">The folder the application was installed into.</param>
    /// <returns>The path of the record.</returns>
    public static string PathOf(string installDirectory) =>
        Path.Combine(installDirectory, InstallationRecord.FileName);

    /// <summary>
    /// Writes the record of an installation.
    /// </summary>
    /// <param name="record">The record.</param>
    /// <param name="path">The path of the record.</param>
    public static void Write(InstallationRecord record, string path)
    {
        ArgumentNullException.ThrowIfNull(record);
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        var folder = Path.GetDirectoryName(Path.GetFullPath(path));

        if (!string.IsNullOrEmpty(folder))
        {
            Directory.CreateDirectory(folder);
        }

        File.WriteAllText(path, JsonSerializer.Serialize(record, Options));
    }

    /// <summary>
    /// Reads the record of an installation.
    /// </summary>
    /// <param name="path">The path of the record.</param>
    /// <returns>
    /// The record, or <see langword="null"/> when the machine carries none —
    /// which is what a machine that was never installed carries.
    /// </returns>
    public static InstallationRecord? Read(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        if (!File.Exists(path))
        {
            return null;
        }

        var json = File.ReadAllText(path);

        return JsonSerializer.Deserialize<InstallationRecord>(json, Options);
    }
}
