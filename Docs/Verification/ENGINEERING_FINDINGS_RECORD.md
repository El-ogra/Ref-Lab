# Engineering Findings Record

**Repository:** github.com/El-ogra/Ref-Lab
**Phase:** safety, integrity and delivery verification
**Nature of this document:** findings only. Nothing in this record was implemented in this phase, and
nothing in it requires a clinical decision unless it says so explicitly.

---

## 1. How the findings were reached

Each finding below was read from the current source tree, not inferred from an earlier document. The
search was read-only: no build, no database operation and no configuration change was performed to
reach these conclusions, and none of them depends on a runtime observation that was not actually made.

**Classification legend used throughout this record and the owner-decisions register:**

| Classification | Meaning |
|---|---|
| **Verified — Implemented** | The behaviour exists in the source and is exercised by an executed test |
| **Verified — Not Implemented** | The source was inspected and the capability is confirmed absent |
| **Partially Implemented** | Part of the requirement exists; the remainder is stated explicitly |
| **Intentional Development Configuration** | A deliberate setting that is correct as it stands and needs no change |
| **Production Requirement — Pending** | A real requirement that needs owner approval, a schema change or infrastructure |
| **Unresolved — Insufficient Evidence** | The available material cannot settle the question, and no conclusion is asserted |

---

## 2. EF-01 — There is no stale-write protection on the database

**Classification: Production Requirement — Pending** (a schema change, therefore owner-gated)

**What the source shows.** A search of `src/` and `tests/` for `IsRowVersion`, `IsConcurrencyToken`,
`rowversion`, `Timestamp` and `ConcurrencyStamp` returns **no occurrence in any first-party source
file**. The only matches are inside third-party Entity Framework assemblies in the build output. No
entity in the model carries a concurrency token, and no fluent configuration declares one.

**What is already in place.** The application layer already defines
`src/RefLab.Application/Common/ConcurrencyException.cs`, and the presentation layer already translates
it into an operator-facing message — *"The record was modified by another user. Reload and try again."*
— in `src/RefLab.Presentation/Common/RequestExecutor.cs`. The failure path is finished; the condition
that raises it does not exist, so the message can never appear.

**Why it matters in this operating model.** The intended model is several workstations on one LAN
against one shared central database. Two operators can hold the same order open at the same time.
The write path marks an entity as fully modified before saving, so the second writer's save silently
overwrites the first writer's values — the last write wins, with no warning to either operator. For a
result that has been entered, reviewed or amended, that is a clinical data-integrity exposure, not a
cosmetic one.

**Why it was not fixed here.** The remedy is a SQL Server `rowversion` column on the aggregates that
are edited concurrently, mapped as a concurrency token, with the save path translating the provider's
concurrency failure into the existing `ConcurrencyException`. That is a **schema change**, and schema
changes are owner-gated in this project. The proposal is recorded here and **no migration was created
or applied**.

**What the owner is asked for:** approval to add a concurrency token to the order, order-test and
result aggregates, and to accept the migration that carries it.

---

## 3. EF-02 — The print-sequence counter lives in the process, not in the database

**Classification: Production Requirement — Pending**

**What the source shows.** `src/RefLab.Infrastructure/Reports/PrintSequenceGenerator.cs` holds the
counter as a single in-memory field initialised to **1984** and increments it with
`Interlocked.Increment`. The class is registered with `AddSingleton<IPrintSequenceGenerator,
PrintSequenceGenerator>` in `src/RefLab.Infrastructure/InfrastructureServiceCollectionExtensions.cs`,
so one counter serves one application process. Every workstation that starts the application therefore
begins again at 1984.

**The persisted origin exists and is never read.** The laboratory settings carry
`ReportSequenceStart` (default 1984) — it is a domain property, it is persisted, it is editable on the
laboratory settings screen and it is validated on the way in. The generator never reads it: its own
documentation says the counter *"is held in memory until Phase 4 persists it alongside the laboratory
settings"*. The setting is therefore decorative at present.

**Why it matters in this operating model.** The sequence number is printed on the report and stored in
the print audit. With several workstations active against one database, two stations can issue the
same sequence number, and every workstation restart re-issues numbers that were already used on that
station. The audit trail can then contain two different reports bearing the same sequence number,
which is precisely the evidence a laboratory relies on when it asks *was this report printed twice,
and when*.

