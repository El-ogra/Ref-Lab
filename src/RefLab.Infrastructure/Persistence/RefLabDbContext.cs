using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using RefLab.Application.Abstractions;
using RefLab.Application.Common;
using RefLab.Domain.Auditing;
using RefLab.Domain.Billing;
using RefLab.Domain.ClinicalKnowledge;
using RefLab.Domain.Configuration;
using RefLab.Domain.Farming;
using RefLab.Domain.Identity;
using RefLab.Domain.Microbiology;
using RefLab.Domain.Patients;
using RefLab.Domain.SendOut;
using RefLab.Infrastructure.Persistence.Configurations;

namespace RefLab.Infrastructure.Persistence;

/// <summary>
/// The Entity Framework Core context of Ref Lab.
/// </summary>
/// <remarks>
/// <para>
/// The context implements the two Application abstractions that describe the
/// persistence store: <see cref="IAppDbContext"/> for reading and
/// <see cref="IUnitOfWork"/> for writing. Both are implemented explicitly, so
/// the Application layer sees only <see cref="IQueryable{T}"/> and never a
/// <c>DbSet&lt;T&gt;</c>.
/// </para>
/// <para>
/// The laboratory is a single-site installation. There is no branch column,
/// no branch table and no per-branch schema: every table in the schema belongs
/// to the one laboratory.
/// </para>
/// </remarks>
public sealed class RefLabDbContext : DbContext, IAppDbContext, IUnitOfWork
{
    /// <summary>
    /// Initialises a new context.
    /// </summary>
    /// <param name="options">The options that select and configure the provider.</param>
    public RefLabDbContext(DbContextOptions<RefLabDbContext> options)
        : base(options)
    {
    }

    /// <summary>The operator accounts.</summary>
    public DbSet<Operator> Operators => Set<Operator>();

    /// <summary>The laboratory settings.</summary>
    public DbSet<LaboratorySettings> LaboratorySettings => Set<LaboratorySettings>();

    /// <summary>The test catalogue.</summary>
    public DbSet<TestDefinition> TestDefinitions => Set<TestDefinition>();

    /// <summary>The reference ranges.</summary>
    public DbSet<ReferenceRange> ReferenceRanges => Set<ReferenceRange>();

    /// <summary>The clinical constants.</summary>
    public DbSet<ClinicalConstant> ClinicalConstants => Set<ClinicalConstant>();

    /// <summary>The clinical sub-groups.</summary>
    public DbSet<ClinicalSubGroup> ClinicalSubGroups => Set<ClinicalSubGroup>();

    /// <summary>The catalogue of physiological conditions.</summary>
    public DbSet<PhysiologicalCondition> PhysiologicalConditions => Set<PhysiologicalCondition>();

    /// <summary>The measurement units.</summary>
    public DbSet<TestUnit> TestUnits => Set<TestUnit>();

    /// <summary>The unit conversion factors.</summary>
    public DbSet<ConversionFactor> ConversionFactors => Set<ConversionFactor>();

    /// <summary>The abbreviations.</summary>
    public DbSet<Abbreviation> Abbreviations => Set<Abbreviation>();

    /// <summary>The prothrombin control calibration table.</summary>
    public DbSet<TestOutcome> TestOutcomes => Set<TestOutcome>();

    public DbSet<CoagulationProfile> CoagulationProfiles => Set<CoagulationProfile>();

    public DbSet<HaematocritProfile> HaematocritProfiles => Set<HaematocritProfile>();

    public DbSet<ProthrombinControlCalibration> ProthrombinControlCalibrations =>
        Set<ProthrombinControlCalibration>();

    /// <summary>The patients.</summary>
    public DbSet<Patient> Patients => Set<Patient>();

    /// <summary>The patient orders.</summary>
    public DbSet<PatientOrder> PatientOrders => Set<PatientOrder>();

    /// <summary>The requested tests of the orders.</summary>
    public DbSet<OrderTest> OrderTests => Set<OrderTest>();

    /// <summary>The patient history sheets.</summary>
    public DbSet<PatientHistory> PatientHistories => Set<PatientHistory>();

    /// <summary>The patient pictures.</summary>
    public DbSet<PatientPicture> PatientPictures => Set<PatientPicture>();

    /// <summary>The payments.</summary>
    public DbSet<Payment> Payments => Set<Payment>();

    /// <summary>The price lists.</summary>
    public DbSet<PriceList> PriceLists => Set<PriceList>();

    /// <summary>The referring parties.</summary>
    public DbSet<ReferringParty> ReferringParties => Set<ReferringParty>();

    /// <summary>The treating physicians.</summary>
    public DbSet<TreatingPhysician> TreatingPhysicians => Set<TreatingPhysician>();

    /// <summary>The antibiotic catalogue.</summary>
    public DbSet<Antibiotic> Antibiotics => Set<Antibiotic>();

