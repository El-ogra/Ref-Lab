# 01 — Executive Completion Assessment

**Repository assessed at:** c61ed014ea07bf4394361dd1d0e34f0142aa3a4b (branch main)
**Legacy reference:** version **1.605**. The earlier program (1.00) is a separate product and is not mixed in.
**Nature:** analysis and planning only. No code was written, no schema was changed, no migration was applied,
no build or test was executed, no configuration was changed, and no legacy or archived tool was run.

---

## 1. Overall project status

**RefLab is a well-architected application with a complete domain model and a complete set of use cases, that
is not yet a laboratory system a laboratory could run.**

That distinction is the whole finding. Every one of the 79 use cases exists, is wired, has a handler, a
validator and a test reference, and sits on a clean four-layer architecture with 25 enforced architectural
guards. **None of the 79 is absent.** But **55 of the 79 do not yet do what the laboratory needs**, and the
catalogue that every one of them depends on is empty.

| Dimension | State |
|---|---|
| Architecture and layering | **Complete and enforced.** Zero package references in the domain; 25 guard tests; 4 pipeline behaviours; 28 mapped tables; 5 migrations; a clean owner-gated migration discipline |
| Domain model | **Complete.** 31 entities, 9 value objects, 16 enums, 8 rule policies, the full result life cycle with its guards, the deterministic reference-range selector |
| Use-case surface | **Complete in extent.** 79 use cases across 14 areas, all with tests |
| Behaviour | **43 of 79 use cases are Partially Complete.** Six recurring causes, all engineering work |
| Clinical content | **Absent.** 609 tests, 48 sub-groups, 1,152 reference ranges, units, conversions, abbreviations and constants are all measured and none of it is loaded |
| Report quality | **Structurally sound, materially incomplete.** One generic document; nine configurable settings never reach it; two divergent compositions; no column headings; no print number |
| Bilingual operation | **Partly present.** An Arabic surface exists and is correctly governed; the switch, the shared key namespace, the culture-bound direction, the culture-aware formatting and the Arabic report body are all pending |
| Specialised laboratories | **Schema-capable but data-empty.** Four specialisations have their own models; the other 43 disciplines are represented only as catalogue rows that do not exist |
| Production readiness | **Not started, and correctly so.** No server, installer, configuration file, backup, restore or recovery runbook — all scheduled, none a defect |
| Prohibited capabilities | **None present.** SMS, e-mail, external result sharing, analyzer integration and branches are all absent from the source |

---

## 2. Actual functional completeness

**Counting method.** The denominator is the **79 use cases that exist in the source** — reproduced
independently by replicating the inventory generator's own regular expressions and directory walk, which is
how the guard's own value of 78 was found to be wrong. "100% Complete" requires the full intended business
behaviour to be implemented, integrated, and supported by a test that **asserts the behaviour** — not merely a
test that mentions the name. Excluded capabilities are counted separately and are **not** counted as missing
work.

| Area | Use cases | 100% Complete | Partially Complete |
|---|---:|---:|---:|
| Patients | 9 | 4 | 5 |
| Auditing | 2 | 0 | 2 |
| Results | 11 | 3 | 8 |
| Reporting | 6 | 0 | 6 |
| Catalogue | 12 | 5 | 7 |
| Configuration | 6 | 6 | 0 |
| Identity | 6 | 0 | 6 |
| Billing | 7 | 1 | 6 |
| Parties | 3 | 0 | 3 |
| SendOut | 5 | 1 | 4 |
| Microbiology | 4 | 1 | 3 |
| Derivation | 4 | 2 | 2 |
| Statistics | 2 | 1 | 1 |
| Worksheets | 2 | 0 | 2 |
| **Total** | **79** | **24 (30%)** | **55 (70%)** |

**No use case is "Implemented but Unverified"** — every one is either behaviourally asserted by a test or
carries a specific, identified gap. **None is "Not Implemented"** — every capability exists. **None is
"Not Applicable"** — the excluded capabilities are not present in the first place. **None is "Blocked by
Owner Decision"** — the four owner-blocked items are *behaviours*, not use cases.

**The six causes behind all 43.** They are what makes the roadmap tractable:

