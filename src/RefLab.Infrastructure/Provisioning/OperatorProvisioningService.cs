using RefLab.Application.Abstractions;
using RefLab.Domain.Identity;
using RefLab.Domain.Rules;

namespace RefLab.Infrastructure.Provisioning;

/// <summary>
/// The owner-run provisioning of the operator accounts of the laboratory.
/// </summary>
/// <remarks>
/// <para>
/// The baseline provisions no account at all: the sign-in requires an
/// operator row that nothing creates, and the only creation path sits behind
/// the sign-in screen. This service is the path the laboratory owner runs to
/// establish the administrator account and to normalise the accounts that
/// already exist.
/// </para>
/// <para>
/// <b>The owner applies it, not the development agent.</b> The service is
/// deliberately not registered in the dependency-injection container and is
/// not reachable from any screen: it is invoked by the owner-run tool in
/// <c>tools/RefLab.Provisioning</c>, against the laboratory database. The
/// credential is read from the console, is validated by the password policy,
/// is stored through the existing PBKDF2 hasher, and appears in no file, no
/// log and no report.
/// </para>
/// <para>
/// <b>The protected administrator account is never modified.</b> The project
/// owner holds an account named <c>developer</c> whose credential is already
/// set, and that account is left exactly as it is: not renamed, not
/// deactivated, not demoted, its grants not replaced and its credential not
/// set, reset or re-hashed. The service therefore <em>creates</em> the
/// protected account when the laboratory has none, and never touches it when
/// it has one. The credential is asked for only when the account has to be
/// created.
/// </para>
/// <para>
/// The service never applies a migration and never creates a schema.
/// </para>
/// </remarks>
public sealed class OperatorProvisioningService
{
    private readonly IAppDbContext _db;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IPasswordHasher _passwordHasher;

    /// <summary>Initialises a new service.</summary>
    public OperatorProvisioningService(
        IAppDbContext db,
        IUnitOfWork unitOfWork,
        IPasswordHasher passwordHasher)
    {
        _db = db;
        _unitOfWork = unitOfWork;
        _passwordHasher = passwordHasher;
    }

    /// <summary>
    /// Whether the laboratory already holds the protected administrator
    /// account.
    /// </summary>
    /// <param name="cancellationToken">The cancellation token.</param>
    public Task<bool> ProtectedAccountExistsAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult(ReadOperators().Any(ProtectedAccountPolicy.IsProtected));

    /// <summary>
    /// Reports the operator accounts of the laboratory and what the
    /// provisioning would do to them. Nothing is written and nothing is
    /// changed in the tracked entities.
    /// </summary>
    /// <param name="cancellationToken">The cancellation token.</param>
    public Task<OperatorProvisioningReport> InspectAsync(CancellationToken cancellationToken = default) =>
        BuildReportAsync(
            OperatorProvisioningAction.Inspect,
            applied: false,
            credentialProvider: null,
            demoteOthers: false,
            cancellationToken);

    /// <summary>
    /// Establishes the protected administrator account when the laboratory has
    /// none, and changes no other account.
    /// </summary>
    /// <param name="credentialProvider">
    /// Asks the owner for the credential of the protected administrator
    /// account. It is called only when that account has to be created; when
    /// the laboratory already holds it, the credential is neither asked for
    /// nor used.
    /// </param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <remarks>
    /// <para>
    /// This run creates one account and touches nothing else. Every other
    /// account of the laboratory keeps the administrator flag, the active
    /// state and every grant it holds: which grants an account needs is the
    /// laboratory's decision, and a run that establishes the first
    /// administrator has no business making it.
    /// </para>
    /// <para>
    /// Reducing the other accounts to normal users is a separate action of its
    /// own — <see cref="DemoteOthersAsync"/> — which the owner asks for
    /// explicitly and which asks for its own confirmation.
    /// </para>
    /// </remarks>
    public Task<OperatorProvisioningReport> ApplyAsync(
        Func<string> credentialProvider,
        CancellationToken cancellationToken = default) =>
        BuildReportAsync(
            OperatorProvisioningAction.Apply,
            applied: true,
            credentialProvider,
            demoteOthers: false,
            cancellationToken);

    /// <summary>
    /// Reduces every account that is not the protected administrator account
    /// to a normal user.
    /// </summary>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <remarks>
    /// Every other account loses the administrator flag and the permission
    /// that administers the operators, so that it is a normal user and cannot
    /// leave the laboratory without administrative access. Its functional
    /// grants are preserved and reported, because which grants an account
    /// needs is the laboratory's decision and not this tool's.
    /// <para>
    /// This is an action of its own, and it is never part of the run that
    /// establishes the protected administrator account.
    /// </para>
    /// </remarks>
    public Task<OperatorProvisioningReport> DemoteOthersAsync(
        CancellationToken cancellationToken = default) =>
        BuildReportAsync(
            OperatorProvisioningAction.DemoteOthers,
            applied: true,
            credentialProvider: null,
            demoteOthers: true,
            cancellationToken);

