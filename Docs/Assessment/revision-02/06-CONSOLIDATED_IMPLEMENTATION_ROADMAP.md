# 06 — Consolidated Implementation Roadmap

**From the actual current state of RefLab to final production release.**
**Repository assessed at:** c61ed014ea07bf4394361dd1d0e34f0142aa3a4b (branch main)
**Scope:** every confirmed gap in the 79 use cases, the six workflows, the specialised laboratories, the
bilingual requirement, the technical foundations and the production environment. No task exists for a
capability that is already implemented and verified.

**Task families:** PAT patients · AUD auditing · RES results · RPT reporting · CAT catalogue ·
CFG configuration · IDN identity · BIL billing · PAR parties · SND send-out · MIC microbiology ·
DRV derivation · STA statistics · WKS worksheets · I18N localisation · ARC architecture · DB database ·
TST testing · EXC exclusions · DOC documentation · DEP deployment · REL release.

---

## 1. The shape of the work

| Stage | Name | Tasks | Nature |
|---|---|---:|---|
| **1** | Remaining core functional development | 30 | **Confirmed defects.** Behaviour exists but does not do what the laboratory needs |
| **2** | Workflow completion and integration | 24 | **Missing behaviour and missing content.** The catalogue, the report pipeline, the specialisations, the send-out chain |
| **3** | Quality, reliability and security | 14 | Concurrency, guards, exclusions, documentation integrity, test capability |
| **4** | Bilingual operation and right-to-left | 10 | The established product requirement |
| **5** | Production readiness, deployment and release | 25 | Server, configuration, packaging, printers, backup, restore, recovery, handover |

**Total: 118 tasks.** Of these, **83 are engineering work with a defined acceptance condition** and **20 are
owner-gated or owner-content**.

**The two findings that shape everything else:**

1. **A confirmed defect in the accession number.** The operator types 13 characters and the system stores a
   different 13 characters, with positions 1-2 and 3-4 exchanged. The accession number is the laboratory's
   filing key and the barcode on the specimen label. **TASK-PAT-08 is the next task.**
2. **The catalogue is empty.** The mechanism for every discipline exists — 47 legacy disciplines, 609 tests,
   1,152 reference ranges — and **none of it is loaded**. A fresh installation can register a patient and
   create an order but has nothing to order and nothing to report.

---

## 2. Stage 1 — Remaining core functional development

*Every task here is a confirmed defect with evidence. Nothing in this stage needs a product decision unless
stated.*

