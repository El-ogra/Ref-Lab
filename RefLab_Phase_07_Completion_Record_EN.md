# RefLab — Phase 7 Completion Record

**Document type:** Phase completion record for the local execution of Phase 7.
**Phase:** Phase 7 — Complete search, statistics and attendance.
**Baseline:** repository commit `e8b52bcebe66d1ed7bcd5d983b7ce56b96e45afc` ("Apply Phase 4, 5, and 6 implementations (RefLab_v03)"), the verified HEAD of `origin/main`.
**Execution mode:** local developer agent, direct file edits, no ZIP archive, no Git commit.
**Completion date:** 2026-12-17.
**Archive:** none produced — this is a local execution; the owner commits after review.
**Migrations applied by the agent:** **none.** One migration was generated and remains pending.

---

## 1. Owner decisions

| Decision | Selection | Date | Rationale |
|---|---|---|---|
| **DEC-21.3** — statistics chart presentation | **OPT-A** — tables only; no charts, no graphs, no CSV export, no Excel export, no new NuGet dependency | 2026-12-17 | The chart is a new dependency and a new presentation mechanism; the analytical value of P7-02 is delivered in full by extended tables, so the owner chose the zero-dependency tabular form. |

The decision is recorded **only in this completion record**, as instructed. The roadmap §21.2 and `RefLab_Phase_07_Execution_Prompt_EN.md` were not modified. Decisions 21.7, 21.8 and 21.9 remain open; none blocks a Phase 7 task.

---

## 2. Task-by-task completion

| Task | Title | Status | Completion evidence |
|---|---|---|---|
| **P7-01** | Extend the patient search to the documented criteria | **Complete** | `SearchPatientsQuery` carries the original three parameters unchanged and adds optional physician, sex, age range, age unit, card number, test code, period and work-state criteria; `SearchPatientsHandler` composes each filter over indexed columns. New enum `PatientWorkState`. Five indexes added through `PatientConfigurations` and migration `20261217141250_AddPatientSearchIndexes`. `PatientWorkViewModel`/`PatientWorkView.xaml` expose every criterion using existing verified caption keys. Nine application unit tests and one integration test over a seeded dataset, including agreement with the reception screen's counts. |
| **P7-02** | Complete the statistics and their presentation | **Complete** | `LaboratoryStatisticsDto` gained `ByReferringParty`, `ByAccountType` and `ByOperator`; the handler counts each patient of the period once in every series so each sums to the headline `PatientCount`. `StatisticsViewModel` and `StatisticsView.xaml` present the three new tables. **OPT-A applied literally**: no chart, no export, no new package. Two unit tests and one SQL Server integration test. |
| **P7-03** | Make the attendance register readable and derive overtime and lateness | **Complete** | New `GetAttendanceRegisterQuery` (paged, new-first, operator filter) and `GetAttendanceSummaryQuery`, both gated on `Permission.ManageSettings` in the handler. New domain rule `AttendanceDerivationRule` with configurable `AttendancePolicy` (working-day start/end, grace minutes, standard work minutes) and `AttendanceDaySummary`; no numbers are hardcoded in the rule. `AuditViewModel`/`AuditView.xaml` record all four event types, read the register back and show the derived figures. Four domain tests, five application tests and one integration test. |
| **P7-04** | Complete the patient account window and the receipt variants | **Complete** | New `ReceiptVariant` enum; `PrintPatientInvoiceCommand` takes an optional variant (default `Itemised`, so existing call sites are unchanged). The handler suppresses per-test lines for the compact receipt and reads `LaboratorySettings.ConnectionReceiptHeader`/`ConnectionReceiptFooter` for both variants; the cash-desk role remains `PrinterRole.Zarf`. `AccountingViewModel`/`AccountingView.xaml` expose the variant selection. Four unit tests and one integration test producing both variants from one settled order. |

No task was skipped, narrowed, deferred or left partial.

---

## 3. Discrepancies between the plan and the code

