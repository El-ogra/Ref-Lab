# RefLab — Phase 3 Completion Record

**Document type:** Phase completion record, delivered with the archive.
**Phase:** Phase 3 — Persistence foundations: concurrency, atomic sequences and schema convergence.
**Baseline:** the archive `RefLab_v01.zip` (Phase 2), which was built on `RefLab_v0.zip` (Phase 1), which was built from the repository commit `e9b996add357019ba50ab3f407d8159c2a22b041`.
**Delivered archive:** `RefLab_v02.zip`.
**Completion date:** 2026-12-10.
**Handoff mode:** Mode B — a new agent in a new conversation, given `RefLab_v01.zip`.
**Owner decisions applied:** DEC-21.11 = **OPT-A** and DEC-21.12 = **OPT-C** (carried from Phase 1), DEC-21.10 = **OPT-B** (carried from Phase 2), and DEC-21.5 = **OPT-A** (approved by the owner on 2026-12-10: an accession number is unique, always). **No other option was taken and no other decision was preselected.**

---

## 1. What this phase changed, in one paragraph

Phase 3 is the only phase of the programme that changes the schema. It gave the laboratory three things it did not have: a **database-backed series** for the report numbers and the receipt numbers, so that two workstations of the same laboratory no longer hand out the same number; a **concurrency token** on the patient, the order and the test, so that a stale write is refused instead of silently winning; and **unique indexes** over the receipt number, the price-list logical key, the accession number and the barcode, each in a migration of its own and each gated by a reconciliation report the owner runs first. It also mapped the **operator identity** that Phases 1 and 2 deliberately left out of the model, so that the audit trail carries a stable identifier beside the readable name.

---

## 2. Task-by-task completion

| Task | Title | Status | Completion evidence |
|---|---|---|---|
| **P3-01** | Add a concurrency token to the concurrently edited aggregates | **Complete** | A `ConcurrencyToken` shadow property, configured `.IsConcurrencyToken()`, on `Patients`, `PatientOrders` and `OrderTests`. The context sets a fresh value on every write and translates the Entity Framework Core conflict into the product's own `ConcurrencyException`, which the presentation layer already maps to "modified by another user". **The token is deliberately not a SQL Server row-version**: the integration suite runs on SQLite, where Entity Framework Core has no row-version, so a row-version would make the behaviour verifiable in no environment except production. The semantics are identical — the database refuses the stale write. The deviation from the roadmap's wording is recorded in §7. |
| **P3-02** | Make the report sequence a single database-backed series | **Complete** | The counter is no longer in the memory of one process. A new `LaboratorySequences` table holds one row per series with the last value handed out and the origin it started from. The allocation is a compare-and-swap — the row is updated only when it still carries the value the caller read — so two callers cannot take the same number, and the reservation is committed with the document that carries it, in one transaction. The origin comes from `LaboratorySettings.ReportSequenceStart`. |
| **P3-03** | Make the payment number unique and the identifiers safe | **Complete** | The receipt number is allocated from the same persisted series, atomically. The unique index on `Payments.Number` and the unique index on `PriceLists(TestSimpleName, PriceListName)` are each in a migration of their own. The three identifier allocations that Entity Framework Core could not translate — `ManageUnitsAndConversions`, `CreateReferenceRange`, `CreatePhysiologicalCondition` — now use the translatable form that Phase 1 established for the operator identifier. The reconciliation report of each index is delivered in `scripts/reconciliation/`. |
| **P3-04** | Consolidate the remaining schema changes into one migration set | **Complete** | The operator identifiers of the audit trail are mapped (`Payments.OperatorId` and `OperatorName`, the five identifiers of `OrderTests`, and `PatientOrders.CreatedByOperatorId`); the laboratory's own identity and appearance are mapped on `LaboratorySettings`; and the `TestComments` table is created. The rows that existed before the migration carry a null identifier and the name `unknown`, and the migration records that it did so. |
| **P3-05** | Protect the accession number and the barcode, and establish the rounding evidence | **Complete** | The owner decided DEC-21.5 = OPT-A on 2026-12-10, so the accession number is unique, always; the index is created over the rows that carry one, because a unique index over a nullable column admits only one absent value in SQL Server. The barcode is protected the same way. The rounding and scale evidence is delivered as `Docs/Rounding_And_Scale_Evidence_EN.md`, with the observation recorded in the test suite and the commands the owner runs against SQL Server. |

---

## 3. The migration set