| ID | Task | Priority | Depends on | Use cases | Readiness |
|---|---|---|---|---|---|
| **TASK-PAT-08** | **Correct the transposition of the order-identifier segments** | **1** | — | PAT-08, PAT-07, PAT-09 | **Ready** |
| TASK-PAT-01 | Duplicate-patient prevention on registration | 2 | — | PAT-02 | **Ready** |
| TASK-PAT-02 | Honour the CreateOrder branch | 2 | — | PAT-02 | **Ready** |
| TASK-PAT-03 | Uniqueness constraint on the order identifier | 3 | OD-A, TASK-DB-02 | PAT-08 | Ready after owner approval |
| TASK-DB-02 | Order-identifier reconciliation report | 3 | — | PAT-08 | **Ready** |
| TASK-PAT-04 | Patient-history read and write surface | 4 | — | PAT-04 | **Ready** |
| TASK-PAT-05 | Patient-picture surface, slot selection, unique (PatientId, Slot) | 4 | — | PAT-05 | **Ready** |
| TASK-PAT-07 | Route the identifier action through the allocate query | 5 | TASK-PAT-08 | PAT-07, PAT-08 | Ready after TASK-PAT-08 |
| TASK-PAT-09 | Patient-search paging control | 5 | — | PAT-01 | **Ready** |
| TASK-AUD-01 | All four attendance events, and a query to read the log back | 3 | — | AUD-01 | **Ready** |
| TASK-AUD-02 | Reception-desk audit trail completeness, refresh, permission | 3 | — | AUD-02 | **Ready** |
| TASK-RES-02 | Reconcile the entered unit with the reported unit | 3 | OD-B | RES-01, RES-08 | Ready after owner answer |
| TASK-RES-11 | Additional slots: immutability after review, report, surface | 3 | — | RES-02 | **Ready** |
| TASK-RES-12 | Persist the derivation provenance of a ratio | 4 | — | RES-03 | **Ready** |
| TASK-RES-13 | The reference-range creation screen path | 2 | — | CAT-06 | **Ready** |
| TASK-MIC-01 | Amend a recorded culture; link it to the result pipeline | 3 | — | MIC-01 | **Ready** |
| TASK-MIC-02 | Amend the antibiotic symbol, scientific name and culture type | 3 | — | MIC-02 | **Ready** |
| TASK-MIC-03 | Farm-result screen path and update preservation | 3 | — | MIC-04 | **Ready** |
| TASK-DRV-03 | Read the international-sensitivity-index factor from the constant | 3 | OD-C | DRV-03 | Ready after owner answer |
| TASK-STA-01 | Statistics: the dead year parameter, unit consistency, query efficiency | 3 | — | STA-01 | **Ready** |
| TASK-WKS-01 | Test-group work-sheet surface and returned path | 4 | — | WKS-01 | **Ready** |
| TASK-WKS-02 | Patient-group work-sheet surface, returned path, empty-selection refusal | 4 | — | WKS-02 | **Ready** |
| TASK-BIL-01 | Record the computed commission in a ledger | 4 | — | BIL-03 | **Ready** |
| TASK-BIL-03 | Hand-over: reconcile the settled amount, safe receipt number, validate the payment type | 2 | — | RES-09, BIL-01 | **Ready** |
| TASK-IDN-01 | Permission-gate the operator list and the audit trail | 3 | — | IDN-06, AUD-02 | **Ready** |
| TASK-CAT-07 | Guard the protected test's analyte name as its number and name are guarded | 2 | — | CAT-03 | **Ready** |
| TASK-CAT-08 | Test-group creation: refuse a missing code, safe code allocation | 3 | — | CAT-04 | **Ready** |
| TASK-CAT-09 | Persist and amend the sub-group delete-protection flag | 3 | — | CAT-05 | **Ready** |
| TASK-CAT-10 | The reference-range creation screen path and the pregnancy factor | 3 | — | CAT-06 | **Ready** |
| TASK-CAT-11 | Clear a condition on a reference range; amend the age band | 3 | — | CAT-07 | **Ready** |
| TASK-CAT-13 | Amend the abbreviation text; refuse a duplicate | 2 | — | CAT-10 | **Ready** |
| TASK-CAT-14 | Case-insensitive duplicate handling for units, factors, abbreviations, conditions | 2 | — | CAT-11, CAT-10, CFG-04 | **Ready** |
| TASK-IDN-01 | Make sign-in indistinguishable for an unknown name and a wrong password; throttle failures | 2 | — | IDN-01 | **Ready** |
| TASK-IDN-02 | Own the password change: ownership check, session invalidation, audit | 2 | — | IDN-02 | **Ready** |
| TASK-IDN-03 | Reject undefined permission ordinals; allocate the identifier in the database | 2 | — | IDN-03 | **Ready** |
| TASK-IDN-04 | Duplicate-name check, clearable role caption, session termination, last-administrator guard | 2 | — | IDN-04 | **Ready** |
| **TASK-IDN-05** | **Bind the permission picker to the command so that applying cannot strip permissions** | **1** | — | IDN-05 | **Ready** |
| TASK-IDN-06 | Permission-gate and authenticate the operator register and its screen | 1 | TASK-IDN-05 | IDN-06 | **Ready** |
| TASK-BIL-02 | Permission-gate and page the payment ledger | 2 | — | BIL-02 | **Ready** |
| TASK-BIL-04 | Enforce the currency guard in the period stock take; one basis for both columns | 2 | OD-O | BIL-04 | Ready after owner answer |
| TASK-BIL-05 | Enforce the currency guard in the scoped stock take; align the basis; expose the scope | 2 | OD-O | BIL-05 | Ready after owner answer |
| TASK-BIL-06 | Fix the account-type default and the wrong field the screen sends | 3 | — | BIL-06 | **Ready** |
| TASK-PTY-01 | Allocate the price-list identifier in the database; unique logical key; amendable analyte and list name | 2 | — | PAR-01 | **Ready** |
| TASK-PTY-02 | Allocate the physician identifier in the database; amendable code and name; duplicate code as a conflict | 2 | — | PAR-02 | **Ready** |
| TASK-PTY-03 | Audit the printed price list, print its currency, assert its content | 3 | — | PAR-03 | **Ready** |
| TASK-CFG-01 | A read-only settings query, so that reading does not write | 2 | — | CFG-01, RPT-02 | **Ready** |
| TASK-CFG-02 | Validate the enumerated settings with IsInEnum | 3 | — | CFG-02 | **Ready** |
| TASK-CFG-03 | Clear the receipt and report header and footer texts | 3 | — | CFG-03, RPT-02 | **Ready** |

