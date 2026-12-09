# R1 — 05: Owner Decisions Register (Revised)

**Purpose:** only the decisions that genuinely require the owner's authority, or information only the
laboratory holds. Nothing that is already established in the project requirements is put here.

**What was removed from the first-round register, and why**

| Removed item | Reason |
|---|---|
| "Confirm the reversal of the one-language-per-screen design" | The bilingual requirement is an **established, explicitly stated product constraint**. Whether the application is bilingual is not an open question. The implementation approach is engineering work — roadmap workstream I18N — and is specified there |
| "The two use cases without a validator" | A convention for parameterless read-only queries. This is an engineering decision with an obvious default, not a matter for the owner. It is handled inside DOC-01 |
| "How should the catalogue be seeded" | An operational choice with a clear safe default — a deployment script, not an application operation — and no clinical-content decision. It is handled inside CAT-01, with the reasoning recorded there. Listed at the end of this register only for visibility, not as a decision |

**Format:** the question · what the evidence shows · the options and what each means operationally · a
recommendation, marked as a recommendation only · what it blocks · the effort involved.

---

## OD-1 — How should a failed test be represented?

**Blocks:** RES-05

**What the evidence shows.** The legacy system stores failure information as **text inside the result
field**; there is no dedicated failure column anywhere in the legacy schema, and the result text fields
cap at 200 characters. The modern domain already treats text as the source of truth in the result value,
with the numeric value derived from it — which fits a text token naturally. No failure representation is
currently defined.

| Option | What it means in practice | Consequence |
|---|---|---|
| **A. A defined text token in the result field** (recommended) | A failed test is recorded as a recognised word or code; the classification logic treats it as a failure rather than a number | No schema change. Fits the existing value object. A clinician must recognise the token, so it must be one your laboratory already uses |
| **B. A dedicated failure flag on the result row** | A boolean or enum column records that the test failed, alongside the result text | Unambiguous, and the report can show "Failed" regardless of language. Requires a schema change and widens the order-test model |
| **C. A separate failure-reason catalogue** | A maintained table of failure reasons referenced by the result | Most expressive; heaviest — a new table, new administration, and a catalogue your laboratory must maintain |

**Recommendation: Option A**, because it needs no schema change and matches both the legacy behaviour and the
existing value object — **but only if the token is one your laboratory already reads**. If your
technologists recognise a specific word, use that word; if not, Option B is cleaner and worth the migration.

**What I need:** which representation your laboratory uses, and the exact word or code if there is one.
**Effort:** about 15 minutes.

---

## OD-2 — What happens to an order that is cancelled, and to its results?

**Blocks:** RES-06

**What the evidence shows.** The legacy system had **no cancellation concept**; it used a delete-then-write
cycle in which 87 delete statements cleared 64 tables for a patient before the new state was written.
RefLab has moved away from that — it keeps an order and its results — but has not yet replaced the
cancellation behaviour, so an order can currently be closed but not cancelled. Independently of that, a
printed or handed-over test can currently be removed from an order.

| Option | What it means in practice | Consequence |
|---|---|---|
| **A. Mark the order cancelled; keep every result** (recommended) | The order takes a cancelled state with who cancelled it, when and why. Results remain permanently and are marked as belonging to a cancelled order | Preserves the clinical and audit history. The printed report must show that the order was cancelled, so an old report cannot be mistaken for a live one |
| **B. Mark the order cancelled and delete its results** | As A, but the result rows are removed | Destroys reviewed and printed results and breaks the print audit trail. **Not recommended** — it is the legacy delete behaviour in new clothing |
| **C. Keep no cancellation at all** | Orders are closed and amended in place, as today | The laboratory has no way to record "this order was cancelled", which every laboratory needs |

**Recommendation: Option A**, together with a rule that a printed or handed-over result can never be
removed — only the order around it can be cancelled.

**What I need:** confirmation of Option A, and whether a cancelled order's results should remain printable.
My recommendation is that they do, with a cancellation notice on the report.
**Effort:** about 20 minutes.

---

## OD-3 — Confirm the combined "enter results and issue the report" action

**Blocks:** RES-07 (documentation only)

**What the evidence shows.** The current build contains a combined action that enters the result and issues
the report in one step, and both it and the standalone print actions share **one report builder**, so the
two paths cannot produce different report content. The previous handoff noted this was implemented but was
**not automatically recorded as your decision**, which is why it is raised here rather than assumed.

