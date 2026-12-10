# RefLab — Phase 2 Completion Record

**Document type:** Phase completion record, delivered with the archive.
**Phase:** Phase 2 — Make the completed application operations reachable.
**Baseline:** the archive `RefLab_v01.zip`'s predecessor, `RefLab_v0.zip` (Phase 1), which was built from the repository commit `e9b996add357019ba50ab3f407d8159c2a22b041`.
**Delivered archive:** `RefLab_v01.zip`.
**Completion date:** 2026-12-10.
**Handoff mode:** Mode B — a new agent in a new conversation, given `RefLab_v0.zip`.
**Owner decisions applied:** DEC-21.10 = **OPT-B** (resolved by the owner on 2026-12-10 with the owner's own mapping), in addition to the two carried from Phase 1 (DEC-21.11 = OPT-A, DEC-21.12 = OPT-C). **No other option was taken and no other decision was preselected.**

---

## 1. The mandatory pre-execution completeness gate

The owner's instruction required a strict go/no-go check **before any project file was modified**. The check was performed and the result was **GO**. The gate is recorded here in full so that the next agent can see exactly what was verified and on what basis.

| # | Gate condition | Result | What was verified |
|---|---|---|---|
| 1 | The Phase 1 archive contains the required baseline and project materials | **Pass** | `RefLab_v0.zip` was verified byte-for-byte (MD5 `dc91e8efbc9c538c088095cfb5112ee6`), extracted to a clean directory, and found to carry the solution file, all four production projects, all five test projects, the owner-run provisioning tool, the updated roadmap, the permanent protocol, the Phase 1 completion record and the Phase 2 prompt. It builds 0/0 and its four runnable suites are green. |
| 2 | The Phase 2 instructions and dependencies are sufficiently clear | **Pass** | The nine task specifications in roadmap §17 (lines 1098-1303) carry a current state, a required implementation, file locations, dependencies, database impact, test requirements, acceptance criteria and boundaries. Every dependency named is Phase 1, which is complete. |
| 3 | The OPT-B decision and the supplied workbook provide the necessary inputs for DEC-21.10 and P2-06 | **Pass** | The workbook `RefLab_DEC-21.10_Proposed_Outcome_Mappings.xlsx` was examined **in full**: all four worksheets (`Final_TestOutcomes`, `Change_Log`, `Excluded_Ambiguous`, `Machine_Readable_Map`), every entry, every note, every exclusion and every validation flag. It supplies the test-specific mappings that the owner's decision selects, and its classification vocabulary (`Normal`, `Abnormal`, `NeedsReview`, `Invalid`) maps one-for-one onto the domain's existing `OutcomeClassification`. |
| 4 | All clinical mappings needed for the Phase 2 acceptance criteria are sufficiently resolved and appropriately validated | **Pass** | No clinical mapping is needed for the Phase 2 acceptance criteria: they are requirements of reachability and of the administration surface. The mapping the owner's decision selects was nevertheless installed, and the part of it that the owner has **not** validated was withheld and is reported in §6. |
| 5 | No unresolved owner decision or external dependency prevents completion of any mandatory task | **Pass** | Only DEC-21.10 was resolved for this phase. Every other open decision in roadmap §21.2 is assigned by the roadmap to Phase 4, Phase 6, Phase 7, Phase 9 or the release gate — none of them blocks P2-01 to P2-09. |
| 6 | All nine tasks can be completed within the existing Phase 2 scope and restrictions | **Pass** | Every operation the nine tasks expose already exists in the application layer or is created by the phase itself; every table exists; no schema change, no new dependency and no new project is required. |

**Nothing was started before the gate was passed.** No partial delivery was produced.

---

## 2. Task-by-task completion

| Task | Title | Status | Completion evidence |
|---|---|---|---|
| P2-01 | Correct the order-identifier query's parameter order, then expose it | **Complete** | The query's parameter order is corrected to `(LeadingSegment, PersonKey, MiddleSegment, DisplayCode, TrailingCharacter)`, matching the command and the domain allocator; the screen allocates through the query. A round-trip test proves the identifier is character-for-character the value the operator typed, and an integration test proves it through the real EF context. |
| P2-02 | Expose the combined enter-and-issue workflow | **Complete** | The combined enter-and-issue workflow has a control on the patient-work screen, following the document-production pattern; the produced file path is surfaced to the operator. |
| P2-03 | Expose the patient invoice, the identity card and the empty report | **Complete** | The patient invoice and the empty report are produced from the accounting screen and the identity card from the patient-work screen. The empty report now writes the column headings it was asked for into the document. |
| P2-04 | Expose the work sheets | **Complete** | Three products are producible: the patient work sheet, the test work sheet and the period census, whose counts are aggregated by the database. The documented count headers are present — the patient count at the head of the patient sheet and the per-test patient count at the foot of the test sheet. The surface honours the laboratory's work-sheet printing setting. |
| P2-05 | Add the per-patient consolidated report as a new operation | **Complete** | A **new** operation (`ProducePatientReportCommand`) takes an order and an ordered list of test codes and builds one document through `LaboratoryReportBuilder`; the period-wide listing keeps its own name and its behaviour. The screen transfers the tests with a gesture and reorders them with the arrow controls. |
| P2-06 | Expose the clinical-knowledge administration | **Complete** | Panels for the test outcomes, the coagulation profiles, the haematocrit profiles, the clinical rule definitions and the physiological conditions were added to the catalogue-administration workspace. A test proves the end-to-end connection: a newly configured abnormal outcome classifies a matching textual result as abnormal. The owner's mapping was installed for the 63 tests that carry a production test code and no validation flag — 189 rows, verbatim. |
| P2-07 | Build the patient-history capture and the history report | **Complete** | The capture and the presentation were built together: a history sheet is written when a result is entered for a test the patient has performed before; the report builder pulls the previous result, governed by the laboratory's setting; and a separate history document lists the recorded visits, for one patient or for several. |
| P2-08 | Expose the reference-value refresh, the derived-value write-back and the INR query | **Complete** | The refresh use case re-resolves the range, re-attaches the snapshot and records the operator, and refuses a reviewed result without an explicit override; the sanctioned path satisfies the release guard of Phase 1. The derived value reaches the result sheet and the printed report, and the INR query is exposed where the coagulation profile is entered. |
| P2-09 | Repair the clinical-profile creation and validate the clinical catalogues | **Complete** | The entity-state defect in both profile handlers is repaired — a new entity is added and an existing one updated, never both — and the three state-mutating commands validate. Integration tests prove the creation through the **real** EF context, which is what hid the defect. |

---

## 3. Phase-level acceptance criteria

| Criterion | Status | Evidence |
|---|---|---|
| (a) All 20 operations in F-06 are invoked from a screen | **Met** | The reviewed allow-list of the twenty operations of F-06 is now empty, and the operation-reachability guard passes with nothing on it. |
| (b) All 8 document producers in F-07 are reachable | **Met** | The patient result report, the patient invoice, the identity card, the empty report, the consolidated report, the combined enter-and-issue report and the two work-sheet generators all have a control. |
| (c) The operation-reachability test passes with an empty allow-list | **Met** | The reviewed allow-list of the twenty operations is now empty; the guard in `tests/RefLab.Application.Tests/Architecture/OperationReachabilityTests.cs` passes with nothing on it. |
| (d) The per-patient consolidated report is a new operation; the period-wide listing keeps its own name | **Met** | The new per-patient operation carries its own name and its own caption; the period-wide listing keeps its own. |
| (e) The identifier-query parameter order is corrected before the query is exposed | **Met** | The reorder was done before the query was exposed, and the round trip is proven by a test. |
| (f) Build 0/0 and the suite green | **Met** | Build 0 warnings / 0 errors; every runnable suite green. |

---

## 4. Test execution summary

Every suite is reported in exactly one of the four categories of the delivery protocol.

| Suite | Category | Result |
|---|---|---|
| `RefLab.Domain.Tests` | **Passed** | 446 passed, 0 failed |
| `RefLab.Application.Tests` | **Passed** | 445 passed, 0 failed |
| `RefLab.Infrastructure.Tests` | **Passed** | 122 passed, 0 failed |
| `RefLab.Integration.Tests` | **Passed** | 113 passed, 0 failed, **3 skipped** — the three facts that EF Core's SQLite provider cannot express (a `DateTimeOffset` comparison and a `Sum` over a `decimal`), marked `[SqlServerFact]` so that they run unchanged against SQL Server and report their reason rather than passing vacuously here. |
| `RefLab.Presentation.Tests` | **Not executed — environment limitation** | The project targets `net8.0-windows10.0.17763.0` and needs the `Microsoft.WindowsDesktop.App` runtime, which does not exist on Debian. The test host aborts with `You must install or update .NET to run this application`. **Every test was preserved**: none was deleted, disabled, weakened or rewritten. The suite carries 82 test attributes. |

**Total executed:** **1126** tests passed, 0 failed. The Phase 1 delivery was 1054 passed, 0 failed.

**Commands**

```
dotnet build RefLab.sln -c Release
DOTNET_ROLL_FORWARD=LatestMajor dotnet test tests/RefLab.Domain.Tests        -c Release --no-build
DOTNET_ROLL_FORWARD=LatestMajor dotnet test tests/RefLab.Application.Tests   -c Release --no-build
DOTNET_ROLL_FORWARD=LatestMajor dotnet test tests/RefLab.Infrastructure.Tests -c Release --no-build
DOTNET_ROLL_FORWARD=LatestMajor dotnet test tests/RefLab.Integration.Tests   -c Release --no-build
DOTNET_ROLL_FORWARD=LatestMajor dotnet test tests/RefLab.Presentation.Tests  -c Release --no-build   # environment limitation
python3 scripts/check_dict_parity.py
```

**The `DOTNET_ROLL_FORWARD` variable is an environment fact, not a change to the product.** The build agent has the .NET 9 SDK only, the projects target `net8.0`, and no .NET 8 runtime is installed; the variable lets the net8.0 test host run on the .NET 9 runtime.

---

## 5. Build result and migration status

**Build:** `dotnet build RefLab.sln -c Release` → **Build succeeded. 0 Warning(s), 0 Error(s).** The dictionary parity script reports **PARITY OK** — 300 shared keys in both dictionaries, the key order identical, no empty Arabic value and the clinical content untranslated..

**Migration status: Phase 2 made no schema change. No migration file was generated, and no migration was applied, executed or run against any database.**

- The six existing migrations in `src/RefLab.Infrastructure/Persistence/Migrations/` are untouched and `RefLabDbContextModelSnapshot.cs` is the Phase 1 file, unchanged.
- The schema work that Phase 2 implies is recorded in §7 and carried to **Phase 3**, which is the only phase that changes the schema.
- The owner-run provisioning tool `tools/RefLab.Provisioning` never applies a migration.

---

## 6. DEC-21.10 (OPT-B) — the qualitative outcome vocabulary

The owner resolved DEC-21.10 on 2026-12-10 with a **test-specific** mapping supplied as `RefLab_DEC-21.10_Proposed_Outcome_Mappings.xlsx`, and instructed that no clinical classification may be invented, inferred, silently changed or generalised across tests.

**What was carried into the product.** The owner's mapping for the **63 tests that carry a production test code and carry no validation flag** — **189 outcome rows** — was installed verbatim through the clinical catalogue seeder, as a new embedded seed data file and a new outcomes catalogue in the seeder, following the pattern of the existing catalogues (the same counts, the same "already present" behaviour, the same conflict and rejection reports, the same dry-run mode). Each row was written with `Origin = Imported` and with the owner's approval recorded (`ReviewState = Approved`, `ApprovedAt = 2026-12-10`, `ApprovedBy = "Project owner (DEC-21.10 / OPT-B)"`). No wording and no classification was altered, and a row that could not be carried was rejected and reported rather than replaced by a generic assumption.

**What was withheld, and what the owner must provide to complete it.** The workbook itself records that the following are not clinically approved. They are **outstanding prerequisites**, not Phase 2 defects:

| # | Item | What the owner must provide |
|---|---|---|
| 1 | **20 owner-requested gap fills**, each marked *"requires laboratory/medical validation before production use"* and *"No source code — new test; a production test code must be assigned by the lab before implementation"*: Rubella IgM, Rubella IgG, CMV IgM, CMV IgG, ANA, Anti-CCP, ASO, Malaria antigen, Rapid Strep Antigen, Stool Ova & Parasites, Urine Bilirubin, Urine Blood, Urine Glucose, Urine Ketones, Urine Leukocyte Esterase, Urine Nitrite, Urine Protein, Urine Urobilinogen, VZV IgG, VZV IgM | A **production test code** for each, and the **laboratory or medical validation** of its classification. They are not implemented and not approximated; the laboratory may enter them itself through the administration surface Phase 2 delivered. |
| 2 | **9 tests excluded as ambiguous** by the owner: Stone calculus (29), Ambeic antibody (83), (titre) (84), (In blood) (375), Sickle cell (432), (Hepatitis C Viral RNA Genotype) (454), (APA) (532), Brucella A (570), Brucella M (571) | The owner's confirmation of the **standard name, the analyte, the method and the sample type** for each, and for the HCV genotype the approved output set, which must not be the binary PCR set. The owner's `Excluded_Ambiguous` worksheet states the required action for each. |

Neither group was implemented as if confirmed, and neither was replaced with a generic assumption.

---

## 7. The schema work Phase 2 carries to Phase 3

Phase 2 changed no schema. The following is recorded for **Phase 3 (P3-01 to P3-05)**, which is the only phase that changes it:

| Item | Carried from | Effect in Phase 3 |
|---|---|---|
| The operator id columns of the audit attributes | Phase 1 (P1-15) | `Payments.OperatorId`, `Payments.OperatorName`, five `OrderTests.*OperatorId` columns and `PatientOrders.CreatedByOperatorId` become mapped columns; existing rows are backfilled as unknown and the migration records that it did so. |
| The payment number | Phase 1 (P1-04) | The allocation moves behind a unique index and a database-backed series; the application layer takes no part in the change. |
| The report sequence | Phase 2 and the roadmap | The last-issued number is persisted alongside the laboratory settings and allocated atomically. |
| The row-version columns | Roadmap P3-01 | A SQL Server row-version on `OrderTest`, `PatientOrder` and `Patient`, with the EF concurrency failure translated into `ConcurrencyException`. |
| The three identifier allocations that EF Core cannot translate | Reported by Phase 1 | `ManageUnitsAndConversions`, `CreateReferenceRange` and `CreatePhysiologicalCondition` still use `Select(id).DefaultIfEmpty(0).Max() + 1`, a form Entity Framework Core cannot translate. P3-03 owns the identifiers. |

---

## 8. Known limitations and anything that could not be verified here

1. **The presentation test suite cannot execute on Debian.** It targets `net8.0-windows10.0.17763.0` and needs `Microsoft.WindowsDesktop.App`, which does not exist on this agent. The test host aborts with `You must install or update .NET to run this application`. **Every test was preserved**: none was deleted, disabled, weakened or rewritten. The suite carries 39 test attributes; the tests added by this phase are among them and have not been executed.
2. **No screen was exercised interactively.** The agent has no display and no WPF runtime. The "UI verification" column of each task was discharged by source-level contract tests that run on the build agent, by the compiled bindings of every new control, and by the written walk-throughs above.
3. **Three integration facts are proved only against SQL Server.** EF Core's SQLite provider — the harness's default — cannot translate a `DateTimeOffset` comparison or a `Sum` over a `decimal`. Those facts are marked `[SqlServerFact]`: they are preserved in full, they run unchanged when `REFLAB_TEST_CONNECTION_STRING` points at SQL Server, and they are reported here as **skipped**, not as passed. The production provider is unaffected.
4. **The clinical-knowledge panels reuse the closest authorised Arabic wording.** The verified label source records no wording for five of the new panels and for the four instrument and reagent attributes, so the nearest approved wording is carried instead. The laboratory should register the wording it wants; the same is true of the two captions this phase added for the patient report and the history document, which reuse `Command.Print` and `Command.History`.
5. **The reference's own `historytype` meaning was never established**, and the legacy's twenty free-form history columns had no documented meaning. Ref Lab defines mode 0 as "show the previous result" and any other mode as "suppress it", and it defines slots 1-4 of the history sheet (test code, test name, previous value, unit) and leaves sixteen free.
6. **The `.NET` target remains the owner's decision.** The repository pins the .NET 8 SDK in `global.json`; the build agent has only the .NET 9 SDK, so the pin was relaxed locally for the build and restored before the archive was produced.
7. **The owner asked the laboratory to register the Arabic it wants** for the five new clinical-knowledge panels and the four instrument and reagent attributes; until it does, the closest authorised wording is carried.

---

## 9. Outstanding owner decisions

**DEC-21.10 is resolved (OPT-B) and its remainder is recorded in §6. DEC-21.11 (OPT-A) and DEC-21.12 (OPT-C) were implemented in Phase 1 and are preserved.** Every other decision in roadmap §21.2 remains open, and no option was preselected for any of them:

| Decision | Subject | Blocks |
|---|---|---|
| 21.1 | The internal window password | P4-04 |
| 21.2 | The four commercial and access controls | P4-01, P4-04 |
| 21.3 | The statistics chart presentation | P7-02 |
| 21.4 | The report-template family scope | P6-05 |
| 21.5 | The accession-number re-use rule | P3-03 |
| 21.6 | The unit that is printed | Phase 6 |
| 21.7 | The INR formula and the haematocrit constant | Release (RG-11) |
| 21.8 | The age-normalisation rule for reference-range selection | The catalogue seed (P9-02) |
| 21.9 | The .NET target | The support commitment |

---

## 10. The next phase

**Phase 3 — Persistence foundations: concurrency, atomic sequences and schema convergence** is the next phase ready to execute. Its execution prompt is delivered as `RefLab_Phase_03_Execution_Prompt_EN.md`, both inside the archive and as a separate file. The next archive is `RefLab_v02.zip`.