### The six defects that are Stage 1's core

**TASK-PAT-08 — the accession-number transposition.** *Ready for implementation. The next task.*
One method, one test. The domain is correct and must not change; the screen passes the first two segments
swapped. Detail in deliverable 08.

**TASK-PAT-01 — duplicate-patient prevention.** The domain does not check, and four other entities do.
A case-insensitive match on name and telephone, surfacing the existing record rather than creating a second
one. No schema change: the existing index on the patient's name and telephone supports the lookup.

**TASK-RES-02 — the unit that is entered but never read.** The operator types a unit; the report prints the
unit captured from the reference range at ordering time; where no range applies, the unit column is empty.
This is a **silent divergence between what the technologist entered and what the report says**. The fix has
two candidate behaviours — the catalogue unit always wins, or the entered unit is recorded and printed — and
that is a small product question (OD-B).

**TASK-BIL-03 — the account can be closed without being paid.** The hand-over records whatever amount is
handed in; nothing compares it with the amount due. The order can be marked complete with nothing paid, and
the invoice then disagrees with the order's state. The receipt number is also a maximum-plus-one over a
separate query, so two concurrent hand-overs can collide.

**TASK-CAT-13 — the abbreviation text can never be amended.** The command accepts it, the validator
requires it, and the handler drops it. A mistyped abbreviation can only have its expansion corrected.

**TASK-AUD-01 — the attendance log records one of four events and cannot be read back.** The screen always
sends "started work"; there is no query for the history, so the persisted log is invisible after the
session ends.

---

## 3. Stage 2 — Workflow completion and integration

*Missing behaviour and missing content. This is where the laboratory becomes usable.*