    /// <summary>The culture results.</summary>
    public DbSet<CultureResult> CultureResults => Set<CultureResult>();

    /// <summary>The send-out requests.</summary>
    public DbSet<SendOutRequest> SendOutRequests => Set<SendOutRequest>();

    /// <summary>The sample dispositions.</summary>
    public DbSet<SampleDisposition> SampleDispositions => Set<SampleDisposition>();

    /// <summary>The print audit trail.</summary>
    public DbSet<PrintAudit> PrintAudits => Set<PrintAudit>();

    /// <summary>The attendance entries.</summary>
    public DbSet<AttendanceEntry> AttendanceEntries => Set<AttendanceEntry>();

    /// <summary>The farms.</summary>
    public DbSet<Farm> Farms => Set<Farm>();

    /// <summary>The farm transactions.</summary>
    public DbSet<FarmTransaction> FarmTransactions => Set<FarmTransaction>();

    /// <inheritdoc />
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);

        base.OnModelCreating(modelBuilder);

        modelBuilder.ConfigureOperator();
        modelBuilder.ConfigureLaboratorySettings();
        modelBuilder.ConfigureLaboratorySequence();

        modelBuilder.ConfigureTestDefinition();
        modelBuilder.ConfigureReferenceRange();
        modelBuilder.ConfigureClinicalConstant();
        modelBuilder.ConfigureClinicalSubGroup();
        modelBuilder.ConfigurePhysiologicalCondition();
        modelBuilder.ConfigureTestUnit();
        modelBuilder.ConfigureConversionFactor();
        modelBuilder.ConfigureAbbreviation();
        modelBuilder.ConfigureTestComment();
        modelBuilder.ConfigureCorrectionFactor();
        modelBuilder.ConfigureProthrombinControlCalibration();
        modelBuilder.ConfigureTestOutcome();
        modelBuilder.ConfigureCoagulationProfile();
        modelBuilder.ConfigureHaematocritProfile();

        modelBuilder.ConfigurePatient();
        modelBuilder.ConfigurePatientOrder();
        modelBuilder.ConfigureOrderTest();
        modelBuilder.ConfigurePatientHistory();
        modelBuilder.ConfigurePatientPicture();
        modelBuilder.ConfigurePatientTreatment();
        modelBuilder.ConfigurePatientImaging();

        modelBuilder.ConfigurePayment();
        modelBuilder.ConfigurePriceList();
        modelBuilder.ConfigureReferringParty();
        modelBuilder.ConfigureTreatingPhysician();

        modelBuilder.ConfigureAntibiotic();
        modelBuilder.ConfigureCultureResult();
        modelBuilder.ConfigureSendOutRequest();
        modelBuilder.ConfigureSampleDisposition();
        modelBuilder.ConfigurePrintAudit();
        modelBuilder.ConfigureAttendanceEntry();
        modelBuilder.ConfigureFarm();
        modelBuilder.ConfigureFarmTransaction();
    }

    /// <inheritdoc />
    IQueryable<T> IAppDbContext.Set<T>()
        where T : class =>
        base.Set<T>();

    /// <inheritdoc />
    void IUnitOfWork.Add<T>(T entity)
        where T : class =>
        base.Set<T>().Add(entity);

    /// <inheritdoc />
    void IUnitOfWork.Update<T>(T entity)
        where T : class =>
        base.Set<T>().Update(entity);

    /// <inheritdoc />
    void IUnitOfWork.Remove<T>(T entity)
        where T : class =>
        base.Set<T>().Remove(entity);

    /// <inheritdoc />
    Task<int> IUnitOfWork.SaveChangesAsync(CancellationToken cancellationToken) =>
        SaveChangesAsync(cancellationToken);

    /// <summary>The name of the shadow property that carries the concurrency token.</summary>
    /// <remarks>
    /// <para>
    /// The token is a shadow property, so that the domain entities stay free of
    /// a property that only the persistence layer has a use for. It is a value
    /// that changes on every write, and the database is the arbiter: an update
    /// that carries a stale token matches no row and is refused.
    /// </para>
    /// <para>
    /// The token is deliberately <em>not</em> a SQL Server row-version. The
    /// integration suite of the product runs on SQLite, and Entity Framework
    /// Core does not support a row-version there, so a row-version token would
    /// make the behaviour verifiable in no environment except production. The
    /// semantics are the same: the database refuses the stale write and the
    /// operator is told the record was changed by another user.
    /// </para>
    /// </remarks>
    internal const string ConcurrencyTokenProperty = "ConcurrencyToken";

    /// <summary>The transaction that holds an allocation and the row that records it.</summary>
    /// <remarks>
    /// A series number is reserved before the document or the payment that
    /// carries it is written. The reservation and the write are therefore held
    /// in one transaction, so that a number is never reserved and then lost.
    /// </remarks>
    internal IDbContextTransaction? AllocationTransaction { get; private set; }

    /// <summary>Opens the transaction that holds an allocation and its record.</summary>
    internal void BeginAllocationTransaction()
    {
        if (AllocationTransaction is null)
        {
            AllocationTransaction = Database.BeginTransaction();
        }
    }

    /// <inheritdoc />
    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        ApplyConcurrencyStamps();

        int written;

        try
        {
            written = await base.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (DbUpdateConcurrencyException exception)
        {
            throw ToConcurrencyException(exception);
        }

        if (AllocationTransaction is not null)
        {
            var transaction = AllocationTransaction;
            AllocationTransaction = null;

            await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
            await transaction.DisposeAsync().ConfigureAwait(false);
        }

        return written;
    }

    /// <inheritdoc />
    public override int SaveChanges()
    {
        ApplyConcurrencyStamps();

        try
        {
            return base.SaveChanges();
        }
        catch (DbUpdateConcurrencyException exception)
        {
            throw ToConcurrencyException(exception);
        }
    }

    /// <inheritdoc />
    public override void Dispose()
    {
        AllocationTransaction?.Dispose();
        AllocationTransaction = null;

        base.Dispose();
    }

    private void ApplyConcurrencyStamps()
    {
        foreach (var entry in ChangeTracker.Entries())
        {
            if (entry.State is not (EntityState.Added or EntityState.Modified))
            {
                continue;
            }

            if (entry.Metadata.FindProperty(ConcurrencyTokenProperty) is null)
            {
                continue;
            }

            entry.Property(ConcurrencyTokenProperty).CurrentValue = Guid.NewGuid();
        }

        MarkOwnersOfChangedOwnedValues();
        MarkOwnersOfChangedOwnedValuesByKey();
    }

    /// <summary>Marks the owning row as changed when one of its owned values changed.</summary>
    /// <remarks>
    /// An owned value object shares the table of the row that carries it, and
    /// its key is the key of that row. A change to such a value therefore
    /// identifies its owner by its key, and the owner is marked as changed
    /// so that its concurrency token takes part in the update.
    /// </remarks>
    private void MarkOwnersOfChangedOwnedValuesByKey()
    {
        foreach (var owned in ChangeTracker.Entries().Where(entry =>
                     entry.State == EntityState.Modified && entry.Metadata.IsOwned()).ToArray())
        {
            var ownership = owned.Metadata.FindOwnership();

            if (ownership is null)
            {
                continue;
            }

            var ownerType = ownership.PrincipalEntityType;

            if (ownerType is null)
            {
                continue;
            }

            // The ownership foreign key names the key of the owning row, and
            // the owned entity carries that key, so the owner is found by it.
            var key = ownership.Properties
                .Select(foreignKey => owned.Property(foreignKey.Name).CurrentValue)
                .ToArray();

            foreach (var candidate in ChangeTracker.Entries().Where(entry =>
                         entry.Metadata.ClrType == ownerType.ClrType))
            {
                var candidateKey = candidate.Properties
                    .Where(property => property.Metadata.IsPrimaryKey())
                    .Select(property => property.OriginalValue)
                    .ToArray();

                if (candidateKey.Length != key.Length || !candidateKey.SequenceEqual(key))
                {
                    continue;
                }

                candidate.State = EntityState.Modified;
                break;
            }
        }
    }

    /// <summary>Marks the row that carries an owned value as changed when the value changes.</summary>
    /// <remarks>
    /// <para>
    /// The price of a test and the money of an order are owned value objects:
    /// their columns live in the table of the row that carries them. A change
    /// confined to such a value does not mark that row as changed, and the
    /// row's concurrency token would then not be part of the update, so a
    /// stale write to the price would not be refused. The owning row is
    /// therefore marked as changed as well, so that the token always guards
    /// it.
    /// </para>
    /// </remarks>
    private void MarkOwnersOfChangedOwnedValues()
    {
        foreach (var owner in ChangeTracker.Entries().Where(entry =>
                     entry.Metadata.FindProperty(ConcurrencyTokenProperty) is not null &&
                     entry.State == EntityState.Unchanged).ToArray())
        {
            foreach (var navigation in owner.Metadata.GetNavigations())
            {
                if (!navigation.TargetEntityType.IsOwned())
                {
                    continue;
                }

                var owned = owner.Reference(navigation.Name).TargetEntry;

                if (owned is not null && owned.State == EntityState.Modified)
                {
                    owner.State = EntityState.Modified;
                    break;
                }
            }
        }
    }

    private static ConcurrencyException ToConcurrencyException(DbUpdateConcurrencyException exception)
    {
        var entry = exception.Entries.FirstOrDefault();

        if (entry is null)
        {
            return new ConcurrencyException("The record", null!);
        }

        var key = entry.Properties
            .Where(property => property.Metadata.IsPrimaryKey())
            .Select(property => property.CurrentValue)
            .FirstOrDefault();

        return new ConcurrencyException(entry.Metadata.Name, key!);
    }
}
