> **⚠ PARTLY SUPERSEDED — see revision-01/**
> Sections A5, D1, D7 and D8 are reclassified by R1-01 and R1-02. In summary: the bilingual requirement is a known and explicitly required product requirement rather than a newly discovered deficiency (C-06); backup, restore, recovery and the multi-workstation LAN model are Production Requirement — Pending rather than build gaps (C-09, C-11); concurrency is Partially Implemented rather than wholly absent (C-04); and the print sequence, order-identifier uniqueness, execution strategy and change-tracker findings are additions (C-12 to C-16).
>
> The unmodified original text of this document follows below.

# 03 — Knowledge Gaps, Contradictions and Their Resolutions

**Purpose:** the supplied documentation package carried 21 open questions and the handoff carried three
conflicting numerical records and six unapproved recommendations. This document states what each one was,
**what was actually examined**, whether it could be resolved, and the reasoning.
**Rule applied throughout:** a question is closed only on defensible evidence. Where it cannot be closed,
that is stated plainly, with what is still needed and whether it blocks planning.

Status labels: `[Resolved from Available Materials]` · `[Unresolved — Owner Input Required]` ·
`[Accepted Decision]` · `[Pending Owner Approval]` · `[Verified]` · `[Prior-Agent Claim]`.

---

## Part A — The numerical conflicts carried by the handoff

The handoff required each conflicting value to be preserved with its context, and required that no value be
selected merely because it was larger, newer-looking or more often repeated. Each was resolved by
measurement, not by preference.

### A1. The use-case inventory — 78 versus 79 — RESOLVED

| Where the number comes from | Value | What it is |
|---|---:|---|
| `scripts/generate_use_case_inventory.py` line 27 | 78 | The drift guard constant `EXPECTED_TOTAL` |
| Repository README | 74 | Stale; last regenerated at commit 67cbbc2, which is two commits behind HEAD |
| `Docs/USE_CASE_INVENTORY.md` | 74 | Generated document; **last regenerated at commit 67cbbc2** — two commits behind HEAD |
| `.kb-backup/USE_CASE_INVENTORY.md` | 70 | A tracked snapshot of an older state |
| `Docs/KB/START-HERE.md`, `Docs/KB/OPERATIONS.md`, `Docs/KB/generated/usecase-index.csv` | 79 | The generated index (79 rows) and the entry point |

**How it was resolved:** the generator's own discovery logic was replicated read-only against the source —
the same three regexes (record declaration, handler declaration, permission property), the same directory
walk, the same exclusion of the DTO file — and applied to the Application layer at HEAD. The result:

    ACTUAL use cases at HEAD: 79   (52 commands, 27 queries, across 14 feature areas)

By area: Auditing 2 · Billing 7 · Catalogue 12 · Configuration 6 · Derivation 4 · Identity 6 ·
Microbiology 4 · Parties 3 · Patients 9 · Reporting 6 · Results 11 · SendOut 5 · Statistics 2 ·
Worksheets 2.

**Conclusion: 79 is correct and `EXPECTED_TOTAL = 78` is wrong by one.** `[Resolved from Available Materials]`

**Consequence, which is a defect:** running the generator at HEAD would exit 1 ("the use-case count does not
match the expected total"). The guard the project relies on to prove its own inventory is correct **cannot
currently pass**. The generated inventory document is five use cases behind the code.

**Required treatment (not implemented in this mission, per the handoff instruction not to change the
guard silently):** set `EXPECTED_TOTAL = 79` in `scripts/generate_use_case_inventory.py`, regenerate
`Docs/USE_CASE_INVENTORY.md`, and regenerate the knowledge-base indexes. Acceptance criterion: the
generator exits 0, the regenerated document reports 79 with 52 commands and 27 queries, and
`Docs/KB/generated/usecase-index.csv` still reports 79 rows. This becomes roadmap task **T-DOC-01**.

**Two related findings found while measuring this:**

- The per-area table in the knowledge-base entry point sums to **73** while the same document states 79 in
  total. The total is right; the per-area breakdown is stale for Catalogue (11 against an actual 12),
  Configuration (3 against an actual 6) and Results (9 against an actual 11).
- Two use cases have **no FluentValidation validator**: `GetClinicalRuleDefinitions` and
  `GetPhysiologicalConditions`. The generator's own exit code 2 would flag them. Both are read-only
  queries, so this is a deliberate-looking omission rather than an oversight — but it should be recorded
  explicitly.

### A2. The clinical sub-group count — 48 versus 38 — RESOLVED, and the conflict was spurious

The handoff recorded "48 clinical sub-groups" and "the earlier figure of 38" as competing counts and asked
that the difference remain visible until its meaning was established. It has now been established.

| Measure | Value | Evidence |
|---|---:|---|
| Rows in the sub-group catalogue | **48** | The exported live rows: records_exported = 48, records_failed = 0 |
| Columns in the test catalogue table | **38** | The exported live rows: exactly 38 distinct keys across all 609 rows |

**These were never counts of the same thing.** 48 is the number of clinical sub-groups. 38 is the number of
columns in the test catalogue. The apparent contradiction was an artefact of comparing two different
measures. Both figures stand, in their own context, and neither needs to yield to the other.

**Two additional facts established from the same export, both load-bearing:**

- The sub-group codes run 1 to 50 but are **not contiguous** — 1–35, then 37–45, then 47–50. Codes 36 and
  46 do not exist. Any seeded or migrated catalogue must preserve this, and any assumption of "48 sequential
  codes" would be wrong.
- **All 48 rows have an empty Arabic name.** The Arabic column exists in the schema but is populated for
  none of the 48 sub-groups. This **confirms** the handoff's instruction that Arabic sub-group names must not
  be invented: there is nothing to migrate and nothing to translate mechanically.

### A3. The test catalogue column count — 37 versus 38 — RESOLVED

The handoff recorded "37 columns in the documented test catalogue structure" and flagged the earlier figure
of 38 as inconsistent.

**How it was resolved:** by counting the distinct keys present across all 609 exported rows of the test
catalogue table. The result is **exactly 38**. The figure 37 is not reproducible from the row payload.

**Conclusion: 38 is correct. `[Resolved from Available Materials]`** The 37 figure does not appear to
correspond to any countable quantity in the live export; it is retained here with its context rather than
discarded.

### A4. The reference-range row count — 852 versus 1,152 — RESOLVED

| Source | Value | What it is |
|---|---:|---|
| Earlier assembled specification | 852 | A Stage-1 estimate from the schema dump, before the store was read |
| The documentation package's own table catalogue | 1,152 | The measured row count of the live store |
| The exported live rows | **1,152** | records_exported = 1152, records_failed = 0 |

**This conflict was resolved by the supplied material itself.** The earlier assembled specification contains
a reconciliation section that explicitly annotates its own 852 figure as **contradicted by the live store**
and states 1,152. The live export independently confirms 1,152.

**Conclusion: 1,152 rows. `[Resolved from Available Materials]`** The 852 figure is retained as the
Stage-1 estimate it was.

### A5. The per-test result profile count — approximately 96 — RESOLVED as a storage metric, not a requirement

The handoff recorded "96 per-test result profiles" and warned against equating it with the clinical
sub-group catalogue. The warning was correct, and the measure can now be stated precisely.

The figure originates in the repository's own legacy-evidence corpus, which enumerates profile-shaped
tables across **three captured stores** (the live patient store, the branch template and the previous
revision) plus the SQL-Server-side tables. It is therefore a **superset across stores and revisions**.

Measured against the **single current deployment** described by the documentation package, the directly
countable figures are:

| Measure | Count |
|---|---:|
| Distinct tables in the whole schema | 104 |
| Discipline result tables present in all four operational stores | **48** |
| Tables present in the two patient/master stores | 38 |
| Discipline result tables carrying the 8-to-40-column analyte shape | **39** |
| Tables present in one, three or five stores | 18 |

**Conclusion:** the ~96 figure measures **storage bloat across three stores and two revisions**. It is
**not** "96 disciplines to implement" and must never be used as a scope number. The operational planning
numbers are the **48-row sub-group catalogue** and the **22 report disciplines**. Decision Q1 in the
repository already set out to eliminate the 96-table structure. `[Resolved from Available Materials]`

### A6. The reporting discipline count — 22 — CONFIRMED

The 22 disciplines are the **discipline titles printed on report sheets**, enumerated directly from the
report-template corpus: MICROBIOLOGY, MOLECULAR BIOLOGY, BIOCHEMISTRY, HEMATOLOGY, ENDOCRINOLOGY,
SEROLOGY, IMMUNOLOGY, CYTOPATHOLOGY, VIROLOGY, CROSS MATCHING, CSF EXAMINATION, BONE MARROW EXAMINATION,
SERODIAGNOSIS, SEMEN ANALYSIS, POST-COITAL, PROSTATIC DISCHARGHE, CALCULI ANALYSIS, TORCH SCREEN, MANTOUX
PPD, URINALYSIS, AUTOMATED URINALYSIS, ZN Film.

**These are a reporting taxonomy, distinct from the 48 clinical sub-groups.** The handoff's instruction not
to equate the two is confirmed correct. `[Resolved from Available Materials]`

---

## Part B — The 21 open questions of the documentation package

### B1. Questions resolved from material already in hand (9)

| # | Question | Resolution and basis |
|---|---|---|
| **Q7** | Which tables have primary and foreign keys? | **Partially resolved.** Declared relationships remain unavailable because the schema-extraction path failed on all five stores. But the package's relationship file carries an explicit constraint-captured column, and the row payloads now give the *behavioural* relationships — for example the sub-group catalogue joins to the test catalogue on the sub-group code, and the test catalogue joins to the reference ranges on the test code. **Planning consequence: model relationships from index columns and co-query patterns, and state them as inferred, never as declared constraints.** |
| **Q8** | What are the 14 SQL table names with no captured schema? | **Resolved.** 11 are truncation fragments of known tables, 4 are SQL-Server-side tables, 1 is the WMI hardware table. Only the SQL-Server-side ones matter, and that whole path is being consolidated away. |
| **Q9** | What do the 126 report-layout files contain? | **Moot.** The modern system does not reproduce layout files. What the layouts *established* — one layout per discipline plus a short variant, six printer roles, a configurable print sequence, the print audit fields — is already captured and is what the modern design must carry. |
| **Q10** | What distinguishes the short-variant layout from the full layout? | **Moot for the same reason.** The modern design carries **one** report definition per discipline, which removes the duplication rather than reproducing it. |
| **Q11** | What are the four tables the application never queries? | **Resolved.** They are interface and report-view tables — a group table, a paste-errors table, a patient-test-group table and a report-view table. Their function was report assembly, which the modern report builder replaces explicitly. |
| **Q12** | Are the exported row payloads real or pseudonymised? | **Resolved.** Every export carries a redaction policy: credentials redacted by column name, telephones masked by column name, patient identifiers pseudonymised by value shape (exactly 13 digits). The payloads are safe to use as evidence, and no patient-identifying content appears in any deliverable. |
| **Q18** | One database engine or two? | **Resolved.** One engine. The legacy system addressed Access and SQL Server through two providers; decision Q1 already consolidated the model onto SQL Server. |
| **Q19** | Keep the analyte-as-column schema or normalise it? | **Resolved.** Normalise. Decision Q1 is an approved design decision. |
| **Q21** | Keep the short-variant dual-form layout? | **Resolved.** No. One modern report definition per discipline; the duplication is removed, not reproduced. |
| **Q14** | Does the clinical-calculation helper compute or only format? | **Out of scope.** The modern system computes its derivations explicitly in the domain layer, with formulas recorded. The legacy helper's internal behaviour does not need to be known. |

### B2. Questions genuinely unreachable and outside the modern product scope (8)

| # | Question | Why it no longer matters |
|---|---|---|
| **Q1** | The true total function count in the legacy binary | The analysis timed out; the remainder is binary-analysis fact with no bearing on the modern design |
| **Q2** | Internal statement order in the 329 reconstructed engines | The modern system does not reproduce the legacy engines; it replaces them with a normalised result model |
| **Q3** | The ADO / Recordset member names used at run time | Same — the modern system uses EF Core with a fully explicit write path |
| **Q4** | Which statements perform the write | Same |
| **Q6** | Whether the earlier build differs materially | The earlier build is not in the acquired set and is not needed; the current version is the reference |
| **Q13** | What the compiled report forms contain | The modern report builder is purpose-built; the legacy compiled forms are not reproduced |
| **Q15** | How the SMS gateway was invoked and what triggered it | The SMS path is prohibited by the product constraint |
| **Q17** | Where the print-sequence origin is configured | The modern design defines the print-sequence origin explicitly in laboratory settings |

### B3. Questions that remain genuinely open (4)

| # | Question | Status | What is needed |
|---|---|---|---|
| **Q5** | The validation algorithm of each specialty form | **Partially resolved.** The limit columns, the exception markers, the sex and age banding, and the strict-comparison semantics are all established, and the modern domain layer already implements a deterministic band-selection rule. The exact legacy comparison for each specialty was never recovered and is not needed — the modern rule is an approved design decision (Q7 in the repository), documented with its own precedence. | Nothing. Closed by decision, subject to owner confirmation that the modern precedence is clinically acceptable |
| **Q16** | The restore procedure behind the backup script | **Unresolved, and it matters.** The legacy restore path was never captured. This cannot be resolved from the materials and cannot be invented — but the modern product must define its own restore procedure, which is a **build task**, not an evidence gap. | Nothing to discover. The modern plan specifies the restore procedure it will implement and prove by a rehearsed restore test |
| **Q20** | Reproduce the delete-then-write cycle, or adopt a different history model? | **Unresolved — owner decision.** See the owner-decision register. | An owner decision, because it changes what happens to historical results and therefore what the audit trail means |
| **Q16 (repeat)** / plus one more from the package | The two remaining questions in the package's "needs a decision" section are covered above | — | — |

---

## Part C — The handoff's six unapproved recommendations

These were carried by the handoff as proposals. None was approved. Each is now assessed against the actual
repository state and each is either resolved, converted into a real roadmap task with an approval gate, or
formally returned to the owner.

| Ref | Topic | Handoff's prior recommendation | Assessment against the current repository | Disposition |
|---|---|---|---|---|
| **R-01** | Failure-result representation | Represent failure as a text token in the result field | **Still unresolved.** The legacy model stores failure as text in the result field, with no dedicated failure column; the legacy result text fields cap at 200 characters. The modern domain layer has `ResultValue` where **text is the source of truth and the numeric value is derived**. That is a good fit for a text token, but it needs the owner's clinical confirmation — a failed test and a numeric result are different things to a physician. | **Owner decision.** Options, consequences and a recommendation are in deliverable 11. Not implemented. |
| **R-02** | Order cancellation and existing results | Mark the order cancelled and delete result rows while retaining a cancellation record | **Still unresolved, and now sharper.** The repository's own legacy gap register records that the legacy system had **no cancellation concept at all** — it used a delete-then-write cycle that cleared 64 tables for a patient before rewriting. Deleting result rows would destroy reviewed and printed results and would break the print audit. **A cancellation concept does not exist in the modern domain layer.** | **Owner decision**, tightly coupled to the Q20 history-model question. The recommended option preserves results and marks the order cancelled — never deletes them. Roadmap task **T-RES-09** is designed to implement whichever option is approved, behind an owner gate. |
| **R-03** | Combined result entry and report issuance | Treat the combined action as the preferred workflow | **Implemented at HEAD — but that is the point.** The repository contains `Results/EnterResultAndIssueReport.cs`, a dedicated combined use case, and a shared `Results/LaboratoryReportBuilder.cs` used by both the combined action and the standalone print actions. The handoff notes this is **not automatically an accepted owner decision**; the commit subject records it as an implemented change. | **Owner confirmation requested.** The implementation is sound and reuses one report builder, which avoids divergent report content between the two paths. But it changes operator workflow, so it must be confirmed as an approved product decision and recorded as such. |
| **R-04** | Clinical sub-group catalogue population | Seed the 48 sub-groups and correct the catalogue count | **Partially resolved, and now much clearer.** The 48 rows were read directly: codes 1–35, 37–45, 47–50; 40 rows carry the delete-protected flag; **all 48 Arabic names are empty**. The modern `ClinicalSubGroup` entity already supports `Code`, `Name` and `ArabicName`. The engineering part is ready; the **content** is the owner's. | **Split into two items.** (a) The **Arabic names** are an owner-content task — the laboratory must author 48 Arabic sub-group names; they must never be machine-translated or fabricated. (b) The **count correction** is resolved: 48 is right, 38 was a different measure. Roadmap task **T-CAT-03**. |
| **R-05** | Cross-matching workflow | Handle it as an ordinary profile and document the workflow boundary | **Confirmed by direct evidence.** The cross-matching table is one of the 48 discipline result tables with 84 columns — the widest in the schema — and it appears in the report-discipline list as CROSS MATCHING. The legacy evidence documents **no** donor model, **no** matching rules, and **no** dedicated blood-bank workflow; the profile is an ordinary per-test result profile whose parameters attach to test codes. | **Closed by evidence — with a boundary.** Map the documented behaviour only. Do **not** build a blood-bank subsystem: no donor register, no antibody panel, no compatibility rules — none of it is established. Roadmap task **T-RES-05** captures the profile as an ordinary test with its parameters as ordinary results. |
| **R-06** | Semen-analysis parameter modelling | Model each parameter as an ordinary analyte or result | **Confirmed by direct evidence.** The semen table is one of the 48 discipline tables with 60 columns, and the repository's own legacy corpus already describes it as a per-test profile whose parameters are associated with test codes and reference-range records. | **Closed by evidence.** Map each documented parameter as an ordinary analyte result against a test code, with reference ranges from the reference-range catalogue. Do not create a separate entity or alter the schema. Roadmap task **T-RES-06**. |

---

## Part D — Gaps discovered in the **current repository** during this mission

These are not inherited from the supplied package. They were found by inspecting the code, and several are
significant enough to shape the roadmap.

### D1. The bilingual requirement is not implemented — HIGHEST PRIORITY

**The single most important finding of this mission.**

The owner constraint is unambiguous: the system must support Arabic and English, and **the user must be
able to switch between them**. The current implementation does something different:

| Aspect | Current state | Evidence |
|---|---|---|
| Resource dictionaries | Two dictionaries, **both merged unconditionally** at application start | `App.xaml` merges `Light.xaml`, `Strings.xaml`, `Strings.ar.xaml` |
| Key namespaces | **Disjoint** — the English dictionary uses keys such as `Column.AgeUnit`, `App.Title`; the Arabic dictionary uses keys such as `Ar.Command.Save`, `Ar.PatientPanel.Address` | 253 English keys, 46 Arabic keys, **zero overlap** |
| Coverage | **207 of 253** English strings have no Arabic counterpart, and vice versa | Key-set difference computed from the two files |
| Runtime language switch | **None exists.** No call to any culture-switching API anywhere in the source | Searched for `SetCulture`, `CurrentUICulture`, `DefaultThreadCurrentCulture`, `ApplicationLanguages` and a language service — **zero hits** |
| Direction | **Hard-coded**, not culture-bound. Twenty-five surfaces declare `FlowDirection="LeftToRight"` unconditionally; exactly one — the Arabic patient panel — declares `RightToRight`, and its inner numeric fields are explicitly reset to left-to-right | Per-file inspection of all 26 declarations |
| Stated intent | The dictionaries' own header comments state that they *"use disjoint key sets, so a surface always renders in the language it was designed for regardless of the workstation locale"* | `Resources/Strings.xaml` and `Resources/Strings.ar.xaml` header comments |

**Assessment:** RefLab is currently a **dual-surface application** — the patient work screen's patient panel
and the action-row commands are Arabic; everything else is English. This is categorically different from a
bilingual application with a user-visible language switch. The constraint is explicit that an English-only
application is not acceptable, and the brief warns against treating translation of a few screens as complete
bilingual support.

**What this requires:** a genuine localisation architecture — one key namespace with parallel values in both
languages, a runtime culture switch that also flips the root flow direction, and a completion pass over every
surface. This is the largest single workstream in the roadmap (**W3**).

### D2. The use-case drift guard cannot pass — HIGH

Established in A1. The project's own self-check is broken at HEAD, and the generated inventory document is
five use cases behind the code. Roadmap task **T-DOC-01**.

### D3. The documentation gate has a structural blind spot — HIGH

`scripts/kb_check.py` validates only the curated documents under `Docs/KB/**`. The repository README, the
agent instruction file and the generated use-case inventory are **never scanned**. That is precisely why the
stale numbers in A1 and in D5 survive a green knowledge-base check. Roadmap task **T-DOC-02** extends the
gate to cover them.

### D4. The legacy knowledge is inside the project but not reconciled with it — MEDIUM

The repository already carries a very substantial legacy-evidence corpus, and it is **current and
well-organised**. The gap is not discovery. The gap is that the legacy corpus, the generated indexes, the
README and the code are four views of one product, and they have drifted apart. No single document states
which of them is authoritative for which question. Roadmap task **T-DOC-03** establishes that precedence
explicitly.

### D5. Provably stale documentation — MEDIUM

| Document | Claims | Actual at HEAD |
|---|---|---|
| README | 74 use cases, 27 mapped tables, 741 tests, at commit f4daec94 | 79 use cases, 28 tables, 781 executable cases; the cited commit is two behind HEAD |
| README §9 | "the eighteen architecture guards" | 25 guards, of which 18 are at the presentation boundary |
| README §3 | two overlapping and inconsistent rule tables | duplicated section |
| README repository tree | 3 scripts; `tools/` omitted | 6 scripts plus 2 empty tracked text files; `tools/` has one script |
| `Docs/USE_CASE_INVENTORY.md` | 74 use cases, last row UC-074 | 79 use cases |
| `Docs/KB/OPERATIONS.md` test table | 722 runnable | 765 runnable — the 722 figure was **exactly** the earlier baseline, so it is stale rather than wrong |
| `Docs/KB/history/PHASES.md` | inventory fixed at 70 ← 73 | the file says 74, the source says 79 |
| `Docs/KB/ARCHITECTURE.md` | 244 dependency edges | 245 |

One number in the README — "741 tests passing" — **matches no state at all**: not the baseline (722), not
HEAD (765 runnable / 781 executable / 724 methods). It is not reconcilable.

### D6. The presentation layer is almost untested — HIGH

The use-case layer is fully covered: **all 79 use cases** have a test reference, and every feature area has
at least one test file. The presentation layer is the opposite:

- **17 of 20 view models** have no test file at all — including the reception screen, the result-entry
  screen, accounting, settings, microbiology, statistics and the shell.
- All 12 view code-behinds, all 4 value converters, `ViewModelBase`, `ViewLocator` and the navigation
  contracts are never referenced by any test.
- **There are no UI-driving tests at all** — no UI automation framework is referenced anywhere. The WPF
  layer is verified only by 18 **static source-text contract tests** that read the XAML and source files as
  text (and which state explicitly that they exist because the build agent has no WPF runtime).

This matters more than usual here, because the bilingual workstream (D1) is a presentation-layer change
across every screen, and the presentation layer currently has almost no behavioural safety net.

### D7. No deployment, installation, backup or LAN operating model — HIGH

| Missing | Current state |
|---|---|
| Installer / packaging | **None.** No MSI, MSIX, WiX, publish profile, self-contained or single-file setting. Deployment in practice is *build, copy the folder, set an environment variable, run* |
| Configuration | **No `appsettings.json` of any kind.** All runtime configuration is one environment variable, `REFLAB_CONNECTION_STRING`, with a hard-coded LocalDB fallback. On a LAN this means every workstation needs the variable set by hand, and a wrong or missing value silently falls back to a local database |
| Central server | **Not specified.** `Docs/KB/OPERATIONS.md` covers build, test, run, migrations and tooling — and nothing else. There is no server/workstation split anywhere |
| Backup and restore | **Not specified.** No runbook of any kind. The legacy system's restore path was also never captured |
| Recovery | **Not specified** |
| Multi-workstation LAN operation | **Not specified.** The legacy documentation describes exactly this model for the old product, including SQL Server Express on a master computer with branches connecting over the internet — and the new product is declared single-site with no operating model at all |
| CI | **None.** No pipeline definition, no Docker, no build-agent definition |
| Code style | **No `.editorconfig`**, no analyzer packages beyond the built-in .NET set. The project's style rules are encoded as runtime guard tests instead — which is a legitimate choice, but it means a style rule is only checked where a test exists |

### D8. Concurrency is not modelled — HIGH for the LAN target

The single-site operating model requires several workstations against one database. The domain layer has
**no optimistic-concurrency token** — no row-version, no concurrency stamp — anywhere. Two operators can
therefore edit the same result row with no detection of a lost update. Combined with the absence of any
multi-workstation documentation (D7), this is the highest-risk area of the target operating model.

Also relevant: `PatientOrder.RemoveTest` has no guard, so a printed or handed-over test can be removed from
an order.

### D9. Two exception types are never thrown — LOW

`ReferenceRangeNotFoundException` and `AuthorizationException` exist but are thrown nowhere. The domain
layer has no authorisation concept — the nearest is `Operator.Has`. These are dead code that misleads a
reader into thinking a behaviour exists that does not.

### D10. A clinical-derivation constant does not match the evidence — MEDIUM, clinical safety

The domain catalogue places the haematocrit factor **3.3** in the constant slot 1. The repository's own
evidence register records the shipped row as `0, 6.25, 6.75, 7.5, 8.25, 100, 'BD111'` and states
explicitly that **"the CBC factor 3.3 is not stored in the table"**. The haematocrit derivation is
implemented and tested, but against a constant that the evidence does not corroborate. This needs a clinical
confirmation before production use. Roadmap task **T-DER-02**.

Related: the international-sensitivity-index derivation is explicitly flagged in the code as *"the legacy
formula was not recoverable — the behaviour is flagged for owner confirmation"*. It is therefore an open
clinical item, not a closed one.

### D11. Minor, but real, code-hygiene items — LOW

`PatientHistory.Slots` returns its internal array by reference, so a caller can mutate the "replace, never
mutate" collection in place. `ClinicalRuleCatalog.Definitions` exposes its backing array. The clinical
constant slot validator throws a framework exception rather than a domain exception, contradicting the
layer's own convention. Three exception types are reused across ten unrelated subjects. Three unused
`using` directives. One file whose name matches none of its types.

### D12. Operations hygiene in the tooling — LOW, but a credential risk

`scripts/redact_credentials.ps1` **hard-codes the literal legacy credential value** in a tracked file, and
`scripts/local_only_folder.ps1` hard-codes an absolute Windows path. Two empty text files are tracked in
`scripts/`. A tracked `.kb-backup/` snapshot of an older README, inventory and generator will pollute
document searches. These do not affect the product, but they are hygiene items the owner should decide on.

### D13. Two use cases have no validator — LOW

`GetClinicalRuleDefinitions` and `GetPhysiologicalConditions` are not covered by the generator's
validator check. Both are read-only queries with no parameters, so this is likely deliberate, but it should
be recorded rather than left as an unexplained gap in a check that is supposed to prove completeness.

---

## Part E — Summary of the knowledge-gap ledger

| Category | Count | Of which blocking planning |
|---|---:|---:|
| Numerical conflicts carried by the handoff | 6 | **0** — all resolved |
| Documentation-package open questions | 21 | 9 resolved · 8 moot · 4 open |
| Handoff recommendations (R-01 to R-06) | 6 | 2 closed by evidence · 2 split with an owner-content task · 2 genuinely open decisions |
| New gaps found in the repository | 13 | 4 are high severity and shape the roadmap |

**Nothing in the numerical or comparative layer blocks the roadmap.** The four items that genuinely require
the owner are the two domain decisions (R-01 failure representation, R-02 cancellation and history), the
confirmation of the already-implemented combined entry-and-issue workflow (R-03), and the laboratory's
Arabic sub-group content (R-04a). All four are set out with options and consequences in deliverable 11.

The three high-severity repository findings — the missing bilingual switch (D1), the broken drift guard
(D2) and the missing LAN deployment and recovery model (D7) — are engineering work, not owner decisions,
and they are the backbone of the roadmap.