| ID | Task | Priority | Depends on | Readiness |
|---|---|---|---|---|
| **TASK-CAT-02** | **Seed the test catalogue, the reference ranges, the units, the conversions, the abbreviations and the price list** | **1** | OD-D | Ready after owner decision |
| **TASK-CAT-01** | **Seed the 48 clinical sub-groups** | **1** | OD-E | Ready after owner decision |
| **TASK-CAT-16** | Seed the clinical constants group and the prothrombin calibration curve | 1 | OD-D | Ready after owner decision |
| TASK-CAT-17 | Per-discipline coverage report over the 47 disciplines | 2 | TASK-CAT-02 | Ready after TASK-CAT-02 |
| **TASK-RES-09** | **A qualitative result that carries an abnormal flag** | **1** | TASK-CFG-06, OD-F | Ready after owner answer |
| TASK-CFG-06 | A result-type and qualitative-outcome configuration | 2 | OD-F | Ready after owner answer |
| TASK-RES-08 | The unit written onto the order comes from the analyte when no range applies | 3 | TASK-RES-02 | Ready after TASK-RES-02 |
| TASK-CAT-04 | Age normalisation: a patient with no recorded age must not receive an infant band | 2 | OD-G | Ready after owner answer |
| TASK-RPT-01 | One document composition: the exporter must write what the renderer produced | 2 | — | **Ready** |
| TASK-RPT-02 | Carry the laboratory settings into the document: paper size, margins, background, layout text, secondary header, logos, dimensions, heading mode | 2 | TASK-CFG-01 | **Ready** |
| TASK-RPT-03 | Print the sequence number on the report and name the file with the identifier | 2 | — | **Ready** |
| TASK-RPT-06 | Print the additional result slots | 3 | TASK-RES-11 | Ready after TASK-RES-11 |
| TASK-RPT-07 | Unify the two report paths: heading mode, comments, critical range, section naming | 2 | TASK-RPT-01 | **Ready** |
| TASK-RPT-08 | Validate the destination directory; do not leave an orphaned file when the save fails | 3 | — | **Ready** |
| TASK-RPT-09 | Make the printer bindings determine where the document is sent | 3 | — | **Ready** |
| TASK-RPT-10 | Print the barcode on the identification card; audit the card | 3 | — | **Ready** |
| TASK-RPT-11 | Print the money on the invoice; print the order's own currency | 2 | — | **Ready** |
| TASK-RPT-12 | The consolidated report: reviewed results only, a summary, an audit row | 2 | — | **Ready** |
| TASK-RPT-13 | Print the column headings on the empty report template | 3 | — | **Ready** |
| TASK-RPT-04 | A reprint and correction path | 4 | OD-H | Ready after owner approval |
| TASK-SND-01 | Mark the test as sent out; record the destination and the prices | 2 | — | **Ready** |
| TASK-SND-02 | Record who dispatched the sample; refuse a second dispatch | 3 | TASK-SND-01 | **Ready** |
| TASK-SND-03 | Record who settled, and the amount; reach the accounting ledger | 3 | TASK-SND-01 | **Ready** |
| TASK-SND-04 | List the sample dispositions; allow a disposition to be voided | 3 | — | **Ready** |

### The five Stage 2 tasks that matter most

**TASK-CAT-02 and TASK-CAT-01 — the catalogue.** The content is measured exactly: **609 tests over 38
columns, 48 sub-groups with non-contiguous codes 1-35, 37-45 and 47-50, 1,152 reference ranges over 18
columns covering 319 test codes, 469 range descriptions and 50 units, 70 units, 167 conversion factors,
650 abbreviations, the clinical constants, the prothrombin calibration curve and the price list.** The
structure is known; the content is ready to load; and every ordinary discipline, every multi-slot discipline
and every specialised model depends on it.

**TASK-RES-09 — the qualitative result.** The classification policy requires a numeric value, so a
**positive** urine pregnancy test, a positive TORCH IgM, a positive hepatitis marker, a positive Widal
titre, a positive Monospot or a positive drugs-of-abuse screen is classified as null and prints an **empty
classification cell**. A positive qualitative result is visually indistinguishable from an unremarkable one
on the printed report. This is the highest-value clinical gap in the project, and it needs the outcome
vocabulary first (TASK-CFG-06) and the laboratory's decision on that vocabulary (OD-F).

**TASK-RPT-01 and TASK-RPT-02 — the document.** The renderer composes a document and the exporter then
**re-composes the PDF independently**, so the exported file does not come from the renderer's composition and
the two have already diverged — the exporter renders the logo and places the signature in the content
column, the renderer places the signature in the page footer. Separately, **nine laboratory settings that
the administrator can configure never reach the document**: the paper size, the four margins, the
background colour, the layout text, the secondary header, the report logo path and the logo dimensions.

**TASK-SND-01 — the send-out chain.** Three domain methods that mark the test as sent, sent out and
configured for referral **have no caller anywhere in the source**, so the operator's own test row never
shows that the test went to another laboratory, and the destination and prices a caller supplies are never
recorded. The referral is invisible from the test it belongs to.

---

## 4. Stage 3 — Quality, reliability and security

