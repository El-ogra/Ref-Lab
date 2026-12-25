# Ref Lab — Medical Laboratory Management System

نظام إدارة مختبرات طبي — إعادة بناء حديثة على أساس أدلة مستخرجة من نظامين
مرجعيين حقيقيين (`V-ROOT-1.00` و `V-CD-2019`).

> A modern re-implementation of the RealLab legacy laboratory information system,
> rebuilt from verified reverse-engineering evidence rather than from legacy code.

---

## 1. Target stack

Fixed by `IDEA.md` and not to be changed without explicit owner approval.

| Concern | Technology |
|---|---|
| Language | C# 12 |
| Framework | .NET 8 |
| Desktop UI | WPF (`net8.0-windows10.0.17763.0`) |
| Presentation pattern | MVVM |
| Architecture | Clean Architecture |
| Request handling | CQRS with MediatR |
| ORM | Entity Framework Core 8 |
| Database | Microsoft SQL Server |

---

## 2. Repository layout

```
Ref Lab/
├── RefLab.sln
├── Directory.Build.props        Shared build settings for every project
├── global.json                  Pinned SDK baseline
├── .gitignore
├── README.md
├── src/
│   ├── RefLab.Domain/           Entities, value objects, enums, domain rules
│   │   ├── ClinicalKnowledge/   Test catalogue, reference ranges, constants
│   │   ├── Identity/            Operators, permissions
│   │   ├── Patients/            Patients, orders, requested tests, history
│   │   ├── Billing/             Payments, referring parties, physicians, prices
│   │   ├── Auditing/            Print audit, delivery audit, attendance
│   │   ├── SendOut/             Send-out requests and sample dispositions
│   │   ├── Rules/               Policies, selectors, calculators
│   │   ├── ValueObjects/        Identifiers, money, measurements, intervals
│   │   ├── Enums/               Sex, classification, lifecycle states
│   │   └── Exceptions/          Domain exception hierarchy
│   ├── RefLab.Application/      CQRS commands/queries, MediatR handlers, DTOs
│   │   ├── Abstractions/        IAppDbContext, IUnitOfWork, ICurrentUser, IClock,
│   │   │                        IPdfExporter, IReportRenderer, IPasswordHasher,
│   │   │                        IPrintSequenceGenerator
│   │   ├── Behaviors/           Validation, authorization, logging, exception translation
│   │   ├── Common/              Paging, the application exception hierarchy, report models
│   │   ├── Features/            One folder per functional area, one file per use case
│   │   └── Validation/          FluentValidation validators
│   ├── RefLab.Infrastructure/   EF Core persistence, QuestPDF, PBKDF2 hashing, desktop session
│   │   ├── Persistence/         RefLabDbContext, fluent configuration, value converters
│   │   │   ├── Configurations/  One fluent configuration per aggregate
│   │   │   ├── Converters/      Value-object and collection conversions
│   │   │   └── Migrations/      The generated SQL Server migration
│   └── RefLab.Presentation/     WPF views and view models (MVVM)
├── Docs/
│   ├── KB/                        The AI knowledge base — start at Docs/KB/START-HERE.md
│   │   ├── START-HERE.md         The single entry point
│   │   ├── CONVENTIONS.md        The traps
│   │   ├── ARCHITECTURE.md       Layers, wiring, guards, recipes
│   │   ├── OPERATIONS.md         Build, test, run, migrations
│   │   ├── DOMAIN-RULES.md       The eight domain policies
│   │   ├── DATA-MODEL.md         The 31 tables
│   │   ├── features/             One file per functional area (14)
│   │   └── generated/             Machine-generated indexes — never hand-edited
│   ├── USE_CASE_INVENTORY.md    Generated from the source — 108 use cases
│   ├── RL-P3-Completion-Report.md
│   ├── RL-P4-Completion-Report.md
│   ├── CLINICAL-DISCREPANCIES.md     The clinical discrepancies that are carried forward unresolved
│   └── LOCAL_AGENT_IMPLEMENTATION_GUIDE.md
├── scripts/
│   ├── generate_use_case_inventory.py
│   ├── kb_build.py               Regenerates Docs/KB/generated from the source
│   └── kb_check.py               Validates the knowledge base against the source
└── tests/
    ├── RefLab.Domain.Tests/         Domain unit tests and architecture guards
    ├── RefLab.Application.Tests/    Application use-case tests and architecture guards
    ├── RefLab.Infrastructure.Tests/ Persistence integration tests, QuestPDF, hashing, session
    ├── RefLab.Integration.Tests/    End-to-end workflow, clinical safety, persistence mapping
    └── RefLab.Presentation.Tests/   View-model and navigation tests
```

