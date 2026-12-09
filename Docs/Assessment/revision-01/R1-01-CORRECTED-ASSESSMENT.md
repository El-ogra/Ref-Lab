# R1 — 01: Corrected Assessment (Revision 01)

**Status:** supersedes the database, deployment, concurrency and localisation sections of
04-REFLAB-CURRENT-STATE.md, 06-ARCHITECTURE-AND-DATA-IMPACT.md, 09-TESTING-AND-QUALITY-STRATEGY.md and
10-DEPLOYMENT-AND-PRODUCTION-READINESS.md, and the corresponding rows of
05-CAPABILITY-TRACEABILITY-MATRIX.md. The unaffected parts of those documents remain valid.

**Repository assessed at:** c61ed014ea07bf4394361dd1d0e34f0142aa3a4b (branch main)
**Method:** read-only inspection. Evidence is cited by file path and, where relevant, by line. No build was
run, no test was executed, and no configuration was changed.

---

## 1. The methodological correction

The previous assessment used a single axis — present or absent — and reported every absence against the
current build as a deficiency. That is the wrong axis for a project in the construction phase, and it
produced three kinds of error:

| Error type | What it produced |
|---|---|
| **A development-stage configuration reported as a defect** | LocalDB was described as the project's database platform and the single developer machine as the operating model. Neither is a defect: both are the intended development arrangement |
| **A production requirement reported as a missing capability of the build** | No server, no installer, no backup runbook and no LAN model were listed as gaps in the current implementation. They are **production-readiness requirements**, correctly scheduled in the deployment phase |
| **An assumption presented as an established fact** | The order-identifier task was written on the assumption that the system generates identifier sequences. It does not — the operator supplies the identifier. The task was therefore aimed at the wrong mechanism |

**The corrected classification scheme** — applied consistently below and in the revised roadmap:

| Label | Meaning |
|---|---|
| **Verified — Implemented** | Confirmed to exist, with the file path and the behaviour that follows from reading it |
| **Verified — Not Implemented** | Confirmed absent after examining the relevant implementation areas, with the search recorded |
| **Partially Implemented** | Some of the requirement is implemented; the remainder is stated precisely |
| **Intentional Development Configuration** | A known and acceptable development-stage arrangement; not a gap |
| **Production Requirement — Pending** | Required by the target production environment; not yet implemented; scheduled in the deployment phase |
| **Unresolved — Insufficient Evidence** | The available evidence does not support a reliable conclusion; the gap is stated exactly |

**The governing principle, applied throughout:** the assessment describes what exists today accurately, and
separately states what remains to be built for the finished system. A thing is not a defect merely because
it is absent from the development environment.

---

## 2. The single most consequential correction

**The application is already a SQL Server application. LocalDB is not an alternative database engine — it is
Microsoft SQL Server Express running in developer mode.**

Evidence — src/RefLab.Infrastructure/InfrastructureServiceCollectionExtensions.cs, the persistence
registration:

    services.AddDbContext<RefLabDbContext>(configure);

and the SQL Server overload:

    return services.AddPersistenceLayer(options => options.UseSqlServer(
        connectionString,
        sql => sql.MigrationsAssembly(typeof(RefLabDbContext).Assembly.FullName)));

The provider is **unconditionally** SQL Server. There is no provider switch, no Access path, and no
alternative engine. The database platform for development and for production is the same: SQL Server.

What differs between development and production is **one string** — the connection string. And that string
is already a runtime parameter, not a compile-time constant:

Evidence — src/RefLab.Presentation/Bootstrap/CompositionRoot.cs:

    public const string ConnectionStringVariable = "REFLAB_CONNECTION_STRING";

    public static IHost BuildHost(string? connectionString = null)
    {
        ...
        builder.Services.AddPersistenceLayer(ResolveConnectionString(connectionString));
        ...
    }

    private static string ResolveConnectionString(string? connectionString)
    {
        var resolved = connectionString;
        if (string.IsNullOrWhiteSpace(resolved))
            resolved = Environment.GetEnvironmentVariable(ConnectionStringVariable);
        if (string.IsNullOrWhiteSpace(resolved))
            resolved = FallbackConnectionString;
        return resolved;
    }

