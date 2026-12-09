# 07 — Owner Decisions and Required Information

**Only genuine owner decisions appear here.** Anything the project requirements already establish is listed
in section B so that it is never asked again, and anything that is an ordinary engineering matter is listed
in section C with the decision already taken.

**Two of the three numbers below are minutes, not hours.** The decisions that take real time are the two
clinical vocabularies (OD-F and the Arabic names) and the migration policy.

---

## A. Decisions genuinely requiring your approval

### OD-A — May an accession number ever be re-used?

**Type:** Product and clinical · **Needed:** before the identifier uniqueness constraint · **Effort:** 10 minutes

**Why it is necessary.** The application currently stores the accession number with **no uniqueness
constraint**, so two orders can carry the same number — and in the multi-workstation target two operators
can read the same barcode from a specimen. A constraint cannot be added until it is known whether re-use is
legitimate, because the two answers require different implementations.

| Option | Consequence |
|---|---|
| **A. An accession number is unique, always** (recommended unless re-use is routine) | A unique constraint on the order. Two patients can never be filed under one number |
| **B. An accession number may be re-used, and the reuse must be visible** | A constraint on the active value plus a recorded supersession, so the history shows that the number was issued twice and why |
| **C. No constraint** | The current behaviour. Two patients can share an accession number and the printed label and the database can disagree |

**Recommendation: Option A**, unless a specimen is routinely rejected or mislabelled and the number is
re-issued. In that case Option B is correct and I will implement the supersession record.

**Blocks:** TASK-PAT-03, TASK-DB-01.

---

### OD-B — When the operator's unit and the catalogue's unit differ, which is printed?

**Type:** Product · **Needed:** before the unit reconciliation · **Effort:** 5 minutes

**Why it is necessary.** The unit the operator types on result entry is **persisted but never read by
anything**. Every report prints the unit captured from the reference range at ordering time, and where no
range applies to that patient the unit column is **empty** — even though the analyte has a unit.

| Option | Consequence |
|---|---|
| **A. The catalogue unit always wins** | The operator's unit is ignored; the report always shows the catalogue unit; the entered unit is not shown anywhere, which is confusing at the bench |
| **B. The entered unit is recorded and printed, and a mismatch with the catalogue is reported to the operator** | The report shows what the technologist actually entered; a mismatch is surfaced rather than silently resolved |

**Recommendation: Option B.** A silent divergence between the entered unit and the printed unit is exactly
the kind of thing that causes a wrong interpretation at the bench. Option A is defensible, but it should be
an explicit choice, not a side effect.

**Blocks:** TASK-RES-02, and TASK-RES-08.

---

### OD-C — Confirm the international-sensitivity-index formula

**Type:** Clinical confirmation · **Needed:** before release · **Effort:** 15 minutes

**Why it is necessary.** The code's **own documentation** states that the legacy formula was *not
recoverable* and that the behaviour is flagged for owner confirmation. The derivation is implemented and
tested against an assumed formula, and it would otherwise be silently relied upon. A clinical derivation
that is wrong is a patient-safety issue.

**What I need:** the formula your laboratory uses, or a documented alternative. I will record its provenance
in the knowledge base.

**Blocks:** TASK-DRV-03.

---

### OD-D — The haematocrit factor: the code and the evidence disagree

**Type:** Clinical confirmation · **Needed:** before release · **Effort:** 10 minutes

**Why it is necessary.** The domain, the rule catalogue and the project's own domain-rules document all
state that the constant slot holds **3.3**. The authentic extraction of the constant table shows the slot
holds **0**. One of the two records is wrong, and the haematocrit derivation is implemented and tested
against the 3.3 assumption.

**What I need:** which is correct — the 3.3 rule as a laboratory convention, or the stored constant value.

**Blocks:** TASK-DRV-01.

---

### OD-E — The qualitative outcome vocabulary

**Type:** Clinical content · **Needed:** before the qualitative classification · **Effort:** one working session