| ID | Task | Priority | Depends on | Readiness |
|---|---|---|---|---|
| TASK-ARC-01 | A concurrency token on the concurrently edited aggregates | 1 | — | **Ready** |
| TASK-ARC-02 | Enforce the token and translate the conflict | 1 | TASK-ARC-01 | **Ready** |
| TASK-ARC-03 | The concurrency migration — owner-gated, additive, backfilling | 2 | TASK-ARC-02, owner approval | Ready after owner approval |
| TASK-ARC-04 | Narrow the write pattern to the columns actually changed | 2 | TASK-ARC-01 | **Ready** |
| TASK-ARC-05 | A SQL Server execution strategy with transient-fault retry | 3 | — | **Ready** |
| TASK-DB-01 | The order identifier uniqueness constraint | 2 | OD-A, TASK-DB-02 | Ready after owner approval |
| TASK-EXC-01 | Extend the delivery-exclusion guard to all four layers; cover e-mail, HTTP and sharing | 2 | — | **Ready** |
| TASK-EXC-02 | Extend the branch-exclusion guard to all four layers | 2 | — | **Ready** |
| TASK-EXC-03 | Add an analyzer-exclusion guard — there is none today | 2 | — | **Ready** |
| TASK-DOC-01 | Repair the use-case drift guard and regenerate the inventory | 1 | — | **Ready** |
| TASK-DOC-02 | Extend the knowledge-base checker to the documents it does not scan | 2 | TASK-DOC-01 | **Ready** |
| TASK-DOC-03 | Encode the documentation precedence | 3 | TASK-DOC-01 | **Ready** |
| TASK-DOC-04 | Correct the six provable contradictions | 2 | TASK-DOC-01 | **Ready** |
| TASK-DOC-05 | Tooling hygiene and the screen-index gap | 3 | — | **Ready** |
| TASK-TST-01 | A Windows-capable test agent | 1 | — | **Ready** |
| TASK-TST-02 | Cover every view model; add the coverage guard | 2 | TASK-TST-01 | Ready after TASK-TST-01 |
| TASK-TST-03 | The concurrency suite on real SQL Server | 2 | TASK-ARC-02, TASK-DB-01 | Ready after those |
| TASK-TST-04 | Behavioural presentation tests replacing the source-text guards | 2 | TASK-TST-01 | Ready after TASK-TST-01 |
| TASK-TST-05 | Permanent constraint guards for the prohibited capabilities | 2 | TASK-EXC-01..03 | **Ready** |
| TASK-TST-06 | The build and test pipeline | 1 | TASK-TST-01 | Ready after TASK-TST-01 |

---

## 5. Stage 4 — Bilingual operation and right-to-left

*The established product requirement. Each task is Verified — Not Implemented.*

| ID | Task | Priority | Depends on | Readiness |
|---|---|---|---|---|
| TASK-I18N-01 | One key namespace with parallel values; replace the disjointness guard with a parity test | 1 | TASK-I18N-05 | **Ready** |
| TASK-I18N-02 | The runtime language switch and dynamic resource resolution | 1 | TASK-I18N-01 | Ready after TASK-I18N-01 |
| TASK-I18N-03 | Bind the layout direction to the active language | 1 | TASK-I18N-02 | Ready after TASK-I18N-02 |
| TASK-I18N-04 | Culture-aware dates, numbers and currency | 1 | TASK-I18N-02 | Ready after TASK-I18N-02 |
| TASK-I18N-05 | Extend the verified Arabic label register; store the preference locally | 1 | OD-I | Ready after owner content |
| TASK-I18N-06 | One canonical reference-range heading in both languages | 3 | TASK-I18N-01 | Ready after TASK-I18N-01 |
| TASK-I18N-07 | A culture-aware report renderer, with an Arabic report body | 1 | TASK-I18N-01, TASK-I18N-04 | Ready after those |
| TASK-I18N-08 | Localised validation, error and notification messages | 2 | TASK-I18N-01 | Ready after TASK-I18N-01 |
| TASK-I18N-09 | The screen-by-screen bilingual completion | 1 | TASK-I18N-01, 03, 04, 08 | Ready after those |
| TASK-I18N-10 | The permanent bilingual guards | 2 | TASK-I18N-01 | Ready after TASK-I18N-01 |