**Consequence:** pointing RefLab at a central production SQL Server requires **configuration only — no code
change**. The previous assessment implied the application could not yet be pointed at a centralised
database. That was wrong.

---

## 3. Subject-by-subject corrected assessment

Each subject is stated in the five-part form: current development state, intended production requirement,
implementation gap, required action, implementation phase.

### S1 — The database platform and the current development database

| Part | Statement |
|---|---|
| **Current Development State** | **Verified — Implemented.** The application targets SQL Server exclusively (InfrastructureServiceCollectionExtensions.cs, UseSqlServer). The development database is SQL Server Express in LocalDB mode, reached through the fallback connection string in CompositionRoot.cs. The schema is applied by the owner from the command line: DatabaseInitializer is registered by AddPersistenceLayer but is deliberately never resolved, and that behaviour is pinned by a guard test. |
| **Intended Production Requirement** | The same SQL Server platform, running as a named instance on the laboratory server. |
| **Implementation Gap** | **None for the platform.** The development arrangement is correct and complete for its stage. |
| **Required Action** | No action on the platform. The one action that touches this area is the configuration task S3. |
| **Implementation Phase** | Development — complete. |

### S2 — The intended production database

| Part | Statement |
|---|---|
| **Current Development State** | **Verified — Implemented.** One central database, 28 tables, 5 migrations, one scoped RefLabDbContext serving both the read and the write side (IAppDbContext and IUnitOfWork are implemented explicitly by the same class, and both are registered from the same scoped instance). |
| **Intended Production Requirement** | The same central database, shared by every workstation on the laboratory LAN. |
| **Implementation Gap** | **None in the data layer.** The persistence architecture is already a central-database architecture. The gap is entirely in deployment and configuration — S5, S6, S10. |
| **Required Action** | No data-layer change. |
| **Implementation Phase** | Development — complete. |

### S3 — Database connection configuration

| Part | Statement |
|---|---|
| **Current Development State** | **Partially Implemented / Intentional Development Configuration.** Resolution order is: an explicit argument to BuildHost, then the REFLAB_CONNECTION_STRING environment variable, then the LocalDB fallback. Two copies of the fallback constant exist — CompositionRoot.cs and RefLabDbContextFactory.cs — and both are documented as development and design-time aids. The design-time factory exists so that dotnet ef never needs a live database. |
| **Intended Production Requirement** | Every workstation resolves the same central server, from configuration an administrator can set per machine without editing source. A workstation that cannot reach the database must fail with a clear diagnostic. |
| **Implementation Gap** | **Production Requirement — Pending.** Two items. (a) There is no configuration file; the connection string must be set as a machine environment variable on each workstation, which is workable but not administrator-friendly and is invisible to the operator. (b) The fallback is **silent**: a packaged build with a missing or mistyped variable starts successfully against a local database. The fallback itself is correct and must stay for development — what is missing is a production guard. |
| **Required Action** | **T-DEP-04** — introduce a per-workstation configuration file as the first resolution step for packaged builds, and make the packaged build fail loudly when no configuration is present. The development fallback is retained for the developer build. **T-DEP-06** — include the configuration file template in the installation package. |
| **Implementation Phase** | Deployment. |

### S4 — Centralised database architecture

| Part | Statement |
|---|---|
| **Current Development State** | **Verified — Implemented.** The application is a central-database client by construction. The context is scoped; IAppDbContext exposes only IQueryable so the Application layer never sees a DbSet. |
| **Intended Production Requirement** | All workstations read and write the one laboratory database. No local data file, no diverging cache. |
| **Implementation Gap** | **Production Requirement — Pending** in one specific place: the print sequence number is allocated from a **process-local counter**, so two workstations would allocate the same numbers. See S8 and section 4. |
| **Required Action** | **T-DEP-09** — make the print sequence allocation database-backed and atomic. No schema change is required for this; the persisted origin already exists. |
| **Implementation Phase** | Deployment. |

### S5 — LAN workstation connectivity