| Cause | Count | Representative example |
|---|---:|---|
| The use case is not reachable, or its screen cannot express its input | 16 | The work sheets, the condition catalogue, the rule catalogue, the identifier allocation, the patient history, the scoped stock take, the account type |
| A field is accepted, validated and then silently dropped | 10 | The abbreviation text, the sub-group delete-protection flag, the antibiotic symbol on amendment, the laboratory prices on creation, the physician code and name on amendment |
| The screen sends values the validator rejects, or the client supplies the primary key | 9 | The reference-range creation, the farm result, the identifier segment split, the price list and the physician register |
| A domain capability has no caller | 7 | The order-test send-out markers, the culture removal, the ratio provenance |
| A configured value never reaches its destination | 5 | The report settings, the sequence origin, the secondary header, the retirement of a condition |
| A rule that exists is not enforced where it matters | 13 | The missing duplicate-patient check, the missing identifier uniqueness, the unprotected test rename, the unowned password change, the unguarded operator screen, the bypassed currency guard |

---

## 3. The six findings that matter most

### 3.1 The accession number is stored transposed — a confirmed defect

The operator types a 13-character accession number and **the application stores a different 13-character
number**, with positions 1-2 and 3-4 exchanged. The domain defines the layout explicitly and validates it;
the **presentation layer** passes the first two segments swapped.

    typed  1511032410037   ->   stored  1115032410037

The accession number is the laboratory's filing key for a visit and the value printed on the specimen label.
The person key it corrupts is the one the legacy system used for turnover reporting. The existing test passes
because it calls the command **directly** with correctly ordered segments and never exercises the screen's
split. **This is the next task.**

### 3.2 A qualitative result can never be flagged abnormal — the highest clinical gap

The classification policy returns null whenever the result is not numeric. A **positive** urine pregnancy
test, a positive TORCH IgM, a positive hepatitis marker, a positive Widal titre, a positive Monospot, a
positive drugs-of-abuse screen — each prints an **empty classification cell**, so a positive qualitative
result is visually indistinguishable from an unremarkable one on the printed report. The legacy system stored
these as text in the per-discipline tables in the same way, but it gave each discipline its own form and its
own layout; RefLab gives it neither.

### 3.3 The catalogue is empty — 47 disciplines with no representation

The legacy 1.605 store held **47 discipline result tables**. RefLab's architecture can express every one of
them — each analyte becomes a test in the catalogue, and four specialisations have their own models. But the
catalogue holds **no tests at all**. A fresh installation can register a patient, create an order, and then
has nothing to order and nothing to report. The content is measured exactly and is ready to load.

### 3.4 The report is a generic document, and its configuration does not reach it

The renderer composes a document and the exporter **re-composes the PDF independently** — so the exported
file does not come from the renderer's composition, and the two have already diverged. **Nine laboratory
settings the administrator can configure never reach the document**: the paper size, the four margins, the
background colour, the layout text, the secondary header, the report logo path and the logo dimensions. The
report has **no column headings** — the reader sees six unnamed cells. It carries **no print sequence
number**, so a paper report cannot be traced to its audit row. **Only one test asserts report content**, and
it checks four tokens.

### 3.5 The permission model is not safe to operate — the most destructive defect in the product

**Pressing "Apply" on the operator administration screen strips every permission from the selected
operator.** The permission list box declares a multiple-selection mode but has **no selected-items
binding**, and the view model never populates its permission collection — so the command always sends an
empty set, and the handler's revoke-then-grant semantics remove everything. A single click removes an
operator's entire access, with no indication that it has done so.

Three further defects in the same area:

- **Changing a password has no ownership check.** The command carries the operator identifier from the
  request; the handler never asks who is calling. **Any caller of the request bus can attempt to change any
  operator's password** — knowing that account's current password is the only barrier.
- **The operator register is readable without authentication** — including which accounts are administrators
  and exactly which permissions each holds — and the screen is **reachable before sign-in**, because the
  navigation carries no authentication check.
- **Undefined permission ordinals are accepted and persisted**, so the stored set can contain a value that
  matches no capability.

The fifteen-capability permission model itself is sound and the pipeline enforces it on 51 use cases. It is
the *administration surface* that is unsafe.

### 3.6 The laboratory's own product requirements are not yet verifiable at the boundary

The delivery exclusion has a guard that scans the presentation layer only; the branch exclusion has the same
limitation; **the analyzer exclusion has no guard at all** — even though the legacy documentation actively
describes an instrument catalogue, so it is the exclusion most likely to be reintroduced by mistake. The
code itself is clean: **no prohibited capability exists anywhere in the source**, and all 20 package
references are ordinary .NET, PDF and test libraries.

