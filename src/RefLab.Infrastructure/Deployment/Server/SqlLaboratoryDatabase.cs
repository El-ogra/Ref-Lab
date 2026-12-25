using System.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using RefLab.Infrastructure.Persistence;
using RefLab.Infrastructure.Persistence.Seeding;
using RefLab.Infrastructure.Provisioning;
using RefLab.Infrastructure.Security;

namespace RefLab.Infrastructure.Deployment.Server;

/// <summary>
/// The laboratory database, over SQL Server.
/// </summary>
/// <remarks>
/// <para>
/// The role administers the instance over Windows authentication: the
/// installer runs on the laboratory server itself, as a member of the local
/// administrators, and a fresh instance grants that account the authority to
/// create the database and the login. The product itself connects with
/// Windows authentication too, so the laboratory never has a credential of
/// its own in a file.
/// </para>
/// <para>
/// <b>The password of the SQL administration login never leaves this class.</b>
/// It is used in the statement that creates the login, it is never written to
/// a file, it is never written to a log, and it is never carried by the
/// command line of a process. The statement that carries it is never quoted
/// in a message: a failure of the statement is reported without it.
/// </para>
/// </remarks>
public sealed class SqlLaboratoryDatabase : ILaboratoryDatabase
{
    private readonly string _administrationConnectionString;
    private readonly string _laboratoryConnectionString;

    /// <summary>Initialises a new laboratory database.</summary>
    /// <param name="administrationConnectionString">
    /// The connection string of the <c>master</c> database of the instance.
    /// </param>
    /// <param name="laboratoryConnectionString">
    /// The connection string of the laboratory database.
    /// </param>
    public SqlLaboratoryDatabase(string administrationConnectionString, string laboratoryConnectionString)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(administrationConnectionString);
        ArgumentException.ThrowIfNullOrWhiteSpace(laboratoryConnectionString);

        _administrationConnectionString = administrationConnectionString;
        _laboratoryConnectionString = laboratoryConnectionString;
    }

    /// <inheritdoc />
    public bool DatabaseExists(string database)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(database);

        using var connection = new SqlConnection(_administrationConnectionString);

        connection.Open();

        using var command = connection.CreateCommand();

        command.CommandText = "SELECT COUNT(*) FROM sys.databases WHERE name = @name;";
        command.Parameters.AddWithValue("@name", database);

        return Convert.ToInt32(command.ExecuteScalar(), System.Globalization.CultureInfo.InvariantCulture) > 0;
    }

    /// <inheritdoc />
    public void CreateDatabase(string database)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(database);

        using var connection = new SqlConnection(_administrationConnectionString);

        connection.Open();

        using var command = connection.CreateCommand();

        command.CommandText = "CREATE DATABASE [" + EscapeName(database) + "];";

        command.ExecuteNonQuery();
    }

    /// <inheritdoc />
    public bool LoginExists(string login)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(login);

        using var connection = new SqlConnection(_administrationConnectionString);

        connection.Open();

        using var command = connection.CreateCommand();

        command.CommandText = "SELECT COUNT(*) FROM sys.sql_logins WHERE name = @name;";
        command.Parameters.AddWithValue("@name", login);

        return Convert.ToInt32(command.ExecuteScalar(), System.Globalization.CultureInfo.InvariantCulture) > 0;
    }

    /// <inheritdoc />
    public void CreateLoginWithMandatoryPasswordChange(string login, string password)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(login);
        ArgumentException.ThrowIfNullOrWhiteSpace(password);

        using var connection = new SqlConnection(_administrationConnectionString);

        connection.Open();

        // The statement carries the password, and it is sent over the
        // connection only. MUST_CHANGE_PASSWORD is what makes the laboratory
        // change the credential at the first use of the login, rather than
        // relying on somebody to remember to do it.
        using var command = connection.CreateCommand();

        command.CommandText =
            "CREATE LOGIN [" + EscapeName(login) + "] WITH PASSWORD = @password, CHECK_POLICY = ON, MUST_CHANGE_PASSWORD = ON;"
            + "ALTER SERVER ROLE [sysadmin] ADD MEMBER [" + EscapeName(login) + "];";

        command.Parameters.AddWithValue("@password", password);

        try
        {
            command.ExecuteNonQuery();
        }
        catch (SqlException exception)
        {
            // The statement is never quoted: it carries the password.
            throw new InvalidOperationException(
                "The SQL administration login '" + login + "' could not be created: " + exception.Message,
                exception);
        }
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<string>> AppliedMigrationsAsync(CancellationToken cancellationToken = default)
    {
        await using var context = CreateContext();

        return (await context.Database.GetAppliedMigrationsAsync(cancellationToken).ConfigureAwait(false)).ToArray();
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<string>> PendingMigrationsAsync(CancellationToken cancellationToken = default)
    {
        await using var context = CreateContext();

        return (await context.Database.GetPendingMigrationsAsync(cancellationToken).ConfigureAwait(false)).ToArray();
    }

    /// <inheritdoc />
    public async Task<int> ApplyPendingMigrationsAsync(CancellationToken cancellationToken = default)
    {
        await using var context = CreateContext();

        var initializer = new DatabaseInitializer(context);

        return await initializer.MigrateAsync(cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<ClinicalCatalogueSeedReport> SeedCatalogueAsync(
        bool dryRun,
        CancellationToken cancellationToken = default)
    {
        await using var context = CreateContext();

        var seeder = new ClinicalCatalogueSeeder(context);

        return await seeder.SeedAsync(ClinicalCatalogueSeed.Load(), dryRun).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<bool> ProtectedAdministratorExistsAsync(CancellationToken cancellationToken = default)
    {
        await using var context = CreateContext();

        var service = new OperatorProvisioningService(context, context, new Pbkdf2PasswordHasher());

        return await service.ProtectedAccountExistsAsync(cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<OperatorProvisioningReport> ProvisionProtectedAdministratorAsync(
        Func<string> credential,
        CancellationToken cancellationToken = default)
    {
        await using var context = CreateContext();

        var service = new OperatorProvisioningService(context, context, new Pbkdf2PasswordHasher());

        return await service.ApplyAsync(credential, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<LaboratoryReadiness> ReadinessAsync(CancellationToken cancellationToken = default)
    {
        await using var context = CreateContext();

        var applied = await context.Database.GetAppliedMigrationsAsync(cancellationToken).ConfigureAwait(false);
        var pending = await context.Database.GetPendingMigrationsAsync(cancellationToken).ConfigureAwait(false);

        return LaboratoryReadinessCheck.Check(context, applied.ToArray(), pending.ToArray());
    }

    /// <summary>
    /// The context of the laboratory database.
    /// </summary>
    private RefLabDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<RefLabDbContext>()
            .UseSqlServer(
                _laboratoryConnectionString,
                sql => sql.MigrationsAssembly(typeof(RefLabDbContext).Assembly.FullName))
            .Options;

        return new RefLabDbContext(options);
    }

    /// <summary>
    /// Escapes a name for use in a statement.
    /// </summary>
    /// <param name="name">The name.</param>
    /// <returns>The name, without the characters that would end the identifier.</returns>
    private static string EscapeName(string name) => name.Replace("]", "]]", StringComparison.Ordinal);
}
