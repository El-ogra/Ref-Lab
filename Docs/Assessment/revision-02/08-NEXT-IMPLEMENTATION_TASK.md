# 08 — Next Implementation Task

**One task. Concrete, small, executable, and ready to begin on your authorization alone.**

---

## 1. The task

| Field | Detail |
|---|---|
| **Task ID** | **TASK-PAT-08** |
| **Title** | **Correct the transposition of the order-identifier segments in the presentation layer, and pin the round trip with a regression test** |
| **Phase** | 1 — Remaining core functional development (Stage A: Construction) |
| **Priority** | **1 — highest** |
| **Owner decision required** | **None.** The correct behaviour is already defined by the domain and asserted by an existing test. No product choice is involved |
| **External dependency** | **None.** No other task must be completed first |
| **Estimated size** | Small — one method body and one test |

---

## 2. Why it must be done first

**The order identifier is the laboratory's primary identity key for a visit.** In the legacy 1.605 product it
was the join key across the whole system: the patient was filed under it, the specimen label carried it, the
patient's rows were deleted by it, and the print audit was traced by it. In RefLab it is the accession
number under which the laboratory files the visit, and it is **the barcode printed on the specimen label** —
the code's own comment says so.

**The application currently stores a different identifier from the one the operator types.** The
transposition was found by inspecting the actual implementation and confirmed arithmetically against the
domain's own concatenation rule.

### The defect, proven

The domain defines the layout explicitly and validates it:

- src/RefLab.Domain/ValueObjects/OrderIdentifier.cs — `LeadingSegment => Value.Substring(0, 2)` — *"Positions 1-2"*
- `PersonKey => Value.Substring(2, 2)` — *"Positions 3-4. The person key used by turnover reporting."*
- `FromSegments` validates each segment and then concatenates:
  `string.Concat(leadingSegment, personKey, middleSegment, displayCode, trailingCharacter)`
- Its own error message names the positions: *"The leading segment (positions 1-2) must be exactly 2 characters long."*

The presentation layer sends the first two segments **swapped**:

src/RefLab.Presentation/ViewModels/PatientWorkViewModel.cs, method `AllocateIdentifierAsync` (line 247),
in the call at lines 271-277:

    new AttachOrderIdentifierCommand(
        OrderId!.Value,
        value.Substring(2, 2),      // sent as LeadingSegment  — this is typed positions 3-4
        value.Substring(0, 2),      // sent as PersonKey       — this is typed positions 1-2
        value.Substring(4, 5),
        value.Substring(9, 3),
        value[12])

### The arithmetic

    operator types                       1511032410037
    sent as LeadingSegment = typed[2:4]  "11"
    sent as PersonKey      = typed[0:2]  "15"
    sent as MiddleSegment  = typed[4:9]  "03241"
    sent as DisplayCode    = typed[9:12] "003"
    sent as TrailingChar   = typed[12]   "7"

    domain concatenates leading + person + middle + display + trailing
    stored identifier                    1115032410037

**The stored identifier is not the identifier the operator typed.** Positions 1-2 and 3-4 are exchanged.
The person key — the field the legacy system used for turnover reporting — reads back as "15", the
characters the operator entered in positions 1-2, rather than "11" from positions 3-4.

### Why the existing tests did not catch it

The application test at
tests/RefLab.Application.Tests/Features/Patients/OrderIdentityTests.cs
(`AttachOrderIdentifierTests.The_identifier_is_attached_to_the_order_and_persisted`) asserts the correct
behaviour — but it calls the command **directly with correctly ordered segments**. The defect is in the
**presentation layer's segment split**, and no test exercises that split. The presentation test file
tests/RefLab.Presentation.Tests/ViewModels/PatientWorkViewModelTests.cs covers only the print commands.

---

## 3. What the task completes or corrects

It makes the accession number that the system stores, the accession number the operator reads on the
specimen label, and the accession number the laboratory files the visit under, **the same value again** —
for the first time since the normalisation moved the identifier from the patient to the order.

It also removes a silent data corruption path: today a transposition is undetectable, because the stored
value is a valid 13-character identifier that simply differs from the typed one, and nothing compares them.

---

## 4. Which use cases and requirements it addresses

| Use case | Relationship |
|---|---|
| **AttachOrderIdentifierCommand** | The command whose contract is being honoured by the screen that calls it |
| **AllocateOrderIdentifierQuery** | The allocate/format half of the same capability, which the screen bypasses |
| **GeneratePatientBarcodeCommand** | The barcode is derived from the identifier, so a transposed identifier produces a transposed barcode on the specimen label |
| **RegisterPatientCommand** | Accepts the accession number at registration through a different path, which is **not** affected — which is why the two paths disagree |

| Requirement | How it is satisfied |
|---|---|
| The 13-character accession number is the laboratory's filing key | The stored identifier equals the operator's identifier, character for character |
| The identifier layout is an operational protocol that must not be reformatted | The domain keeps the layout; the screen stops reinterpreting it |
| Results must be traceable to the right visit | A transposed accession number files a visit under a different number |
| Specimen labels must carry the correct barcode | The barcode derives from the identifier |

---

## 5. Exact files and components involved

| File | Change |
|---|---|
| src/RefLab.Presentation/ViewModels/PatientWorkViewModel.cs | Method `AllocateIdentifierAsync` (line 247), the call at lines 271-277: pass `value.Substring(0, 2)` as the leading segment and `value.Substring(2, 2)` as the person key. No other change to the method is required |
| tests/RefLab.Presentation.Tests/ViewModels/PatientWorkViewModelTests.cs | Add a test that drives the command through the view model with a known 13-character value and asserts that the identifier stored on the order is character-for-character identical to the value typed |