- **P7-01 period filters:** the SQLite test harness cannot translate a comparison on a `datetimeoffset` column, so the integration test compares the search and the reception register over the whole register; the period criteria are proved by application unit tests. No test was weakened.
- **P7-02 integration test:** marked `[SqlServerFact]` for the same provider limitation; reported as *Not executed — environment limitation* on the SQLite harness, not as a pass.
- **P7-04 compact receipt:** the composition engine needs at least one table column; the compact receipt therefore carries one total line while suppressing all per-test lines. The money is identical to the itemised variant and no domain behaviour was added.
- **Caption discipline:** no Arabic wording was invented. New surfaces reuse existing keys of `Docs/ui-labels-verified.md`; the few new column captions are English-only literals.

---

## 4. Build result

`dotnet build RefLab.sln -c Release` — **Build succeeded, 0 Warning(s), 0 Error(s)** with `TreatWarningsAsErrors=true`.

---

## 5. Test tally

| Suite | Category | Result |
|---|---|---|
| `RefLab.Domain.Tests` | Passed | 494 passed, 0 failed, 0 skipped |
| `RefLab.Application.Tests` | Passed | 501 passed, 0 failed, 0 skipped |
| `RefLab.Infrastructure.Tests` | Passed | 128 passed, 0 failed, 0 skipped |
| `RefLab.Integration.Tests` | Passed | 131 passed, 0 failed, **4 skipped** — 3 pre-existing `[SqlServerFact]` facts and the new `StatisticsIntegrationTests` fact, all skipped with the documented SQLite `datetimeoffset` reason |
| `RefLab.Presentation.Tests` | Passed | 82 passed, 0 failed, 0 skipped — executed on this Windows host |

**Total: 1,336 passed, 0 failed, 4 skipped.** The four exclusion guards (EX-1…EX-4) remain green.

`python scripts/check_dict_parity.py` → **PARITY OK** (327 shared keys, no empty Arabic value).

`python scripts/kb_build.py` regenerated the index tier; `python scripts/kb_check.py` then reports all curated checks green (V3, V4, V5, V6, V7, V8, V9, V10, V11, V12, V13, V14) but still exits with **3 failures** on stale pre-existing numeric claims in `README.md` (2) and `IMPLEMENTATION_SUMMARY.md` (1), which state "84 use cases" against 107 in the source. Those two root documents are outside this agent's permitted write scope and were not modified.

---

## 6. Migration status

- Migrations before Phase 7: **14**, all applied by the owner on LocalDB; verified by `dotnet ef migrations list` (14 listed, no `(Pending)` marker).
- Generated by Phase 7: **`20261217141250_AddPatientSearchIndexes`** — five non-unique indexes on `Patients.ReferringPhysicianCode`, `Patients.Sex`, `Patients.Age`, `Patients.Phone` and `Patients.Mobile`.
- `dotnet ef migrations list` confirms it is marked **`(Pending)`**. **It was not applied.** No `dotnet ef database update`, no `Database.Migrate()` and no migration SQL was executed.
- `MigrationTests` was updated with the new name and index assertions; `No_index_of_the_chain_is_created_twice` and `The_model_and_the_migration_agree` pass.

---

## 7. Deviations

- The new indexes are five single-column indexes rather than composite covering indexes; each corresponds directly to a documented filter and the chain remains additive.
- The attendance policy is supplied through DI as `AttendancePolicy.Default`; an installation replaces that singleton to set its own parameters. No schema column was added for it, in keeping with the roadmap's "no database impact" for P7-03.
- V9/V12 documentation counts in `Docs/KB/START-HERE.md` and `Docs/KB/CONVENTIONS.md` were refreshed to the new source figures under the permitted `Docs/KB/` exception. The corresponding root documents were left untouched.

---

## 8. Limitations and items for the owner

- Apply `20261217141250_AddPatientSearchIndexes` in order, after the fourteen already applied, on a copy first.
- Visual verification of the four changed screens and the printing of the receipt remain the owner's responsibility on his Windows machines; no print-spooler test was added.
- The SQL Server-only statistics reconciliation fact runs only when a laboratory SQL Server instance is configured.
- The three stale "84 use cases" claims in `README.md` and `IMPLEMENTATION_SUMMARY.md` need the owner's decision to update; the agent was forbidden from touching them.

---

## 9. Next phase

Phase 8 — Complete the bilingual operation and the right-to-left layout. The execution prompt is delivered as `RefLab_Phase_08_Execution_Prompt_EN.md`.
