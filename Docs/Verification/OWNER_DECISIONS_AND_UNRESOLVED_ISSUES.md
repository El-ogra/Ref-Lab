# Owner Decisions and Unresolved Issues Register

**Repository:** github.com/El-ogra/Ref-Lab
**Branch:** main
**Baseline commit inspected:** c61ed014ea07bf4394361dd1d0e34f0142aa3a4b
**Phase:** safety, integrity and delivery verification

**Purpose.** This register carries forward every decision that still needs the laboratory owner's
authority, states what the evidence actually shows for each one, and says plainly which items this
phase closed. Decisions whose identifiers came from the earlier register keep their identifiers, so a
decision can be followed across the phases without losing its history.

---

## 1. How to read this register

**Classification legend:**

| Classification | Meaning |
|---|---|
| **Verified — Implemented** | Built in this phase, exercised by an executed test, and verified |
| **Verified — Not Implemented** | The source was inspected and the capability is confirmed absent — this is a correct, deliberate absence |
| **Partially Implemented** | Part of the requirement exists; the remainder is named below |
| **Intentional Development Configuration** | A deliberate setting that is correct as it stands |
| **Production Requirement — Pending** | A real requirement needing owner approval, a schema change, or infrastructure |
| **Unresolved — Insufficient Evidence** | The available material cannot settle it, and no conclusion is asserted |

**Status legend:** OPEN — needs a decision · OPEN — needs a confirmation · CLOSED — this phase ·
CLOSED — earlier · SETTLED — not a question.

**Effort** is the owner's time, not the engineer's.

---

## 2. Part A — What this phase closed

| Item | Was | Now | Evidence |
|---|---|---|---|
| The permission-assignment defect: the screen displayed one collection while the command sent another, and the handler treats the submitted set as the complete desired set — so an empty set revoked every permission | An unrecorded destructive defect | **Verified — Implemented** | The assignment command now refuses an empty set unless the caller states the removal is intentional; the screen loads the operator's existing permissions, sends exactly the ticked set, reloads from the database after saving, and offers removal of every permission only through a separate confirmed action. Seven application-level tests and seven presentation-level tests cover it; the seven application tests executed, the presentation ones did not (no Windows runtime) |
| Password-change authorisation: one command took a target operator identifier and verified the supplied current password against that account, establishing nothing about who was asking | An unauthorised-access exposure | **Verified — Implemented** | The self-service change takes no target — the target is the session, and an unauthenticated caller is refused. The administrative reset is a separate command requiring the permission to manage operators. The operator register is now permission-gated, navigation is refused before sign-in, and the operator-administration control is disabled until then. The password policy and the PBKDF2 hashing are unchanged. Nine application-level tests cover it |
| The age-scoped range could be selected for a patient whose age was simply unknown, because the query supplied 0 years | A clinical safety defect | **Verified — Implemented** | The patient's age is carried through exactly as recorded; an age-scoped band is not selected for a patient of unknown age, and the query raises a clear validation message. Five domain tests cover the missing-age and mismatched-unit cases |
| The seeder's report carried a counter for rejected entries that was never incremented, so the report could not be relied on | An inaccurate report | **Verified — Implemented** | The seeder now accounts for every catalogue in five separate figures — received, eligible, seeded, already present, rejected — and reports a same-key/different-content record as a conflict rather than a duplicate. It never overwrites the laboratory's own content. Eleven seeder tests cover it, including the dry-run-writes-nothing and repeat-runs-create-no-duplicates cases |
| Stale documentation: the README said 74 use cases while the source held 79; the frozen revision hashes in the curated documents pointed at a revision that was not the final source state; the top-level project documentation was excluded from the numeric-claim check | Verified — Not Implemented (the exclusion), with a stale count behind it | **Verified — Implemented** | The count is now measured at **80** and reconciled across the README, the generated inventory and the source. The knowledge-base check now validates the top-level project documentation, and it caught two real problems the moment it was written. The frozen hashes now point at the generated manifest |

---

## 3. Part B — Clinical confirmations that remain open

Each of these is set out in full, with the measured content and what is needed, in
Docs/Verification/REMAINING_CLINICAL_CONFIRMATIONS.md. Summarised here:

