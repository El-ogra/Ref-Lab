> **⚠ PARTLY SUPERSEDED — see revision-01/**
> Section 3 (the five-store topology) is corrected by R1-01 section 5 and correction C-08: the branch stores are schema-only templates with zero rows, 48 tables are common to all four operational stores, and the earlier program's patient store is not among the five. Section 5 A6 (the provenance of the ~96 figure) is corrected by C-07: the figure spans four captured sources across two program versions.
>
> The unmodified original text of this document follows below.

# 02 — Target-System Functional Understanding

**Purpose:** a RefLab-oriented description of the legacy reference laboratory system, distilled from the
supplied documentation package and the consolidated analysis archive. It is stated in product terms, with
no dependency on any external archive.
**Epistemic status:** every claim below is marked. `[Verified]` = directly read in an inspected artefact.
`[Inferred]` = supported by converging evidence but not literally stated. `[Not determined]` = the
evidence needed is not in the acquired set.
**What this is not:** it is not a re-derivation of the analysis. The completed analysis was read and used.

---

## 1. System identity and scale

| Property | Value | Basis |
|---|---|---|
| Form | Single-process desktop application, native-compiled VB6, PE32 x86 | [Verified] package: System Overview |
| Size / build | 76,292,096 bytes; PE build stamp 1595435962 = 2020-07-22 16:39:22 UTC | [Verified] |
| Import surface | 231 external locations, **all** pointing at the VB6 runtime library — no third-party DLL is linked | [Verified] |
| Functions recovered | 8,021 (consistent across two independent extraction passes) | [Verified] |
| Data stores | **Five** Microsoft Access stores + one SQL Server path | [Verified] |
| Tables across stores | 104 (103 carrying exported row payloads) | [Verified] |
| Columns captured | 5,026 | [Verified] |
| Report layouts referenced | 126 (68 full + 58 short variants) | [Verified] |
| Specialty-engine table-set signatures | 220 across 969 targeted functions (125 across the 329 that failed to decompile) | [Verified] |
| Distinct SQL statements | 1,153 in the corpus; 1,196 attributed to functions across 2,199 slots | [Verified] |

**Two facts shape everything else** and are the root cause of the whole architectural gap between the
legacy system and a modern laboratory system:

1. **The schema is mutated at run time and analytes are stored as columns.** 319 ALTER and 28 CREATE
   statements ship inside the executable. The picture table alone receives 86 ALTER statements; the CBC
   table receives 18 for differential slots; the culture table 44 for organism slots. Adding a test means
   altering a table, not inserting a row.
2. **The write path is late-bound and therefore invisible to static analysis.** No INSERT or UPDATE literal
   exists anywhere — not in 2,199 attributed SQL statements, not in 23.85 MB of decompiled C. Row deletion
   *is* fully observable: 87 DELETE statements fan out over 64 distinct tables, all guarded by patientid.
   The writes themselves happen through COM member names that the runtime resolves from project object
   tables that are not stored as text.

## 2. Component topology

    UI layer (runtime-built control trees, one dispatch table per form instance)
      |-- Specialty engines (220 table-set signatures; 219 functions above 64 KiB)
      |     |-- five Access stores + one SQL Server path
      |     |-- 126 report layouts
      |     |-- backup subsystem
      |     |-- external delivery paths (SMS gateway, e-mail helper)   [EXCLUDED by product constraint]
      |-- Report / layout engines (34 large functions with no SQL)
            |-- 13 compiled report forms
            |-- four commercial PDF output roots
            |-- print audit (printnum / resultprint / prevuser / prevdate)

There is **no server component and no persistent service**. The executable is the only holder of business
logic; everything else is a passive target it queries, launches or writes to.

## 3. The data layer — five stores, one of them obsolete

| Store | Role | Tables | Note |
|---|---|---:|---|
| DB1 | Master patient / operator database — the live system of record | 103 | Contains patients (operators), patientinfo, testtable, normalrange, and every specialty result table |
| DB3 | **Previous revision of the same database** | 90 | Same table names, smaller schema. A legacy backup copy, not a second live store |
| DB2 | Branch configuration database | 49 | Multi-branch configuration — **excluded by the single-site product constraint** |
| DB4 | System copy of the branch database | 49 | Same schema as DB2, separate file |
| DB5 | Small operational database | 3 | history, patientinfo, wasl — all three empty in the captured copy |

Plus a SQL Server path used for six tables only: lbc, igeallergy, samples, useraccounts, loger, fmf.

**[Verified] The deployment was genuinely multi-branch.** The stores DB2/DB4 hold branch configuration, the
operator table carried a branch column, and the order identifier encoded a branch digit at position 9.
This is exactly the complexity the single-site product constraint removes — and RefLab has already removed
it by owner decision (branch column, Labbranch table and the branch digit all deleted in the previous
project phase).

**[Verified] Two database dialects coexist.** The Access data-shape syntax (SHAPE / APPEND / RELATE) is
interleaved with SQL Server constructs (IDENTITY, AUTOINCREMENT, Top N), and the same logical statement
appears in both forms. 27 SHAPE statements assemble multi-table report datasets by relating the subgroup
catalogue to the test catalogue and the test catalogue to the reference ranges.

**Implication for RefLab:** one engine, one schema, no branch store, no runtime schema mutation. This is
already the direction RefLab took (decision Q1 in the repository: a single unified order-test-result table
replaces the legacy profile tables).

## 4. The core data model

### 4.1 The patient spine

| Table | Columns | Role |
|---|---:|---|
| patientinfo | 39 | The order / visit header: demographics, pricing method, discount, referral |
| patienttest | 46 | The **requested test row** — one row per test on an order, carrying the result and its lifecycle flags |
| history | 25 | Patient history: selector 1 and 2, column1 through column10 |
| patients | 33 | **The operator table** — accounts, permission grants, and a clear-text password column. Not patient demographics |

**[Verified] Naming trap:** the table named *patients* holds operators. This trap is already documented in
the RefLab repository's own legacy-evidence corpus.

### 4.2 The result representation — the single most important finding

patienttest carries a primary result column plus four numbered result columns (resultt1 through resultt4).
The SQL corpus proves both usages: a composite selection reads resultt1..resultt4 for a given testcode,
while a simple test reads only the primary column.

> **A single order-test row can therefore carry up to five result components.**
> [Verified structurally] **No field declares that a test is composite.** The component count is implicitly
> encoded by which result columns a given testcode uses, and that mapping was never recovered.

**This is the direct functional justification for RefLab's decision Q1** (unified OrderTestResult table):
the legacy model had no declarative notion of a panel, so RefLab must *supply* one (a parent test with
child analyte tests) rather than merely inherit it.

### 4.3 The lifecycle flags

Six flags ride on the result row and together define the result's state:

| Flag | Meaning |
|---|---|
| resultfinsh | results completed / finished |
| resultreview | results reviewed / validated |
| resultprint | report printed |
| give | results issued to the requester |
| sentout | the test was performed by another laboratory |
| printnum | the print sequence number (with printuser, printdate, prevuser, prevdate) |

The review chain resultfinsh → resultreview → resultprint → give is the legacy validation model. It is
**not** a Westgard-style rule evaluation: the reference system stores clinical constants but the evidence
does not establish that any rule engine evaluates results against them.

## 5. Identifier semantics — the join key of the whole system

The 13-character order identifier encodes date, operator and sequence in fixed positions:

| Slice | Length | Use | Functions using it |
|---|---:|---|---:|
| SUBSTRING(patientid,3,2) | 2 | operator key, joined against printuser | 110 |
| SUBSTRING(patientid,3,4) | 4 | operator key, longer form | 99 |
| SUBSTRING(patientid,5,2) | 2 | date, month-day form | 54 |
| SUBSTRING(patientid,5,4) | 4 | date, month-day-year form | 52 |
| SUBSTRING(patientid,10,3) | 3 | patient sequence within the day | 32 |
| SUBSTRING(patientid,2,1) | 1 | single-character slice | 58 |
| SUBSTRING(patientid,9,1) | 1 | single-character slice | 58 |

The identifier is the predicate of all 87 patient-deletion statements. In the legacy system it also carried
the branch digit at position 9. **[Verified]** RefLab has already decided: the identifier keeps its
13-character layout, but position 9 now belongs to the middle segment.

## 6. The catalogue — the numbers that were in dispute

All figures below were measured directly against the exported live row payloads, not taken from a
document's prose.

### 6.1 Test catalogue — 609 tests, 38 columns

| Measure | Value | Basis |
|---|---:|---|
| Rows in the test catalogue | **609** | [Verified] live export, records_exported = 609, failed = 0 |
| Columns | **38** | [Verified] 38 distinct keys across all 609 exported rows |
| Distinct work-sheet / profile names | 241 | [Verified] |
| Distinct history names | 379 | [Verified] |
| Distinct sample types | 70 | [Verified] |
| Distinct pricing-log groups | 7 | [Verified] |
| Rows carrying an Arabic test name | present (testnamear) | [Verified] e.g. FBG → "سكر صائم" |

**Resolution of the "37 versus 38" conflict:** the live export yields exactly **38**. The figure 37 is not
supported by the row payload. The correct catalogue column count is **38**.

### 6.2 Clinical sub-groups — 48 rows, no Arabic names

| Measure | Value | Basis |
|---|---:|---|
| Rows in the sub-group table | **48** | [Verified] live export, records_exported = 48 |
| Code range | 1 to 50, **not contiguous** (1–35, 37–45, 47–50; 36 and 46 absent) | [Verified] |
| Rows with a non-empty Arabic name | **0 of 48** | [Verified] — every arname field is empty |
| Rows flagged as delete-protected | 40 of 48 | [Verified] |

**Resolution of the "48 versus 38" conflict:** these were never competing counts of the same thing.
**48 is the number of clinical sub-groups** (rows in the sub-group catalogue); **38 is the number of
columns in the test catalogue**. The apparent contradiction was an artefact of two different measures
being compared. Both are correct in their own context.

**Consequence for RefLab:** the Arabic name column exists in the schema but is **empty for every one of the
48 sub-groups**. The handoff's instruction not to invent or fabricate Arabic sub-group names is therefore
**[Verified]** against the primary data. Sub-group Arabic naming is an owner-content task, not an
engineering task.

### 6.3 Reference ranges — 1,152 rows

| Measure | Value | Basis |
|---|---:|---|
| Rows | **1,152** | [Verified] live export, records_exported = 1152 |
| Columns | 18 | [Verified] |
| Distinct tests covered | 319 distinct testcode values (317 distinct short names) | [Verified] |
| Distinct reference-range descriptions | 469 | [Verified] |
| Sex dimension | All / Male / Female / blank | [Verified] |
| Age dimension | lower age, upper age, unit in Days / Mons. / Years | [Verified] |
| Units in use | 50 distinct | [Verified] |
| Exception markers | nolowexe and nohighexe ("Low" / "High") | [Verified] |
| Range-kind marker | a REFRANGE column added at run time by ALTER | [Verified] |

**Resolution of the "852 versus 1,152" conflict:** the earlier assembled specification (generation G3 of
the archive) **explicitly annotates its own 852 figure as contradicted by the live store and states 1,152**.
The live export confirms 1,152. **Resolved: 1,152 rows.** The earlier figure was a Stage-1 estimate; it is
retained here with its context rather than silently discarded.

### 6.4 The three taxonomies must not be conflated

This is the single most important conceptual point for planning.

| Taxonomy | Count | Source of truth | What it is |
|---|---:|---|---|
| **Clinical sub-groups** | 48 | Sub-group table rows | The clinical grouping of tests (Blood Glucose, Liver Functions, TORCH Screen…). Used for selection and grouping on screen. |
| **Result-profile tables** | ~96 (legacy figure); **48** discipline tables in the four operational stores; 38 tables in the two patient/master stores | Schema table inventory | The per-discipline tables that physically hold analyte columns. **Not a clinical taxonomy — a storage artefact.** |
| **Reporting disciplines** | 22 | Report-template corpus | The discipline *titles* printed on report sheets: MICROBIOLOGY, MOLECULAR BIOLOGY, BIOCHEMISTRY, HEMATOLOGY, ENDOCRINOLOGY, SEROLOGY, IMMUNOLOGY, CYTOPATHOLOGY, VIROLOGY, CROSS MATCHING, CSF EXAMINATION, BONE MARROW EXAMINATION, SERODIAGNOSIS, SEMEN ANALYSIS, POST-COITAL, PROSTATIC DISCHARGHE, CALCULI ANALYSIS, TORCH SCREEN, MANTOUX PPD, URINALYSIS, AUTOMATED URINALYSIS, ZN Film. |

**Resolution of the "~96 per-test result profiles" figure:** it is a **legacy evidence-corpus figure**, produced
by enumerating profile-shaped tables across three captured Access stores and the SQL-Server-side tables.
It is a superset. Measured against the single current deployment described by the documentation package,
the directly countable figures are **48 discipline tables present in all four operational stores** and
**39 of them carry the 8-to-40-column analyte shape**. Therefore **96 must not be read as "96 disciplines to
implement"**. The operational planning number is the 48-row sub-group catalogue and the 22 report
disciplines; the ~96 figure is a storage-bloat metric that decision Q1 already set out to eliminate.

## 7. Specialty engines — the behavioural core

The legacy application is not a general LIMS with configurable tests. It is **one compiled engine per
discipline**, each hard-wired to its own table, its own report layout and its own form:

| Property | Value |
|---|---|
| Distinct table-set signatures | 220 |
| Functions above the 64 KiB decompiler ceiling | 219 (largest: 439,730 bytes) |
| Engines that carry SQL | 928 of 969 |
| Shared infrastructure | 61 functions own the sub-group table; 120 own the history table |
| Short-variant twin pairs | **36** discipline pairs, each with a dedicated near-identical engine |
| Same-layout clones (no layout) | 327 additional pairs |

The 36 short-variant pairs are exact twins: identical instruction count, identical reference count,
identical table set — differing only in which layout file they open (for example the CBC layout and the
CBC_S layout) and in their form dispatch table. **[Not determined]** whether the short form is a separate
user-visible screen or the same screen rendered narrower, because the layout file contents were never
captured.

**Reconstructed result-entry screen behaviour** (from the engine profile):

1. the control tree is built at run time (81,020 object instantiations and 240,366 COM error checks in the
   failed engines alone);
2. the form binds to its own dispatch table;
3. control properties are set at run time — Caption, Font, Bold, ForeColor, Left, Size, Visible, Underline;
4. the specialty's table and the shared sub-group and history tables are read;
5. the grid is filled from the specialty table and bounded by the limit columns lowlimit, highlimit,
   nolowexe, nohighexe;
6. the result row is written (late-bound);
7. the report sheet is rendered from the layout file.

## 8. Reporting and printing

| Measure | Value | Basis |
|---|---:|---|
| Report layout files referenced | 126 (68 full + 58 short variants) | [Verified] |
| Layouts named by the targeted functions | 65, of which 15 have a full/short pair | [Verified] |
| Engines that open at least one layout | 248 | [Verified] |
| Compiled per-specialty report forms | 13 | [Verified] |
| Commercial PDF output roots | 4 | [Verified] |
| Print audit fields | printnum, resultprint, prevuser, prevdate, edituser, editdate | [Verified] |
| Date / time formats in the corpus | dd-MMM-yyyy, dddd dd MMM yyyy, hh:nn AM/PM, dd-MMM | [Verified] |
| Print-sequence origin | a configurable literal, not hard-coded | [Verified] |
| Report strip configuration | read from the report-view table by strip number and description | [Verified] |

**[Verified] The legacy PDF path was a hard-coded third-party printer driver** (a Bullzip PDF Printer
device name, with the driver override recorded in 217 of 228 report-template files). RefLab decision Q4
already records that this path is **replaced, never reproduced** — the correct call, because it was a
third-party driver dependency, not vendor business logic.

**[Not determined]** the content and semantics of the layout files themselves — column widths, which
sections print, and what the short-variant suffix changes.

## 9. Billing

    test catalogue (patient price, lab price, sample type)
      -> price list / price menu
        -> order header (pricing method, discount basis, computed total)
          -> payment rows (amount)
            -> patient total, with duplicate detection by counting patientid against the summed amount

**[Verified]** Monetary values were stored as Double in the legacy system. RefLab decision Q6 already
corrects this to decimal — a data-integrity correction, explicitly approved.

## 10. Security and permissions as they were

| Finding | Basis |
|---|---|
| The operator table carries 17 permission-grant columns (grant1 through grant17), plus a secondary password word and a branch column | [Verified] schema + ALTER history |
| A clear-text password column was added to the operator table at run time | [Verified] |
| Connection strings were held **inside the database** — the SQL account table was altered to carry host, drive and type columns | [Verified] |
| A first-run / activation password procedure is documented in the shipped setup manual | [Verified] |
| The administrative role literal exists and its role is established in the legacy corpus | [Verified] |

**[Verified] The legacy security posture is unacceptable for a modern product**: credentials in clear text
inside the database, connection strings inside the database, and permission expressed as 17 ad-hoc grant
columns rather than a role model. RefLab already replaces this with a permission collection, PBKDF2
password hashing and a session abstraction — a correct and already-approved correction.

## 11. Integrations — and the constraint that removes most of them

| Integration | Legacy behaviour | RefLab product constraint |
|---|---|---|
| Hosted SMS gateway, driven through Internet Explorer COM automation | 55 literal occurrences; four dedicated SMS tables (sender, list, groups, template) all mutated at run time | **Prohibited.** Not to be reimplemented |
| E-mail delivery helper | Present | **Prohibited.** Not to be reimplemented |
| External result-sharing portal | Present in the legacy corpus | **Prohibited.** Not to be reimplemented |
| PDF output | Four commercial PDF roots | **In scope**, via the modern PDF renderer, minus the hard-coded driver |
| WMI hardware query | Win32_Processor | **Out of scope** — no functional requirement survives it |
| Browser COM automation | Used only as the SMS transport | **Out of scope** — disappears with the SMS path |
| Backup subsystem | Script-driven, invoked with an /i flag; the restore path was never captured | **In scope** — but must be redesigned, not reproduced |
| Branch configuration store and branch digit in the identifier | Present | **Prohibited** by the single-site constraint |

**This is an important net effect: roughly a third of the legacy system's external surface is removed by
the owner's own constraints, and another third (branch handling, clear-text credentials, run-time schema
mutation, the 96-table storage bloat) is removed by the approved design decisions. The remaining target is
a clean single-site, bilingual, LAN laboratory system.**

## 12. Operational expectations

| Area | Legacy behaviour | Basis |
|---|---|---|
| Installation | Installer media with per-OS cabinet payloads and a manifest; a VB6 runtime redistributable; a documented activation procedure; a required font install step | [Verified] |
| Configuration | An application-wide settings file, a patient/result data settings file, an identification-card settings file, plus thousands of per-test report template keys | [Verified] |
| Data root | The application attaches to a configurable data root; the branch database and the master database are separate files | [Verified] |
| Backup | Script-driven, invoked with the /i flag | [Verified] |
| Restore | **Never captured** | [Not determined] |
| Print architecture | Six printer roles — report printer, patient-card printer, work-sheet printer and others — mapped per configuration | [Verified] |
| Work sheets | Per-test INI/RTF report templates: 228 files, with item counts from 0 to 561 | [Verified] |
| Report normalisation | 12 distinct spellings of the reference-range heading, including a vendor typo | [Verified] |
| Work-station model | The legacy product was a single-workstation desktop app with a local Access file | [Verified] |
| Target operating model | **One site, several LAN workstations, one central database** | Owner constraint |

**[Verified]** The legacy print architecture already had six distinct printer roles. That is a *good*
pattern and should be preserved: laboratory printing is not one destination.

## 13. What the supplied documentation explicitly leaves undetermined

| # | Question | Can it be closed from the material in hand? |
|---|---|---|
| Q1 | The true total function count (analysis timed out; 7,697 code sites have instructions but no function) | **No** — and not needed for planning |
| Q2 | Internal statement order inside the 329 reconstructed engines | **No** — and not needed for planning |
| Q3 | The ADO / Recordset member names used at run time | **No** — requires parsing the legacy object tables |
| Q4 | Which statements perform the write | **No** — follows Q3 |
| Q5 | The validation algorithm of each specialty form | **Partly** — the limit columns and the comparison semantics are known; the exact comparison is not |
| Q6 | Whether the earlier build differs materially | **No** — the earlier executable is not in the acquired set |
| Q7 | Which tables have declared primary and foreign keys | **Yes, partially** — the relationship evidence carries a constraint-captured column; declared relationships remain unavailable, so relationships must be modelled from index columns and co-query patterns |
| Q8 | The 14 SQL table names with no captured schema | **Yes** — 11 are truncation fragments, 4 are SQL-Server-side, 1 is the WMI table |
| Q9 / Q10 | Layout file contents and the meaning of the short variant | **No** — and it does not need to be, because the modern system does not reproduce layout files |
| Q11 | The four tables the application never queries | **Yes** — identified as interface / report-view tables |
| Q12 | Whether the exported row payloads are real or pseudonymised | **Yes — resolved.** They are pseudonymised |
| Q13 / Q14 | The content of the compiled report forms; whether the clinical calculation helper computes or formats | **No** — and both are out of the modern product scope |
| Q15 | How the SMS gateway was invoked and what triggered it | **Out of scope** — the SMS path is prohibited |
| Q16 | The restore procedure behind the backup script | **No** — and this one *does* matter, because the modern product must define its own restore procedure |
| Q17 | Where the print-sequence origin is configured | **No** — but the modern design can define it explicitly |
| Q18 | One database engine or two | **Resolved by constraint and by approved decision Q1** — one engine |
| Q19 | Keep the analyte-as-column schema or normalise it | **Resolved by approved decision Q1** — normalise |
| Q20 | Reproduce delete-then-write, or move to a different history model | **Decision required from the owner** (see the owner-decision register) |
| Q21 | Keep the short-variant dual-form layout | **Resolved by design** — one modern report definition per discipline |

**Of the 21 open questions in the supplied package, 9 are resolved from material already in hand, 8 are
genuinely unreachable and outside the modern product scope, and 4 are either partially resolved or
elevated into explicit owner decisions.**