**What was not done.** No central allocation was implemented. The safe fix is a database-backed atomic
allocation that uses the already-persisted `ReportSequenceStart` as its origin, so that no schema
change is strictly required — but it changes how the counter behaves, and it must be verified against
SQL Server rather than against the in-memory test fixture. It is recorded, not done.

---

## 4. EF-03 — There is no verified backup-and-restore procedure

**Classification: Production Requirement — Pending**

**What the source shows.** The repository contains no backup script, no restore script, no scheduled
backup job definition, and no runbook describing how a backup is taken, where it is stored, how long
it is kept or how a restore is proved. The scripts directory holds only the documentation-tooling
scripts and two unrelated maintenance scripts; the tools directory holds a single manifest-verification
helper. Searching the project's own documentation outside the preserved legacy evidence corpus returns
no current operational procedure.

**Why it matters in this operating model.** The laboratory will run on one central SQL Server that
every workstation depends on. A backup procedure that has never been executed and never been proven
is not a backup procedure. Until a restore has been performed on a non-production copy and the
result verified, the recovery time and the recovery point are unknown, and the answer cannot be given
to anyone who asks what happens if the server fails.

**What the owner is asked for:** a decision on the backup schedule, the retention period, the storage
location and the restore-verification interval — and an owner with the authority to let a restore be
run against a test copy.

---

## 5. EF-04 — There is no production installer or deployment package

**Classification: Production Requirement — Pending**

**What the source shows.** There is no installer project, no packaging definition, no publish profile
and no deployment package in the repository. The deliverable is the source tree plus a
`dotnet publish`; there is no signed, versioned artefact that a technician can install on a
workstation, and no mechanism that installs the .NET desktop runtime, creates the database, points
the application at the shared server or registers the report printer.

**Why it matters in this operating model.** Several workstations are installed and re-installed by
hand. Each installation is an opportunity for the connection string, the printer selection and the
runtime version to differ between stations, and none of it is recorded anywhere.

**What was deliberately not done.** Building a packaging pipeline would introduce new tooling and new
dependencies, which is outside a verification phase and which the phase instruction forbids. The
finding is recorded with its purpose and impact so that the owner can commission it as a separate,
deliberate piece of work.

---

## 6. EF-05 — The catalogue model carries no LOINC identifiers and no UCUM unit codes

**Classification: Production Requirement — Pending** for the capability · **Unresolved — Insufficient
Evidence** for the mapping

**What the source shows.** A search of every first-party `*.cs` file for `LOINC` and `UCUM` returns
**no occurrence**. The string `LOINC` appears exactly once in the product data, as an entry in the
laboratory's own abbreviation table — an abbreviation the laboratory uses, not a code on a test.

The consequence is that the catalogue is identified only by the laboratory's own naming:

- a test is keyed by an internal integer and named by a free-text analyte name;
- a unit is a free-text name — 70 units, of which **23 unit names used by the conversion factors have
  no row in the unit catalogue**;
- a reference range is keyed by an integer, a test code and a sub-group code.

**Why it matters.** Without a coded identifier and a coded unit, the catalogue cannot be exchanged
with any other system in a machine-readable way, cannot be validated against a published terminology,
and cannot be checked for collisions automatically. The laboratory's own names remain the only
source of truth — which is correct for a single-site installation and is the reason this is a
*production requirement* rather than a defect.

**The honest limit.** The evidence available here does not establish a LOINC or UCUM mapping for any
individual test or unit, and none was invented. Producing one requires the laboratory's verified
terminology or a licensed terminology service.

---

## 7. EF-06 — One shared central database, not an offline synchronisation system

**Classification: Intentional Development Configuration** — the operating model is settled by the
owner's requirement and needs no further decision

**What the source shows.** The persistence layer selects Microsoft SQL Server unconditionally
(`UseSqlServer` in `src/RefLab.Infrastructure/InfrastructureServiceCollectionExtensions.cs`), the
connection string is supplied at runtime by the composition root, and the schema is never applied
automatically — the composition root does not resolve the database initialiser. The context itself
documents the single-site model: *"The laboratory is a single-site installation. There is no branch
column, no branch table and no per-branch schema: every table in the schema belongs to the one
laboratory."*

**The difference, stated plainly.** A **central shared database** means every workstation reads and
writes the same live data over the LAN, so a result entered at one bench is immediately visible at
every other bench, and a patient seen by two operators is one patient. An **offline synchronisation
system** means each workstation holds its own copy, and the copies are reconciled afterwards — a
different architecture, with conflict resolution, replication, a synchronisation schedule and its own
failure modes.

