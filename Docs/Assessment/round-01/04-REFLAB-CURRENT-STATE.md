> **⚠ PARTLY SUPERSEDED — see revision-01/**
> Sections 5.1 (localisation), 7 (build and tooling) and 8 (deployment and operations) are reclassified by R1-01 and R1-02. In summary: the application is a SQL Server application and the LocalDB connection string is a runtime default, not a platform limitation (C-01); the bilingual requirement is known and scheduled, not newly discovered (C-06); and the deployment, configuration, backup and recovery items are Production Requirement — Pending (C-09, C-11). Sections 1 to 4 and 9 to 10 stand.
>
> The unmodified original text of this document follows below.

# 04 — RefLab Current-State Assessment

**Repository:** github.com/El-ogra/Ref-Lab · **branch** main · **commit assessed:** c61ed014ea07bf4394361dd1d0e34f0142aa3a4b
**Method:** read-only inspection of a clone of the repository at that commit. Files were read; nothing was
modified. **No build was run and no test was executed** — every count below is a static reading of source
text, and no claim is made that any test passes.
**Companion documents:** deliverable 03 records what was found wrong; this document records what exists.

---

## 1. The shape of the solution

| Layer | Project | Target framework | Files | Role |
|---|---|---|---:|---|
| Domain | RefLab.Domain | net8.0 | 70 .cs + 1 csproj | Entities, value objects, enums, rules, exceptions |
| Application | RefLab.Application | net8.0 | 129 .cs | 79 use cases, MediatR pipeline, DTOs, abstractions |
| Infrastructure | RefLab.Infrastructure | net8.0 | 29 .cs | EF Core 8, SQL Server, QuestPDF, PBKDF2, session, clock |
| Presentation | RefLab.Presentation | net8.0-windows10.0.17763.0 | 59 .cs + 26 .xaml | WPF views, view models, MVVM, themes, resources |
| Tests | 5 projects | net8.0 / net8.0-windows | 116 .cs | 724 test methods · 781 executable cases |

Solution: `RefLab.sln` with 9 projects and `src`/`tests` solution folders. Tracked files: **1,136**
(317 under `src/`, 121 under `tests/`).

Shared build settings, applied to all nine projects by `Directory.Build.props`: C# 12, .NET 8,
nullable enabled, implicit usings enabled, **warnings as errors**, .NET analyzers enabled, deterministic
builds, `CheckEolTargetFramework=false`, and `SatelliteResourceLanguages=en;ar`.

**The architectural contract is real, not aspirational.** The Domain layer has zero package references and
zero project references, enforced by the project file and by a guard test. The Application layer references
neither the persistence nor the presentation assembly and does not reference Infrastructure. Infrastructure
is wired from the composition root only. **25 architecture guard tests** enforce this — 3 domain, 4
application, 18 at the presentation boundary — and all 25 were confirmed to exist by name.

## 2. Domain layer — complete and well-built

**70 files, 7,343 lines, 90 public types: 72 classes, 16 enums, 2 structs/records, zero interfaces.**

| Aspect | Finding |
|---|---|
| Entities | **31 types.** Every one is a sealed class with a private parameterless constructor and a guarded `static Create` factory. There is no aggregate base class and no shared identity contract |
| Value objects | **9:** AgeBand, CriticalInterval, Money, OrderIdentifier, PatientId, Percentage, RatioResult, ReferenceInterval, ResultValue |
| Domain policies | **8** in `Rules/`, plus `ClinicalRuleCatalog` and `PasswordPolicy`: `ClinicalConstantResolver`, `ClinicalDerivationPolicy`, `CommissionCalculator`, `IdentifierAllocator`, `ReferenceRangeSelector`, `ResultClassificationPolicy`, `ProthrombinControlPoint` |
| Enums | **16**, including the result state machine (NotEntered → Entered → Reviewed → Printed → Delivered), the reference band kinds, the clinical rule status, the six printer roles, the 15 permissions |
| Exception hierarchy | **7** files of domain exceptions, plus rules-level exceptions |
| Domain events | **None.** There is no event mechanism at all |
| Repository interfaces | **None.** Persistence goes through `IAppDbContext` and `IUnitOfWork` in the Application layer. There is no repository contract to implement |

**Rules are enforced where they should be.** Guard clauses in the factories, preconditions in behaviour
methods, cross-aggregate computation delegated to `Rules/`. The clinically significant invariants are
implemented and guarded: a reviewed result is immutable; printing and hand-over require prior review; a
send-out must be dispatched before it can be settled; the urine-analysis test code is immutable; an
order identifier must be exactly 13 characters.

**Three findings the owner should know about** (detailed in deliverable 03, section D):

- The **Westgard 2 CV rule is registered only.** Confirmed at four independent levels: the domain type
  explicitly states it holds no evaluation logic, a repository-wide search finds no code computing any
  Westgard statistic, the two existing tests assert only the recorded status, and the repository's own gap
  register records it as *"registered only — no evaluation, no test"*. This is correctly recorded as an
  accepted decision and must not be described as implemented.
- **There is no aggregate that could host rule evaluation.** The layer models no control run, no control
  observation and no quality-control level. Implementing the rule would need a new aggregate and a service,
  plus promoting the catalogue entry — a substantial project, not a switch.
- The haematocrit derivation is implemented against a constant that the project's own evidence register says
  is **not** stored in the legacy table. This needs clinical confirmation.

## 3. Application layer — comprehensive, with one broken guard

**79 use cases across 14 feature areas** (52 commands, 27 queries), every one with a handler and a test
reference. The pipeline has four behaviours, in this order: **validation → authorisation → logging →
domain-exception translation**. This is a well-built CQRS layer.

| Area | Use cases | Area | Use cases |
|---|---:|---|---:|
| Catalogue | 12 | Patients | 9 |
| Results | 11 | Billing | 7 |
| Configuration | 6 | Identity | 6 |
| Reporting | 6 | SendOut | 5 |
| Derivation | 4 | Microbiology | 4 |
| Parties | 3 | Auditing | 2 |
| Statistics | 2 | Worksheets | 2 |

**All 79 use cases are referenced by a test**, and every feature area has at least one test file. This layer
has no coverage gap.

**Two use cases have no validator**: `GetClinicalRuleDefinitions` and `GetPhysiologicalConditions` — both
parameterless read-only queries.

**The drift guard is broken.** `scripts/generate_use_case_inventory.py` sets `EXPECTED_TOTAL = 78`; the
source yields **79**. The generator would exit 1. The generated inventory document was last regenerated two
commits ago and reports 74. Full detail in deliverable 03, section A1.

## 4. Infrastructure layer — sound, and deliberately conservative

| Piece | Finding |
|---|---|
| `RefLabDbContext` | **28 `DbSet` properties** — 28 mapped tables, one per aggregate of the laboratory |
| Configurations | **6 files** in `Persistence/Configurations/`, one per functional group, plus a shared value-object configuration helper |
| Migrations | **5**, in strict lineage: `InitialCreate` (the first 27 tables), `AddReportFooterAndLayoutText`, `AddReportBrandingAndSampleOrigin`, `AddReferenceRangePhysiologicalCondition`, `AddPhysiologicalConditionCatalogue` (adds table 28) |
| Converters | **7**: patient id, three string-list variants, permission collection (comma-separated), susceptibility list, printer-role map |
| Owned value objects | **6 aggregates** own value objects, each with a **name prefix** to prevent column collisions in the same table — a real trap that has been solved correctly |
| Reports | **QuestPDF 2026.9.1** — the modern replacement for the legacy hard-coded PDF printer driver |
| Security | **PBKDF2** password hashing, replacing the legacy clear-text password column |
| Session | A desktop session abstraction for the current operator |
| Configuration | **One environment variable**: `REFLAB_CONNECTION_STRING`, with a hard-coded LocalDB fallback. **No `appsettings.json` exists** |
| Migration safety | `DatabaseInitializer` is registered but **never resolved** — the schema is never applied automatically, and a guard test pins that |

**Deliberately and correctly absent:** no SMS gateway, no e-mail sender, no external result-sharing
integration anywhere in the source. The product constraint on prohibited external delivery is **fully
satisfied today**. The 15-member permission enum also documents, in its own XML comment, exactly why the
legacy operator table's 17 permission bits became 15 — the seventeenth governed digital delivery, which was
removed with SMS, and the sixteenth governed branch features, which the single-site decision removed.

## 5. Presentation layer — competent, and bilingual only in part

**14 views, 2 panels, 3 controls, 20 view models, 2 windows** (the shell and the sign-in window).

| Area | Surfaces |
|---|---|
| Views | Reception, PatientWork, TestCatalogue, CatalogueAdministration, LaboratorySettings, ReportSetup, Microbiology, Accounting, PartiesPricing, OperatorAdministration, SendOutQueue, Audit, Statistics, SignIn |
| Panels | Derivation, MethodSheet |
| Controls | PatientPanel, CataloguePanel, ResultsGrid |
| Resources | 2 string dictionaries, 2 themes, 1 converter file (4 converters) |

Navigation is a registered screen model with a locator, driven by view models, and covered by a presentation
boundary guard suite. Error presentation is centralised.

### 5.1 The bilingual gap — assessed in full

This is the most significant capability gap in the product and is covered in detail in deliverable 03
(section D1) and deliverable 07.

| Aspect | State |
|---|---|
| Arabic string coverage | 46 Arabic keys against 253 English keys, in **disjoint namespaces** — so the two dictionaries do not translate each other |
| Runtime language switch | **Does not exist.** No culture-switching call anywhere in the source |
| Right-to-left | **Hard-coded** per surface, not culture-driven. Twenty-five surfaces are unconditionally left-to-right; the one Arabic panel is right-to-left with its numeric fields reset |
| Fonts | An Arabic font family is declared in the theme |
| Governance | Arabic strings are correctly constrained to come from the verified label register, and the register is honoured |

**What is right:** the Arabic surface that exists is well-made, and the discipline around Arabic content is
exactly right — no invented strings, a controlled register, an explicit localisation boundary.

**What is missing:** everything that makes the product *bilingual* rather than *dual-surface*. The
requirement is that a user can switch languages; today a user cannot, because no switch exists.

### 5.2 Presentation test coverage

**17 of 20 view models have no test file.** All 12 view code-behinds, all 4 converters, `ViewModelBase`,
`ViewLocator` and the navigation contracts are never referenced by a test. There are **no UI-driving
tests** — the WPF layer is verified only by 18 static source-text contract tests that read the XAML as
text, which exist precisely because the build agent has no WPF runtime.

## 6. Tests

| Project | Files | Test methods | Executable cases |
|---|---:|---:|---:|
| RefLab.Domain.Tests | 43 | 306 | 341 |
| RefLab.Application.Tests | 42 | 287 | 296 |
| RefLab.Infrastructure.Tests | 9 | 61 | 65 |
| RefLab.Integration.Tests | 15 | 54 | 63 |
| RefLab.Presentation.Tests | 7 | 16 | 16 |
| **Total** | **116** | **724** | **781** |

Non-Presentation (runnable without Windows): **708 methods / 765 executable cases** — matching the handoff's
recorded figure of 781 total with 765 non-WPF and 16 WPF.

| Infrastructure | Finding |
|---|---|
| Database strategy | SQLite in-memory as the default; **real SQL Server** selected by the `REFLAB_TEST_CONNECTION_STRING` environment variable, deliberately distinct from the application's variable so a harness can never reach the laboratory database. The real-SQL-Server path creates a uniquely named database, applies the generated migration, and drops it on disposal |
| No containers | No Testcontainers, no Respawn, no in-memory EF provider. The tests use a real relational engine |
| MediatR testing | The Application tests build the **real** pipeline over fakes, so validation, authorisation, logging and exception translation all execute |
| Architecture guards | 25 tests, 42 executable cases, all present by name |
| Skipped tests | **None.** No test is skipped anywhere |

## 7. Build, tooling and CI

| Aspect | Finding |
|---|---|
| SDK | `global.json` pins 8.0.100 with `rollForward: latestMajor` |
| Package management | **No central package management.** Every version is inline in the nine project files |
| Notable packages | MediatR **12.5.0** (pinned below 13 for licence reasons) · FluentValidation 11.11.0 · EF Core 8.0.33 · QuestPDF 2026.9.1 · CommunityToolkit.Mvvm 8.4.2 · xUnit 2.9.3 |
| CI | **None.** No pipeline definition, no Docker, no build-agent definition anywhere in the repository |
| Code style | **No `.editorconfig`, no analyzer packages.** Style rules are encoded as runtime guard tests instead — a legitimate approach, but it means a rule is only enforced where a test exists |
| Knowledge-base tooling | `kb_build.py` (generates 8 index artefacts) and `kb_check.py` (10 validation categories, scope limited to `Docs/KB/**`) are well built — but the generator's guard constant is wrong, and the checker's scope excludes the README and the inventory document |
| Transformation scripts | Two PowerShell scripts that apply and roll back a packaged transformation, verifying SHA-256 before writing and backing up every affected file |

## 8. Deployment and operations

| Area | State |
|---|---|
| Installer / packaging | **None.** No MSI, MSIX, WiX, publish profile, or self-contained setting |
| Configuration | **One environment variable** plus a hard-coded LocalDB fallback. No configuration file |
| Central server | **Not specified anywhere.** `Docs/KB/OPERATIONS.md` covers build, test, run, migrations and tooling, and nothing else |
| Backup and restore | **Not specified.** No runbook of any kind |
| Recovery | **Not specified** |
| Multi-workstation LAN operation | **Not specified** |
| Security hardening | Not specified — no accounts policy, no network guidance, no service-account model |
| .NET 8 end of support | .NET 8 reached end of support on 10 November 2026; the warning is suppressed so the build stays green, and the project specification itself recommends moving to .NET 10 LTS (supported to 14 November 2028) once approved |

## 9. What is implemented, partial, or missing

| Classification | Contents |
|---|---|
| **Implemented and acceptable** | The four-layer architecture and its 25 guards · the domain model and its business rules · the 79 use cases with full test coverage · the 28-table persistence model with 5 migrations · permissions with 15 capabilities · PDF rendering and PBKDF2 hashing · the print audit · the audit trail · attendance · send-out and sample disposition · microbiology · billing, price lists, referring parties and commission · statistics and stock take · work sheets · the clinical derivations · the reference-range band selection · **the single-site decision, already executed** · **the prohibition on external result delivery, already satisfied** |
| **Implemented but requires correction** | The use-case drift guard constant · the generated inventory document · the README and the operations test table · the haematocrit constant against the evidence |
| **Implemented but requires confirmation** | The combined enter-result-and-issue-report workflow · the international-sensitivity-index formula |
| **Partially supported** | **Localisation** — an Arabic surface exists and is well governed, but there is no switch and no parity · **Reporting** — a report builder and a combined path exist, but the operator workflow is unconfirmed · **Printing** — six printer roles are configurable, but there is no device deployment guidance for a LAN |
| **Not implemented** | **Runtime language switching and full RTL** · **A cancellation concept** · **Optimistic concurrency** · **A quality-control / control-run aggregate** (so the Westgard rule cannot be evaluated) · **Backup, restore and recovery** · **A server and workstation deployment model** · **An installer or packaging pipeline** · **Continuous integration** · **A configuration file** |
| **Not applicable — excluded by product constraint** | SMS · e-mail result delivery · external result-sharing portals · branch management · branch reporting · branch configuration · cloud sharing · multi-site operation |
| **Requires an unresolved owner decision** | The failure-result representation · order cancellation and the history model · confirmation of the combined entry-and-issue workflow · the laboratory's Arabic sub-group names |

## 10. The honest summary

**RefLab is a well-architected, well-tested, genuinely modern application with a solid domain model, a
complete use-case surface, and a clean layering discipline that is enforced by automated guards rather than
by convention. It is a genuinely good foundation.**

Three things stand between it and a production-ready laboratory system, and all three are about **operating
the product**, not about the code:

1. **It is not bilingual.** It is dual-surface. The requirement is explicit, and this is the largest
   workstream.
2. **It cannot be operated as a multi-workstation LAN system.** There is no server model, no installer, no
   configuration file, no backup or restore, and no concurrency protection. The legacy product had a
   documented model for this; the new product has none.
3. **Its own self-checks do not pass, and its documentation contradicts itself in six places.** The code is
   the reference — but the reference and the documentation disagree, and a future implementer will be misled.