| Part | Statement |
|---|---|
| **Current Development State** | **Intentional Development Configuration.** The application runs on one development computer against LocalDB. No workstations are connected. This is the current project stage. The application itself contains **no** workstation-count assumption: there is no per-workstation state, no local data file, and no branch concept in the schema (verified: no branch column, no branch table, no branch-switching command, and the branch digit at position 9 of the 13-character order identifier has been repurposed). |
| **Intended Production Requirement** | Several workstations reach one server over the LAN and work concurrently. |
| **Implementation Gap** | **Production Requirement — Pending.** Connectivity itself needs no code — the connection string carries the server name. What is missing is the operational specification and the two mechanisms that a multi-writer environment exposes: conflict detection (S8) and central sequence allocation (S4). |
| **Required Action** | **T-DEP-01** to **T-DEP-03** — server specification, hardened installation, and database creation. **T-DEP-07** — the network and configuration guide. **T-ARC-01** to **T-ARC-03** and **T-DEP-09** — the two multi-writer mechanisms. |
| **Implementation Phase** | Deployment, with the concurrency mechanism developed before it because it is a code change. |

### S6 — Server and client deployment

| Part | Statement |
|---|---|
| **Current Development State** | **Verified — Not Implemented (and expected at this stage).** There is no installer, no publish profile, no packaging pipeline, and no CI definition. The application runs from a developer build. Two scripts exist that write to the tracked tree (Apply-Transformation.ps1, Rollback-Transformation.ps1) and are development tooling, not deployment tooling. |
| **Intended Production Requirement** | A versioned installation package per workstation, plus a documented server procedure. |
| **Implementation Gap** | **Production Requirement — Pending.** |
| **Required Action** | **T-DEP-05** — workstation prerequisites. **T-DEP-06** — the versioned installation package. **T-DEP-07** — the installation and configuration guide. **T-DEP-08** — printer-role deployment across workstations. **T-DEP-10** — the client build pipeline. |
| **Implementation Phase** | Deployment. |

### S7 — Backup and restore

| Part | Statement |
|---|---|
| **Current Development State** | **Verified — Not Implemented (for the new system).** Searched: no backup or restore tooling exists in scripts/ or tools/; Docs/KB/OPERATIONS.md contains no backup, restore, snapshot or recovery content — its only match for "restore" is the dotnet restore package command. The legacy backup script and its /i invocation belong to the **legacy product**, not to RefLab. |
| **Intended Production Requirement** | A scheduled backup of the one laboratory database, a restore procedure the laboratory can execute, and a rehearsed restore. |
| **Implementation Gap** | **Production Requirement — Pending.** The absence is complete and unaddressed — this is the largest operational gap in the project. |
| **Required Action** | **T-DEP-12** — the backup procedure and schedule. **T-DEP-13** — the restore procedure. **T-DEP-14** — the recovery objective and disaster procedure. **T-DEP-15** — the server-rebuild procedure. **T-DEP-16** — the rehearsal, with a row-count reconciliation. |
| **Implementation Phase** | Deployment. **T-DEP-16 must be executed before the first production day.** |

### S8 — Concurrent access and conflicting updates

This subject required the most careful investigation, and the previous assessment reached the right
conclusion by an incomplete route. Here is what the code actually does.