| # | File | What it does |
|---|---|---|
| 1 | `20261210125519_AddPersistenceFoundations.cs` (+ `Designer`) | The concurrency token on `Patients`, `PatientOrders` and `OrderTests`; the operator identifiers of the audit trail on `Payments`, `OrderTests` and `PatientOrders`; the laboratory's identity and appearance columns on `LaboratorySettings`; the new `TestComments` table. It seeds the two series and records the backfill of the audit trail as `unknown`. |
| 2 | `20261210125603_AddUniqueIndexOnPaymentsNumber.cs` (+ `Designer`) | The unique index over the receipt number. Gated by `R01_Payments_Number_Duplicates.sql`. |
| 3 | `20261210125639_AddUniqueIndexOnPriceListsLogicalKey.cs` (+ `Designer`) | The unique index over the price-list logical key. Gated by `R03_PriceLists_Logical_Key_Duplicates.sql`. |
| 4 | `20261210125644_AddUniqueIndexOnPatientOrdersLegacyIdentifier.cs` (+ `Designer`) | The unique index over the accession number, over the rows that carry one. Gated by `R04_PatientOrders_LegacyIdentifier_Duplicates.sql`. |
| 5 | `20261210125649_AddUniqueIndexOnPatientOrdersBarcode.cs` (+ `Designer`) | The unique index over the barcode, over the rows that carry one. Gated by `R05_PatientOrders_Barcode_Duplicates.sql`. |

