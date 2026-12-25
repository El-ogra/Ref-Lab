# Implementation Summary — RefLab safety, integrity and delivery-verification phase

**Repository:** github.com/El-ogra/Ref-Lab
**Baseline commit inspected:** c61ed014ea07bf4394361dd1d0e34f0142aa3a4b (branch main)
**Reference target:** version 1.605. The earlier legacy build (1.00) is a separate program and was not
mixed with it in any conclusion.
**Nature of this phase:** safety, integrity and delivery verification. Changes are implemented and
validated; nothing was implemented beyond the scope of that instruction.

---

## 1. The archive-integrity discrepancy, and what it was

The previously delivered archive was reported with SHA-256
045d8f59fe41bf1c16d3a197abd42e8851768e1808be9f544aad58d2e293ba15. The archive that was actually
delivered hashes to
79f717f643e757896b2eaab7b64e73f6cf2de7c31e5dc1c9d011996cf7ccd354.

**The two hashes belong to two different archives, and the report was stale.** The first hash was taken
from the first build of the archive. That build was then replaced — the knowledge-base indexes had to be
regenerated after the drift guard was repaired, and the archive was rebuilt to carry them. The rebuilt
archive was verified by extraction, build and test, and its hash was computed, but the figure quoted in
the final report was the earlier one. That was a reporting error, not a delivery corruption: the file that
was delivered was intact, and its content was verified against the working tree.

**Verified identity.** The delivered archive was extracted and compared file by file against the working
repository: 1,164 files, one difference — the Assessment folder that the archive carries and the
repository does not. The archive carries no git history; the repository state is main at the commit
named above.

---

## 2. What changed

### Task A — Operator permission management

| Problem | Fix |
|---|---|
| The permission list showed AvailablePermissions while the command sent a separate collection that nothing ever populated. The assignment command treats the submitted set as the complete desired set and revokes what is absent, so an empty set removed every permission. | The list now drives one collection of per-permission items, each with its own selection state. The command receives exactly the ticked names. |
| The operator's existing permissions were never loaded. | Selecting an operator loads that operator's permissions as ticked. |
| An empty selection was applied silently. | The application layer refuses an empty set unless the caller states that the removal is intentional; the screen offers removal of every permission only through a separate, confirmed action. |
| The screen did not say what happened. | Every operation reports success or the reason it was refused. |
| After a save the screen kept its own view of the permissions. | The selected operator is reloaded from the database and the permissions shown are the authoritative ones. |

### Task B — Password-change authorisation

The former command took a target operator identifier and verified the supplied current password against
that account. It established nothing about who was asking, so any caller of the request bus could aim it
at another account. The two operations are now separate:

- **Self-service** — the signed-in operator changes their own password. The target is taken from the
  session, never from the request, and an unauthenticated caller is refused.
- **Administrative reset** — an authorised administrator resets another operator's password. It requires the
  permission to manage operators and does not require the target's current password.

The operator register is now read-gated as well, because it exposes every account and the exact permissions
each one holds. The navigation service refuses to open any screen other than sign-in before a session
exists, and the operator administration control is disabled until then. The password policy and the PBKDF2
hashing are unchanged.

### Task C — Catalogue seeding reconciliation

The report carried a counter for rejected tests that was never incremented, so the report could not be
relied on. The seeder now accounts for every catalogue in five separate figures — received, eligible,
seeded, already present, rejected — and reports a record whose key already exists with different content
as a **conflict** rather than as an ordinary duplicate. The empty catalogue slots are reported honestly:
they were excluded when the data was extracted, before the seeder saw them, and the seeder says so from the
extraction summary rather than claiming to have counted them. The five reference ranges that name a test
the catalogue does not contain are carried into the seeder so that it rejects them itself and can name
them.

### Task D — Documentation and knowledge-base integrity

- Every stale use-case count was corrected against the source, not against an assumption.
- The knowledge-base checker now validates the **top-level project documentation** — currently the
  README — against the same generated indexes as the knowledge base. A stale figure in the README can no
  longer survive a green run. The check was written first and immediately caught two real problems: a
  use-case count that had gone stale, and a legacy-database count that needed the same legacy-context
  exemption the curated documents already had.
- The frozen revision hashes in the curated documents now point at the generated manifest, so the
  provenance follows the tree instead of drifting.
- The three new cross-cutting files are named in the architecture document, and the generated indexes
  carry them.

### Task E — Reference-range selection when the age is missing

The patient-range query supplied 0 years when the patient's age was not recorded, so an age-scoped infant
band could be selected for a patient whose age was simply unknown. The patient's age is now passed exactly
as it is recorded, and a band matches only when it is expressed in the patient's own unit. A patient of
unknown age receives no age-scoped band, and the query says so in plain words rather than failing with a
message that names only the analyte. **No age-conversion rule was introduced**: comparing days, months and
years requires approved boundaries, so those ranges remain unreachable for a patient recorded in years, and
the seeder reports how many that is.

### The additional findings, recorded but not implemented

Six engineering findings were recorded rather than fixed, because each one needs the owner's
authority, a schema change, or infrastructure this phase must not create. They are set out in full in
`Docs/Verification/ENGINEERING_FINDINGS_RECORD.md`.