| Part | Statement |
|---|---|
| **Current Development State** | **Partially Implemented.** Three findings, each verified:<br><br>**(a) Detection is absent.** A repository-wide search of src/ and tests/ for IsConcurrencyToken, ConcurrencyToken, rowversion, [Timestamp], ConcurrencyStamp, DbUpdateConcurrencyException and IsRowVersion returns **zero hits**. No aggregate carries a version, so SQL Server cannot reject a stale write.<br><br>**(b) The error path is already wired.** src/RefLab.Application/Common/ConcurrencyException.cs exists, and src/RefLab.Presentation/Common/RequestExecutor.cs maps it to the operator-facing message "The record was modified by another user. Reload and try again." **The presentation half of concurrency handling is done; only the detection half is missing.** The previous assessment described this as though nothing existed.<br><br>**(c) The write pattern determines the severity.** IUnitOfWork.Update is implemented in RefLabDbContext as base.Set<T>().Update(entity). EF Core's Update marks **every property of the entity as modified**, so the emitted UPDATE writes all columns. src/RefLab.Application/Features/Results/EnterResult.cs line 71 calls _unitOfWork.Update(orderTest). With no version predicate, a value changed by another operator between load and save is overwritten.<br><br>**(d) The change tracker is process-long, and that is deliberate.** tests/RefLab.Integration.Tests/Integration/ExecutionModelTests.cs states that MediatR resolves handlers from the root provider while the context is registered as scoped, so the whole application shares one long-lived RefLabDbContext for the life of the process, and pins that behaviour in three tests. The comment is explicit: "That is not an accident of the test harness; it is how the desktop application is wired." |
| **Intended Production Requirement** | Two operators must never silently lose one another's work on the same result, order or payment. |
| **Implementation Gap** | **Production Requirement — Pending, with one code-level defect class.** In the current single-operator development environment there is no concurrent writer, so (a) causes no loss today. It becomes a correctness requirement the moment a second workstation exists. Independently of that, the Update() whole-entity pattern in (c) is a latent hazard that the multi-workstation target activates. |
| **Required Action** | **T-ARC-01** — a concurrency token on the aggregates edited through IUnitOfWork.Update, mapped as a SQL Server rowversion so the database is the arbiter. **T-ARC-02** — application-layer enforcement translating a mismatch into the ConcurrencyException that already exists and is already presented. **T-ARC-03** — the migration, owner-gated, additive, backfilling every existing row. **T-ARC-04** — narrow the write pattern so a handler does not write back untouched columns, reducing the blast radius of a conflict. **T-TST-03** — the concurrency test suite on real SQL Server. |
| **Implementation Phase** | Development (the code), scheduled to complete **before** the multi-workstation deployment. |

**Why the token is the minimum necessary change.** The alternative — narrowing the update so that only the
columns actually modified are written — reduces the window but does not close it, because the two writers
may modify the *same* column. Detecting that requires a version the database can compare. A rowversion
column is the smallest mechanism that lets SQL Server itself reject the stale write, and it is a single
additive column per affected table.

**Scope of the token, determined by evidence rather than assumption.** The affected aggregates are those
edited through IUnitOfWork.Update — principally OrderTest (EnterResult.cs line 71). The implementation
task must enumerate the complete set by search before the migration is generated.

### S9 — Data consistency and transaction safety

| Part | Statement |
|---|---|
| **Current Development State** | **Verified — Implemented, and stronger than the previous assessment credited.** Every use case calls SaveChangesAsync **exactly once**: 46 SaveChangesAsync calls across 46 feature files, and no feature file contains more than one. EF Core wraps a single SaveChanges call in an implicit transaction, so **each use case is atomic**. There is no handler that performs a partial write followed by a second, separately-committed write. No explicit transaction is used anywhere — a search for BeginTransaction, TransactionScope, IsolationLevel and UseTransaction across src/ and tests/ returns zero hits, which is the correct outcome given the one-save-per-use-case rule rather than a gap.<br><br>Two further verified facts: there are 26 indexes in the schema, of which 6 are unique (Antibiotics.Symbol, Farms.Name, Operators.Name, ReferringParties.Code, TreatingPhysicians.Code, PhysiologicalConditions.Code), and there are 9 foreign keys. The persistence design also handles the owned-value-object column-collision hazard correctly, by prefixing every owned column with its property name. |
| **Intended Production Requirement** | A use case either completes fully or not at all; a partially written order must never exist. |
| **Implementation Gap** | **Two production requirements pending.** (a) **No transient-fault resilience.** There is no EnableRetryOnFailure, so no SQL Server execution strategy is configured; a transient network fault on a LAN will surface as a failure with no automatic retry. (b) **The order identifier is not uniqueness-constrained.** ConfigureOrderIdentifier in ValueObjectConfigurations.cs maps the value with HasMaxLength(13) and IsRequired() and **no unique index**; the model snapshot contains no index on the order identifier. Two orders may therefore carry the same accession number — and in the multi-workstation target two operators may read the same barcode from a specimen. |
| **Required Action** | **T-ARC-05** — configure the SQL Server execution strategy with transient-fault retry, appropriate to a LAN. **T-DB-01** — add a uniqueness constraint on the order identifier, **subject to the owner decision in the decision register**, because a laboratory may legitimately re-issue an accession number. **T-DB-02** — extend the coverage report to reconcile the order identifier against the accession-numbering protocol. |
| **Implementation Phase** | Development for the execution strategy and the reconciliation; the uniqueness constraint is owner-gated and applied through a new migration. |