**Why it is necessary.** **A qualitative result can never be flagged abnormal**, because the classification
policy requires a numeric value. A positive urine pregnancy test, a positive TORCH IgM, a positive hepatitis
marker, a positive Widal titre, a positive Monospot or Rose Waller, a positive drugs-of-abuse screen — all
print an **empty classification cell** on the report, and are visually indistinguishable from an
unremarkable result.

To fix this the application needs to know, for each analyte, **which textual outcomes exist and which of
them are abnormal**. That is clinical content and it cannot be invented.

| Option | Consequence |
|---|---|
| **A. A configurable outcome catalogue per analyte** (recommended) | The laboratory defines the outcomes and marks the abnormal ones. The application compares the entered text against the catalogue. Flexible, and the content is yours to maintain |
| **B. A single global convention** — every outcome that is not "Normal" and not empty is abnormal | Far less work, and it is wrong for analytes where more than one outcome is abnormal or where an intermediate value exists |

**What I need:** for the qualitative analytes in your catalogue, the list of possible outcomes and which are
abnormal. I will prepare the sheet from the catalogue.

**Blocks:** TASK-CFG-06, TASK-RES-09. **This is the highest-value clinical decision in the register.**

---

### OD-F — Age normalisation for reference-range selection

**Type:** Clinical · **Needed:** before the catalogue is seeded · **Effort:** 20 minutes

**Why it is necessary.** The age band matches **only when the units are identical** — the legacy rule was
age unit equality as part of the predicate, and RefLab reproduces it faithfully. The consequence is
measurable: **317 of the 1,152 reference ranges — 27 per cent — are expressed in days or months**, and they
can therefore never be selected for a patient whose age is recorded in years. A paediatric range expressed
in days or months is unreachable for a child recorded in years.

Separately, a patient with **no recorded age is treated as 0 years**, so an adult of unknown age can
silently receive an infant band.

| Option | Consequence |
|---|---|
| **A. Normalise the patient's age to a canonical unit before selection** | One age is converted to years, months and days and compared against every band. Every band becomes reachable. The conversion is a clinical rule and must be yours |
| **B. Record the patient's age in the unit the band uses, at entry** | The operator picks the unit. Awkward, and error-prone |
| **C. Keep the legacy rule and accept that 27 per cent of the bands are unreachable** | Faithful, and clinically wrong for paediatric ranges |

**Recommendation: Option A**, with the conversion rule confirmed by you.

**Blocks:** TASK-CAT-04, and therefore the catalogue seed.

---

### OD-G — The scope of the legacy data migration

**Type:** Policy · **Needed:** before the catalogue import · **Effort:** 30 minutes

**Why it is necessary.** The legacy system holds live patient records with historical results. The
**catalogue** content is migratable with confidence because its structure was measured exactly. Patient
records are a different matter: the legacy result semantics, the identifier mapping and the privacy position
all need your judgement.

| Option | Consequence |
|---|---|
| **A. Migrate the catalogue only** (recommended as the first step) | The new system starts with the full test catalogue, reference ranges, units, conversions, abbreviations, constants and price list, and no patient history. Clean, low risk, immediately useful |
| **B. Migrate the catalogue and the active patients** | More value, more risk. Requires a defined identifier mapping and a reconciliation, and the historical result semantics differ |
| **C. Migrate everything** | The highest clinical continuity and the highest risk. Two legacy behaviours were never recoverable, so the semantics cannot be fully established |

**What I need:** which option, and whether historical results carry any legal or clinical retention
obligation I should plan around.

**Blocks:** TASK-CAT-02, TASK-CAT-16, TASK-REL-01.

---

### OD-H — The Arabic names of the 48 clinical sub-groups

**Type:** Owner content · **Needed:** before the Arabic catalogue screen is finished · **Effort:** one working session

**Why it is necessary.** The legacy sub-group catalogue holds **48 rows**, and the Arabic name column is
**empty for every one of them**. There is nothing to migrate and nothing that can be safely
machine-translated. A sub-group name appears on the request form, the work sheet and the printed report, so
a wrong Arabic name is a clinical error rather than a cosmetic one.