    private async Task<OperatorProvisioningReport> BuildReportAsync(
        OperatorProvisioningAction action,
        bool applied,
        Func<string>? credentialProvider,
        bool demoteOthers,
        CancellationToken cancellationToken)
    {
        var operators = ReadOperators();

        var entries = new List<OperatorProvisioningEntry>();

        foreach (var @operator in operators)
        {
            if (ProtectedAccountPolicy.IsProtected(@operator))
            {
                // The protected administrator account is left exactly as it
                // is. It is reported, so that the owner sees its state, and
                // it is never written.
                entries.Add(new OperatorProvisioningEntry(
                    @operator.Id,
                    @operator.Name,
                    IsProtectedAccount: true,
                    @operator.IsAdministrator,
                    @operator.IsAdministrator,
                    @operator.IsActive,
                    @operator.IsActive,
                    Describe(@operator),
                    Describe(@operator),
                    "The protected administrator account: it exists, and it was not modified in any respect."));

                continue;
            }

            var wasAdministrator = @operator.IsAdministrator;

            var before = Describe(@operator);

            if (!demoteOthers)
            {
                // The run establishes the protected administrator account and
                // nothing else. The account is reported as it is, and it is
                // not written.
                entries.Add(new OperatorProvisioningEntry(
                    @operator.Id,
                    @operator.Name,
                    IsProtectedAccount: false,
                    wasAdministrator,
                    wasAdministrator,
                    @operator.IsActive,
                    @operator.IsActive,
                    before,
                    before,
                    applied
                        ? "Untouched: this run establishes the protected administrator account and changes no other account."
                        : "As it is: nothing was changed."));

                continue;
            }

            var after = before
                .Where(name => !string.Equals(name, nameof(Permission.ManageOperators), StringComparison.Ordinal))
                .ToArray();

            if (applied)
            {
                // Every other account is reduced to a normal user: it is not
                // an administrator, and it does not administer the operators
                // either.
                @operator.SetAdministrator(false);

                if (@operator.Permissions.Contains(Permission.ManageOperators))
                {
                    @operator.Revoke(Permission.ManageOperators);
                }

                _unitOfWork.Update(@operator);
            }

            var changed = wasAdministrator || !before.SequenceEqual(after, StringComparer.Ordinal);

            entries.Add(new OperatorProvisioningEntry(
                @operator.Id,
                @operator.Name,
                IsProtectedAccount: false,
                wasAdministrator,
                false,
                @operator.IsActive,
                @operator.IsActive,
                before,
                after,
                changed
                    ? "Reduced to a normal user: the administrator flag was cleared and the permission that administers the operators was removed."
                    : "Already a normal user: nothing changed."));
        }

        if (applied && !operators.Any(ProtectedAccountPolicy.IsProtected))
        {
            var created = CreateProtectedAccount(RequireCredential(credentialProvider));

            _unitOfWork.Add(created);

            entries.Add(new OperatorProvisioningEntry(
                created.Id,
                created.Name,
                IsProtectedAccount: true,
                WasAdministrator: false,
                IsAdministrator: true,
                WasActive: false,
                IsActive: true,
                Array.Empty<string>(),
                Array.Empty<string>(),
                "The protected administrator account was created: the administrator flag was set, no explicit grant was given and the credential was supplied at execution time."));
        }

        if (applied)
        {
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }

        return new OperatorProvisioningReport(
            applied,
            ProtectedAccountPolicy.ProtectedOperatorName,
            entries,
            action);
    }

    private Operator CreateProtectedAccount(string password)
    {
        // The allocation is expressed in a form every provider can
        // translate: the maximum of a nullable projection is null for an
        // empty table, and the default-if-empty form of LINQ is not
        // translatable by Entity Framework Core.
        var nextId = (_db.Set<Operator>()
            .Select(@operator => (int?)@operator.Id)
            .Max() ?? 0) + 1;

        var created = Operator.Create(
            nextId,
            ProtectedAccountPolicy.ProtectedOperatorName,
            _passwordHasher.Hash(password));

        created.SetAdministrator(true);
        created.SetActive(true);

        return created;
    }

    private Operator[] ReadOperators() =>
        _db.Set<Operator>()
            .OrderBy(@operator => @operator.Name)
            .ToArray();

    private static string[] Describe(Operator @operator) =>
        @operator.Permissions
            .Select(permission => permission.ToString())
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToArray();

    private static string RequireCredential(Func<string>? credentialProvider)
    {
        if (credentialProvider is null)
        {
            throw new InvalidOperationException(
                "The laboratory has no protected administrator account, so a credential is required to create one.");
        }

        var password = credentialProvider();

        if (string.IsNullOrEmpty(password))
        {
            throw new InvalidOperationException(
                "The credential of the protected administrator account is required. Supply it at execution time.");
        }

        PasswordPolicy.Validate(password);

        return password;
    }
}
