using System.Data;
using System.Text;
using Microsoft.Data.SqlClient;

namespace RefLab.Infrastructure.Deployment.Server;

/// <summary>
/// The maintenance of the laboratory database, over SQL Server.
/// </summary>
/// <remarks>
/// <para>
/// The backup is taken without compression, because SQL Server Express
/// refuses it (the deployment runbook §7.2), and it is verified with
/// <c>RESTORE VERIFYONLY</c> before the upgrade goes on: a backup that has
/// not been verified is a file, not yet a backup.
/// </para>
/// <para>
/// The reconciliation reports are the SQL files of
/// <c>scripts/reconciliation/</c>. They are read and executed as they are,
/// and the rows they return are the duplicates that would stop the unique
/// index from being created.
/// </para>
/// </remarks>
public sealed class SqlLaboratoryMaintenance : ILaboratoryMaintenance
{
    private readonly string _administrationConnectionString;

    /// <summary>Initialises a new maintenance.</summary>
    /// <param name="administrationConnectionString">
    /// The connection string of the <c>master</c> database of the instance.
    /// </param>
    public SqlLaboratoryMaintenance(string administrationConnectionString)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(administrationConnectionString);

        _administrationConnectionString = administrationConnectionString;
    }

    /// <inheritdoc />
    public bool Backup(string database, string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(database);
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);

        using var connection = new SqlConnection(_administrationConnectionString);

        connection.Open();

        using var command = connection.CreateCommand();

        // The path of the backup is a literal of the statement, because SQL
        // Server does not accept a parameter in BACKUP DATABASE. The path is
        // escaped and it comes from the installation itself, never from the
        // operator.
        command.CommandText =
            "BACKUP DATABASE [" + EscapeName(database) + "] TO DISK = N'" + EscapeLiteral(path) +
            "' WITH FORMAT, STATS = 10;";

        command.ExecuteNonQuery();

        return true;
    }

    /// <inheritdoc />
    public bool VerifyBackup(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        using var connection = new SqlConnection(_administrationConnectionString);

        connection.Open();

        using var command = connection.CreateCommand();

        command.CommandText = "RESTORE VERIFYONLY FROM DISK = N'" + EscapeLiteral(path) + "';";

        command.ExecuteNonQuery();

        return true;
    }

    /// <inheritdoc />
    public IReadOnlyList<ReconciliationFinding> RunReconciliationReports(string folder)
    {
        if (string.IsNullOrWhiteSpace(folder) || !Directory.Exists(folder))
        {
            return Array.Empty<ReconciliationFinding>();
        }

        var findings = new List<ReconciliationFinding>();

        foreach (var file in Directory.EnumerateFiles(folder, "R*.sql", SearchOption.TopDirectoryOnly)
                     .OrderBy(path => path, StringComparer.Ordinal))
        {
            var name = Path.GetFileNameWithoutExtension(file);

            using var connection = new SqlConnection(_administrationConnectionString);

            connection.Open();

            using var command = connection.CreateCommand();

            command.CommandText = File.ReadAllText(file);

            var rows = 0;

            using (var reader = command.ExecuteReader())
            {
                while (reader.Read())
                {
                    rows++;
                }
            }

            findings.Add(new ReconciliationFinding(
                name,
                rows,
                rows == 0
                    ? "the laboratory holds no duplicate of this kind"
                    : "the laboratory holds " + rows + " row(s) that would stop a unique index from being created"));
        }

        return findings;
    }

    /// <summary>
    /// Escapes a name for use in a statement.
    /// </summary>
    private static string EscapeName(string name) => name.Replace("]", "]]", StringComparison.Ordinal);

    /// <summary>
    /// Escapes a literal for use in a statement.
    /// </summary>
    private static string EscapeLiteral(string value) => value.Replace("'", "''", StringComparison.Ordinal);
}