**What I need:** the Arabic equivalent of each of the 48 names, in the wording your laboratory already uses.
I will prepare the list as a single sheet, and the approved values will go into the verified label register.

**Blocks:** TASK-I18N-05, and the Arabic face of the catalogue screen.

---

### OD-I — The failure-result representation

**Type:** Product and clinical · **Needed:** before release · **Effort:** 15 minutes

**Why it is necessary.** The legacy system stored failure information as **text in the result field**, with
no dedicated failure column and a 200-character cap on the text. RefLab has no defined representation, so a
failed test cannot currently be distinguished from a valid result.

| Option | Consequence |
|---|---|
| **A. A defined text token in the result field** (recommended) | Fits the existing value object and needs no schema change. The token must be one your laboratory already reads |
| **B. A dedicated failure flag on the result row** | Unambiguous and language-independent, but needs a schema change and widens the order-test model |
| **C. A failure-reason catalogue** | The most expressive and the heaviest — a new table, new administration, and a catalogue you maintain |

**Recommendation: Option A**, if the token is one your laboratory already uses; otherwise Option B.

**Blocks:** the failure-handling behaviour in Stage 2.

---

### OD-J — Order cancellation and the fate of its results

**Type:** Product and audit · **Needed:** before release · **Effort:** 20 minutes

**Why it is necessary.** The legacy system had **no cancellation concept** — it deleted the patient's rows
across 64 tables and rewrote them. RefLab has moved away from that but has not replaced it: an order can be
closed and amended in place, and **a printed or handed-over test can currently be removed from an order**.

| Option | Consequence |
|---|---|
| **A. Mark the order cancelled; keep every result** (recommended) | The order carries who cancelled it, when and why. The results stay permanently and are marked as belonging to a cancelled order. The printed report shows the cancellation, so an old report cannot be mistaken for a live one |
| **B. Mark the order cancelled and delete the results** | Destroys reviewed and printed results and breaks the print audit trail. I do not recommend it |
| **C. No cancellation** | The laboratory has no way to record that an order was cancelled |

**What I need:** confirmation of Option A, and whether a cancelled order's results should remain printable.
My recommendation is that they do, with a cancellation notice on the report.

**Blocks:** TASK-DB-04, TASK-RES-06.

---

### OD-K — Confirm the combined "enter results and issue the report" action

**Type:** Workflow confirmation · **Needed:** before release · **Effort:** 10 minutes

**Why it is necessary.** The build contains a combined action that enters the result and issues the report
in one step, sharing one report builder with the standalone print action so the two cannot diverge. It was
**implemented but never recorded as an accepted product decision**, so it is raised here rather than assumed.

**Recommendation: keep it.** The shared builder removes a real risk — two print paths drifting apart.

**What I need:** a yes or no, and if yes, whether it becomes the default button.

**Blocks:** the decision record only.

---

### OD-L — May a patient record ever be deleted?

**Type:** Policy · **Needed:** before any future capability · **Effort:** 10 minutes

**Why it is necessary.** The legacy system could delete a patient, destructively, across 64 tables.
**RefLab has no patient-deletion capability at all** — a deliberate and correct choice. If the laboratory
has a legal obligation to erase a patient's data, that obligation has to be served by a controlled, audited
erasure path rather than by the legacy cascade.

**What I need:** confirmation that deletion stays impossible, or the circumstance in which it must be
possible.

---

### OD-M — The reprint and correction model

**Type:** Product · **Needed:** before release · **Effort:** 20 minutes

**Why it is necessary.** A corrected result is amended and reprinted with a new sequence number, with **no
link between the two issues** and no marking of the earlier one. Two paper reports for one visit can then
exist with different values and no indication that one supersedes the other.

| Option | Consequence |
|---|---|
| **A. Every issue is a numbered issue of one report, and each issue states which it supersedes** | The audit trail is complete. The printed document carries the issue number and the statement of supersession |
| **B. Reprints are numbered but not linked** | The current behaviour with a sequence number added |

**Recommendation: Option A.** A laboratory that issues a corrected report must be able to prove which one is
current.