| ID | Decision | Type | Needed | Effort | Blocks |
|---|---|---|---|---|---|
| C-1 (OD-D) | The haematocrit constant: the code says 3.3, the shipped table's first slot holds 0 | Clinical confirmation | Before release | 10 min | Reliance on the haematocrit derivation |
| C-2 (OD-C) | The international-sensitivity-index formula — and the explicit difference from an INR calculation | Clinical confirmation | Before release | 15 min | Release of the prothrombin derivation |
| C-3 (OD-E) | The qualitative outcome vocabulary: which textual outcomes exist and which are abnormal | Clinical content | Before the qualitative classification | A session | The classification cell on every text result |
| C-4 (OD-H) | The Arabic names: 48 sub-groups, none with a name; 503 tests, 6 with one | Clinical content | Before the Arabic catalogue | A session | The Arabic catalogue, request form, work sheet and report |
| C-5 (OD-F) | The age-normalisation rule and its exact boundaries | Clinical | Before the catalogue is seeded | 20 min | The reachability of 317 ranges |
| C-6 | The physiological-condition vocabulary for the ten condition-qualified ranges that carry no code | Clinical content | Before the catalogue is seeded | A session | Those ten ranges; the condition cascade |
| C-7 | The explicit activation list for the 408 inactive tests | Product | Whenever the scope changes | 10 min | Nothing today — a statement of scope |
| C-8 | The 23 unit names used by the conversion factors but absent from the unit catalogue | Clinical content | Before the catalogue is seeded | 30 min | Automatic resolution of a referenced unit |
| C-9 | What happens to the five reference ranges whose test the catalogue does not contain | Product | Before the catalogue is seeded | 10 min | Nothing today — they are reported, not applied |
| C-10 | The rule at an age-band boundary, and the precedence among overlapping bands | Clinical | Any time | 10 min | Nothing structurally |

**C-5 is partially closed.** The defect that let a patient of unknown age receive an infant band was
repaired in this phase and is covered by executed tests. What remains open is only the *conversion
rule* itself, which was deliberately not invented.

---

## 4. Part C — Technical and production decisions that remain open

### OD-N — The framework target after .NET 8

**Status: OPEN — needs a decision** · **Type: technical direction** · **Needed: before the release** ·
**Effort: 10 minutes** · **Blocks: nothing today**

**What the evidence shows.** .NET 8 reached end of support on **10 November 2026** — before this
phase. The project specification mandates .NET 8, and the shared build configuration suppresses the
end-of-support warning so the build stays green while the decision remains with the owner. The
suppression is explicit and carries a comment saying to remove it the moment the target framework is
upgraded. The current targets are net8.0 for the domain, application, infrastructure and the three
cross-platform test projects, and net8.0-windows10.0.17763.0 for the presentation project and its
test project. The pinned SDK baseline is 8.0.100 with roll-forward to the latest major.

**The compatibility and migration recommendation, for the owner's approval — prepared, not applied.**

| Option | What it means | Consequence |
|---|---|---|
| **A. Retarget to .NET 10 LTS** (recommended) | One contained change: the target framework of ten project files, the pinned SDK baseline, and the removal of the end-of-support suppression | The product ships on a framework with support until November 2028. The change touches every project, so it must be made while the suite still passes |
| **B. Stay on .NET 8** | No change | The build stays green, but the product ships on an unsupported framework with no security updates, and the suppression remains a standing workaround |
| **C. Defer, with a date** | Retarget after the first release | Avoids disturbing a working build now, and makes the deferral an explicit, dated commitment |

**Why the recommendation is A.** Retargeting after production is materially harder, because every
deployed workstation must then be updated. **The retarget was not performed in this phase**, because
the phase instruction forbids changing the target framework.

**What is needed from you:** the option, and if C, the date by which it will be done.

### OD-O — The concurrency token on the database

**Status: OPEN — needs a decision** · **Type: production requirement** · **Needed: before the
laboratory runs more than one workstation** · **Effort: 5 minutes to decide, then the work** ·
**Blocks: nothing today, but the exposure grows with every workstation**