### S10 — Production configuration and installation

| Part | Statement |
|---|---|
| **Current Development State** | **Verified — Not Implemented (expected at this stage).** No appsettings.json of any kind exists; all runtime configuration is the single environment variable described in S3. The project documentation specifies build, test, run, migrations and knowledge-base tooling, and nothing about deployment. |
| **Intended Production Requirement** | A per-workstation configuration the laboratory administrator can read and edit; an installation package; printer-role mapping across the LAN; operator account policy. |
| **Implementation Gap** | **Production Requirement — Pending.** |
| **Required Action** | **T-DEP-04** (configuration file and loud failure), **T-DEP-06** (installation package), **T-DEP-08** (printer roles), **T-DEP-17** (operator account policy), **T-DEP-18** (workstation security baseline), **T-DEP-19** (permission review against real job functions). |
| **Implementation Phase** | Deployment. |

---

## 4. Findings that were **absent** from the previous assessment

These are additions, not corrections. They emerged from the deeper investigation of the write path.

| # | Finding | Classification | Evidence |
|---|---|---|---|
| N1 | **The print sequence number is allocated from a process-local counter.** PrintSequenceGenerator holds private long _next = 1984 and is registered as a Singleton, so there is one counter per process. Its own documentation states the counter is "held in memory until Phase 4 persists it alongside the laboratory settings". The persisted origin **already exists** — LaboratorySettings.ReportSequenceStart, default 1984, settable through ConfigureLaboratorySettingsCommand with validation, and mapped — but the generator never reads it. The number is consumed by three use cases and lands in PrintAudit.SequenceNumber. | **Intentional Development Configuration** today (one process, one counter — correct). **Production Requirement — Pending** for the multi-workstation target, where two workstations would allocate the same sequence numbers and the print audit would become ambiguous. | src/RefLab.Infrastructure/Reports/PrintSequenceGenerator.cs; src/RefLab.Domain/Configuration/LaboratorySettings.cs line 89; src/RefLab.Application/Features/Configuration/ConfigureLaboratorySettings.cs line 56; PrintAudit.SequenceNumber |
| N2 | **The order identifier is supplied by the operator, not generated by the system.** PatientWorkViewModel.AllocateIdentifierAsync reads a 13-character value from IdentifierInput, validates its length, splits it into the five positional segments and calls AttachOrderIdentifierCommand; IdentifierAllocator.Allocate is a pure composition function over those segments. | **Verified — Implemented** (the layout is enforced by the domain, which is correct — the code comments state that the domain remains the authority on the layout). The previous task "make identity allocation conflict-safe" was aimed at a mechanism that does not exist. | src/RefLab.Presentation/ViewModels/PatientWorkViewModel.cs line 248; src/RefLab.Domain/Rules/IdentifierAllocator.cs; src/RefLab.Application/Features/Patients/AttachOrderIdentifier.cs |
| N3 | **The order identifier has no uniqueness constraint** (see S9). | **Production Requirement — Pending**, owner-gated. | ValueObjectConfigurations.cs line 113; RefLabDbContextModelSnapshot.cs |
| N4 | **No SQL Server execution strategy is configured** (see S9). | **Production Requirement — Pending.** | Search across src/ for EnableRetryOnFailure: zero hits |
| N5 | **The Update() whole-entity write pattern** (see S8c) is a latent hazard that the multi-workstation target activates. | **Partially Implemented** — correct today, hazard on the target. | RefLabDbContext (IUnitOfWork.Update); EnterResult.cs line 71 |
| N6 | **Every read is tracked.** There is no AsNoTracking anywhere in src/, so the process-long change tracker accumulates every entity ever loaded. In a full working day this grows without bound and retains stale snapshots. | **Production Requirement — Pending.** | Search across src/ for AsNoTracking and QueryTrackingBehavior: zero hits; combined with ExecutionModelTests |