**The decision.** The intended operating model is one laboratory site, several workstations on one
LAN and one shared central database. **No offline synchronisation subsystem was built, and none should
be.** Building one would add a large amount of machinery to solve a problem the laboratory does not
have. This is recorded here so that the phrase is unambiguous for anyone reading the requirement
later: the requirement is *central shared database*, not *offline copies with reconciliation*.

**What is still needed.** A central database has consequences that a copy-based system does not: the
network path between the workstation and the server becomes part of the clinical path, and the
database becomes a single point of failure. EF-03 and the absence of a restore procedure are the
direct consequences of that choice, and they are recorded above for exactly that reason.

---

## 8. The "double-key mechanism" — what the requirement actually is

**Classification: Verified — Implemented** (the mechanism exists) · **Unresolved — Insufficient
Evidence** (one segment's semantics were never established)

**The phrase itself.** The expression *"double-key mechanism"* appears nowhere in the source tree, in
the preserved evidence corpus, or in any document produced so far. It is not a name the project uses
for anything, so it cannot be implemented as if it were a named component.

**What the requirement actually turns out to be.** The nearest real mechanism is the **13-character
composite order identifier**, which carries **two keys** in one string:

| Positions | Segment | Established use | Where it is used |
|---|---|---|---|
| 1–2 | Leading segment | Semantics never established | — |
| **3–4** | **Person key** | **Used by turnover reporting** | `OrderIdentifier.PersonKey` |
| 5–9 | Middle segment | Semantics never established; absorbs the position the branch occupied | `OrderIdentifier.MiddleSegment` |
| **10–12** | **Display code** | **Printed on the specimen label** | `OrderIdentifier.DisplayCode` |
| 13 | Trailing character | Semantics never established | `OrderIdentifier.TrailingCharacter` |

**Source.** `src/RefLab.Domain/ValueObjects/OrderIdentifier.cs` — the segment properties and the
assembly in `FromSegments`, which concatenates the segments in exactly that order and validates each
against the length of the position it names.

**Intended behaviour.** The identifier is built and attached when an order is created
(`AttachOrderIdentifier` / `AllocateOrderIdentifier`), and it is displayed on the patient work
screen. The person key serves turnover reporting; the display code serves the bench, where the
technologist reads the label. Both are derived from the same string, so a change to the layout breaks
patient identity, label printing and turnover reporting **at the same time** — which is why the domain
documents the layout as a hard contract.

**Affected component.** `OrderIdentifier` in the domain, the order-identity application feature, and
the patient work screen.

**Why this is stated.** The transposition defect that was repaired earlier in this project lived
precisely here: the screen passed the first two segments the wrong way round, so the stored value
differed from the typed value. The phrase was therefore pointing at this identifier and at nothing
else.

**The honest limit.** Three of the five segments have semantics that were never established by the
evidence. They are carried verbatim and are documented as such. No interpretation of the leading
segment, the middle segment or the trailing character was invented, and no second key was
manufactured to make the phrase fit.

---

## 9. Summary

| ID | Finding | Classification | Needs |
|---|---|---|---|
| EF-01 | No concurrency token; the error path exists but nothing raises it | Production Requirement — Pending | Owner approval for a schema change, then a migration |
| EF-02 | Print sequence is process-local and ignores the persisted origin | Production Requirement — Pending | Central allocation, verified against SQL Server |
| EF-03 | No verified backup-and-restore procedure | Production Requirement — Pending | Owner policy, then an executed restore on a test copy |
| EF-04 | No production installer or deployment package | Production Requirement — Pending | A separate, deliberate packaging work item |
| EF-05 | No LOINC identifiers and no UCUM unit codes | Production Requirement — Pending / Unresolved — Insufficient Evidence | Laboratory terminology; no mapping may be invented |
| EF-06 | One shared central database is the operating model | Intentional Development Configuration | Nothing — recorded so the phrase is unambiguous |
| EF-07 | The "double-key mechanism" is the 13-character composite order identifier | Verified — Implemented / Unresolved — Insufficient Evidence | Nothing — clarified, not implemented |

---

## 10. What was deliberately not done

- No concurrency token, no `rowversion` column and no migration.
- No change to the print-sequence behaviour.
- No backup, restore or deployment tooling, and no new dependency introduced to build any.
- No LOINC code, UCUM code or invented mapping of any kind.
- No offline synchronisation subsystem, and no synchronisation abstraction left behind as a stub.
- No interpretation of the "double-key mechanism" beyond the mechanism that demonstrably exists.