**Status:** 108 / 108 use cases implemented, 108 / 108 with a validator,
103 / 108 covered by a test, 31 tables mapped, 0 build warnings.

1470 automated test cases pass on a non-Windows agent — 528 domain, 522 application,
257 infrastructure, 159 integration (3 skipped: SQL-Server-only cases) and 4 installer.
The Presentation test project requires the Windows desktop runtime and is **not**
executed by that agent; it is listed in the test report rather than counted as passing.

> The earlier "74 / 74 … 741 tests" figures were measured at commit `f4daec94…`,
> two commits back, and are kept here only as the history of the project. The
> drift guard that produced the inventory was repaired at the same time: the
> constant in `scripts/generate_use_case_inventory.py` had been raised from 74 to
> 78 while five use cases were added, so it was one short of the 79 the source
> actually contains, and the inventory generator could not pass.

> The earlier figure of "70 / 70 … 535 tests" was the Phase 4 baseline of the
> three test projects that existed then. The count was corrected on 2026-11-14
> when the use-case drift guard was repaired and the Application layer was found
> to define three further use cases. See `Docs/KB/history/PHASES.md` §5.

**The laboratory is a single-site installation.** The legacy `Labbranch` table,
the branch column of the operator table, the branch digit at position 9 of the
13-character order identifier and the multi-branch stock-take were all removed
by owner decision in Phase 4. The order identifier keeps its 13-character
layout, but position 9 now belongs to the middle segment.

## 2b. Domain layer — Phase 2 delivery

The Domain layer carries **zero package references and zero project references**.
It is a pure business model. Its content is derived from the verified legacy
schema rather than invented:

| Folder | Legacy source |
|---|---|
| `ClinicalKnowledge/` | `testtable` (38 cols), `normalrange` (18 cols), `constanttable`, `subgrouptable`, `testunits`, `converts`, `abbreviations` |
| `Identity/` | `patients` — the **operator** table (33 cols) |
| `Patients/` | `patientinfo` (39 cols), `patienttest` (46 cols), `history` (25 cols) |
| `Billing/` | `Gehats` (21 cols), `payment` (10 cols), `pricelist`, `mowzaf` |
| `Auditing/` | `printuser`/`printdate`/`printnum`, `SMSSender`, `loger` |
| `SendOut/` | `patienttest.sentout`/`send`/`otherlabname`, microbiology sample tables |

**Every domain decision is traceable to a documented legacy artefact.** Where
the legacy behaviour is not established, the domain says so in an XML
documentation comment rather than inventing a rule.

---

## 2c. Persistence layer — Phase 4 delivery

`RefLab.Infrastructure` implements the two Application abstractions that
describe the store, over a single Entity Framework Core context.

| Abstraction | Implementation | Contract |
|---|---|---|
| `IAppDbContext` | `RefLabDbContext` | `IQueryable<T>` only — the Application layer never sees a `DbSet<T>` |
| `IUnitOfWork` | `RefLabDbContext` | The same scoped instance as the query side, so a handler sees one consistent snapshot |

| Piece | Content |
|---|---|
| `RefLabDbContext` | 31 tables mapped, one per aggregate of the laboratory |
| `Persistence/Configurations/` | One fluent configuration per aggregate; value objects are mapped with `OwnsOne` |
| `Persistence/Converters/` | The `PatientId`, permission, printer and collection conversions |
| `Persistence/Migrations/` | `InitialCreate` — the SQL Server migration that creates the whole schema |
| `DatabaseInitializer` | Applies the pending migrations |
| `AddPersistenceLayer` | Registers the context, `IAppDbContext`, `IUnitOfWork` and the initialiser |

**Applying the schema to an installation is owner-gated.** The migration is
generated and reviewed; it is never applied automatically, and an existing
migration is never modified.

---

## 2d. Clinical catalogue — the content the laboratory works from

The catalogue is **data, not code**, and it now travels with the application as an embedded resource.

| Piece | Where | Content |
|---|---|---|
| The catalogue itself | src/RefLab.Infrastructure/Persistence/Seeding/SeedData/clinical-catalogue.json | 48 clinical sub-groups · 503 tests · 1,147 reference ranges · 70 units · 167 conversion factors · 650 abbreviations · 2 groups of clinical constants |
| The loader | src/RefLab.Infrastructure/Persistence/Seeding/ClinicalCatalogueSeed.cs | Reads the embedded resource |
| The seeder | src/RefLab.Infrastructure/Persistence/Seeding/ClinicalCatalogueSeeder.cs | Writes it, idempotently, with a dry run and a reconciliation report |
| The measurements behind it | Docs/KB/legacy/evidence/REFERENCE_CATALOGUE_FACTS.md | Every count, distribution and the contradictions that remain |