---

## 4. Immediate next action

**TASK-PAT-08 — Correct the transposition of the order-identifier segments in the presentation layer, and
pin the round trip with a regression test.**

| | |
|---|---|
| **Why first** | It is the only confirmed defect that corrupts the laboratory's primary identity key. It has **no dependency**, **no owner decision** and **no schema change**, and it is small enough to complete in one focused sitting |
| **What it corrects** | The identifier stored on the order becomes character-for-character the identifier the operator typed |
| **Files** | src/RefLab.Presentation/ViewModels/PatientWorkViewModel.cs, method AllocateIdentifierAsync, the command call at lines 271-277; plus one test in tests/RefLab.Presentation.Tests/ViewModels/PatientWorkViewModelTests.cs |
| **Must not change** | The domain. The layout, the validation and the concatenation in OrderIdentifier are correct, and the existing application-level test already asserts them |
| **Verification** | A regression test that fails before the change and passes after it |
| **Next after it** | TASK-PAT-01 — duplicate-patient prevention |

**60 further tasks are ready for implementation on your authorization alone.** The full specification is in
deliverable 08.

---

## 5. The major remaining gaps, in order

| # | Gap | Nature | Task |
|---|---|---|---|
| 1 | The accession number is stored transposed | **Defect** | TASK-PAT-08 |
| 2 | The catalogue holds no tests, ranges, sub-groups, units, conversions, abbreviations, constants or price list | **Missing content** | TASK-CAT-01, TASK-CAT-02, TASK-CAT-16 |
| 3 | A qualitative result cannot be flagged abnormal | **Missing clinical behaviour** | TASK-RES-09, TASK-CFG-06 |
| 4 | No duplicate-patient prevention | **Missing behaviour** | TASK-PAT-01 |
| 5 | The report is generic, its settings do not reach it, and it has no headings or print number | **Defect and missing behaviour** | TASK-RPT-01 … TASK-RPT-13 |
| 6 | The order identifier carries no uniqueness constraint | **Missing integrity** | TASK-PAT-03, TASK-DB-01 |
| 7 | The send-out referral is invisible from the test it belongs to | **Defect** | TASK-SND-01 … TASK-SND-04 |
| 8 | The language cannot be switched, the direction is hard-coded, the formatting is invariant | **Known requirement pending** | TASK-I18N-01 … TASK-I18N-10 |
| 9 | A patient with no recorded age is treated as 0 years and can receive an infant band | **Defect with a clinical consequence** | TASK-CAT-04 |
| 10 | The hand-over settles the account without reconciling the amount | **Defect** | TASK-BIL-03 |
| 11 | No concurrency token, so two operators can lose an update | **Production requirement** | TASK-ARC-01 … ARC-05 |
| 12 | No server, installer, configuration file, backup, restore or recovery runbook | **Production requirement** | TASK-DEP-01 … DEP-19 |
| 13 | **The permission picker strips permissions; the password change has no ownership check; the operator register is unauthenticated** | **Defect — security** | TASK-IDN-01 … TASK-IDN-06 |
| 14 | The stock-take sums raw amounts across currencies and measures its two columns on different bases | **Defect** | TASK-BIL-04, TASK-BIL-05 |
| 15 | The client supplies the primary key of the price list and the physician register | **Defect** | TASK-PTY-01, TASK-PTY-02 |
| 16 | Sixteen use cases are unreachable from a screen, or their screen cannot express their input | **Missing surface** | Spread across Stage 1 and Stage 2 |
| 17 | The use-case drift guard fails and six documents contradict the code | **Defect in the tooling** | TASK-DOC-01 … TASK-DOC-05 |

---

## 6. What the developer should read next

**The single next task is fully specified in deliverable 08** — its boundaries, its prerequisites, its
acceptance criteria and its verification. It requires no further reading to begin.

After it, the roadmap in deliverable 06 gives the complete order, the dependencies, the phase assignment and
the readiness classification for all 103 tasks. Deliverable 02 gives the evidence for every use case, and
deliverable 03 gives the end-to-end workflow analysis with the specialised laboratory inventory.

**Fifteen owner decisions are listed in deliverable 07.** Nine of them take five to thirty minutes. None of
them blocks the start of the work.
