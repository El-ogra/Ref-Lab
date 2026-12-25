using Microsoft.Data.SqlClient;

namespace RefLab.Infrastructure.Deployment;

/// <summary>
/// Removes the laboratory database, over SQL Server.
/// </summary>
/// <remarks>
/// The database is dropped by the engine and not by a file operation. The
/// connections are closed first, because a database that is in use cannot be
/// dropped, and the laboratory would otherwise keep the database open after
/// the application was removed.
/// </remarks>
public sealed class SqlLaboratoryDatabaseRemoval : ILaboratoryDatabaseRemoval
{
    private readonly string _administrationConnectionString;

    /// <summary>Initialises a new removal.</summary>
    /// <param name="administrationConnectionString">
    /// The connection string of the <c>master</c> database of the instance.
    /// </param>
    public SqlLaboratoryDatabaseRemoval(string administrationConnectionString)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(administrationConnectionString);

        _administrationConnectionString = administrationConnectionString;
    }

    /// <inheritdoc />
    public void DropDatabase(string database)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(database);

        using var connection = new SqlConnection(_administrationConnectionString);

        connection.Open();

        using var command = connection.CreateCommand();

        command.CommandText =
            "ALTER DATABASE [" + database.Replace("]", "]]", StringComparison.Ordinal) +
            "] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [" +
            database.Replace("]", "]]", StringComparison.Ordinal) + "];";

        command.ExecuteNonQuery();
    }
}