**Three properties the seeder guarantees.**

1. **It never invents.** A row that cannot be carried faithfully is **rejected, counted and reported** —
   never silently dropped and never silently altered. The reference catalogue's own gaps (106 empty
   catalogue slots, 5 reference ranges that name no test, 23 unit names with no unit row, 10
   condition-marked ranges with no condition code) all reach the report.
2. **It is idempotent.** A row whose key is already present is left alone, so an interrupted run can be
   repeated without duplicating anything and without overwriting what the laboratory has changed.
3. **It is gated.** Like applying a migration, seeding is an owner operation. The application never calls
   it at start-up; the owner runs it and reads the reconciliation report it produces.

**What the seeder deliberately does not do.** It does not supply an Arabic name for anything the
laboratory has not supplied: all 48 sub-groups and 497 of the 503 tests carry **no Arabic name** in the
reference catalogue, and inventing one would put a wrong clinical label on a request form and a printed
report. The report says so.

**One contradiction it surfaces rather than hides.** The CBC constant group slot 1 carries the value 0,
while the clinical rule catalogue in the domain states that the haematocrit factor is 3.3 and that it is
stored in that slot. The shipped value is seeded as shipped, and the report asks the laboratory to confirm
the factor before the haematocrit derivation is relied upon.

## 3. Dependency rule

```
Presentation ──▶ Application ──▶ Domain ◀── Infrastructure
        └──────────── Composition Root only ────────────┘
```

| Rule | Enforcement |
|---|---|
| The Domain layer has **no** package references | `DomainLayerBoundaryTests` |
| The Application layer references no persistence or WPF assembly | `ApplicationLayerBoundaryTests` |
| The Application layer does not reference the Infrastructure layer | `ApplicationLayerBoundaryTests` |

The `Infrastructure` layer is wired to the rest of the solution from the
composition root only. It never leaks upward.

| Rule | Enforcement |
|---|---|
| The Domain layer has **no** package references | `Domain_references_only_the_base_class_library` |
| The Domain layer has **no** project references | `RefLab.Domain.csproj` |
| The Application layer references no persistence or WPF assembly | `Application_does_not_reference_persistence_or_presentation_frameworks` |
| The Application layer does not reference the Infrastructure layer | `Application_does_not_reference_the_infrastructure_layer` |

---

## 4. Prerequisites

| Requirement | Version |
|---|---|
| Windows | 10 (build 1809 or later) |
| Visual Studio | 2022 (17.11 or later) with the **.NET desktop development** workload |
| .NET SDK | 8.0.100 or later (`global.json` permits any newer major) |
| SQL Server | 2019 or later — required from Phase 4 onward |
| `dotnet-ef` | 8.0.x — `dotnet tool install --global dotnet-ef --version 8.*` |

---

## 5. Build and test

From the repository root:

```powershell
dotnet restore RefLab.sln
dotnet build   RefLab.sln -c Debug
dotnet build   RefLab.sln -c Release
dotnet test    RefLab.sln -c Release
```

Or from Visual Studio 2022: open `RefLab.sln`, select the `Debug|Any CPU`
configuration, and build.

---

## 6. Approved design decisions

| ID | Decision | Rationale |
|---|---|---|
| **Q1** | A unified `OrderTestResult` table paired with `TestDefinition` replaces the 51 legacy profile tables. | Removes the legacy structural bloat while preserving the clinical data. |
| **Q2** | Only security vulnerabilities and data-integrity flaws are fixed. All other business logic, workflows and clinical behaviour is matched exactly to the legacy system. | Preserves verified behaviour while closing real defects. |
| **Q3** | `MediatR` is pinned to the **12.x** line (MIT). | MediatR 13 and later require a commercial licence. |
| **Q4** | The legacy PDF path (a hard-coded `Bullzip PDF Printer` device name) is replaced, never reproduced. | It was a third-party driver dependency, not vendor code. |
| **Q5** | The Domain layer carries no package reference and no project reference. | The business model must be testable without any framework. |
| **Q6** | Monetary amounts use `decimal`; the legacy system used `Double`. | Binary floating point cannot represent decimal currency exactly. A data-integrity correction. |
| **Q7** | The reference range is banded by sex and age, and the selection among overlapping bands is resolved deterministically. | The legacy selection rule was never established. |

---

## 7. Governance

- The Domain layer carries no package references. A reviewer finding one must
  reject the change.
- Business rules live in the Domain layer only and are never duplicated.
- Arabic user-interface labels come from `ui-labels-verified.md`. New Arabic
  strings must be documented there or explicitly approved; they are never
  invented.