**What the evidence shows.** No entity carries a concurrency token; a search of the first-party
sources for a row-version mapping returns nothing. The application already defines the concurrency
exception and already translates it into an operator-facing message, so the failure path is complete
and the condition that raises it simply does not exist. The write path marks an entity as fully
modified before saving, so the second of two operators to save the same order overwrites the first
without any warning. The remedy — a SQL Server row-version column mapped as a concurrency token, with
the provider's concurrency failure translated into the exception that already exists — is a **schema
change**, and schema changes are owner-gated. It is set out in full in
Docs/Verification/ENGINEERING_FINDINGS_RECORD.md (EF-01).

**What is needed from you:** approval to add the column to the order, order-test and result
aggregates and to accept the migration that carries it.

### OD-P — The print-sequence counter

**Status: OPEN — needs a decision** · **Type: production requirement** · **Needed: before the second
workstation is installed** · **Effort: 5 minutes to decide, then the work**

**What the evidence shows.** The counter is a field in memory, initialised to 1984, incremented
atomically within one process, and registered as a singleton. Every workstation that starts the
application begins again at 1984. The laboratory settings already carry a persisted report-sequence
origin, editable on the settings screen and validated on the way in — and the counter never reads it.
With several workstations against one database, two stations can issue the same sequence number, and a
restart re-issues numbers already used on that station, so the print audit can hold two different
reports under one sequence number. The fix is a database-backed atomic allocation that uses the
already-persisted origin, so no schema change is strictly required — but it must be verified against
SQL Server, not against the in-memory test fixture. See EF-02.

### OD-Q — The backup-and-restore procedure

**Status: OPEN — needs a decision** · **Type: production requirement** · **Needed: before the
laboratory holds live patient data** · **Effort: 20 minutes to decide**

**What the evidence shows.** No backup script, no restore script, no retention statement, no
verification procedure and no runbook exist. A procedure that has never been executed and never been
proven is not a procedure. With one central database that every workstation depends on, the recovery
time and the recovery point are currently unknown, and cannot be given to anyone who asks. See EF-03.

**What is needed from you:** the backup schedule, the retention period, the storage location, and
authority to run a restore against a non-production copy to prove it works.

### OD-R — The installer and the deployment package

**Status: OPEN — needs a decision** · **Type: production requirement** · **Needed: before the first
workstation goes live** · **Effort: 5 minutes to decide, then the work**

**What the evidence shows.** There is no installer project, no packaging definition, no publish
profile and no deployment package. Installation is manual, per workstation, and each installation is
an opportunity for the connection string, the printer selection and the runtime version to differ
between stations with nothing recording it. Building packaging would introduce new tooling and new
dependencies, which is outside a verification phase. See EF-04.

### OD-S — LOINC identifiers and UCUM unit codes

**Status: OPEN — needs a decision and content** · **Type: production requirement** · **Needed: before
any exchange with another system** · **Effort: a session for the terminology, then the work**

**What the evidence shows.** No first-party source file contains either term. The string appears once
in the product, as an entry in the laboratory's own abbreviation table. The catalogue is identified
only by internal integers and free-text names; units are free text, and 23 unit names used by the
conversion factors have no row in the unit catalogue. The evidence available here does not establish a
mapping for any individual test or unit, and none was invented. See EF-05.

**What is needed from you:** whether coded identifiers and coded units are wanted at all for a
single-site installation, and — if they are — the laboratory's verified terminology or a licensed
terminology service.

### OD-T — Who runs the catalogue load, and when

**Status: OPEN — needs a decision** · **Type: operational** · **Needed: before the catalogue is
loaded** · **Effort: 10 minutes**

**What the evidence shows.** The seeder now exists, is gated rather than automatic, reports its
accounting in five figures per catalogue, reports conflicts without overwriting, and performs a dry
run that writes nothing. It was exercised only against the throw-away in-memory database of the test
fixture — never against a live database, and never at application start-up. What remains undecided is
**who runs it and when**: as a deployment script the owner runs and reviews, or as a deliberate,
separately-permissioned administrative operation. The recommendation remains the former, so that a
bulk load of 503 tests and 1,147 ranges cannot be triggered by a mis-click in the live database. The
full reconciliation is in Docs/Verification/CATALOGUE_SEEDING_RECONCILIATION.md.

---

## 5. Part D — Decisions carried forward unchanged from the earlier register