---

## 5. Reference-system version separation

The reference material covers **two distinct programs**. They must never be merged, and the target for this
project is the later one.

| Property | **Target: version 1.605** | Earlier program: version 1.00 |
|---|---|---|
| Executable | RLS_v1605.exe / the reference executable | the earlier build |
| Size | 76,292,096 bytes | 59,150,336 bytes |
| SHA-256 | c54ce6c8c98a679efc5ab485bc4b313b452026d6a40f9bda36eca7ea18df93c0 | 12828D0A… |
| File version | 1.605 | 1.00 |
| MSVBVM60 imports | **231** | **186** |
| Patient store | **103 tables / 1,682 columns** | **93 tables / 1,527 columns** |
| Functions | 8,021 (8,250 symbols, the 229 difference being MSVBVM60 import locations) | — |

Two further stores were captured alongside the 1.605 patient store: the **branch template** (49 tables /
969 columns / 0 rows) and the **backup store** (90 tables / 1,381 columns).

**Correction to the previous report.** The five-store topology described in the documentation package is
the **1.605 deployment**, and its members are: the live patient store (103), the branch-configuration store
(49, schema only, zero rows), the previous-revision backup store (90), the system copy of the branch
database (49), and a small operational store (3 tables). The v1.00 patient store is **not** among them — it
belongs to the separate earlier program. The previous report described the "~96 per-test profile tables"
figure as spanning "three stores and two revisions"; the precise provenance is the union across **four**
captured sources — the v1.605 patient store, the v1.00 patient store, the branch template and the backup
store. The operational conclusion is unchanged: the figure is a storage-bloat metric and must not be used
as a scope number.

**A second correction, on the legacy operating model.** The previous report stated that "the legacy system
was a single-workstation desktop application with a local Access file". **That is wrong for 1.605.** The
legacy 1.605 deployment already had a central-database model:

    Master laboratory + reception branches.
    SQL Server installed once in the laboratory; database on the master computer only.
    Branches may connect through the internet.
    Branch_Data.mdb (49 schema-only tables, 0 rows) seeds a new branch's profile tables.
    Patient.branch (operator attribute) + SUBSTRING(patientid,9,1) (branch in identifier).

(Evidence: Docs/KB/legacy/architecture/DEPLOYMENT.md section 9.)

**Why this correction matters to the plan.** The target is therefore **not** "introduce a multi-workstation
central database to a workstation application". It is **"keep the central-database model that the legacy
product already had, and remove only the branch dimension"** — which the project has already done by owner
decision. The multi-workstation production requirements shrink correspondingly to the two genuine
multi-writer mechanisms (conflict detection, central sequence allocation) plus the deployment and
operational material.

**Version applicability, as the project's own legacy corpus records it:** the multi-engine deployment, the
installer, the licensing, the installation media, the branch model and the branch template are
**1.605 only**. The earlier program had no installer in its artefact set, and its deployment is inferred
from the manual as client/server over a shared database.

---

## 6. The bilingual requirement: a known requirement, not a newly found deficiency

The previous report presented the absence of a language switch as its highest-priority newly discovered
deficiency. That framing was wrong in kind, and this section replaces it.

**The requirement is established.** Arabic and English with a user-visible switch, and complete
right-to-left support, is an explicit, standing product constraint of this project. It is not a question
and it is not an open decision.

**What the current implementation state actually is:**

| Aspect | State | Classification |
|---|---|---|
| Arabic user-interface strings | 46 keys, all traceable to the verified Arabic label register; 78 Arabic tokens across the XAML; the register discipline — never invent a string — is correctly enforced | **Verified — Implemented** |
| English user-interface strings | 253 keys | **Verified — Implemented** |
| Key namespace | The two dictionaries use disjoint key sets, zero overlap, and a guard test asserts that disjointness | **Intentional Development Configuration** for the dual-surface arrangement that was built; it does not satisfy the requirement |
| Runtime language switch | No culture-switching call anywhere in src/ | **Verified — Not Implemented** |
| Culture-bound direction | 26 hard-coded FlowDirection declarations; 25 unconditional left-to-right | **Verified — Not Implemented** |
| Resource resolution | 296 StaticResource lookups; a live switch requires dynamic resolution | **Verified — Not Implemented** |
| Culture-aware formatting | CultureInfo.CurrentCulture is read twice, both in the shell status strip; everything else uses InvariantCulture | **Verified — Not Implemented** |
| Localised validation and error messages | Domain and application exception messages are English literals | **Verified — Not Implemented** |
| Arabic printed reports | No cultural formatting contract in the report renderer | **Verified — Not Implemented** |