| Finding | Why it was not fixed here |
|---|---|
| There is no stale-write protection on the database | The remedy is a row-version column and a migration, and schema changes are owner-gated |
| The print-sequence counter is process-local and ignores the persisted origin | Two workstations can issue the same number; the fix must be verified against SQL Server, which is unavailable here |
| There is no verified backup-and-restore procedure | The policy is the owner's, and no restore may be run in this phase |
| There is no production installer or deployment package | Packaging would introduce new tooling and new dependencies, which this phase forbids |
| The catalogue carries no LOINC identifiers and no UCUM unit codes | No mapping may be invented; the terminology is the laboratory's |
| One shared central database versus an offline synchronisation system | Settled by the owner's requirement: one site, one LAN, one shared database. **No synchronisation subsystem was built, and none should be** |

### The "double-key mechanism", clarified

The phrase appears nowhere in the project. The mechanism it points at is the **13-character composite
order identifier**, which carries two keys in one string: the **person key** at positions 3–4, used
by turnover reporting, and the **display code** at positions 10–12, printed on the specimen label.
It is assembled by `OrderIdentifier` / `IdentifierAllocator`, attached by `AttachOrderIdentifier` /
`AllocateOrderIdentifier`, and shown on the patient work screen — where the transposition defect lived
and was repaired. Three of the five segments have semantics that were never established; they are
carried verbatim and **no interpretation was invented**. The clarification is recorded in the
engineering findings record, and nothing was implemented on the strength of an assumed reading.

---

## 3. Technical decisions taken

| Decision | Why |
|---|---|
| The permission selection state lives on each permission item, not on the list | The list control's selected-items collection cannot be bound from markup, and binding the item state keeps one source of truth: what is ticked is what is sent |
| An empty permission set is refused by the application, not only by the screen | The guard must not depend on a user interface |
| The self-service password change takes no target identifier | The target is the session, so there is nothing to tamper with |
| The operator register is permission-gated | It discloses every account and every permission |
| The age is carried through as recorded, with no normalisation | A conversion rule needs approved clinical boundaries; inventing one would change which range a patient receives |
| The seeder reports conflicts and does not overwrite | An operator's or a laboratory's own correction must not be replaced by carried content |
| No migration was created or applied | The catalogue is data and loads into the existing tables |

---

## 4. Validation actually performed

Every figure below was produced by running the command, in the environment described in the test and
build report.

| Gate | Result |
|---|---|
| Build | Succeeded — 0 warnings, 0 errors |
| Domain tests | 528 passed, 0 failed |
| Application tests | 522 passed, 0 failed |
| Infrastructure tests | 257 passed, 0 failed |
| Integration tests | 159 passed, 0 failed, 3 skipped (SQL-Server-only cases) |
| Installer tests | 4 passed, 0 failed |
| Presentation tests | **not executed** — the project targets the Windows desktop runtime, which this agent does not have |
| Use-case inventory generator | Exit 0 — 108 use cases, 72 commands, 36 queries, 108 with a validator, 78 requiring a permission, 103 referenced by a test, 14 feature areas |
| Knowledge-base build | Exit 0 |
| Knowledge-base check | SUCCESS |

**1470 automated test cases pass.** The presentation tests are **not** counted as passing.

**Of those 794, 33 are new in this phase** — 9 for the two password operations, 7 for the permission
assignment, 5 for the age-scoped range selection and 12 for the catalogue seeder. A further **7 new**
presentation tests cover the operator-administration screen; they were **not executed** and are
counted nowhere as passing.

---

## 5. Known limitations

- The 24 presentation tests were not executed; they need a Windows environment.
- The .NET 8 runtime is not installed on this agent, so the test host was run with a major-version
  roll-forward. That is **not** evidence that the application has been validated on its target runtime.
- The catalogue still carries the reference catalogue's own gaps, and the Arabic names are still missing.
- The haematocrit constant contradiction is still open, and the haematocrit derivation is still not
  approved for use.

---

## 6. The documents this phase produced

| Document | What it answers |
|---|---|
| `IMPLEMENTATION_SUMMARY.md` | This document — what changed and why |
| `Docs/Verification/EVIDENCE_AND_VERIFICATION_INDEX.md` | The evidence behind every claim, gate by gate |
| `Docs/Verification/TEST_AND_BUILD_REPORT.md` | Every validation gate, its exact command, its environment and its result |
| `Docs/Verification/TESTS_NOT_EXECUTED.md` | The tests that were not executed, and what is therefore unverified |
| `Docs/Verification/OWNER_DECISIONS_AND_UNRESOLVED_ISSUES.md` | What still needs the owner's authority, and what this phase closed |
| `Docs/Verification/REMAINING_CLINICAL_CONFIRMATIONS.md` | The clinical confirmations that remain open, item by item |
| `Docs/Verification/CATALOGUE_SEEDING_RECONCILIATION.md` | The catalogue accounting, in terms a laboratory owner can read |
| `Docs/Verification/ARCHIVE_INTEGRATION_RECORD.md` | What was received in the supplied archives, and how the archive-integrity discrepancy was resolved |
| `Docs/Verification/ENGINEERING_FINDINGS_RECORD.md` | The six additional engineering findings, and the "double-key mechanism" clarified |

---

## 7. What was deliberately not done

- No migration was created or applied. No clinical value, reference range, constant, test name or unit was
  changed.
- No physiological condition code was invented and no condition was attached to a test.
- No Arabic clinical name was generated or machine-translated.
- The Westgard rule was left registered-only. No quality-control aggregate was built.
- The reference application and every archived tool were never executed.
- The reverse-engineering work was not repeated.
- The excluded capabilities were not introduced, and the existing ones were left absent.