**Files deliberately NOT changed:** src/RefLab.Domain/ValueObjects/OrderIdentifier.cs and
src/RefLab.Domain/Rules/IdentifierAllocator.cs. **The domain is correct** — its layout, its validation and
its concatenation are right, and the existing application-level test already asserts them. Changing the
domain to accommodate a screen bug would corrupt the one place the layout is defined.

**Not changed either:** the presentation XAML. The defect is in the code-behind view model, not in a binding.

---

## 6. Prerequisites

**None.** The task has no dependency on any other roadmap task, no schema change, no configuration change,
no owner decision, and no new package. It is a single-method correction plus a single regression test.

The only precondition is that the build and the existing test suite are green before the change — which is
the project's standing rule, not a task dependency.

---

## 7. Expected implementation deliverables

1. A one-line-pair correction in `PatientWorkViewModel.AllocateIdentifierAsync`, with a comment recording
   that the segment order must match the domain layout.
2. A regression test in the presentation test project that asserts the round trip.
3. The regenerated knowledge-base indexes, because the knowledge-base tooling indexes the source tree and
   the repository rule requires `python scripts/kb_build.py` after a source change.
4. A one-line entry in the project's change log recording that the stored identifier was corrected to match
   the typed identifier.

**Explicitly not part of this task:** the uniqueness constraint on the identifier (TASK-DB-03), the
duplicate-patient prevention (TASK-PAT-01), the identifier reconciliation report (TASK-DB-02), and the
barcode re-derivation after an identifier change. Each is a separate task in the roadmap and none of them
is required for this fix.

---

## 8. Acceptance criteria

| # | Criterion | How it is checked |
|---|---|---|
| 1 | Given a 13-character identifier typed into the identifier field, the identifier stored on the order is **character-for-character identical** to the typed value | The new regression test asserts equality of the full 13-character string |
| 2 | `OrderIdentifier.PersonKey` (positions 3-4) equals the operator's characters in positions 3-4 | The new test asserts the value read back from the stored order |
| 3 | `OrderIdentifier.LeadingSegment` (positions 1-2) equals the operator's characters in positions 1-2 | The new test asserts the value read back from the stored order |
| 4 | `DisplayCode` (positions 10-12) and the trailing character (position 13) are unchanged | The new test asserts both |
| 5 | A 12-character or 14-character entry is still refused with a clear message | The existing length check in `AllocateIdentifierAsync` is untouched and stays covered |
| 6 | The domain's own validation and concatenation are unchanged | The existing application-level tests in OrderIdentityTests continue to pass unmodified |
| 7 | The build is clean | `dotnet build RefLab.sln -c Release` — 0 warnings, 0 errors |
| 8 | The whole suite is green | `dotnet test RefLab.sln -c Release` — all five projects |
| 9 | The knowledge base is current | `python scripts/kb_build.py` then `python scripts/kb_check.py` — SUCCESS |

---

## 9. How completion will be verified

**By the test, not by inspection.** The regression test is the verification: it fails against the current
code and passes after the correction. That is the whole point of writing it in the presentation test
project rather than adding another application-level test — the application-level test already passed with
the defect present, because it never went through the screen's segment split.

A reviewer confirming the fix should check three things and nothing else:

1. The new test fails when the two substring indices are exchanged, and passes when they are not.
2. The existing application-level identifier tests are unmodified and still pass.
3. The domain files are unmodified in the change.

---

## 10. What the next task will be

After TASK-PAT-08, the next task on the critical path is:

**TASK-PAT-01 — Duplicate-patient prevention on registration.** A case-insensitive match on the patient's name
and telephone, surfacing the existing record for confirmation instead of silently creating a second patient
record. It is the same feature area, the same screen, the same command file, and it is the other half of the
patient-record integrity problem that TASK-PAT-08 opens. It requires no owner decision and no schema change.

The task after that is **TASK-RES-01 — a qualitative-result classification**, which needs
**TASK-CFG-03** (a result-type and qualitative-outcome configuration) to be specified first.

---

## 11. Why this task and not another

| Candidate | Why it was not selected |
|---|---|
| **TASK-CAT-02 — seed the catalogue** | The highest-leverage task in the project, but it is large, it needs a dry run and a rollback, it depends on an owner decision on migration, and it is not a defect — it is content that the project has not produced yet. It follows the defects, not precedes them |
| **TASK-RES-01 — qualitative classification** | The most important clinical gap, but it requires a new configuration model first (TASK-CFG-03) and an owner decision on the outcome vocabulary. It is a larger, two-step piece of work |
| **TASK-DB-03 — identifier uniqueness** | Valuable, but it is owner-gated on the accession re-use question, and the reconciliation report must come first |
| **TASK-DOC-01 — repair the drift guard** | Genuine and quick, but it repairs the project's ability to report on itself, not the product's clinical or operational correctness. It has no bearing on a patient being filed under the wrong number |
| **TASK-ARC-01 — concurrency token** | The correct engineering task for the multi-workstation target, but it is a production-readiness requirement, not a defect, and it does not affect a single-workstation laboratory today |

**TASK-PAT-08 is selected because it is the only candidate that is simultaneously a confirmed defect, a
correction of the laboratory's primary identity key, free of dependencies and owner decisions, small enough
to complete in a single focused sitting, and verifiable by a test that fails before the change and passes
after it.**
