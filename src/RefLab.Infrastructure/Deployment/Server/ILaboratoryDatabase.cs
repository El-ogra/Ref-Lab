using RefLab.Infrastructure.Persistence.Seeding;
using RefLab.Infrastructure.Provisioning;

namespace RefLab.Infrastructure.Deployment.Server;

/// <summary>
/// The laboratory database, as the server role sees it.
/// </summary>
/// <remarks>
/// <para>
/// The role needs to create the database, apply the schema, seed the
/// catalogue, establish the administrator and read the readiness of the
/// installation. All of that is behind this seam, so that the orchestration
/// of the role can be exercised on a build agent that has no SQL Server.
/// </para>
/// <para>
/// The seam carries no credential of the laboratory. The one credential it
/// does carry — the password of the SQL administration login — is a parameter
/// of the call that creates the login, and the implementation never writes it
/// anywhere.
/// </para>
/// </remarks>
public interface ILaboratoryDatabase
{
    /// <summary>
    /// Whether the laboratory database exists.
    /// </summary>
    /// <param name="database">The name of the database.</param>
    /// <returns><see langword="true"/> when the database exists.</returns>
    bool DatabaseExists(string database);

    /// <summary>
    /// Creates the laboratory database.
    /// </summary>
    /// <param name="database">The name of the database.</param>
    void CreateDatabase(string database);

    /// <summary>
    /// Whether the SQL administration login exists.
    /// </summary>
    /// <param name="login">The name of the login.</param>
    /// <returns><see langword="true"/> when the login exists.</returns>
    bool LoginExists(string login);

    /// <summary>
    /// Creates the SQL administration login with a password the laboratory has
    /// to change at its first use.
    /// </summary>
    /// <param name="login">The name of the login.</param>
    /// <param name="password">
    /// The password of the login. It is used by this call and by nothing else:
    /// it is not written to a file, not written to a log, and not carried by
    /// a command line.
    /// </param>
    void CreateLoginWithMandatoryPasswordChange(string login, string password);

    /// <summary>
    /// The migrations the laboratory holds.
    /// </summary>
    /// <param name="cancellationToken">The token of the operation.</param>
    /// <returns>The identifiers of the applied migrations.</returns>
    Task<IReadOnlyList<string>> AppliedMigrationsAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// The migrations the laboratory still needs.
    /// </summary>
    /// <param name="cancellationToken">The token of the operation.</param>
    /// <returns>The identifiers of the pending migrations.</returns>
    Task<IReadOnlyList<string>> PendingMigrationsAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Applies the pending migrations of the schema.
    /// </summary>
    /// <param name="cancellationToken">The token of the operation.</param>
    /// <returns>The number of migrations that were applied.</returns>
    Task<int> ApplyPendingMigrationsAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Writes the clinical catalogue, or reports what it would write.
    /// </summary>
    /// <param name="dryRun">Whether nothing is written.</param>
    /// <param name="cancellationToken">The token of the operation.</param>
    /// <returns>The report of the run.</returns>
    Task<ClinicalCatalogueSeedReport> SeedCatalogueAsync(bool dryRun, CancellationToken cancellationToken = default);

    /// <summary>
    /// Whether the laboratory holds the protected administrator account.
    /// </summary>
    /// <param name="cancellationToken">The token of the operation.</param>
    /// <returns><see langword="true"/> when the account exists.</returns>
    Task<bool> ProtectedAdministratorExistsAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Establishes the protected administrator account.
    /// </summary>
    /// <param name="credential">
    /// The credential of the account. It is asked for at the moment of the
    /// run and it is never written to a file or to a log.
    /// </param>
    /// <param name="cancellationToken">The token of the operation.</param>
    /// <returns>The report of the run.</returns>
    Task<OperatorProvisioningReport> ProvisionProtectedAdministratorAsync(
        Func<string> credential,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Reads what the laboratory holds and says whether it is ready.
    /// </summary>
    /// <param name="cancellationToken">The token of the operation.</param>
    /// <returns>The readiness of the installation.</returns>
    Task<LaboratoryReadiness> ReadinessAsync(CancellationToken cancellationToken = default);
}