**Blocks:** TASK-RPT-04.

---

### OD-O — Which stock-take basis is authoritative?

**Type:** Business · **Needed:** before the financial reports are trusted · **Effort:** 15 minutes

**Why it is necessary.** The two stock takes currently **measure their gross income on different bases**: the
period stock take counts the **payments dated in the period**, while the scoped stock take counts the
**payments of the orders in the scope**. The same period therefore produces two different income figures
depending on which command was used, and **nothing in the product or the documentation says which one is
authoritative**. Both also sum the raw amounts, so the currency-mismatch guard never fires and payments in
two currencies are added together under the currency string the caller supplied.

| Option | Consequence |
|---|---|
| **A. One basis for both: income is recognised on the payment date** | Both stock takes report the same period income. The scoped one then filters by the orders that carry the scope, which means a payment on an out-of-scope order is excluded — and the document must say so |
| **B. One basis for both: income is recognised on the order date** | Both report the same period income, and an order raised in the period but paid later is counted in that period |
| **C. Keep the two bases and label each document** | The laboratory accepts two different figures and each report names its basis |

**Recommendation: Option A**, with the document stating its basis explicitly, and a mixed-currency period
refused rather than silently totalled. The currency behaviour I will implement either way — refusing a
mixed-currency total is a correctness fix, not a choice.

**Blocks:** TASK-BIL-04, TASK-BIL-05.

### OD-N — The framework target after .NET 8

**Type:** Technical direction · **Needed:** before the release · **Effort:** 10 minutes

**Why it is necessary.** .NET 8 reached end of support on **10 November 2026**. The project specification
mandates .NET 8 and the build suppresses the warning; the specification itself recommends **.NET 10 LTS**,
supported until 14 November 2028.

**Recommendation: retarget to .NET 10 LTS before the release.** The change is contained, and retargeting
after production is materially harder because every workstation must then be updated.

**What I need:** the option, and if the deferral is chosen, the date by which it will be done.

---

## B. Requirements already established by you — not asked again

| Requirement | How it is treated in the plan |
|---|---|
| **Arabic and English with a user-visible switch, and complete right-to-left support** | An established requirement. Stage 4. **It is not a question and it is not an open decision.** The implementation approach is specified as engineering |
| **One laboratory site; several workstations on one LAN; one shared central database** | An established requirement. Stage 5 |
| **No SMS, no e-mail result delivery, no external result-sharing portal** | An established constraint. **Verified — not present in the source.** Protected by permanent guards (TASK-EXC-01) |
| **No multi-branch laboratory management** | An established constraint. **Verified — not present in the source.** Protected by permanent guards (TASK-EXC-02) |
| **No direct analyzer integration and no automatic analyzer result transmission** | An established constraint. **Verified — not present in the source.** A guard does not yet exist — TASK-EXC-03 |
| **The Westgard rule is registered only, never evaluated** | An accepted decision. **Verified** at four independent levels. No task evaluates it |
| **The physiological condition catalogue is laboratory-configurable** | An accepted decision. Implemented. The gaps are reachability and the retirement effect, which are engineering tasks |
| **Arabic strings come only from the verified label register and are never invented** | An established rule. Enforced by guard B9. TASK-I18N-05 extends the register under your approval |
| **Database schema changes are owner-gated and are never applied automatically** | An established rule. Every migration task carries an approval gate |
| **The reference target is version 1.605** | An established constraint. The earlier program is treated as a separate product throughout |

---

## C. Technical matters I will resolve independently

These are engineering decisions with a clear safe default. I am not asking you about them, and I will record
the reasoning in the implementation.