| ID | Decision | Status | Effort | Blocks |
|---|---|---|---|---|
| OD-A | May an accession number ever be re-used? | OPEN — needs a decision | 10 min | The uniqueness constraint, the patient duplicate check |
| OD-B | When the entered unit and the catalogue unit differ, which is printed? | OPEN — needs a decision | 5 min | The unit reconciliation and the result report |
| OD-G | The scope of the legacy data migration — catalogue only, catalogue plus active patients, or everything | OPEN — needs a policy | 30 min | The catalogue import and the patient history |
| OD-I | How a failed test is represented | OPEN — needs a decision | 15 min | The failure behaviour |
| OD-J | What happens to a cancelled order and to its results | OPEN — needs a decision | 20 min | The cancellation behaviour and the result report |
| OD-K | Confirm the combined enter-result-and-issue-the-report workflow | OPEN — needs a confirmation | 10 min | The decision record only |
| OD-L | Whether a patient record may ever be deletable | OPEN — needs a decision | 10 min | Nothing today — the capability does not exist and the safe default is that it stays that way |
| OD-M | The reprint model | OPEN — needs a decision | 20 min | The print audit trail |

---

## 6. Part E — Unresolved — insufficient evidence

These are recorded as open questions, not as findings and not as decisions, because the material
available does not settle them. **No conclusion is asserted for any of them.**

| Question | What is missing | Consequence |
|---|---|---|
| The exact rule at an age-band boundary, and the precedence among overlapping bands | The reference system's rule was not established by the evidence. Ref Lab applies a documented, deterministic rule | The band a patient at a boundary age receives is a clinical question, not an engineering one — see C-10 |
| Whether the reference system flagged qualitative results | The outcomes were stored as text; no evidence establishes any flagging | Does not change the modern design. It is the honest limit of what is known, and it is why C-3 exists |
| The reference system's per-discipline validation algorithms | Never recovered | The single modern rule is therefore unverified against any discipline-specific clinical expectation — which is exactly why C-3 and C-5 exist |
| The semantics of three of the five segments of the 13-character order identifier | The leading segment, the middle segment and the trailing character were never established | They are carried verbatim and documented as such. **No interpretation was invented.** The "double-key mechanism" is clarified in EF-07 as the identifier's person key and display code |
| Whether the reference system honoured the report-sequence origin setting | The setting is persisted and configurable; the reference behaviour was not established | Does not block. The modern behaviour is defined explicitly, and EF-02 records that the current implementation does not honour it |
| Actual runtime behaviour on the target runtime | The .NET 8 runtime is not installed on the agent; the tests ran with a major-version roll-forward | **The roll-forward is not evidence that the application has been validated on .NET 8.** See the test and build report |
| Behaviour against SQL Server | No server was available; the suite ran against the in-memory SQLite fixture | The schema, the concurrency semantics and the print-sequence allocation are unverified against the production engine |
| The behaviour of the operator-administration screen | The Windows desktop runtime is not available; 24 presentation tests were not executed | The application-layer rule is covered by sixteen executed tests. The screen itself is implemented but not verified — see the tests-not-executed list |

---

## 7. Part F — Settled by the owner's requirement, and therefore not a question

| Requirement | How it is treated |
|---|---|
| Arabic and English with a user-visible switch and complete right-to-left support | An established requirement. Not an open decision. The **content** it needs is C-4 |
| One laboratory site, several workstations on one LAN, one shared central database | An established requirement. Recorded explicitly as EF-06 so that it is not confused with an offline synchronisation system — **no synchronisation subsystem was built, and none should be** |
| No SMS, no e-mail result delivery, no external result-sharing portal | An established constraint. Confirmed absent from the source |
| No multi-branch laboratory management | An established constraint. Confirmed absent from the source |
| No direct analyser integration and no automatic analyser result transmission | An established constraint. Confirmed absent from the source |
| The Westgard rule is registered only, never evaluated | An accepted decision. No evaluation was added, and no quality-control subsystem was built |
| The physiological-condition catalogue is laboratory-configurable | An accepted decision. The mechanism is implemented; the **vocabulary** is C-6 |
| Arabic strings come only from the verified label register and are never invented | An established rule, enforced by a guard test |
| Database schema changes are owner-gated and never applied automatically | An established rule. **No migration was created or applied in this phase** |

---

## 8. Part G — What this phase deliberately did not decide

