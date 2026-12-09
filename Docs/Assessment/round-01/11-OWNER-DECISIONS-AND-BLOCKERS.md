> **⚠ PARTLY SUPERSEDED — see revision-01/**
> This register is superseded by R1-05-OWNER-DECISIONS-REGISTER.md. OD-11 is removed because the bilingual requirement is already established, OD-10 and OD-12 are removed as engineering conventions, and six new decisions surface from the deeper investigation, of which OD-10 in the revised register — whether an accession number may be re-used — is genuinely new and now blocks DB-01.
>
> The unmodified original text of this document follows below.

# 11 — Owner Decision Register

**Purpose:** only the decisions that genuinely require the owner's authority, or that need information the
available materials cannot supply. Everything else in this mission was resolved by analysis and is recorded
in deliverable 03.

**Format for each decision:** the question · what the evidence actually shows · the options and what each
one means operationally · a recommendation, marked as a recommendation only · what it blocks.

**Status legend:** [Accepted Decision] · [Pending Owner Approval] · [Unresolved — Owner Input Required]

---

## Part A — Decisions already taken, preserved

### D1 — The clinical rule catalogue is definition-only

**Status: [Accepted Decision]** — preserve.

The Westgard 2 CV rule is **registered, not evaluated**. Confirmed at four independent levels: the domain
type states it holds no evaluation logic; a repository-wide search finds no code computing any Westgard
statistic; the two existing tests assert only the recorded status; and the project's own gap register records
it as registered only.

**What this means for the plan:** no roadmap task evaluates the rule. The domain has no aggregate able to
host such an evaluation — there is no control run, no control observation and no quality-control level.
Implementing the rule would require a new aggregate, a new service, and a change to the compile-time
catalogue. That is a separate project requiring explicit authorisation, and it is **not** in this roadmap.

### D2 — The physiological condition catalogue is owner-configurable

**Status: [Accepted Decision]** — preserve.

A free-text, laboratory-definable code list — not a hard-coded enumeration. Implemented: an immutable code
of at most 16 characters, a display name, an active flag, a sort order, a unique index, case-insensitive
duplicate rejection, and deactivation that preserves the row.

**What this means for the plan:** nothing to change. It is referenced by the patient, by the reference range
and by the reference snapshot, which is the correct scope for a condition qualifier.

---

## Part B — Decisions that require the owner

### OD-1 — How should a failed test be represented?

**Status: [Pending Owner Approval]** · **Blocks:** T-RES-08

**What the evidence shows.** The legacy system stores failure information as **text inside the result
field**. There is no dedicated failure column anywhere in the legacy schema. The result text fields carry a
maximum length of 200 characters. The modern domain already treats text as the source of truth in the
result value, with the numeric value derived from it — which fits a text token naturally.

**The options.**

| Option | What it means in practice | Consequence |
|---|---|---|
| **A. A defined text token in the result field** (recommended) | A failed test is recorded as a recognised word or code in the result field; the classification logic treats it as a failure rather than as a number | No schema change. The existing value object already supports it. A clinician must recognise the token — so the token must be one the laboratory already uses, and it must be printed legibly |
| **B. A dedicated failure flag on the result row** | A boolean or an enum column records that the test failed, alongside the result text | Clearer and unambiguous; the report can show "Failed" regardless of the language. But it needs a **schema change** and it widens the OrderTests model |
| **C. A separate failure reason table** | A catalogue of failure reasons, referenced by the result | The most expressive; also the heaviest — a new table, new administration, and a reason catalogue the laboratory must maintain |

**Recommendation: Option A**, because it needs no schema change and matches both the legacy behaviour and the
existing value object — **but only if the token is one your laboratory already uses**. If your technologists
read failures from a specific word, use that word. If not, Option B is cleaner and worth the migration.

**What I need from you:** which representation your laboratory uses in practice, and the exact word or code
if there is one.

---

### OD-2 — What should happen to an order that is cancelled, and to its results?

**Status: [Pending Owner Approval]** · **Blocks:** T-DB-04, T-RES-09

**What the evidence shows.** The legacy system had **no cancellation concept at all**. Instead it used a
delete-then-write cycle: 87 delete statements cleared 64 tables for a patient before the new state was
written. RefLab has moved away from that — it keeps an order and its results — but it has **not yet
replaced the cancellation behaviour**, so today an order can only be closed, not cancelled. There is also a
gap worth fixing regardless: a printed or handed-over test can currently be removed from an order.

**The options.**

| Option | What it means in practice | Consequence |
|---|---|---|
| **A. Mark the order cancelled; keep every result** (recommended) | The order takes a cancelled state with who cancelled it, when and why. Results stay, permanently, marked as belonging to a cancelled order | Preserves the clinical and audit history. Nothing is lost. The printed report must show that the order was cancelled, so an old report can never be mistaken for a live one |
| **B. Mark the order cancelled and delete its results** | As A, but the result rows are removed | Destroys reviewed and printed results, and breaks the print audit trail. **I do not recommend this.** It is the legacy delete behaviour in a new coat |
| **C. Keep no cancellation at all** | The order is closed and amended in place, as today | The simplest, but it gives the laboratory no way to say "this order was cancelled", which every laboratory needs |

**Recommendation: Option A**, together with a rule that a printed or handed-over result can never be
removed — only the order around it can be cancelled.

**What I need from you:** confirmation of Option A, and whether a cancelled order's results should still be
printable — my recommendation is that they remain printable, with a cancellation notice on the report.

---

### OD-3 — Confirm the combined "enter results and issue the report" action

**Status: [Pending Owner Approval]** · **Blocks:** T-RES-10 (documentation only)

**What the evidence shows.** The current build contains a combined action that enters the result and issues
the report in one step, and both it and the separate print actions share **one report builder**, so the two
paths cannot produce different report content. The previous handoff noted that this was implemented but
**was not automatically recorded as your decision** — so I am raising it rather than assuming it.

**The options.**

| Option | What it means in practice | Consequence |
|---|---|---|
| **A. Keep the combined action as the primary workflow** (recommended) | The technologist enters the result and the report is issued in one action; the separate print action remains available for reprints | Fewer steps at the bench. The shared builder guarantees consistency. The operator's habit changes, so it must be recorded and trained |
| **B. Remove the combined action** | Results are always entered first and printed separately | More steps. The shared builder would need to be unwound, and the two paths would then be free to diverge |

**Recommendation: Option A**, on the grounds that the shared report builder removes a real risk — two print
paths drifting apart.

**What I need from you:** a yes or no, and if yes, whether the combined action becomes the default button
or sits alongside the existing ones.

---

### OD-4 — The Arabic names of the 48 clinical sub-groups

**Status: [Unresolved — Owner Input Required]** · **Blocks:** T-CAT-03, and the Arabic face of the
catalogue screen

**What the evidence shows.** The legacy catalogue holds **48 clinical sub-groups** — Blood Glucose, Kidney
Functions, Liver Functions, Lipids Profile, Urine Examination, TORCH Screen, Cross Matching, Semen
Examination and so on. The Arabic name column **exists but is empty for all 48 rows**. There is nothing to
migrate, and nothing that can be safely machine-translated.

**Why this must come from you.** A sub-group name appears on the request form, on the work sheet and on the
printed report. A wrong Arabic name is a clinical error, not a cosmetic one.

**What I need from you:** the Arabic equivalent of each of the 48 names, in the wording your laboratory
already uses. I will prepare the list as a single sheet for you to complete, and it will be added to the
verified label register.

**Interim behaviour:** until the names are supplied, the catalogue screen and the request form will show the
sub-group without an Arabic name rather than a wrong one. That is the correct behaviour, but it means the
Arabic catalogue screen is not finished until this is done.

---

### OD-5 — Confirm the international-sensitivity-index formula

**Status: [Unresolved — Owner Input Required]** · **Blocks:** T-DER-01

**What the evidence shows.** The formula could not be recovered from the legacy evidence. The current code
implements an assumed formula and **explicitly flags it in its own documentation** as awaiting your
confirmation. It is implemented and tested, which means it would be silently relied upon.

**What I need from you:** confirmation of the formula your laboratory uses, or a documented alternative. A
clinical derivation that is wrong is a patient-safety issue, which is why this is on the list despite being
a single formula.

---

### OD-6 — The haematocrit constant: the code and the evidence disagree

**Status: [Unresolved — Owner Input Required]** · **Blocks:** T-DER-02

**What the evidence shows.** The domain uses a haematocrit factor of **3.3**, taken from the haematocrit
equals haemoglobin times 3.3 rule. But the project's own evidence register records the shipped constant
row as a different set of values and states explicitly that **the 3.3 factor is not stored in the legacy
table**. So one of the two records is wrong.

**What I need from you:** which is correct — the factor 3.3 as a laboratory rule, or the stored constant
values from the legacy system. If your laboratory uses the 3.3 rule, the evidence register needs correcting;
if not, the derivation constant needs correcting. Either way one of them is currently misleading.

---

### OD-7 — Should historical patient data be migrated from the legacy system?

**Status: [Unresolved — Owner Input Required]** · **Blocks:** T-REL-01

**What the evidence shows.** The legacy system holds live patient records with historical results. The
**catalogue** content is migratable with confidence — the structure was measured exactly. Patient records
are a different matter: the legacy result semantics, the identifier mapping and the privacy position all
need your judgement, and the legacy identifier carried a branch digit at position 9 that the modern system
has repurposed.

**The options.**

| Option | What it means | Consequence |
|---|---|---|
| **A. Migrate the catalogue only** (recommended as the first step) | The new system starts with the full test catalogue, reference ranges, units, conversions, abbreviations, constants and price list, and no patient history | Clean, low-risk, and immediately useful. The laboratory begins operating in the new system from a known-good reference data set |
| **B. Migrate catalogue and active patients** | As A, plus the patients currently under investigation | More value, more risk. Requires a defined identifier mapping, a reconciliation, and a careful handling of historical results whose semantics differ |
| **C. Migrate everything** | As B, plus the full history | The highest clinical continuity and the highest risk. Requires the legacy result semantics to be fully understood — and two legacy behaviours were never recoverable |

**Recommendation: Option A first**, with Option B considered once the new system has been running and the
laboratory can see what it actually needs.

**What I need from you:** which option you want, and whether historical results carry any legal or clinical
retention obligation I should plan around.

---

### OD-8 — Should a patient record ever be deletable?

**Status: [Unresolved — Owner Input Required]** · **Blocks:** nothing today; a future capability

**What the evidence shows.** The legacy system could delete a patient, and it did so destructively —
cascading across 64 tables. **RefLab has no patient-deletion capability at all.** That was a deliberate
architectural choice, and a good one: clinical systems should not destroy patient history.

**The options.** Keep it impossible (recommended); or allow deletion under a guarded, audited, privileged
path. If your laboratory has a legal obligation to erase a patient's data, that obligation needs to be
served — but by a controlled erasure path with an audit record, not by the legacy cascade.

**What I need from you:** confirmation that patient deletion should remain impossible, or a statement of the
circumstance in which it must be possible.

---

### OD-9 — Should the framework be moved off .NET 8?

**Status: [Pending Owner Approval]** · **Blocks:** nothing in the current roadmap; it should be decided
before the release

**What the evidence shows.** .NET 8 reached end of support on **10 November 2026** — before this assessment.
The project specification mandates .NET 8 and the build suppresses the end-of-support warning so the build
stays green. The specification itself recommends **.NET 10 LTS**, supported until 14 November 2028.

**The options.**

| Option | What it means | Consequence |
|---|---|---|
| **A. Retarget to .NET 10 LTS now** (recommended) | One contained change: the target framework, the global.json roll-forward, and removing the end-of-support suppression | The product starts life on a supported framework. The change is small but touches every project and every test project, and it must be done while the tests still pass |
| **B. Stay on .NET 8** | No change | Builds stay green, but the product ships on an unsupported framework with no security updates, and the suppression remains a standing workaround |
| **C. Defer to after the first release** | Retarget later | Avoids disturbing a working build now, and leaves the deferral as an explicit, dated commitment |

**Recommendation: Option A, before the release.** Retargeting after production is materially harder, because
every deployed workstation must then be updated.

**What I need from you:** which option, and if C, the date by which it will be done.

---

### OD-10 — How should the clinical catalogue be seeded?

**Status: [Pending Owner Approval]** · **Blocks:** T-CAT-01

**What the evidence shows.** The catalogue content is known exactly and the loading operation is
straightforward. The question is **who runs it and when**.

| Option | What it means | Consequence |
|---|---|---|
| **A. A deployment script run by the owner** (recommended) | The catalogue is loaded once, during installation, by a script the owner runs and reviews | The clinical catalogue cannot be altered accidentally by a laboratory operator. The catalogue administration screen remains for day-to-day edits |
| **B. An administrative operation inside the application** | The owner triggers the load from the catalogue administration screen | Convenient, but it puts a bulk load of 609 tests and 1,152 reference ranges one mis-click away from the live database |

**Recommendation: Option A**, with the application option available for a deliberate, separately-permissioned
re-seed.

**What I need from you:** a yes or no on Option A.

---

### OD-11 — Confirm the reversal of the "one language per screen" design

**Status: [Pending Owner Approval]** · **Blocks:** the whole localisation workstream

**What the evidence shows.** The current design deliberately keeps the Arabic and English dictionaries
**disjoint**, so that each screen renders in the language it was designed for, and a **guard test enforces
that disjointness**. It is a coherent, deliberate design — and it is the opposite of what your constraint
requires. My whole localisation workstream depends on reversing it.

**The options.**

| Option | What it means | Consequence |
|---|---|---|
| **A. Reverse it — one key namespace with both language values, and a live switch** (recommended) | Every screen becomes available in both languages, with a switch and correct right-to-left behaviour | This is what the constraint requires. It is the largest single workstream in the roadmap. The guard test is replaced by a stronger parity test |
| **B. Keep the dual-surface design** | The Arabic screens stay Arabic and the rest stay English | The constraint explicitly says an English-only application is not acceptable. This option is only viable if the constraint itself changes |

**Recommendation: Option A.** It is the only option consistent with the stated requirement.

**What I need from you:** confirmation that the dual-surface design is to be reversed. I have treated this as
the intent of the constraint, but the current design is deliberate, so I am not reversing a deliberate
decision on my own authority.

---

### OD-12 — The two use cases without a validator

**Status: [Pending Owner Approval]** · **Blocks:** nothing; it is a documentation decision

**What the evidence shows.** Two read-only queries have no FluentValidation validator:
GetClinicalRuleDefinitionsQuery and GetPhysiologicalConditionsQuery. Neither takes a parameter, so there is
nothing to validate — this is almost certainly deliberate. But the project's own generator flags them as an
anomaly, so it should be recorded rather than left unexplained.

**What I need from you:** nothing, unless you want a different convention. My recommendation is to record
the exemption explicitly in the generator so the check stops flagging it.

---

## Part C — Items that are **not** decisions

These were raised or could reasonably be raised, and each is settled. Recording them here prevents them from
being reopened.

| Item | Why it is not a decision |
|---|---|
| Whether to reintroduce SMS, e-mail or external result sharing | **Excluded by your constraint.** Not a question. A permanent guard test will keep it excluded |
| Whether to reintroduce branch management | **Excluded by the single-site constraint.** Already removed from the product |
| Whether to evaluate the Westgard rule | **Accepted decision D1** says definition only. Building the quality-control subsystem would be a separate project requiring explicit authorisation, and it is not in this roadmap |
| Whether to reproduce the legacy analyte-as-column schema | **Decided** — decision Q1 normalises it, and it is already implemented and tested |
| Whether to reproduce the legacy delete-then-write cycle | **Not reproduced.** The replacement is the append-only history model. The remaining question is only *what happens on cancellation*, which is OD-2 |
| Whether to reproduce the short-variant report duplication | **Not reproduced.** One report definition per discipline |
| Whether to keep MediatR on 12.x | **Settled** — 13 and later require a commercial licence |
| Whether to build a quality-control subsystem | **Not in this roadmap.** It would need its own authorisation and its own project |
| Whether to adopt central package management | A preference, not a need. The current explicit versions work |
| Whether to split the application into services | Not needed for a single-site model with one database, and it would conflict with the single-site constraint |

---

## Part D — Summary

| ID | Question | Type | Blocks | Effort for the owner |
|---|---|---|---|---|
| OD-1 | Failure-result representation | Product decision | T-RES-08 | 15 minutes |
| OD-2 | Cancellation and result retention | Product decision | T-DB-04, T-RES-09 | 20 minutes |
| OD-3 | Confirm the combined entry-and-issue workflow | Confirmation | T-RES-10 | 10 minutes |
| OD-4 | 48 Arabic sub-group names | Content | T-CAT-03 | A working session |
| OD-5 | International-sensitivity-index formula | Clinical confirmation | T-DER-01 | 15 minutes |
| OD-6 | The haematocrit constant | Clinical confirmation | T-DER-02 | 10 minutes |
| OD-7 | Whether to migrate historical patient data | Product decision | T-REL-01 | 30 minutes |
| OD-8 | Whether patient deletion stays impossible | Product decision | — | 10 minutes |
| OD-9 | .NET 8 end of support | Technical decision | — | 10 minutes |
| OD-10 | How the catalogue is seeded | Operational decision | T-CAT-01 | 10 minutes |
| OD-11 | Confirm the reversal of the dual-surface design | Product decision | The whole localisation workstream | 10 minutes |
| OD-12 | The two unvalidated use cases | Documentation | — | 2 minutes |

**Twelve items. None of them blocks the start of the work.** Eight are decisions or confirmations that take
minutes; two need a short working session (the Arabic names); one is a data-migration policy; and one — the
reversal of the dual-surface design — is the confirmation that unlocks the largest workstream.

**Only one of the twelve is genuinely load-bearing for the schedule: OD-11.** Everything else can proceed
while these are being answered, and the roadmap has been sequenced so that no workstream is blocked
indefinitely by any single answer.