- Database schema changes require explicit owner approval and are never applied
  automatically. Existing migrations are never modified.
- The reference system at `F:\REAL_LAB_COPY` is strictly read-only and is never
  executed.

---

## 8. Known issue — .NET 8 end of support

**.NET 8 reaches end of support on 10 November 2026.** `IDEA.md` mandates .NET 8,
so the `NETSDK1138` end-of-life warning is suppressed in `Directory.Build.props`
via `CheckEolTargetFramework=false` in order to keep the build green while the
framework-version decision rests with the project owner.

**.NET 10 (LTS)** is supported until 14 November 2028 and is the recommended
target once approved. Removing the suppression and retargeting is a contained
change.

---

## 9. Project documentation

### Start here

| Document | Content |
|---|---|
| **`Docs/KB/START-HERE.md`** | **The entry point for any AI agent or new developer** — the four layers, the fourteen functional areas, and the task-to-document routing table |
| `Docs/KB/CONVENTIONS.md` | The traps: the `Application` name collision, `Docs` casing, migration rules, permissions |
| `Docs/KB/ARCHITECTURE.md` | Layers, the composition root, the request pipeline, the twenty-five architecture guards, recipes for adding a use case, a screen or a table |
| `Docs/KB/OPERATIONS.md` | Build, test, run, migrations, the knowledge-base tooling |
| `Docs/KB/DOMAIN-RULES.md` | The eight domain policies, with their formulas and their legacy provenance |
| `Docs/KB/DATA-MODEL.md` | The 31 tables, the relationships, the owned value objects and the migration lineage |
| `Docs/KB/features/*.md` | One file per functional area — 14 files |
| `Docs/KB/generated/*.csv` | Machine-generated indexes of files, symbols, use cases, tables, screens and dependencies |

Keep the knowledge base honest:

```powershell
python scripts/kb_build.py    # regenerate the indexes from the source
python scripts/kb_check.py    # fail if any index is stale or any link is broken
```

### Verification of the current delivery

| Document | Content |
|---|---|
| `IMPLEMENTATION_SUMMARY.md` | What the safety, integrity and delivery-verification phase changed, and why |
| `Docs/Verification/EVIDENCE_AND_VERIFICATION_INDEX.md` | The evidence behind every claim of that phase, gate by gate |
| `Docs/Verification/TEST_AND_BUILD_REPORT.md` | Every validation gate, its exact command, its environment and its result |
| `Docs/Verification/TESTS_NOT_EXECUTED.md` | The tests that were **not** executed, and what is therefore unverified |
| `Docs/Verification/OWNER_DECISIONS_AND_UNRESOLVED_ISSUES.md` | What still needs the owner's authority, and what the phase closed |
| `Docs/Verification/REMAINING_CLINICAL_CONFIRMATIONS.md` | The clinical confirmations that remain open, item by item |
| `Docs/Verification/CATALOGUE_SEEDING_RECONCILIATION.md` | The catalogue accounting, in terms a laboratory owner can read |
| `Docs/Verification/ARCHIVE_INTEGRATION_RECORD.md` | What was received in the supplied archives, and how the archive-integrity discrepancy was resolved |
| `Docs/Verification/ENGINEERING_FINDINGS_RECORD.md` | The six additional engineering findings, and the "double-key mechanism" clarified |

### Specification and evidence

| Document | Content |
|---|---|
| `IDEA.md` | Authoritative project specification |
| `ui-labels-verified.md` | Verified Arabic user-interface labels |
| `RL-P0-RPT-001` — Phase 0 Discovery Report | Input verification, architectural assessment, roadmap |
| `RL-P4-Completion-Report.md` — Phase 4 Completion Report | Branch removal, the persistence layer, the schema and the migration |
| `Docs/KB/history/PHASES.md` | Phase-by-phase index, owner decisions, known gaps |

### Legacy evidence — describes the *old* systems, not this one

| Document | Content |
|---|---|
| `Data_Model_and_Workflow_Entities_V2.md` | Verified legacy data model (40 entities, 19 observed relationships) |
| `Business_Rules_V2.md` | 45 verified legacy business rules |
| `Functional_Specification_V2.md` | 48 legacy functions and 7 workflows |
| `Functionality_Requirements_Matrix_V2.md` | 48 functions mapped to 72 requirements |
| `Database documentation.md` | The legacy `Patients.mdb` (103 tables) |
| `Documenting the Executable File.md` | The legacy `real lab system.exe` (VB6) |
| `ReferenceIndex/` | An index of the legacy evidence archives — **not** an index of the code (see `ReferenceIndex/README.md`) |