- **It did not change any clinical value** — no reference range, limit, constant, test name, unit or
  conversion factor was altered. The one value that contradicts a rule (the haematocrit constant) was
  left exactly as shipped and escalated as C-1.
- **It did not resolve the age-conversion question** — that would have changed which range a patient
  receives.
- **It did not invent a physiological-condition code**, attach a condition to a test, or write a
  qualitative abnormality rule.
- **It did not activate any of the 408 inactive tests.**
- **It did not retarget the framework** — the recommendation is recorded and the decision is left with
  the owner.
- **It did not create or apply a migration.**
- **It did not build an offline synchronisation subsystem, a packaging pipeline, a backup subsystem or
  a quality-control subsystem** — each is recorded as a finding with its purpose and impact.
- **It did not guess.** Where the evidence was insufficient, the item is in Part E, marked
  *Unresolved — Insufficient Evidence*.

---

## 9. Part H — Summary

| ID | Decision | Classification | Needed | Effort | Blocks |
|---|---|---|---|---|---|
| C-1 / OD-D | The haematocrit constant | Production Requirement — Pending | Before release | 10 min | The haematocrit derivation |
| C-2 / OD-C | The ISI formula, and the INR distinction | Production Requirement — Pending | Before release | 15 min | The prothrombin derivation |
| C-3 / OD-E | The qualitative outcome vocabulary | Production Requirement — Pending | Before the classification | A session | The classification cell |
| C-4 / OD-H | The Arabic clinical names | Production Requirement — Pending | Before the Arabic catalogue | A session | The Arabic catalogue and its screens |
| C-5 / OD-F | The age-normalisation rule | **Partially Implemented** | Before the catalogue is seeded | 20 min | 317 ranges |
| C-6 | The condition vocabulary | Production Requirement — Pending | Before the catalogue is seeded | A session | Ten ranges; the condition cascade |
| C-7 | The activation list for 408 tests | Production Requirement — Pending | Whenever the scope changes | 10 min | Nothing |
| C-8 | The 23 undefined unit names | Production Requirement — Pending | Before the catalogue is seeded | 30 min | Unit resolution |
| C-9 | The five orphaned reference ranges | Production Requirement — Pending | Before the catalogue is seeded | 10 min | Nothing |
| C-10 | The age-band boundary rule | Unresolved — Insufficient Evidence | Any time | 10 min | Nothing structurally |
| OD-A | Accession-number re-use | Production Requirement — Pending | Before the constraint | 10 min | PAT-03, DB-01 |
| OD-B | Which unit is printed | Production Requirement — Pending | Before the reconciliation | 5 min | RES-02, RES-08 |
| OD-G | The migration scope | Production Requirement — Pending | Before the import | 30 min | The catalogue import |
| OD-I | The failure representation | Production Requirement — Pending | Before release | 15 min | The failure behaviour |
| OD-J | Cancellation and result retention | Production Requirement — Pending | Before release | 20 min | DB-04, RES-06 |
| OD-K | The combined workflow | Production Requirement — Pending | Before release | 10 min | The decision record |
| OD-L | Patient deletion | Intentional Development Configuration | Whenever needed | 10 min | Nothing |
| OD-M | The reprint model | Production Requirement — Pending | Before release | 20 min | RPT-04 |
| OD-N | The framework target | Production Requirement — Pending | Before release | 10 min | Nothing |
| OD-O | The concurrency token | Production Requirement — Pending | Before the second workstation | 5 min | Nothing |
| OD-P | The print-sequence allocation | Production Requirement — Pending | Before the second workstation | 5 min | Nothing |
| OD-Q | Backup and restore | Production Requirement — Pending | Before live data | 20 min | Nothing |
| OD-R | The installer | Production Requirement — Pending | Before the first workstation | 5 min | Nothing |
| OD-S | LOINC and UCUM identifiers | Production Requirement — Pending | Before any exchange | A session | Nothing |
| OD-T | Who runs the catalogue load | Production Requirement — Pending | Before the load | 10 min | The catalogue import |

**Twenty-five items. Nine are five to thirty minutes. Three need a working session with laboratory
content. None of them blocks the laboratory from continuing to use the product as it stands — and none
of them was resolved by an assumption in this phase.**