**Corrected statement of the position.** RefLab today is a **dual-surface** application: the Arabic patient
panel and command row are Arabic, and the remaining twelve screens are English. This is **not** a defect in
the sense of something built wrongly — it is a **known requirement whose implementation is pending**, and
the build is on a deliberate trajectory toward it. The correct classification for each missing element is
**Verified — Not Implemented**, and the correct scheduling is a development-phase workstream that completes
before the deployment phase.

**The one genuine implementation decision** the reversal of the disjoint-dictionary design requires is
*how* to do it, and that is an engineering task, not an owner decision. The revised roadmap specifies it:
one key namespace with parallel values in both languages, a parity test that replaces the disjointness
guard, dynamic resource resolution, a culture-bound root direction, and per-workstation persistence of the
preference.

---

## 7. Re-classification of the whole previous finding set

Only entries whose classification changes are listed. The remainder of the 83-capability assessment in
05-CAPABILITY-TRACEABILITY-MATRIX.md stands.

| Capability | Previous label | Corrected label | Phase |
|---|---|---|---|
| SQL Server as the database platform | Implied as absent; LocalDB described as the platform | **Verified — Implemented** | — |
| Central database architecture | "Not specified" / missing | **Verified — Implemented** in the data layer; **Production Requirement — Pending** only for the two multi-writer mechanisms | Deployment |
| Connection configuration | "Application configuration from a file — absent" (capability gap) | **Partially Implemented** — a runtime parameter and an environment variable exist; **Production Requirement — Pending** for a per-workstation file and a loud failure in packaged builds | Deployment |
| Server, installer, packaging, CI | "Not implemented" (build gap) | **Verified — Not Implemented**, reclassified as **Production Requirement — Pending** (CI alone belongs in the development phase) | Deployment (CI: development) |
| Backup and restore | "Not specified" (build gap) | **Verified — Not Implemented** for the new system; **Production Requirement — Pending**; the largest operational item | Deployment |
| Disaster recovery | "Not specified" | **Production Requirement — Pending** | Deployment |
| Optimistic concurrency | "E — Not implemented", high severity | **Partially Implemented** — detection absent, error path and operator message already present and already wired; **Production Requirement — Pending**, with a latent hazard in the Update() pattern | Development, before deployment |
| Order identifier uniqueness | Not assessed | **Verified — Not Implemented**; **Production Requirement — Pending**, owner-gated | Development |
| Print sequence allocation | Not assessed | **Intentional Development Configuration** today; **Production Requirement — Pending** for multi-workstation | Deployment |
| Transient-fault resilience | Not assessed | **Production Requirement — Pending** | Development |
| Long-lived change tracker | Not assessed | **Verified — Implemented** and deliberate (pinned by tests); its memory growth is a **Production Requirement — Pending** | Development / Deployment |
| Multi-workstation LAN operation | "Not specified anywhere" (treated as a build gap) | **Production Requirement — Pending** — the model is known from the legacy product and from the current architecture | Deployment |
| Bilingual application | "E — Not implemented", "highest-priority newly discovered deficiency" | **Known and explicitly required product requirement**; each element separately **Verified — Not Implemented** and scheduled | Development |
| Documented operations | "Not specified" (build gap) | **Verified — Not Implemented** for the new system; **Production Requirement — Pending** | Deployment |
| Use-case drift guard | "C — requires correction" | **Verified — Implemented but requires correction** — stands unchanged | Development |
| Documentation contradictions | "C — requires correction" | **Verified — Implemented but requires correction** — stands unchanged | Development |

**Nothing in the clinical domain, the result lifecycle, the catalogue, billing, microbiology or the audit
trail changes classification.** Those were correct, and they remain correct.