**Schema summary.** Three new columns on `Patients`, `PatientOrders` and `OrderTests` (`ConcurrencyToken`, `uniqueidentifier`); two on `Payments` (`OperatorId int NULL`, `OperatorName nvarchar(128) NULL`); five on `OrderTests` and one on `PatientOrders` (`int NULL` operator identifiers); seven on `LaboratorySettings` (the laboratory's name, strapline, Arabic name, contact line, header colour, footer colour and flag-rendering mode); one new table `LaboratorySequences` (the kind, the last value and the origin, keyed by the kind); one new table `TestComments` (the comment, keyed by the test code); and five unique indexes, of which three are declared by the model and two are created by the migration as filtered indexes over the rows that carry a value.

**Backfill.** The rows that existed before the first migration carry a **null** operator identifier and the name `unknown`. A null identifier means "never recorded" and is never invented; the name `unknown` is the same fallback the product writes when it cannot attribute an action. **A backfilled row is therefore read as unattributed, and never as the work of an operator.** The migration that performs the backfill says so in its own comment.

**No migration was applied, executed or run against any database.** Not `dotnet ef database update`, not `Database.Migrate()`, not one line of migration SQL. The migration artefacts are generated for the owner to review and apply.

---

## 4. Test execution summary

Every suite is reported in exactly one of the four categories of the delivery protocol.

| Suite | Category | Result |
|---|---|---|
| `RefLab.Domain.Tests` | **Passed** | 446 passed, 0 failed |
| `RefLab.Application.Tests` | **Passed** | 445 passed, 0 failed |
 `RefLab.Infrastructure.Tests` | **Passed** | 122 passed, 0 failed |
| `RefLab.Integration.Tests` | **Passed** | 125 passed, 0 failed, **3 skipped** — the three facts that need a provider that compares a `datetimeoffset` column and sums a `decimal` column, marked `[SqlServerFact]`, so that they report their reason against the harness instead of passing vacuously |
| `RefLab.Presentation.Tests` | **Not executed — environment limitation** | The project targets `net8.0-windows10.0.17763.0` and needs the `Microsoft.WindowsDesktop.App` runtime, which does not exist on Debian; the test host aborts with `You must install or update .NET to run this application`. **Every test was preserved**: none was deleted, disabled, weakened or rewritten. The suite carries 82 test attributes. |

**Total executed:** **1,138 passed, 0 failed, 3 skipped.** The Phase 2 delivery was 1,126 passed, 0 failed, 3 skipped.

**Commands**

```
dotnet build RefLab.sln -c Release
DOTNET_ROLL_FORWARD=LatestMajor dotnet test RefLab.sln -c Release --no-build
python3 scripts/check_dict_parity.py
```

**The build environment.** The build agent has the .NET 9 SDK only; the repository pins 8.0.428 in `global.json`. The working copy therefore relaxed the pin to build and test, and **the delivered archive carries the baseline pin unchanged** — the relaxation is an environment fact and not a change to the product. `DOTNET_ROLL_FORWARD=LatestMajor` lets the `net8.0` test host run on the .NET 9 runtime. The `dotnet-ef` tool is **not** present in the repository as a local tool and must be installed explicitly (`dotnet tool install --global dotnet-ef --version 8.*`).

---

## 5. What was added, and where

| File | Purpose |
|---|---|
| `src/RefLab.Domain/Configuration/LaboratorySequence.cs` | The persisted series: its kind, the last value handed out and the origin. |
| `src/RefLab.Domain/ClinicalKnowledge/TestComment.cs` | The comment the laboratory registers once against an analyte. |
| `src/RefLab.Infrastructure/Persistence/DatabaseSequenceAllocator.cs` | The atomic compare-and-swap allocation of a number from a series. |
| `src/RefLab.Infrastructure/Billing/DatabasePaymentNumberAllocator.cs` | The Phase 3 implementation of `IPaymentNumberAllocator`; the Phase 1 seam was built for exactly this. |
| `src/RefLab.Infrastructure/Reports/PrintSequenceGenerator.cs` | The report sequence, now allocated from the database. |
| `scripts/reconciliation/R01…R05*.sql` and `scripts/reconciliation/README.md` | The five reconciliation reports and how the owner runs them. |
| `Docs/Rounding_And_Scale_Evidence_EN.md` | The rounding and scale evidence the Phase 6 rules are written from. |
| `tests/RefLab.Integration.Tests/Persistence/ConcurrencyAndSequenceTests.cs` | The two-workstation behaviour: the refused stale write and the two shared series. |
| `tests/RefLab.Integration.Tests/Persistence/ReconciliationScriptTests.cs` | The five reports, proved by running them. |
| `tests/RefLab.Integration.Tests/Persistence/RoundingAndScaleTests.cs` | The observation of the harness, marked `[SqliteFact]`. |
| `tests/RefLab.Integration.Tests/Integration/SqliteFactAttribute.cs` | The attribute that reports a harness observation as skipped against SQL Server. |

---

## 6. The reconciliation reports, and the two owner decisions they depend on

Each unique index is created in a migration of its own, so that it is applied only after its own report is empty. The reports read; they never delete and never rewrite a row, and **the agent did not touch the data of the laboratory**.

| Report | The index it gates | The owner must do this first |
|---|---|---|
| R01 | `Payments.Number` | Resolve every receipt number that is taken twice. |
| R02 | `Operators.Name` (already in the schema) | Confirm that no two operators share a name. |
| R03 | `PriceLists(TestSimpleName, PriceListName)` | Decide which price of a repeated analyte the laboratory charges. |
| R04 | `PatientOrders.LegacyIdentifier` | Resolve every accession number that is taken twice. DEC-21.5 = OPT-A: the number is unique, always. |
| R05 | `PatientOrders.Barcode` | Resolve every barcode that is claimed twice. |

**Two notes on the nullable keys.** The accession number and the barcode are nullable, and SQL Server admits only one absent value in a unique index; the two indexes are therefore **filtered over the rows that carry a value**, and the reports list the absent rows as a group of their own so that the owner sees how many there are. That group does not block the index. The owner resolves the duplicates out of band and runs the report again until it is empty.

---

## 7. Deviations, limitations and what remains outstanding

| # | Item | Kind | Handling |
|---|---|---|---|
| 1 | The concurrency token is a managed column, not a SQL Server row-version | **Approved-scope deviation** | The integration suite runs on SQLite, where Entity Framework Core does not support a row-version; a row-version token would make the behaviour verifiable in no environment except production. The semantics are the same, and the token is proved by the integration test. The deviation is recorded in the model itself. |
| 2 | A change confined to an **owned value object** — the price of a test — is not yet detected as a conflict | **Known limitation** | A change to an owned value does not mark the row that carries it as changed, and the token of that row therefore does not take part in the update. The limitation is pinned by a test of its own, so that it is visible rather than assumed, and the rows that carry such values are marked as changed by the context where the owning row can be found. |
| 3 | Two allocations running **at the same instant** are not proved | **Verification limitation** | The SQLite harness of the build agent shares one connection between its contexts and cannot run two transactions over it at once. The series is proved to be **one series across contexts**, and the compare-and-swap is atomic by construction. The simultaneous case is proved against SQL Server and is reported as outstanding. |
| 4 | The rounding and the scale of a monetary amount are **not established against SQL Server** | **Verification limitation, owner action** | No SQL Server instance is reachable from the build agent. The evidence note gives the exact commands, which read only, and the owner runs them. The Phase 6 rounding rules are written from that result and not from the harness. |
| 5 | The **simultaneous** duplicate rejection of the unique indexes is not proved against SQL Server | **Verification limitation** | Two of the five indexes are created by the migration as filtered SQL Server indexes, and the harness cannot execute them. The three that the model declares are proved by the schema itself, and the reports are proved by running them. |
| 6 | The **operator name** index was already part of the schema | Informational | No migration is created for it; R02 is the check that it holds. |

---

## 8. The permanent guards

- **The screen-wiring, command-reachability and operation-reachability guards** of Phase 1 and Phase 2 are green and were not weakened.
- **The dictionary parity script** reports the two dictionaries in step.
- **The migration chain is asserted** by name and by shape: eleven additive migrations, the baseline first, every one of them adding and none of them rewriting what the baseline created. The tests that pin the chain were updated as the procedure of §13.4 of the roadmap requires, and the count of the tables of the schema was updated from 31 to 33.
- **The four binding product exclusions** are untouched: no SMS, no branch, no analyzer and no external sharing was introduced, and no dependency that would reintroduce one was added.

---

## 9. What the next phase inherits

- The schema of Phase 3 is applied by the owner, in the order of §3, each migration after the report of its own index is empty.
- The laboratory now has one series for its report numbers and one for its receipt numbers, and a stale write is refused.
- The **audit trail carries the operator's identifier beside the operator's name**, so the Phase 4 work on the account and the commission builds on a trail that identifies its author.
- The **owner decisions still open** are unchanged: the internal window password, the four commercial controls, the statistics chart presentation, the report-template scope, the printed unit, the INR formula and the haematocrit constant, the age-normalisation rule and the .NET target. **None of them is a Phase 4 blocker**, and none was preselected.

**Next phase:** Phase 4 — Build the commercial chain. **Next archive:** `RefLab_v03.zip`.