---

## 6. Stage 5 — Production readiness, deployment and release

| ID | Task | Priority | Depends on | Readiness |
|---|---|---|---|---|
| TASK-DEP-01 | The server specification | 1 | — | **Ready** |
| TASK-DEP-02 | Server installation and hardening | 1 | TASK-DEP-01 | Ready after TASK-DEP-01 |
| TASK-DEP-03 | Database creation and the owner-gated migration application | 1 | TASK-DEP-02, TASK-ARC-03, TASK-DB-01 | Ready after those |
| TASK-DEP-04 | A per-workstation configuration file; a loud failure in packaged builds | 1 | — | **Ready** |
| TASK-DEP-05 | The workstation prerequisites | 2 | — | **Ready** |
| TASK-DEP-06 | The versioned installation package | 1 | TASK-DEP-04, TASK-DEP-05 | Ready after those |
| TASK-DEP-07 | The installation and configuration guide | 2 | TASK-DEP-06 | Ready after TASK-DEP-06 |
| TASK-DEP-08 | The printer-role deployment across the LAN | 2 | TASK-DEP-05, TASK-RPT-09 | Ready after those |
| TASK-DEP-09 | The barcode and label device behaviour | 3 | TASK-DEP-05 | Ready after TASK-DEP-05 |
| TASK-DEP-10 | A database-backed print sequence allocation | 1 | TASK-DEP-03 | Ready after TASK-DEP-03 |
| TASK-DEP-11 | The change-tracker and query-tracking policy for long sessions | 2 | TASK-ARC-04 | **Ready** |
| TASK-DEP-12 | The backup procedure and schedule | 1 | TASK-DEP-03 | Ready after TASK-DEP-03 |
| TASK-DEP-13 | The restore procedure | 1 | TASK-DEP-12 | Ready after TASK-DEP-12 |
| TASK-DEP-14 | The recovery objective and the disaster procedure | 2 | TASK-DEP-13 | Ready after TASK-DEP-13 |
| TASK-DEP-15 | The server-rebuild procedure | 3 | TASK-DEP-14 | Ready after TASK-DEP-14 |
| **TASK-DEP-16** | **The restore rehearsal — a gate before the first production day** | **1** | TASK-DEP-13 | Ready after TASK-DEP-13 |
| TASK-DEP-17 | The operator account policy | 2 | — | **Ready** |
| TASK-DEP-18 | The workstation security baseline | 2 | TASK-DEP-17 | Ready after TASK-DEP-17 |
| TASK-DEP-19 | The permission review against the real job functions | 2 | TASK-DEP-17, TASK-IDN-01 | Ready after those |
| TASK-REL-01 | The catalogue and data migration reconciliation | 2 | TASK-CAT-02, TASK-DEP-03, OD-D | Ready after those |
| TASK-REL-02 | The acceptance scenario in both languages | 1 | Stages 1-5 | Ready after the stages |
| TASK-REL-03 | The operator handbook | 2 | TASK-REL-02 | Ready after TASK-REL-02 |
| TASK-REL-04 | The administrator and support handbook | 2 | TASK-DEP-07, 12, 13, 14, 16, 17 | Ready after those |
| TASK-REL-05 | The release gate execution | 1 | All | Ready after all |
| TASK-REL-06 | The support model handover | 3 | TASK-REL-04 | Ready after TASK-REL-04 |

---

## 7. Dependencies, and what can start now