| Matter | My decision |
|---|---|
| How the catalogue is seeded | **A deployment script run by the owner**, not an application operation — so a bulk load of 609 tests and 1,152 ranges cannot be triggered by a mis-click in the live database |
| Which document composition wins | The **renderer** becomes the single authority and the exporter writes what the renderer produced; the exporter's independent composition is removed |
| The scope of the exclusion guards | **All four layers**, not the presentation layer alone |
| Whether to add a row-version column or a managed concurrency token | A **SQL Server row-version**, so the database is the final arbiter of a stale write |
| How the print sequence becomes central | A **database-backed atomic allocation** using the already-persisted settings value as the origin; no schema change |
| Where the language preference is stored | **Locally per workstation**, so one operator's choice cannot change another operator's screen |
| The order-identifier uniqueness mechanism | A **unique index**, so the database enforces it, applied only after the existing data is reconciled |
| How the two report paths are unified | The **shared builder** becomes the only path; the patient report stops building its own document |
| Whether the patient report prints unreviewed results | **No** — it follows the same reviewed guard as every other print path |
| The order of the file write and the database commit | The **file is written after a successful commit**, so a failed save leaves no orphaned document |

---

## D. Matters that need more evidence before a conclusion is possible

| Question | What is missing | Consequence |
|---|---|---|
| The exact rule at an age-band boundary | The precedence is documented and deterministic; the boundary rule itself was not established | Must be settled before the catalogue is seeded, because it affects which band a child at exactly the boundary age receives |
| Whether the legacy system flagged qualitative results | The legacy stored them as text in the per-discipline tables; no evidence establishes any flagging | Does not change the modern design, but it is the honest limit of what is known |
| The legacy per-discipline validation algorithms | Never recovered | The modern single rule is therefore unverified against any discipline-specific clinical expectation — which is exactly why OD-E and OD-F exist |
| Whether the legacy honoured the report sequence start setting | The setting is persisted and configurable; the legacy behaviour was not established | Does not block: the modern behaviour is defined explicitly by TASK-DEP-10 |
| Actual runtime performance | **No build or test was executed in this assessment.** The load observations are reasoned from the query shapes, not measured | Must be measured in the Stage 3 performance task |

---

## E. Decisions that can safely be postponed

| Decision | Can wait until | Why it is safe to wait |
|---|---|---|
| OD-N — the .NET 10 retarget | Before the release | Nothing in Stages 1 to 4 depends on it, and the change is contained |
| OD-M — the reprint model | Before the release | It improves the audit trail; it does not block the laboratory working |
| OD-L — patient deletion | Whenever the laboratory needs it | The capability does not exist, and the safe default is that it stays that way |

---

## F. Summary

| ID | Decision | Type | Needed | Effort | Blocks |
|---|---|---|---|---|---|
| OD-A | Accession re-use | Product / clinical | Before the uniqueness constraint | 10 min | PAT-03, DB-01 |
| OD-B | Which unit is printed | Product | Before the unit reconciliation | 5 min | RES-02, RES-08 |
| OD-C | The ISI formula | Clinical | Before release | 15 min | DRV-03 |
| OD-D | The haematocrit constant | Clinical | Before release | 10 min | DRV-01 |
| OD-E | The qualitative outcome vocabulary | Clinical content | Before the qualitative classification | A session | CFG-06, RES-09 |
| OD-F | Age normalisation | Clinical | Before the catalogue seed | 20 min | CAT-04, CAT-02 |
| OD-G | The data migration scope | Policy | Before the import | 30 min | CAT-02, CAT-16, REL-01 |
| OD-H | The 48 Arabic sub-group names | Content | Before the Arabic catalogue | A session | I18N-05 |
| OD-I | The failure representation | Product / clinical | Before release | 15 min | The failure behaviour |
| OD-J | Cancellation and result retention | Product / audit | Before release | 20 min | DB-04, RES-06 |
| OD-K | The combined entry-and-issue workflow | Confirmation | Before release | 10 min | The decision record |
| OD-L | Patient deletion | Policy | Whenever needed | 10 min | Nothing today |
| OD-M | The reprint model | Product | Before release | 20 min | RPT-04 |
| OD-N | The .NET 10 retarget | Technical | Before release | 10 min | Nothing |

**Fourteen items. Nine are five to thirty minutes. Two are working sessions with laboratory content. One is
a policy question. None blocks the start of the work: 43 tasks are ready to implement immediately, and
**TASK-PAT-08 — the accession-number transposition — is ready on your authorization alone.**