| Option | What it means in practice | Consequence |
|---|---|---|
| **A. Keep it as the primary workflow** (recommended) | The technologist enters the result and the report is issued in one action; the separate print action remains for reprints | Fewer steps at the bench. The shared builder removes the risk of the two print paths drifting apart. The operator's habit changes, so it must be recorded and trained |
| **B. Remove it** | Results are always entered first and printed separately | More steps. The shared builder would need unwinding, and the two paths would then be free to diverge |

**Recommendation: Option A**, because the shared report builder removes a real risk.

**What I need:** a yes or no, and if yes, whether the combined action becomes the default button or sits
alongside the existing ones. **Effort:** about 10 minutes.

---

## OD-4 — The Arabic names of the 48 clinical sub-groups

**Blocks:** CAT-03, and the Arabic face of the catalogue screen

**What the evidence shows.** The legacy catalogue holds **48 clinical sub-groups** — Blood Glucose, Kidney
Functions, Liver Functions, Lipids Profile, Urine Examination, TORCH Screen, Cross Matching, Semen
Examination and so on. The Arabic name column **exists but is empty for all 48 rows**. There is nothing to
migrate, and nothing that can be safely machine-translated.

**Why this must come from you.** A sub-group name appears on the request form, on the work sheet and on the
printed report. A wrong Arabic name is a clinical error, not a cosmetic one.

**What I need:** the Arabic equivalent of each of the 48 names, in the wording your laboratory already uses.
I will prepare the list as a single sheet for you to complete, and the approved values will be added to the
verified Arabic label register.

**Interim behaviour:** until the names are supplied, the catalogue screen and the request form show the
sub-group without an Arabic name rather than with a wrong one. That is the correct behaviour, but it means
the Arabic catalogue screen is not finished until this is done.

**Effort:** one working session.

---

## OD-5 — Confirm the international-sensitivity-index formula

**Blocks:** DER-01

**What the evidence shows.** The formula could not be recovered from the legacy evidence. The current code
implements an assumed formula and **explicitly flags it in its own documentation** as awaiting your
confirmation. It is implemented and tested, which means it would otherwise be silently relied upon.

**What I need:** confirmation of the formula your laboratory uses, or a documented alternative. A clinical
derivation that is wrong is a patient-safety issue, which is why this is on the list despite being a single
formula. **Effort:** about 15 minutes.

---

## OD-6 — The haematocrit constant: the code and the evidence disagree

**Blocks:** DER-02

**What the evidence shows.** The domain uses a haematocrit factor of **3.3**, from the haematocrit equals
haemoglobin times 3.3 rule. But the project's own evidence register records the shipped constant row as a
different set of values and states explicitly that **the 3.3 factor is not stored in the legacy table**. One
of the two records is wrong.

**What I need:** which is correct — the 3.3 factor as a laboratory rule, or the stored constant values. If
your laboratory uses the 3.3 rule, the evidence register needs correcting; if not, the derivation constant
needs correcting. Either way, one of them is currently misleading. **Effort:** about 10 minutes.

---

## OD-7 — Should historical patient data be migrated?

**Blocks:** REL-01

**What the evidence shows.** The legacy system holds live patient records with historical results. The
**catalogue** content is migratable with confidence, because its structure was measured exactly. Patient
records are a different matter: the legacy result semantics, the identifier mapping and the privacy position
all need your judgement.

| Option | What it means | Consequence |
|---|---|---|
| **A. Migrate the catalogue only** (recommended as the first step) | The new system starts with the full test catalogue, reference ranges, units, conversions, abbreviations, constants and price list, and no patient history | Clean, low risk, immediately useful. The laboratory begins operating from a known-good reference data set |
| **B. Migrate the catalogue and active patients** | As A, plus the patients currently under investigation | More value, more risk. Requires a defined identifier mapping, a reconciliation, and careful handling of historical results whose semantics differ |
| **C. Migrate everything** | As B, plus the full history | Highest clinical continuity, highest risk. Two legacy behaviours were never recoverable, so the semantics cannot be fully established |

**Recommendation: Option A first**, with Option B considered once the new system has been running and the
laboratory can see what it actually needs.

**What I need:** which option you want, and whether historical results carry any legal or clinical retention
obligation I should plan around. **Effort:** about 30 minutes.

---

## OD-8 — Can a patient record ever be deleted?

**Blocks:** nothing today; it constrains a future capability

**What the evidence shows.** The legacy system could delete a patient, destructively, cascading across 64
tables. **RefLab has no patient-deletion capability at all** — a deliberate architectural choice, and a good
one. Clinical systems should not destroy patient history.