### The critical path to the first production day

    TASK-PAT-08  (identifier transposition)
      -> TASK-PAT-01  (duplicate patients)
      -> TASK-CAT-02  (catalogue seed)
      -> TASK-REL-01  (reconciliation)
      -> TASK-REL-02  (acceptance)  ->  TASK-REL-05  (release gate)

    TASK-ARC-01 -> ARC-02 -> ARC-03 -> DB-01 -> DEP-03 -> DEP-12 -> DEP-13 -> DEP-16 [GATE]

    TASK-I18N-05 -> I18N-01 -> I18N-02 -> I18N-04 -> I18N-07 -> I18N-09 -> REL-02

### Ready for implementation immediately — 60 tasks

TASK-PAT-08 · TASK-PAT-01 · TASK-PAT-02 · TASK-PAT-04 · TASK-PAT-05 · TASK-PAT-09 · TASK-DB-02 ·
TASK-AUD-01 · TASK-AUD-02 · TASK-RES-11 · TASK-RES-12 · TASK-RES-13 · TASK-MIC-01 · TASK-MIC-02 ·
TASK-MIC-03 · TASK-STA-01 · TASK-WKS-01 · TASK-WKS-02 · TASK-BIL-01 · TASK-BIL-03 · TASK-IDN-01 ·
TASK-CAT-05 · TASK-CAT-07 · TASK-IDN-01 … TASK-IDN-06 · TASK-BIL-02 · TASK-BIL-06 · TASK-PTY-01 … TASK-PTY-03 · TASK-CAT-08 · TASK-CAT-09 · TASK-CAT-10 · TASK-CAT-11 · TASK-CAT-13 ·
TASK-CAT-14 · TASK-CFG-01 · TASK-CFG-02 · TASK-CFG-03 · TASK-RPT-01 · TASK-RPT-02 · TASK-RPT-03 ·
TASK-RPT-07 · TASK-RPT-08 · TASK-RPT-09 · TASK-RPT-10 · TASK-RPT-11 · TASK-RPT-12 · TASK-RPT-13 ·
TASK-SND-01 · TASK-SND-02 · TASK-SND-03 · TASK-SND-04 · TASK-ARC-01 · TASK-ARC-02 · TASK-ARC-04 ·
TASK-ARC-05 · TASK-EXC-01 · TASK-EXC-02 · TASK-EXC-03 · TASK-DOC-01 … TASK-DOC-05 · TASK-DEP-01 ·
TASK-DEP-04 · TASK-DEP-05 · TASK-DEP-11 · TASK-DEP-17

### Ready after an owner decision — 20 tasks

TASK-PAT-03 · TASK-DB-01 · TASK-RES-02 · TASK-RES-09 · TASK-CAT-01 · TASK-CAT-02 · TASK-CAT-04 ·
TASK-CAT-16 · TASK-CFG-06 · TASK-I18N-05 · TASK-ARC-03 · TASK-RPT-04 · TASK-REL-01 · and the
owner-content items.

### Blocked by dependencies only — the remainder

Everything else waits on a task named in its row of the tables above.

---

## 8. Verification and release gates

| Gate | What must be proven | When |
|---|---|---|
| **G1** | The build is clean — 0 warnings, 0 errors | Every change |
| **G2** | The whole suite passes on a Windows agent | Every change |
| **G3** | The use-case drift guard exits 0 and the inventory reports 79 | Every change |
| **G4** | The knowledge-base check succeeds | Every change |
| **G5** | The localisation parity test passes | Stage 4 |
| **G6** | The migration chain applies to a real SQL Server, empty and populated | Stage 2 and Stage 5 |
| **G7** | The concurrency suite passes on real SQL Server with two connections | Stage 3 |
| **G8** | The excluded-capability guards pass — no SMS, no e-mail, no external sharing, no analyzer, no branch | Stage 3 |
| **G9** | The catalogue reconciliation matches the measured legacy counts | Stage 2 |
| **G10** | The report content is asserted — the range, the classification, the unit, the identifier, the print number, the additional slots and the invoice money | Stage 2 |
| **G11** | The restore is rehearsed and reconciled | Before production |
| **G12** | A packaged build with no configuration fails loudly | Before production |
| **G13** | The acceptance scenario passes in both languages | Release |