**The options.** Keep it impossible (recommended); or allow deletion under a guarded, audited, privileged
path. If your laboratory has a legal obligation to erase a patient's data, that obligation needs to be
served — by a controlled erasure path with an audit record, not by the legacy cascade.

**What I need:** confirmation that patient deletion should remain impossible, or the circumstance in which
it must be possible. **Effort:** about 10 minutes.

---

## OD-9 — Should the framework move off .NET 8?

**Blocks:** nothing in the roadmap; it should be settled before the release

**What the evidence shows.** .NET 8 reached end of support on **10 November 2026**, before this assessment.
The project specification mandates .NET 8 and the build suppresses the end-of-support warning so the build
stays green. The specification itself recommends **.NET 10 LTS**, supported until 14 November 2028.

| Option | What it means | Consequence |
|---|---|---|
| **A. Retarget to .NET 10 LTS now** (recommended) | One contained change: the target framework, the global.json roll-forward, removing the end-of-support suppression | The product starts life on a supported framework. Small but touches every project and every test project, and is best done while the tests still pass |
| **B. Stay on .NET 8** | No change | Builds stay green, but the product ships on an unsupported framework with no security updates, and the suppression remains a standing workaround |
| **C. Defer until after the first release** | Retarget later | Avoids disturbing a working build now, and leaves an explicit dated commitment |

**Recommendation: Option A, before the release.** Retargeting after production is materially harder,
because every deployed workstation must then be updated.

**What I need:** which option, and if C, the date by which it will be done. **Effort:** about 10 minutes.

---

## OD-10 — May an accession number ever be re-used?

**Blocks:** DB-01, and the identity of every order

**What the evidence shows.** The order identifier is **supplied by the operator** — the technician reads or
types a 13-character accession number, the presentation layer splits it into the five positional segments,
and the domain assembles and validates the layout. The identifier is the accession number the laboratory
files the visit under and the value printed on the specimen label. Today the database places **no uniqueness
constraint** on it: ConfigureOrderIdentifier maps it with a length and a required flag and no unique index,
and the model snapshot has no index on it. Two orders can therefore carry the same accession number — and in
the multi-workstation target two operators can read the same barcode from a specimen.

| Option | What it means | Consequence |
|---|---|---|
| **A. An accession number is unique, always** (recommended if your laboratory re-issues numbers rarely) | A unique constraint is added to the database; a duplicate attachment is rejected with a clear message | Prevents two patients being filed under one accession number. Requires the existing data to be reconciled first (DB-02) |
| **B. An accession number may be re-used after a correction, and the reuse must be visible** | A uniqueness constraint on the active value plus a recorded supersession, so the history shows that number N was issued twice and why | More faithful to a correction workflow, but adds a supersession concept to the domain and a further field to reconcile |
| **C. No constraint** | The current behaviour | Two patients can share an accession number, and the printed label and the report can disagree with the database |

**Recommendation: Option A**, unless your laboratory actively re-issues an accession number when a specimen
is rejected or mislabelled — in which case Option B is the correct choice and I would implement the
supersession record.

**What I need:** whether an accession number is ever re-used in your laboratory, and if so, under what
circumstances. **Effort:** about 10 minutes.

---

## Matters deliberately **not** put to the owner

These are recorded here so that they are not raised later.

| Matter | Where it is handled | Why it is not an owner decision |
|---|---|---|
| The bilingual application and the language switch | Workstream I18N | An established, explicitly stated requirement |
| The single-site operating model and the removal of branches | Already implemented | An established decision, already executed |
| The prohibition on SMS, e-mail and external result sharing | Guard TST-05 | An established constraint |
| Westgard rule evaluation | Not in the roadmap | An accepted decision that the rule stays defined-only |
| The unified order-test model, decimal money, the replaced PDF driver | Already implemented | Approved design decisions Q1, Q6, Q4 |
| How the catalogue is seeded | CAT-01 | A safe default exists; no clinical-content decision is involved |
| The validator exemption for two parameterless queries | DOC-01 | An engineering convention with an obvious default |
| Central package management, a web client, an event bus, a repository layer | Not proposed | Not needed; each would add complexity without a requirement |
| The concurrency mechanism itself | Workstream ARC | The requirement is established; only the mechanism was open, and the mechanism is engineering |
| The backup, restore and recovery design | Workstream DEP | The requirement is established; only the procedure was unwritten |
