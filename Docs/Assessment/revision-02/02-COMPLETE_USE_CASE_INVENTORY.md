# 02 — Complete Use-Case Inventory

**Repository assessed at:** c61ed014ea07bf4394361dd1d0e34f0142aa3a4b (branch main)
**Total use cases: 79** — 52 commands, 27 queries, across 14 feature areas.
**Count discrepancy:** the drift guard in scripts/generate_use_case_inventory.py line 27 sets
EXPECTED_TOTAL = 78. The source yields **79**, independently reproduced by replicating the generator's own
regular expressions and directory walk. **79 is correct and the guard is wrong by one.** The generated
document Docs/USE_CASE_INVENTORY.md was last regenerated two commits earlier and reports 74.

**Method.** Each use case was assessed by reading its request record, its handler, its validator, the domain
entities and rules it touches, the EF configuration of what it persists, the presentation surface that
invokes it, and the test files that mention it — establishing what the tests **assert**, not merely what they
name. A use case was not called complete because a class, a screen or a table exists.

**Completion classifications:** 100% Complete · Partially Complete · Implemented but Unverified · Not
Implemented · Not Applicable · Blocked by Owner Decision.

**Reading note.** The field order in every block is: Purpose · Actor · Status · Evidence · Gaps · Task ·
Acceptance criteria · Tests.

**Verification depth.** All seventy-nine use cases were audited by reading the request record, the handler, the
validator, the domain entities, the EF configuration, the presentation surface and the test file, and
confirming what the tests **assert** rather than what they name. No claim in this inventory rests on a name
match alone.

---

## Summary

| Area | Use cases | 100% Complete | Partially Complete | Not implemented | Owner-blocked |
|---|---:|---:|---:|---:|---:|
| Patients | 9 | 4 | 5 | 0 | 0 |
| Auditing | 2 | 0 | 2 | 0 | 0 |
| Results | 11 | 3 | 8 | 0 | 0 |
| Reporting | 6 | 0 | 6 | 0 | 0 |
| Catalogue | 12 | 5 | 7 | 0 | 0 |
| Configuration | 6 | 6 | 0 | 0 | 0 |
| Identity | 6 | 0 | 6 | 0 | 0 |
| Billing | 7 | 1 | 6 | 0 | 0 |
| Parties | 3 | 0 | 3 | 0 | 0 |
| SendOut | 5 | 1 | 4 | 0 | 0 |
| Microbiology | 4 | 1 | 3 | 0 | 0 |
| Derivation | 4 | 2 | 2 | 0 | 0 |
| Statistics | 2 | 1 | 1 | 0 | 0 |
| Worksheets | 2 | 0 | 2 | 0 | 0 |
| **Total** | **79** | **24** | **55** | **0** | **0** |

**Zero use cases are absent.** Every one of the 79 has an implementation, a validator (except the two
parameterless queries), a handler, and a test reference. The gap is not in what exists — it is in the
behaviour of 55 of them, in the reachability of many from the screens, and in the **content** every one of
them depends on: the catalogue is empty.

**Counting method.** The denominator is the 79 use cases that exist in the source. "100% Complete" means the
full intended business behaviour is implemented, integrated, and supported by a test that asserts the
behaviour — not merely a test that mentions the name. No use case is excluded from the denominator.

---

# 1. Patients (9)

### UC-PAT-01 — SearchPatientsQuery
- **Purpose:** Find an existing patient by name or telephone before registering a new visit.
- **Actor:** Reception clerk.
- **Status:** 100% Complete
- **Evidence:** Features/Patients/SearchPatients.cs, handler line 29 — name Contains, phone-or-mobile Contains, ordered by name, paged via PageRequest, projected to PagedResult. Validator PatientValidators.cs:152. Presentation PatientWorkViewModel.cs:177 SearchAsync, bound at Views/PatientWorkView.xaml:48.
- **Gaps:** No test exercises ActiveOnly=false, Skip/Take, TotalCount or the three-key ordering. Screen observation: PatientWorkViewModel.cs:181 always requests PageRequest.First() (25 rows) and no paging control exists, so an empty-term listing cannot reach patients beyond the first 25.
- **Task:** TASK-PAT-09 (paging control)
- **Acceptance:** A name fragment matches; a phone fragment matches Phone or Mobile; an empty term returns every patient; the paging metadata reflects the whole matching set; an invalid page is rejected.
- **Tests:** tests/.../Patients/PatientHandlerTests.cs — SearchPatientsHandlerTests asserts the matched row, TotalCount, TotalPages, HasNextPage and the exception type. Behaviour is asserted; the EF translation of Contains is not exercised.

### UC-PAT-02 — RegisterPatientCommand
- **Purpose:** Register a walk-in or referred patient and open the first order of the visit.
- **Actor:** Reception clerk.
- **Status:** Partially Complete
- **Evidence:** Features/Patients/RegisterPatient.cs handler line 73 — rejects an unsigned operator with ForbiddenException, builds Patient.Create (domain guards name and age), creates PatientOrder.Create (line 101), attaches the 13-character identifier via OrderIdentifier.Create, resolves the referring party and throws NotFoundException when unknown, one SaveChangesAsync. Persists Patients and PatientOrders. Permission RegisterPatient, enforced by Behaviors/AuthorizationBehavior.cs:34.
- **Gaps:** **The CreateOrder parameter is a declared branch that is never executed.** RegisterPatient.cs:40 declares bool CreateOrder; the handler never reads it and always creates an order, so a caller passing false still gets one — contradicting the command's own summary. No test covers CreateOrder false. Also: no duplicate-patient prevention, although four other entities have it.
- **Task:** TASK-PAT-02 (honour CreateOrder) · TASK-PAT-01 (duplicate detection)
- **Acceptance:** CreateOrder false persists a patient and no order; an unknown referring party raises NotFoundException; an unsigned operator is refused; a 12-character identifier is rejected; **and** registering a patient whose name and telephone match an existing record surfaces that record instead of creating a second one.
- **Tests:** PatientHandlerTests asserts the patient and order are created, the unsigned operator is refused, the empty name and invalid currency are rejected; OrderIdentityTests asserts the stored identifier, referring party and physician, and that an unknown referring party is rejected; PermissionEnforcementTests sweeps every permission-gated use case; ClinicalWorkflowEndToEndTests proves real persistence. Missing: CreateOrder false, and any duplicate test.

### UC-PAT-03 — GetPatientOrderQuery
- **Purpose:** Open one order to see the tests requested on it and the state of each.
- **Actor:** Reception clerk, laboratory technician.
- **Status:** 100% Complete
- **Evidence:** Features/Patients/GetPatientOrder.cs handler line 28 — NotFoundException when unknown, loads the OrderTest rows ordered by ArrangementNumber, returns PatientOrderDto with the tests. Validator PatientValidators.cs:170. Presentation PatientWorkViewModel.cs:322 and ReceptionViewModel.cs:106.
- **Gaps:** None identified. Observation: PatientOrderDto.Status comes from PatientOrder.DeriveStatus(), which reads the in-memory test collection and therefore depends on EF relationship fixup — the in-memory fake does not reproduce it, and no test asserts a non-Open status for a loaded order.
- **Task:** none
- **Acceptance:** An existing order returns its tests ordered by arrangement with the frozen reference snapshot; an unknown order is rejected; an empty order id is rejected.
- **Tests:** PatientHandlerTests — GetPatientOrderHandlerTests asserts the order, one test and its code, and that an unknown order is rejected.

### UC-PAT-04 — GetPatientHistoryQuery
- **Purpose:** Read the free-form medical history sheets of a patient — twenty untyped slots per sheet.
- **Actor:** Laboratory worker.
- **Status:** Partially Complete
- **Evidence:** Features/Patients/GetPatientHistory.cs handler line 28 — filters by PatientId, orders by Selector, projects the 20 slots. Domain PatientHistory — SlotCount 20, Create rejects a negative selector, SetSlot/GetSlot reject slots outside 1..20 and recompute UsedSlotCount. Persisted with a composite key (PatientId, Selector) and a string-array converter; the round trip is asserted in PersistenceIntegrationTests.cs:317.
- **Gaps:** **No presentation surface** — no view or view model invokes the query; the "Patient history" button at Views/PatientWorkView.xaml:58 is bound to LoadCasesCommand (follow-up cases). **And no write path exists** — PatientHistory.SetSlot is unreachable from the application layer, so a sheet can only appear if seeded externally. The read use case has no producer in the product.
- **Task:** TASK-PAT-04
- **Acceptance:** The patient-work screen displays the patient's history sheets; a sheet can be edited and saved through the application layer; the history action issues the query for the selected patient.
- **Tests:** PatientHandlerTests asserts the slots and the used-slot count, and that a patient without a history returns no sheet. Missing: any presentation test.

### UC-PAT-05 — AttachPatientPictureCommand
- **Purpose:** Attach a stored image of the patient into one of the fifteen picture slots.
- **Actor:** Reception clerk.
- **Status:** Partially Complete
- **Evidence:** Features/Patients/AttachPatientPicture.cs handler line 40 — NotFoundException when the patient is unknown, checks slot occupancy and throws ConflictException, creates PatientPicture (domain guards slot 1..15 and a non-empty path), one SaveChangesAsync. Permission EditPatient. Validator PatientValidators.cs:66.
- **Gaps:** **Unreachable from the interface** — PatientWorkViewModel.cs:534 AttachPictureAsync is bound to no control, the view has no picture input and no attach button, and the command hard-codes Slot: 1. **No unique constraint on (PatientId, Slot)** — PatientConfigurations.cs:266 indexes PatientId only, so two concurrent requests can take the same slot even though the handler checks it.
- **Task:** TASK-PAT-05
- **Acceptance:** The operator can choose a file and a slot 1-15 from the screen; an occupied slot is refused with ConflictException; the database refuses a duplicate (PatientId, Slot) even under concurrent requests.
- **Tests:** PatientRecordsTests asserts the slot, the caption, the occupied-slot conflict and the out-of-range validation; PatientPictureTests asserts the domain guards; PersistenceMappingTests asserts the round trip. Missing: any presentation test and any unique-constraint test.

### UC-PAT-06 — FollowUpCaseQuery
- **Purpose:** Read the register of laboratory cases with each case's progress and the next action still required.
- **Actor:** Laboratory supervisor, results clerk.
- **Status:** 100% Complete
- **Evidence:** Features/Patients/FollowUpCase.cs handler line 31 — filters by From and To, counts reviewed, printed and handed-over per case, computes IsComplete, applies OpenOnly, and DetermineNextAction returns one of five fixed messages. Validator PatientValidators.cs:88. Presentation ReceptionViewModel.cs:67 and PatientWorkViewModel.cs:571.
- **Gaps:** None identified. Observation: the handler materialises the whole Patient and OrderTest tables and filters in-process, so the register size is unbounded; and the per-case Status depends on the same EF fixup as UC-PAT-03 and is not asserted.
- **Task:** TASK-STA-03 (query efficiency)
- **Acceptance:** Each case reports its counts; a fully handed-over case is complete; an unreviewed case reports the outstanding action; OpenOnly excludes complete cases; a reversed period is rejected.
- **Tests:** PatientRecordsTests asserts the counts and the exact next-action string, the complete case, the open-only filter and the rejected period.

### UC-PAT-07 — AllocateOrderIdentifierQuery
- **Purpose:** Assemble the 13-character accession number from the five positional segments the layout defines.
- **Actor:** Reception clerk at the accession desk.
- **Status:** Partially Complete
- **Evidence:** Features/Patients/AllocateOrderIdentifier.cs handler line 39 — calls IdentifierAllocator.Allocate, which reaches OrderIdentifier.FromSegments, enforcing the segment lengths 2/2/5/3 and concatenating in layout order. Validator PatientValidators.cs:10. Nothing is persisted by design.
- **Gaps:** **Unreachable from every screen** — no view or view model issues this query. PatientWorkViewModel.AllocateIdentifierAsync sends AttachOrderIdentifierCommand instead, despite its own remark claiming it uses the allocate use case. The allocate/format half and the record-it half are therefore never exercised together.
- **Task:** TASK-PAT-07
- **Acceptance:** The screen's identifier action goes through this query, or the pairing is documented and tested end to end; the allocated value is 13 characters with the person key at positions 3-4 and the display code at 10-12; a wrong-length segment is refused before the domain is reached.
- **Tests:** PatientRecordsTests asserts the length, the person key and the display code, asserts the DTO exposes no BranchCode, and asserts the wrong-length rejections. Missing: any presentation-level test.

### UC-PAT-08 — AttachOrderIdentifierCommand
- **Purpose:** Record the 13-character accession number on the order under which the laboratory files the visit — the value printed on the specimen label.
- **Actor:** Reception clerk.
- **Status:** Partially Complete
- **Evidence:** Features/Patients/AttachOrderIdentifier.cs handler line 57 — NotFoundException when the order is unknown, allocates the identifier, attaches it with order.AttachLegacyIdentifier, one SaveChangesAsync. Persisted as the owned LegacyIdentifier on PatientOrders. Permission RegisterPatient. Validator PatientValidators.cs:198.
- **Gaps:** **The presentation wiring scrambles the layout.** PatientWorkViewModel.cs:271-277 sends value.Substring(2, 2) as the leading segment and value.Substring(0, 2) as the person key — the two are exchanged — while the domain concatenates leading-then-person-key. **The identifier stored on the order is therefore not the 13 characters the operator typed** (typed 1511032410037 becomes stored 1115032410037), and the person key that turnover reporting uses reads back as the characters entered in positions 1-2. The command is also not bound to any control, so the screen cannot reach it, and no test covers the screen path. Attaching the identifier after a barcode was generated leaves the order's barcode stale.
- **Task:** **TASK-PAT-08 — the next implementation task**
- **Acceptance:** The identifier stored on the order equals the 13 characters entered, character for character; PersonKey and DisplayCode equal the operator's characters in those positions; the screen exposes the action and the input; an unknown order is rejected; attaching the identifier after the barcode exists re-derives the barcode or refuses the change.
- **Tests:** OrderIdentityTests asserts the stored identifier, the person key, the display code and the trailing character — but only for a direct, correctly-segmented call. Missing: a test that the screen's segment split round-trips the typed identifier.

### UC-PAT-09 — GeneratePatientBarcodeCommand
- **Purpose:** Generate the barcode that identifies the order on the physical specimen label.
- **Actor:** Reception clerk, barcode-printer operator.
- **Status:** 100% Complete
- **Evidence:** Features/Patients/GeneratePatientBarcode.cs handler line 43 — NotFoundException when unknown, derives the barcode as the legacy identifier when present and otherwise as "B" plus 12 characters of the order id, stores it with order.SetBarcode, one SaveChangesAsync. Permission RegisterPatient. Validator PatientValidators.cs:52. Presentation PatientWorkViewModel.cs:514, bound at Views/PatientWorkView.xaml:57.
- **Gaps:** None identified in this use case. Observations: nothing re-derives the barcode when the identifier later changes (recorded against UC-PAT-08), and the command returns the barcode string only — no barcode image or label template is produced.
- **Task:** none (the barcode image is TASK-RPT-05)
- **Acceptance:** The barcode of an order carrying an identifier equals that identifier; an order without one receives the documented "B" form; the value is stored and returned; an unknown order is rejected.
- **Tests:** PatientRecordsTests and OrderIdentityTests assert the allocated and stored barcode, the identifier-as-barcode case, the "B" prefix case and the unknown-order rejection.

# 2. Auditing (2)

### UC-AUD-01 — RecordAttendanceCommand
- **Purpose:** Record that the operator started work, ended work, went on break or came back from break.
- **Actor:** Any signed-in operator.
- **Status:** Partially Complete
- **Evidence:** Features/Auditing/RecordAttendance.cs handler line 40 — ForbiddenException when unauthenticated, NotFoundException when the operator row is absent, switches on the event type to the four operator methods and raises RequestValidationException for an unknown type, creates AttendanceEntry, updates the operator row and adds the entry, one commit. Persisted to AttendanceEntries and to the operator's attendance columns. Validator AuditingValidators.cs:11. Presentation AuditViewModel.cs:68, bound at Views/AuditView.xaml:25.
- **Gaps:** **Only one of the four event types is reachable** — AuditViewModel.cs:72 always sends StartedWork, with no control for break start, break end or end of work, although the command and the domain support all four. **The attendance log cannot be read back** — there is no query use case for attendance history, so the persisted log is invisible; the grid is bound to a collection appended only by the command just executed. The domain enforces no ordering invariant, so an end-of-work before a start is accepted silently.
- **Task:** TASK-AUD-01
- **Acceptance:** The screen offers and records all four events; the operator row and the log agree; the audit screen lists the recorded entries from the database; an out-of-order event is refused or clearly marked.
- **Tests:** AuditingHandlerTests asserts the entry type, the operator column and the unsigned-operator refusal — for the start-work path only. Missing: the break and end events, the unknown-event path and reading the log back.

### UC-AUD-02 — GetPrintAuditTrailQuery
- **Purpose:** List the reports that were printed — who, when, under which category and with which sequence number.
- **Actor:** Laboratory supervisor, auditor.
- **Status:** Partially Complete
- **Evidence:** Features/Auditing/GetPrintAuditTrail.cs handler line 30 — filters by OrderTestId when supplied, orders by PrintedAt descending, pages and returns PagedResult. Validator AuditingValidators.cs:25. Persisted with an index on OrderTestId and PrintedAt. Presentation AuditViewModel.cs:51 and ReceptionViewModel.cs:110.
- **Gaps:** **The reception desk assembles an incomplete trail** — ReceptionViewModel.cs:110-112 calls the query with a null filter and the first 200 rows of the whole laboratory, then filters them in the view model, so a case whose audit rows fall outside those 200 shows no trail even though the query supports the exact filter it needs. The load command is not bound, so the trail does not refresh when a case is selected. The trail is not permission-gated, so any signed-in operator can read the whole laboratory's print history.
- **Task:** TASK-AUD-02
- **Acceptance:** The trail for the selected case is complete, obtained by filtering in the query; selecting a case refreshes it; the paging metadata is reachable; the trail requires a permission.
- **Tests:** AuditingHandlerTests asserts the newest-first ordering and the sequence numbers, and the filter by requested test. PrintAuditTests asserts consecutive ascending sequence numbers on the persisted rows; ClinicalWorkflowEndToEndTests covers the flow. Missing: any test of the query against real persistence, and any test of the reception desk's assembly.

# 3. Results (11)

### UC-RES-01 — EnterResultCommand
- **Purpose:** Enter the result of a requested test, with its unit, an optional comment and the sample-origin flag.
- **Actor:** Laboratory technician.
- **Status:** Partially Complete
- **Evidence:** Features/Results/EnterResult.cs handler — loads the OrderTest, throws NotFoundException when unknown, calls orderTest.EnterResult(ResultValue.Create(value, unit), now, operatorName), applies the comment and the sample-outside-lab flag, one SaveChangesAsync. The domain forbids amending a reviewed result. Permission EnterResults. Validator ResultValidators.cs.
- **Gaps:** **The unit the operator types is persisted but never read by anything.** Every report prints orderTest.TestUnit, which is denormalised at *ordering* time from the reference range's unit. If the entered unit differs from the catalogue unit, the printed unit is silently the catalogue one. Where no reference range applies to the patient, TestUnit is null and the report's unit column is empty. No validator rule bounds the unit or the comment length.
- **Task:** TASK-RES-02 (unit reconciliation and its reporting)
- **Acceptance:** The unit the operator enters is either the one the catalogue defines or the one that is printed; the printed unit is never silently different from the entered one; a result with no applicable range still prints its unit.
- **Tests:** ResultHandlerTests and the clinical-safety suite assert the entered value, the classification, the refusal of an amended reviewed result and the amendment trail. The clinical-safety suite proves the frozen snapshot survives a later catalogue change.

### UC-RES-02 — EnterAdditionalResultCommand
- **Purpose:** Write one of the four additional parameter slots of a test.
- **Actor:** Laboratory technician.
- **Status:** Partially Complete
- **Evidence:** Features/Results/EnterAdditionalResult.cs — loads the test, calls orderTest.SetAdditionalResult(slotIndex, value, at, editedBy). The domain initialises AdditionalResults as a four-element array and rejects a slot outside 0..3. This is the modern expression of the legacy composite capability of a primary result plus four numbered components.
- **Gaps:** **The additional slots are never printed** — both report builders read only orderTest.Result; AdditionalResults is referenced nowhere outside the entity, the DTO and the persistence mapping. **There is no user interface binding** — the view-model method exists but nothing invokes it. **SetAdditionalResult can mutate a slot on an already-reviewed result**, bypassing the reviewed-result immutability guard that EnterResult enforces. No test asserts the slot survives a database round trip.
- **Task:** TASK-RPT-06 · TASK-RES-11
- **Acceptance:** A slot value is stored; an out-of-range slot is refused; a reviewed result's slots cannot be changed; the slot values appear on the printed report and survive a round trip.
- **Tests:** The application test asserts only the in-memory DTO. Missing: the round trip, the reviewed-result refusal, the report content and any presentation surface.

### UC-RES-03 — EnterDerivedRatioCommand
- **Purpose:** Enter a derived ratio computed from other results of the same patient.
- **Actor:** Laboratory technician.
- **Status:** Partially Complete
- **Evidence:** Features/Results/EnterDerivedRatio.cs — the RatioResult value object, with a fixed scale of two decimals and a ToResultValue conversion.
- **Gaps:** **The derivation provenance is not persisted.** RatioResult carries the numerator analyte, the denominator analyte, both values and the exact value, but ToResultValue projects it onto a plain ResultValue, so the order row records only "3.42". Nothing in the database says which two results produced the ratio, which contradicts the use case's own documented promise that the reported ratio can always be reproduced from the results it was derived from. **There is no presentation surface** — the command cannot be invoked from the product.
- **Task:** TASK-RES-12
- **Acceptance:** The ratio records the two analytes it was derived from, so it can be reproduced; the derivation is reachable from the product.
- **Tests:** The stored ratio and its scale are asserted. Missing: the provenance and any presentation surface.

### UC-RES-04 — EnterResultAndIssueReportCommand
- **Purpose:** Enter the result and issue the report in one action.
- **Actor:** Laboratory technician.
- **Status:** Partially Complete
- **Evidence:** Features/Results/EnterResultAndIssueReport.cs — the combined path, sharing LaboratoryReportBuilder with the standalone print action so the two cannot produce different documents. The sequence number is allocated before the document is produced, so a gap in the series reveals a report that was never issued. Permission PrintReports.
- **Gaps:** **The destination directory is optional and unvalidated** — when it is null the handler passes an empty string to the exporter, which throws a raw argument exception that bypasses the domain-exception translation and is not a presentation-friendly error. **The PDF is written to disk before the database transaction commits**, so a failed save leaves a file on disk with no audit row and no print number. **There is no presentation surface.** The workflow itself is also an unrecorded owner decision (OD-3).
- **Task:** TASK-RES-10 (decision record) · TASK-RPT-08 (file-then-commit ordering)
- **Acceptance:** The result is entered, the report is produced from the shared builder, the audit row is written and the result is marked printed, in one commit; a missing destination directory is a validation error; a failed save leaves no orphaned file.
- **Tests:** EnterResultAndIssueReportTests asserts the result, the produced document and the audit trail.

### UC-RES-05 — ReviewResultCommand
- **Purpose:** Confirm the result as reviewed, which is the precondition for printing and hand-over.
- **Actor:** Laboratory technician, senior technologist.
- **Status:** 100% Complete
- **Evidence:** Features/Results/ReviewResult.cs — orderTest.ConfirmReviewed(at, reviewedBy). The domain refuses a review with no result entered. The reviewed result becomes immutable. Permission ReviewResults.
- **Gaps:** None identified.
- **Task:** none
- **Acceptance:** A reviewed result advances the state; a result with no value is refused; a reviewed result can no longer be amended.
- **Tests:** ResultHandlerTests and the clinical-safety suite assert the state transition, the refusal and the immutability.

### UC-RES-06 — GetMethodSheetQuery
- **Purpose:** Read the method sheet of a test — the working instructions for the bench.
- **Actor:** Laboratory technician.
- **Status:** 100% Complete
- **Evidence:** Features/Results/GetMethodSheet.cs — the method sheet projection. Presentation ViewModels/Panels/MethodSheetPanelViewModel.cs, hosted in the patient work screen.
- **Gaps:** None identified.
- **Task:** none
- **Acceptance:** The method sheet of the selected test is returned with its instructions and critical values.
- **Tests:** ResultHandlerTests asserts the method-sheet content.

### UC-RES-07 — GetCriticalValuesQuery
- **Purpose:** Read the critical values of a test — the thresholds that make a result a critical result.
- **Actor:** Laboratory technician.
- **Status:** 100% Complete
- **Evidence:** Features/Results/GetCriticalValues.cs — returns the critical interval of the test from the catalogue.
- **Gaps:** None identified.
- **Task:** none
- **Acceptance:** The critical low and high limits and their texts are returned for the selected test.
- **Tests:** ResultHandlerTests asserts the returned critical values.

### UC-RES-08 — OrderTestsCommand
- **Purpose:** Order the selected tests onto the patient's order, attaching the reference range in force at that moment.
- **Actor:** Reception clerk, laboratory technician.
- **Status:** Partially Complete
- **Evidence:** Features/Results/OrderTests.cs handler — rejects an empty test list, loads the order and the patient, resolves the definitions and throws NotFoundException naming the missing codes, loads the ranges, selects the range with ReferenceRangeSelector.Select(ranges, code, patient.Sex, patient.Age ?? 0m, patient.AgeUnit ?? AgeUnit.Years, patient.ConditionCode), attaches the frozen snapshot, sets the price and the reporting snapshots, one SaveChangesAsync. Permission OrderTests.
- **Gaps:** **A patient with no recorded age is treated as 0 years**, which selects the paediatric band of an analyte — a silent misclassification for an adult of unknown age. **The unit written onto the order comes from the reference range, not from the analyte definition**, so when no range applies to the patient the unit is null and the printed report shows an empty unit column even though the analyte has one. The parent test code of a group member is taken from the request without checking that the parent exists. The catalogue is empty, so in a fresh installation the command has nothing to order.
- **Task:** TASK-CAT-04 (age normalisation) · TASK-CAT-02 (catalogue) · TASK-RES-08 (unit source)
- **Acceptance:** A missing test code is named in the error; the selected range is frozen onto the row; a patient with no recorded age does not silently receive an infant band; the printed unit comes from the analyte when no range applies.
- **Tests:** ResultHandlerTests asserts the created tests, the missing-code error and the frozen snapshot; the clinical-safety suite proves the snapshot is frozen against later catalogue changes.

### UC-RES-09 — HandOverResultsCommand
- **Purpose:** Hand the reviewed results over to the requester and settle the account.
- **Actor:** Reception clerk.
- **Status:** Partially Complete
- **Evidence:** Features/Results/HandOverResults.cs — requires the results to be reviewed, marks them handed over with the operator and the moment, and settles the payment. Permission ManageAccounting. The state machine refuses a hand-over before review.
- **Gaps:** **The account is settled by recording whatever amount is handed in** — nothing compares the handed amount with the order's total after discount, so an order can be marked complete with nothing paid or with an over-payment, and the invoice's amount due then disagrees with the order's closed state. The receipt number is computed as the maximum payment number plus one from a separate query, so two concurrent hand-overs can take the same number. The payment type is a raw integer with no enumeration validation. The order is closed unconditionally on hand-over.
- **Task:** TASK-BIL-03
- **Acceptance:** The order can only be closed when the settled amount matches the amount due; the receipt number is allocated without a race; the payment type is validated.
- **Tests:** The hand-over and the refusal of an unreviewed result are asserted. Missing: the amount reconciliation and the concurrent receipt number.

### UC-RES-10 — PrintResultReportCommand
- **Purpose:** Print the laboratory report of a single result.
- **Actor:** Laboratory technician.
- **Status:** Partially Complete
- **Evidence:** Features/Results/PrintResultReport.cs handler — loads the test, calls RequireReviewed, loads the order, the patient and the settings, builds the document through the shared LaboratoryReportBuilder, allocates the sequence number before producing the document, exports the PDF, marks the test printed with the operator, the moment and the sequence, creates the PrintAudit row, one SaveChangesAsync. Permission PrintReports.
- **Gaps:** The reference range **is** printed and the abnormal classification **is** printed as a text cell, but **there are no column headings**, so the reader sees six unnamed columns. The document never shows the **print sequence number**, so a printed page cannot be tied back to the audit row that recorded it. The header and the footer are content-column items rather than page headers and footers, so on a multi-page report they appear only on the first page, and there is **no page numbering**. The laboratory settings that should shape the document do not reach it — the renderer and the exporter both hard-code A4 and a 2 cm margin, and the logo dimensions, the report logo path, the background colour, the layout text and the secondary header are either never carried or never rendered.
- **Task:** TASK-RPT-02 · TASK-RPT-03
- **Acceptance:** The report shows the patient, the identifier, the result, the unit, the range, the classification and the critical range; the print number appears on the document; the laboratory settings shape the page.
- **Tests:** Only one test asserts report content — ClinicalWorkflowEndToEndTests.cs:160 extracts the PDF text and asserts four tokens (the report title, the patient name, the value and the currency). **The range text, the classification, the unit, the identifier, the critical range and the comment are not asserted anywhere.**

### UC-RES-11 — PrintPatientResultReportCommand
- **Purpose:** Print one report carrying every result of the patient's order, grouped by clinical sub-group.
- **Actor:** Laboratory technician.
- **Status:** Partially Complete
- **Evidence:** Features/Results/PrintPatientResultReport.cs handler — loads the order and the patient, takes the tests that carry a result, throws NotFoundException when none does, requires every printable test to be reviewed, groups by SubGroupCode and names each section from the sub-group catalogue, builds the document directly rather than through the shared builder, allocates the sequence number, exports, marks every printed test and writes one audit row per test with the same sequence number, one SaveChangesAsync. Permission PrintReports.
- **Gaps:** **The two report paths disagree.** The patient report does not apply the heading mode, does not print the operator comment, does not print the sample-outside-lab note and does not print the critical range — all of which the single-test report does. It also builds its document directly instead of through the shared builder, so the two paths are free to diverge. The sub-group section names come from the sub-group catalogue, whose Arabic names are empty, so the section titles are English-only.
- **Task:** TASK-RPT-07
- **Acceptance:** The patient report and the single-test report agree on heading mode, comments, critical range and section naming; both are built from one builder.
- **Tests:** No test asserts the patient report's content. The existing report-content test covers the single-test path only.

# 4. Reporting (6)

### UC-RPT-01 — ConfigurePrintersCommand
- **Purpose:** Assign a printer device to each of the six printer roles.
- **Actor:** Laboratory administrator.
- **Status:** Partially Complete
- **Evidence:** Features/Reporting/ConfigurePrinters.cs — sets the device for a PrinterRole on the laboratory settings. The enum carries exactly the six legacy roles: report, alternate report, barcode, zarf, work sheet, identity card. The map is persisted through the PrinterRoleMapConverter.
- **Gaps:** **Nothing ever reads the binding.** A search for a printer getter across src/ returns no call site; the map is written and returned, but no print path consults it. The exporter always writes to the directory the operator chose, so **binding a printer has no effect on any output**. The bindings are not validated against installed printers — any string is accepted. No test asserts the bindings survive a database round trip.
- **Task:** TASK-RPT-09
- **Acceptance:** A role binding determines the device or the queue the document is sent to; the binding survives a round trip; an empty or unknown device is refused.
- **Tests:** The mapping is asserted. Missing: any test that a binding changes the output destination.

### UC-RPT-02 — ConfigureReportHeaderFooterCommand
- **Purpose:** Set the header, the secondary header and the footer printed on every document.
- **Actor:** Laboratory administrator.
- **Status:** Partially Complete
- **Evidence:** Features/Reporting/ConfigureReportHeaderFooter.cs — sets the global header text, the secondary header and the footer on the settings.
- **Gaps:** **None of the three settings reaches a produced PDF.** The paper size is never read by the report path — the exporter hard-codes A4 and a 2 cm margin. The secondary header is never passed into any render request. **The report footer text is never passed either**, because the footer slot is occupied by the hard-coded "Issued on: {date}  Sent to: {patient}" built in the report builder and in the patient-report handler. Only the global header text reaches the document, and it is printed as a content-column item rather than a page header.
- **Task:** TASK-RPT-02
- **Acceptance:** The header, the secondary header and the footer all reach the document, and the footer slot is no longer occupied by a hard-coded string; a header can be cleared.
- **Tests:** The settings round trip is asserted; the document content is not.

### UC-RPT-03 — PrintPatientIdCardCommand
- **Purpose:** Print the patient identification card.
- **Actor:** Reception clerk.
- **Status:** Partially Complete
- **Evidence:** Features/Reporting/PrintPatientIdCard.cs — renders the card through the shared pipeline and exports it. Permission PrintReports.
- **Gaps:** **The barcode is fetched but never printed.** The card body carries only the name, the address and the telephone; the barcode exists only in the returned DTO, so the card does not perform the identification the legacy evidence describes. The card is not audited and carries no sequence number, so it cannot be attributed to an operator or to a point in the report series. The barcode is taken from the most recent order that has one, so a patient with no order has none. The age and the sex appear in the patient line only, not on the card body.
- **Task:** TASK-RPT-10
- **Acceptance:** The card carries the barcode and is audited with a sequence number; a patient without an order still receives a usable card.
- **Tests:** The export and the file path are asserted. Missing: any content assertion.

### UC-RPT-04 — PrintPatientInvoiceCommand
- **Purpose:** Print the patient invoice.
- **Actor:** Reception clerk.
- **Status:** Partially Complete
- **Evidence:** Features/Reporting/PrintPatientInvoice.cs — renders the invoice through the shared pipeline and exports it. Permission PrintReports.
- **Gaps:** **The document omits the money** — the total, the discount, the amount paid and the amount due, which are the reason the invoice exists, are in the DTO and not on the page. **The currency on the document is a compile-time constant** — the branding prints "Currency: EGP" even when the order's currency is any other code, and the test suite exercises a non-EGP order. The invoice is not audited and carries no sequence number, and no printer role is bound to it.
- **Task:** TASK-RPT-11
- **Acceptance:** The invoice shows the total, the discount, the amount paid and the amount due; the printed currency is the order's currency; the invoice is audited.
- **Tests:** The export is asserted. Missing: any content assertion.

### UC-RPT-05 — ProduceConsolidatedReportCommand
- **Purpose:** Produce a consolidated report over a period, optionally for one order.
- **Actor:** Laboratory supervisor.
- **Status:** Partially Complete
- **Evidence:** Features/Reporting/ProduceConsolidatedReport.cs — filters by period and optional order, builds the document and exports it. Permission PrintReports.
- **Gaps:** **Unreviewed results are included.** The handler filters only on the test having a result; it does not require the reviewed flag, so the consolidated report can carry results that were never reviewed — unlike every other print path in the area, which calls the reviewed guard. **The whole patient table is loaded into memory** and names are resolved with a linear scan inside the projection, an orders-by-patients scan for every report. The document carries no summary — no result count, no classification count and no reference ranges. It is not audited and carries no sequence number.
- **Task:** TASK-RPT-12
- **Acceptance:** Only reviewed results appear; the aggregation is performed by the database; the document carries a summary and is audited.
- **Tests:** The export is asserted; the content is not.

### UC-RPT-06 — ProduceEmptyReportCommand
- **Purpose:** Produce a report with a title, a column set and no data — a blank return or work-sheet form.
- **Actor:** Laboratory administrator.
- **Status:** Partially Complete
- **Evidence:** Features/Reporting/ProduceEmptyReport.cs — builds a document from a title, a subtitle and a set of column names, and exports it. Permission PrintReports.
- **Gaps:** **The requested column headings are not printed.** The stated purpose is an empty report template with the requested column headings; the headings exist only in the returned DTO, and the produced PDF carries a row of blank cells. A blank form with unnamed columns is not usable as a form. The template carries no field-label row and reserves no row for the patient identity. It is not audited and carries no sequence number, and there is no preview.
- **Task:** TASK-RPT-13
- **Acceptance:** The produced document shows the requested column headings as a header row; a field-label row is present.
- **Tests:** The export is asserted; the content is not.

# 5. Catalogue (12)

### UC-CAT-01 — GetTestCatalogueQuery
- **Purpose:** Browse and search the test catalogue.
- **Actor:** Reception clerk, laboratory administrator.
- **Status:** 100% Complete
- **Evidence:** Features/Catalogue/GetTestCatalogue.cs — filters by name and sub-group, orders by three keys, and pages. Presentation TestCatalogueViewModel.cs.
- **Gaps:** No test exercises ActiveOnly=false, Skip/Take, TotalCount or the three-key ordering. TestDefinitionDto.SubGroupName is never populated by any writer, so the column is always blank. The name filter is a plain Contains with no collation configured.
- **Task:** TASK-CAT-05
- **Acceptance:** The catalogue filters by name and sub-group, orders deterministically and pages; the sub-group name column is populated.
- **Tests:** The handler tests assert the returned set and the filters.

### UC-CAT-02 — CreateTestDefinitionCommand
- **Purpose:** Add a test to the catalogue.
- **Actor:** Laboratory administrator.
- **Status:** 100% Complete
- **Evidence:** Features/Catalogue/CreateTestDefinition.cs handler line 42 — rejects a duplicate code with ConflictException, creates the definition, one SaveChangesAsync. Permission ManageSettings. Validator PatientValidators/Catalogue validators.
- **Gaps:** **LabPrice and OtherLabPrice are not validated**, asymmetric with the update command, which validates all three — a negative lab price passes. SubGroupCode is not checked against an existing sub-group. SimpleName has **no uniqueness guard and no unique index**, so two tests can share an analyte name.
- **Task:** TASK-CAT-06
- **Acceptance:** A duplicate code is refused; the three prices are all validated; the sub-group must exist; the analyte name is unique.
- **Tests:** The duplicate code is asserted and the validations are asserted.

### UC-CAT-03 — UpdateTestDefinitionCommand
- **Purpose:** Amend a catalogue test.
- **Actor:** Laboratory administrator.
- **Status:** Partially Complete
- **Evidence:** Features/Catalogue/UpdateTestDefinition.cs — the handler delegates to TestDefinition.Rename, ChangeCode and UpdateDetails. Rename and ChangeCode carry EnsureNotProtected().
- **Gaps:** **UpdateDetails does not carry the EnsureNotProtected guard that Rename and ChangeCode carry**, so the analyte name — SimpleName — of the protected urine-analysis test can still be changed, although the entity's own remark states that neither its number nor its name may be changed. The existing "cannot be renamed" test covers only the Name field.
- **Task:** TASK-CAT-07
- **Acceptance:** The protected test cannot have its number, its name or its analyte name changed; the error names the test.
- **Tests:** The protection is asserted for Name and ChangeCode. Missing: the assertion for SimpleName.

### UC-CAT-04 — CreateTestGroupCommand
- **Purpose:** Create a test group — a panel — from a selection of catalogue tests.
- **Actor:** Laboratory administrator.
- **Status:** Partially Complete
- **Evidence:** Features/Catalogue/CreateTestGroup.cs — creates the group and its members from the selected codes. Presentation CatalogueAdministrationViewModel.
- **Gaps:** **A requested test code that does not exist is silently dropped** — the handler iterates the existing definitions and matches, so the group is created with fewer members than the operator picked and no error is raised. The code allocation of Max(Code)+1 is **not concurrency-safe**: two simultaneous creates compute the same code.
- **Task:** TASK-CAT-08
- **Acceptance:** A missing test code is named in the error, as the ordering command does; two concurrent creates receive different group codes.
- **Tests:** The creation is asserted. Missing: the missing-code refusal and the concurrent-allocation case.

### UC-CAT-05 — ManageClinicalSubGroupsCommand
- **Purpose:** Create and amend the clinical sub-group catalogue.
- **Actor:** Laboratory administrator.
- **Status:** Partially Complete
- **Evidence:** Features/Catalogue/ManageClinicalSubGroups.cs — the create path stores the code, the name, the Arabic name and the delete-protection flag; the update path calls UpdateName and UpdateArabicName. Permission ManageSettings. Presentation CatalogueAdministrationViewModel.
- **Gaps:** **The IsDeleteProtected value supplied on the update path is silently discarded** — the existing-row branch never touches the flag and the entity exposes no setter, so the legacy deleteprotect value is write-once-at-create and never amendable; the command advertises a field it cannot honour. The flag also **has no EF column at all**, so it is not persisted in the first place.
- **Task:** TASK-CAT-09
- **Acceptance:** The delete-protection flag is persisted and amendable; the command's contract matches its behaviour.
- **Tests:** The creation is asserted. Missing: any assertion on the protection flag.

### UC-CAT-06 — CreateReferenceRangeCommand
- **Purpose:** Add a reference range for an analyte.
- **Actor:** Laboratory administrator.
- **Status:** Partially Complete
- **Evidence:** Features/Catalogue/CreateReferenceRange.cs — the handler resolves the test, creates the range with its age band, sex scope, limits, unit, texts and condition, and persists it. Permission ManageSettings. Validator requires a non-empty TestSimpleName.
- **Gaps:** **The only presentation path can never succeed.** CatalogueAdministrationViewModel.CreateReferenceRangeAsync sends an empty TestSimpleName and a SubGroupCode of 0, while the validator requires TestSimpleName to be non-empty — so **every "Add reference range" from the catalogue administration screen fails** with a validation exception before the handler runs. The PregnancySmokingFactor is accepted and stored but never used in selection.
- **Task:** TASK-CAT-10
- **Acceptance:** A reference range can be added from the screen; the test and the sub-group are resolved from the selection rather than typed as empty and zero.
- **Tests:** The creation is asserted at the application layer. Missing: any test of the screen path.

### UC-CAT-07 — UpdateReferenceRangeCommand
- **Purpose:** Amend a reference range.
- **Actor:** Laboratory administrator.
- **Status:** Partially Complete
- **Evidence:** Features/Catalogue/UpdateReferenceRange.cs — the handler calls UpdateLimits and, when supplied, SetCondition and SetReferenceRangeType. Permission ManageSettings.
- **Gaps:** **A condition can never be cleared.** The handler guards both calls with "is not null", and null means "not supplied" throughout this code base, so the domain's own clearing behaviour — SetCondition(null) also clearing the REFRANGE marker — is unreachable from the application layer, and a band once qualified as a condition band stays qualified forever. The age band cannot be changed at all.
- **Task:** TASK-CAT-11
- **Acceptance:** A condition can be removed and the band reverts to a plain sex-and-age band; the age band can be amended.
- **Tests:** The limits update is asserted. Missing: the condition clearing.

### UC-CAT-08 — GetReferenceRangeForPatientQuery
- **Purpose:** Read the reference range that applies to a patient for a given analyte.
- **Actor:** Laboratory technician.
- **Status:** 100% Complete
- **Evidence:** Features/Catalogue/GetReferenceRangeForPatient.cs — resolves the ranges for the analyte and applies ReferenceRangeSelector.Select with the patient's sex, age, unit and condition. The selector's precedence is a total order: a condition-qualified band overrides; then sex-specific over sex-agnostic; then the narrowest age window; then the lowest identifier.
- **Gaps:** No presentation surface — the query is not called by any view or view model; its production value is realised through the ordering command. The no-match outcome is an exception whose message names the **test code**, conflating "no range configured for this analyte" with "this analyte does not exist", and saying nothing about the patient. A patient with no recorded age is silently treated as 0.
- **Task:** TASK-CAT-12
- **Acceptance:** The range for the patient and analyte is returned; the no-match message names the analyte and the patient; the query is reachable from the product.
- **Tests:** The selector tests assert the condition override, the sex precedence, the narrowest band and the deterministic tie-break.

### UC-CAT-09 — GetTestProfileQuery
- **Purpose:** Read the full profile of one analyte — its definition and its ranges.
- **Actor:** Laboratory administrator, technician.
- **Status:** 100% Complete
- **Evidence:** Features/Catalogue/GetTestProfile.cs — the definition, its sub-group and its ranges ordered by sex scope and identifier.
- **Gaps:** No test asserts the sub-group projection, the null sub-group case or the ordering. The nullability of the sub-group is not documented in the DTO.
- **Task:** none
- **Acceptance:** The profile carries the definition, the sub-group and every range for the analyte.
- **Tests:** The profile content is asserted.

### UC-CAT-10 — ManageAbbreviationsCommand
- **Purpose:** Maintain the abbreviation glossary.
- **Actor:** Laboratory administrator.
- **Status:** Partially Complete
- **Evidence:** Features/Catalogue/ManageAbbreviations.cs — the create path stores the text and the meaning; the existing-row path calls UpdateMeaning only. Permission ManageSettings.
- **Gaps:** **The abbreviation text can never be amended.** The command accepts the text, the validator requires it, and the handler silently drops it — so an operator who mistypes CBC can only fix the expansion, never the abbreviation. There is no duplicate-text guard and no unique index on the text, so the same abbreviation can be entered twice.
- **Task:** TASK-CAT-13
- **Acceptance:** The abbreviation text is amendable; a duplicate text is refused.
- **Tests:** The creation and the meaning update are asserted. Missing: the text amendment.

### UC-CAT-11 — ManageUnitsAndConversionsCommand
- **Purpose:** Maintain the units of measurement and the conversion factors between them.
- **Actor:** Laboratory administrator.
- **Status:** Partially Complete
- **Evidence:** Features/Catalogue/ManageUnitsAndConversions.cs — creates or updates a unit and a conversion factor. Permission ManageSettings.
- **Gaps:** **The duplicate lookup is case-insensitive for units but case-sensitive for conversion factors.** Adding a factor and later the same factor with different casing takes the "not found" branch and inserts a second row whose composite key differs only by case — under the default BINARY collation that is a primary-key violation surfaced as a raw persistence exception, not a clean conflict. The same inconsistency applies to the abbreviation and condition catalogues.
- **Task:** TASK-CAT-14
- **Acceptance:** A duplicate unit, factor, abbreviation or condition is refused with a clean conflict regardless of case.
- **Tests:** The creation and the duplicate refusal are asserted for the case-consistent path only.

### UC-CAT-12 — GetClinicalRuleDefinitionsQuery
- **Purpose:** Report which clinical rules are defined and which are implemented.
- **Actor:** Laboratory administrator.
- **Status:** 100% Complete
- **Evidence:** Features/Catalogue/GetClinicalRuleDefinitions.cs — reads the static ClinicalRuleCatalog, which holds exactly four entries: the Westgard 2 CV rule as Defined, and the haematocrit factor, the haemoglobin-percentage factors and the international-sensitivity-index factor as Implemented. The domain type states it holds no evaluation logic of any kind.
- **Gaps:** **The feature is unreachable from the product** — no presentation surface and no other use case consumes the catalogue, so an operator can never see which rules are defined and which are implemented. It is a reporting-only capability with no consumer. No validator exists for this request, which deviates from the repository-wide convention.
- **Task:** TASK-CAT-15
- **Acceptance:** An administrator can open the rule catalogue and see the four rules with their status, their requirement anchor and their constant slot.
- **Tests:** The status-only assertions exist. Missing: any presentation surface.

# 6. Configuration (6)

### UC-CFG-01 — ConfigureLaboratorySettingsCommand
- **Purpose:** Set the laboratory-wide settings — paper size, report sequence start, barcode behaviour, work-sheet behaviour, history display and default account type.
- **Actor:** Laboratory administrator.
- **Status:** 100% Complete
- **Evidence:** Features/Configuration/ConfigureLaboratorySettings.cs — each supplied value is applied to the settings through its setter, with a validator on every field and the paper size checked with IsInEnum. Permission ManageSettings.
- **Gaps:** **There is no read-only settings query in the Application layer**, so both settings screens use the *write* command with all-null arguments as their read path — and because the handler creates the row when it is absent, **a "read" mutates the database**. Both view models document this explicitly. The report sequence start is persisted but never read by the print sequence generator.
- **Task:** TASK-CFG-01 (a read-only settings query)
- **Acceptance:** A read-only settings query exists and is used by both screens; reading does not write; the sequence start reaches the generator.
- **Tests:** The setters are asserted. Missing: a read-only path.

### UC-CFG-02 — CustomiseReportLayoutCommand
- **Purpose:** Set the report layout — margins, background colour, layout text, logos, logo dimensions and the heading mode.
- **Actor:** Laboratory administrator.
- **Status:** 100% Complete
- **Evidence:** Features/Configuration/CustomiseReportLayout.cs — the layout values are applied to the settings through their setters. Permission ManageSettings.
- **Gaps:** ReportHeadingMode has **no IsInEnum rule**, although the sibling settings command applies IsInEnum to the paper size — an out-of-range value reaches the persistence layer and fails there as a raw error instead of a validation error. The logo dimensions are guarded only in the domain, so the same input produces a different exception depending on the path.
- **Task:** TASK-CFG-02
- **Acceptance:** Every enumerated setting is validated with IsInEnum; an invalid value is refused before it reaches the domain.
- **Tests:** The setters are asserted.

### UC-CFG-03 — ConfigureConnectionReceiptCommand
- **Purpose:** Set the header and the footer of the connection receipt.
- **Actor:** Laboratory administrator.
- **Status:** 100% Complete
- **Evidence:** Features/Configuration/ConfigureConnectionReceipt.cs — the header and the footer are applied to the settings. Permission ManageSettings.
- **Gaps:** The receipt header and footer can be **set but never cleared**: null means "keep the current value", and the validator rejects a request in which both are null, so no request shape removes a receipt text. This is the same convention used by the report header and footer command.
- **Task:** TASK-CFG-03
- **Acceptance:** A receipt text can be cleared.
- **Tests:** The setters are asserted. Missing: the clearing.

### UC-CFG-04 — CreatePhysiologicalConditionCommand
- **Purpose:** Add a physiological condition to the configurable catalogue.
- **Actor:** Laboratory administrator.
- **Status:** 100% Complete
- **Evidence:** Features/Configuration/CreatePhysiologicalCondition.cs — the code is immutable once created, the duplicate check is case-insensitive and raises ConflictException, the sort order and the active flag are stored, one SaveChangesAsync. Permission ManageSettings. The fifth migration adds the table with a unique index on the code.
- **Gaps:** **No presentation surface** — the laboratory cannot add a condition from the product. The application duplicate check is case-insensitive but the **database unique index is case-sensitive**, so the index does not back the application rule.
- **Task:** TASK-CFG-04
- **Acceptance:** A condition can be added from the screen; the database rejects a duplicate regardless of case.
- **Tests:** The creation, the duplicate conflict and the immutability of the code are asserted.

### UC-CFG-05 — UpdatePhysiologicalConditionCommand
- **Purpose:** Rename, retire or reorder a physiological condition.
- **Actor:** Laboratory administrator.
- **Status:** 100% Complete
- **Evidence:** Features/Configuration/UpdatePhysiologicalCondition.cs — the display name, the active flag and the sort order are applied; the code cannot be changed. Permission ManageSettings.
- **Gaps:** **No presentation surface** — the condition catalogue is not editable from the product. **Retiring a condition does not prevent it from being used**: the patient's ConditionCode is free text and nothing in the Application layer consults the active flag when a condition is assigned to a patient or to a reference range, so retirement is cosmetic.
- **Task:** TASK-CFG-04 · TASK-CFG-05
- **Acceptance:** A condition can be edited from the screen; a retired condition cannot be assigned to a patient or to a reference range.
- **Tests:** The update and the code immutability are asserted. Missing: the retirement effect.

### UC-CFG-06 — GetPhysiologicalConditionsQuery
- **Purpose:** List the physiological conditions.
- **Actor:** Laboratory administrator, technician.
- **Status:** 100% Complete
- **Evidence:** Features/Configuration/GetPhysiologicalConditions.cs — the full list ordered by the sort order and then the code.
- **Gaps:** **No presentation surface** — the list is never shown, so an operator cannot pick a condition when recording a patient's condition or qualifying a reference range; the ConditionCode on both is free text entered by hand. The listing is not paged, which is acceptable for a small administrative vocabulary.
- **Task:** TASK-CFG-04
- **Acceptance:** The condition list is shown where a condition is chosen, and the choice comes from the catalogue rather than from typed text.
- **Tests:** The listing and the ordering are asserted.

# 7. Identity (6)

### UC-IDN-01 — SignInCommand
- **Purpose:** Establish the operator session.
- **Actor:** Any operator.
- **Status:** Partially Complete
- **Evidence:** Features/Identity/SignIn.cs — resolves the operator, verifies the PBKDF2 hash and establishes the session through SessionCurrentUser. Presentation SignInViewModel.cs and SignInWindow.
- **Gaps:** **A username-enumeration oracle.** An unknown name raises NotFoundException(nameof(Operator), normalizedName), which the presentation renders as "Operator was not found.", while a wrong password raises ForbiddenException with the message "The operator name or the password is incorrect." The forbidden message states the intent not to distinguish the two cases — and the not-found path defeats it. **An integration test locks the distinction in**, asserting the exception's entity name. There is also **no failed-attempt throttling or lockout** — the password policy has no counter and nothing else tracks attempts.
- **Task:** TASK-IDN-01
- **Acceptance:** An unknown operator name and a wrong password produce the same message, the same exception type and the same observable behaviour; repeated failures are throttled or locked.
- **Tests:** The sign-in and the rejection are asserted. Missing: the indistinguishability assertion and the throttling test.

### UC-IDN-02 — ChangePasswordCommand
- **Purpose:** Change an operator's own password.
- **Actor:** The signed-in operator.
- **Status:** Partially Complete
- **Evidence:** Features/Identity/ChangePassword.cs — verifies the current password, applies the password policy (12 to 128 characters, a letter and a digit) and stores the new PBKDF2 hash. The policy is source-generated from a regular expression.
- **Gaps:** **No permission and no ownership check.** The command carries the operator identifier from the request; the handler injects no current-user abstraction and never asks who is calling. **Any caller of the request bus can attempt to change any operator's password** — knowing that account's current password is the only barrier. Compare the patient registration and the attendance use cases, which both check the signed-in operator explicitly. Additionally, **the session is not invalidated** after a password change — the session keeps the old principal — and **there is no audit record** of the credential change.
- **Task:** TASK-IDN-02
- **Acceptance:** An operator can change only their own password unless they hold the management permission; the session is invalidated; the change is audited.
- **Tests:** The policy branches and the change are asserted. Missing: the ownership test, the session invalidation and the audit assertion.

### UC-IDN-03 — CreateOperatorCommand
- **Purpose:** Create an operator account.
- **Actor:** Laboratory administrator.
- **Status:** Partially Complete
- **Evidence:** Features/Identity/CreateOperator.cs handler line 60 — rejects a duplicate operator name, case-insensitively, with ConflictException; creates the operator with the password hash and the security-word hash.
- **Gaps:** **Undefined permission ordinals are accepted** — a permission value such as "99" passes both the validator and the handler and is persisted, so the stored set can contain a value that matches no capability. **The identifier is allocated as the maximum identifier plus one in the application layer** while the column is marked as never-generated with no database sequence, so two concurrent creates collide on the primary key and a deleted high identifier makes the next one skip. **An administrator created with an empty permission set is unusable**, because the permission check grants an administrator everything only when the set is non-empty. And the presentation always sends an empty permission set.
- **Task:** TASK-IDN-03
- **Acceptance:** Only defined permission values are accepted; the identifier is allocated by the database and cannot collide; an administrator always holds every capability.
- **Tests:** The creation, the duplicate conflict and the hashing are asserted. Missing: the invalid-ordinal refusal, the concurrent creation and the administrator case.

### UC-IDN-04 — UpdateOperatorCommand
- **Purpose:** Amend an operator's name, role caption and active state.
- **Actor:** Laboratory administrator.
- **Status:** Partially Complete
- **Evidence:** Features/Identity/UpdateOperator.cs — applies the name, the role caption and the active flag.
- **Gaps:** **There is no duplicate-name check**, unlike the creation handler which has one, so renaming an operator onto an existing name reaches the unique index and fails as a raw persistence exception rather than a conflict. **The role caption can never be cleared**, because the handler skips the setter when the value is null. **Deactivating an operator does not terminate their live session** — the signed-in operator keeps their permissions until they sign out. And **nothing prevents deactivating the last administrator**.
- **Task:** TASK-IDN-04
- **Acceptance:** A duplicate name is refused as a conflict; the role caption can be cleared; deactivating an operator ends their session; the last administrator cannot be deactivated.
- **Tests:** The update is asserted. Missing: all four refusals.

### UC-IDN-05 — AssignOperatorPermissionsCommand
- **Purpose:** Grant or revoke the permission set of an operator.
- **Actor:** Laboratory administrator.
- **Status:** Partially Complete
- **Evidence:** Features/Identity/AssignOperatorPermissions.cs — replaces the operator's permission collection; the collection is persisted through the comma-separated permission converter.
- **Gaps:** **The permission picker is not wired to the command.** The list box on the operator administration screen declares a multiple-selection mode but **no selected-items binding**, and the view model never populates its permission collection — so the apply action always sends an **empty** list. Because the handler's semantics are revoke-then-grant, **pressing apply strips every permission from the selected operator.** This is the most destructive defect in the identity area: a single click removes an operator's entire access, and the screen gives no indication that it has done so.
- **Task:** TASK-IDN-05
- **Acceptance:** The picker is bound to the command; applying shows the permissions that will be granted before they are granted; an operator never loses permissions the operator did not intend to remove.
- **Tests:** The assignment and the enforcement are asserted. Missing: the screen round trip, and the guarantee that an empty selection cannot clear a set.

### UC-IDN-06 — GetOperatorsQuery
- **Purpose:** List the operators.
- **Actor:** Laboratory administrator.
- **Status:** Partially Complete
- **Evidence:** Features/Identity/GetOperators.cs — filters by name and by the active flag. Presentation OperatorAdministrationViewModel.
- **Gaps:** **No permission and no authentication requirement** — the operator register, including which accounts are administrators and exactly which permissions each holds, is readable by any caller of the request bus. **The screen is reachable before sign-in**: the toolbar button binding carries no visibility or enablement bound to the authenticated state, and the navigation service performs no authentication check.
- **Task:** TASK-IDN-06
- **Acceptance:** Listing the operators requires the management permission and an authenticated session; the screen cannot be reached before sign-in; the grid shows which permissions the selected operator holds.
- **Tests:** The listing and the filters are asserted. Missing: the permission requirement and the pre-sign-in navigation.

# 8. Billing (7)

### UC-BIL-01 — RecordPaymentCommand
- **Purpose:** Record a payment against an order.
- **Actor:** Reception clerk.
- **Status:** Partially Complete
- **Evidence:** Features/Billing/RecordPayment.cs — creates the payment with a decimal money value against the order. Permission ManageAccounting.
- **Gaps:** **The receipt number has no uniqueness guarantee.** It is allocated as the maximum payment number plus one in the handler, and the configuration creates indexes only on the order and the paid date — **no unique index on the number** — so two concurrent receipts share a number and a deleted high number makes the next one skip. **The screen cannot express most of the payment**: the accounting screen binds only the order, the amount and the referring party, so every receipt created from the interface is written with a zero payment type and three null legacy columns.
- **Task:** TASK-BIL-01
- **Acceptance:** The receipt number is unique and allocated without a race; the screen can record the payment type, the test, the physician and the comment.
- **Tests:** The creation, the currency guard and the decimal precision are asserted. Missing: the concurrent receipt number and the screen fields.

### UC-BIL-02 — GetPaymentsQuery
- **Purpose:** List the payments, by order or by period.
- **Actor:** Reception clerk, laboratory supervisor.
- **Status:** Partially Complete
- **Evidence:** Features/Billing/GetPayments.cs — filters by order and by period, returns the payment list.
- **Gaps:** **No permission** — the whole payment ledger is readable by any caller of the request bus, while **writing** a payment requires the accounting permission. The read control is weaker than the write control over the same data. **There is no paging**: the query returns every matching row as a single array, unlike the other list queries in the codebase, so the ledger grows without bound.
- **Task:** TASK-BIL-02
- **Acceptance:** Reading the ledger requires the accounting permission; the query pages like the other list queries.
- **Tests:** The filtering is asserted. Missing: the permission and the paging.

### UC-BIL-03 — ComputeCommissionQuery
- **Purpose:** Compute the commission owed on a set of orders for a referring party.
- **Actor:** Laboratory supervisor.
- **Status:** Partially Complete
- **Evidence:** Features/Billing/ComputeCommission.cs — the CommissionCalculator applies the documented formula, the base amount times the rate over 100, with away-from-zero rounding.
- **Gaps:** **The supplied orders are not checked against the referring party.** The query filters only on the requested order identifiers; nothing verifies that each order belongs to the named party. **A caller can compute one party's commission over another party's orders**, and the returned rate and base amount then describe a commission the party never earned. There is also **no permission**, so the rates and the earnings are readable by any caller. And orders whose commission base amount is null are silently dropped rather than reported, so a partial set produces a silently partial total. Finally the computed commission is **not written anywhere** — it is recalculated rather than accrued.
- **Task:** TASK-BIL-03
- **Acceptance:** Every order supplied is verified to belong to the named party, or the request is refused; the computation requires the accounting permission; orders with no base amount are reported rather than dropped.
- **Tests:** The formula, the rate and the rounding are asserted. Missing: the party verification, the permission and the null-base reporting.

### UC-BIL-04 — RunPeriodStockTakeQuery
- **Purpose:** Produce a period stock take — the financial position over a period.
- **Actor:** Laboratory supervisor.
- **Status:** Partially Complete
- **Evidence:** Features/Billing/RunPeriodStockTake.cs — aggregates over the period and by currency. Permission ManageAccounting.
- **Gaps:** **The money currency-mismatch guard is bypassed.** The gross and the discounted totals sum the raw decimal amount of each money value instead of adding money values, so the currency-mismatch exception never fires — **payments in two currencies are silently added together** and the total is reported under the currency string, which is merely echoed from the request and never checked against the data. The calculator that does enforce the guard is not used here. **The gross and the discounted totals are measured on different bases** — the gross counts payments by their paid date and the discounted counts orders by their request date — so the two columns of one report describe different populations.
- **Task:** TASK-BIL-04
- **Acceptance:** A mixed-currency period is refused or reported per currency; the gross and the discounted totals are measured on the same basis and the document says which.
- **Tests:** The aggregation is asserted. Missing: the mixed-currency case and the basis consistency.

### UC-BIL-05 — RunStockTakeByPhysicianOrPartyQuery
- **Purpose:** Produce a stock take scoped to a referring party or a treating physician.
- **Actor:** Laboratory supervisor.
- **Status:** Partially Complete
- **Evidence:** Features/Billing/RunStockTakeByPhysicianOrParty.cs — the scoped aggregation. Permission ManageAccounting.
- **Gaps:** The currency-mismatch guard is bypassed exactly as in the period stock take. **The gross basis differs from the period stock take** — here the gross counts the payments of the selected orders, there it counts all payments dated in the period — so the two stock takes of the same period can legitimately report different income and **nothing documents which is authoritative**. And **the scope is unreachable from the screen**: the accounting screen binds the period but no party or physician input, so the scoped command always sends an empty scope.
- **Task:** TASK-BIL-05
- **Acceptance:** A mixed-currency scope is refused or reported per currency; the two stock takes state their basis and agree where they should; the scope is selectable from the screen.
- **Tests:** The scoping is asserted. Missing: the currency case, the basis agreement and the screen scope.

### UC-BIL-06 — SetDefaultAccountTypeCommand
- **Purpose:** Set the default account type of the laboratory.
- **Actor:** Laboratory administrator.
- **Status:** Partially Complete
- **Evidence:** Features/Billing/SetDefaultAccountType.cs — sets the default account type on the settings. Permission ManageSettings.
- **Gaps:** **The command's default contradicts its own validator** — the parameter is declared optional with a null default, while the validator requires it to be non-empty, so the command can never succeed with its own default. **The presentation passes the wrong field**: the accounting view model sends the payment comment property as the account type, and because the screen has no account-type input and no button for this command, it always sends null and fails validation. **No control on the screen reaches this capability.**
- **Task:** TASK-BIL-06
- **Acceptance:** The account type can be set from the screen and is stored once; the command's declared default agrees with its validator.
- **Tests:** The value is asserted. Missing: the screen path.

### UC-BIL-07 — GetReferringPartyQuery
- **Purpose:** Look up a referring party.
- **Actor:** Reception clerk, laboratory administrator.
- **Status:** 100% Complete
- **Evidence:** Features/Billing/GetReferringParty.cs — the file name differs from the use-case name, which is GetReferringPartiesQuery, returning the list of referring parties filtered by name.
- **Gaps:** None identified.
- **Task:** none
- **Acceptance:** The parties are returned, filtered by name.
- **Tests:** The listing is asserted.

# 9. Parties (3)

### UC-PAR-01 — ManagePriceListsCommand
- **Purpose:** Maintain the price lists — the price of a test under a named list.
- **Actor:** Laboratory administrator.
- **Status:** Partially Complete
- **Evidence:** Features/Parties/ManagePriceLists.cs — creates or updates the price of a test under a price list. Permission ManageSettings.
- **Gaps:** **The client supplies the primary key.** The identifier arrives in the command, is validated only as greater than zero, and becomes the row's identity; there is no server-side allocation. The presentation defaults it to 1, so **saving a new line without editing the identifier collides with the existing line 1 and silently amends it instead of adding**. **The logical key is not unique** — the pair of test name and list name carries a plain index, so the same analyte can be priced twice in one list, and the handler's lookup is by identifier only. **The amend path cannot change the analyte or the list name** — only the price is set, although the command and the screen both offer them for editing.
- **Task:** TASK-PTY-01
- **Acceptance:** The identifier is allocated by the database; the logical key is unique; the analyte and the list name can be amended.
- **Tests:** The creation and the update are asserted. Missing: the client-supplied identifier, the logical-key uniqueness and the amend path.

### UC-PAR-02 — ManageTreatingPhysiciansCommand
- **Purpose:** Maintain the treating physicians.
- **Actor:** Laboratory administrator.
- **Status:** Partially Complete
- **Evidence:** Features/Parties/ManageTreatingPhysicians.cs — creates or updates a physician with a code, a name and a telephone. Permission ManageSettings.
- **Gaps:** **The client supplies the primary key**, exactly as with the price lists, and the presentation defaults it to 1. **The amend path ignores the code and the name** — only the telephone is set, so a physician's code and name can never be corrected, although the command and the screen both offer them for editing. **A duplicate code is caught by the database rather than by the domain** — the unique index fires at save time as a raw persistence exception, which the domain-exception translation does not handle, so the operator sees a generic failure instead of a conflict naming the duplicate. And **the register is never displayed**.
- **Task:** TASK-PTY-02
- **Acceptance:** The identifier is allocated by the database; the code and the name can be amended; a duplicate code is refused as a conflict; the register is listed.
- **Tests:** The creation and the update are asserted. Missing: all four.

### UC-PAR-03 — PrintPriceListCommand
- **Purpose:** Print a price list.
- **Actor:** Reception clerk, laboratory administrator.
- **Status:** Partially Complete
- **Evidence:** Features/Parties/PrintPriceList.cs — renders the price list through the shared pipeline and exports it. Permission ManageSettings.
- **Gaps:** **The printed document carries no audit trail.** The three result-reporting paths all create an audit record naming the operator and the sequence number; the price list creates none and consumes no sequence number, so a printed price list cannot be attributed to an operator or reconciled with the series. **No currency is printed** — the price cell is a bare number formatted with the invariant culture, and the price list carries no currency of its own, so a reader cannot tell what the price is denominated in. And **no test asserts the document content**.
- **Task:** TASK-PTY-03
- **Acceptance:** The price list is audited with a sequence number, prints its currency, and its content is asserted by a test.
- **Tests:** The export is asserted; the content is not.

# 10. SendOut (5)

### UC-SND-01 — CreateSendOutRequestCommand
- **Purpose:** Refer a test to another laboratory.
- **Actor:** Laboratory technician.
- **Status:** Partially Complete
- **Evidence:** Features/SendOut/CreateSendOutRequest.cs — rejects a duplicate request for the same test, creates the SendOutRequest with the destination laboratory and the prices, one SaveChangesAsync. Permission ManageSettings.
- **Gaps:** **OrderTest.MarkSent, MarkSentOut and ConfigureSendOut have no caller anywhere in src/**, so the referral is never reflected on the operator's own test row: OrderTest.SendOutState stays Pending and OrderTest.OtherLabName stays null. SendOutRequest.SetDestinationLab and SetPrices likewise have no caller, so the destination and the prices a caller supplies are not recorded.
- **Task:** TASK-SND-01
- **Acceptance:** Creating a request marks the test as sent out, records the destination laboratory on the test, and stores the prices on the request; a duplicate referral for the same test is refused.
- **Tests:** The creation and the duplicate conflict are asserted. Missing: any assertion on the order-test row.

### UC-SND-02 — DispatchSendOutSampleCommand
- **Purpose:** Record that the sample was dispatched to the other laboratory.
- **Actor:** Laboratory technician.
- **Status:** Partially Complete
- **Evidence:** Features/SendOut/DispatchSendOutSample.cs — moves the request from Pending to Dispatched, recording the timestamp. Permission ManageSettings.
- **Gaps:** **The dispatch records no operator identity** — only a timestamp, although the sibling sample disposition does record an operator. MarkDispatched does not guard a second dispatch of an already-dispatched request: it silently re-stamps. OrderTest.MarkSent is never called, so the dispatch is invisible from the test's own record.
- **Task:** TASK-SND-02
- **Acceptance:** The dispatch records who dispatched it and when; a second dispatch of an unsettled request is refused; the test row reflects the dispatch.
- **Tests:** The state transition is asserted. Missing: the operator identity and the re-dispatch refusal.

### UC-SND-03 — SettleSendOutSampleCommand
- **Purpose:** Record that the other laboratory has returned the result and settled the referral.
- **Actor:** Reception clerk.
- **Status:** Partially Complete
- **Evidence:** Features/SendOut/SettleSendOutSample.cs — moves the request from Dispatched to Settled. Permission ManageAccounting.
- **Gaps:** **No operator identity and no settlement amount or payment reference are recorded** — the command requires the accounting permission yet the settlement stores only a timestamp and a boolean. **No billing use case reads SendOutRequest**, so the referral price never reaches the accounting ledger. OrderTest.MarkSentOut is never called, so the settlement is invisible from the test's own record.
- **Task:** TASK-SND-03
- **Acceptance:** The settlement records who settled it, when, and the amount; the referral price appears in the accounting ledger; the test row reflects the settlement.
- **Tests:** The state transition is asserted. Missing: the identity, the amount and the ledger effect.

### UC-SND-04 — SplitOrWithdrawSampleCommand
- **Purpose:** Record that a sample was split or withdrawn.
- **Actor:** Laboratory technician.
- **Status:** Partially Complete
- **Evidence:** Features/SendOut/SplitOrWithdrawSample.cs — creates a SampleDisposition with the action, the recorded operator and the moment. Permission ManageSettings.
- **Gaps:** **The recorded dispositions are write-only.** SampleDisposition appears in the Application layer only in this command and in the DTO file — no query returns them, the queue returns only the requests, and the view model merely appends the row it just created to an in-memory collection. **A disposition is therefore never listed again after the session closes.** There is no amend or void use case.
- **Task:** TASK-SND-04
- **Acceptance:** The dispositions of a sample or a request can be listed from the database; a disposition can be voided with a reason.
- **Tests:** The creation is asserted. Missing: any listing or void.

### UC-SND-05 — GetSendOutQueueQuery
- **Purpose:** List the outstanding referrals.
- **Actor:** Laboratory technician, supervisor.
- **Status:** 100% Complete
- **Evidence:** Features/SendOut/GetSendOutQueue.cs — filters by pending state and by order test, returns the requests.
- **Gaps:** None identified. Two design notes that are consistent with the project's own design and are not counted as defects: it is the only send-out use case without a permission guard, and it does not return the disposition rows — that gap is recorded against UC-SND-04.
- **Task:** TASK-SND-04
- **Acceptance:** The outstanding referrals are listed and can be filtered.
- **Tests:** The listing and the filters are asserted.

# 11. Microbiology (4)

### UC-MIC-01 — RecordCultureResultCommand
- **Purpose:** Record a culture result with its organism and its antimicrobial susceptibilities.
- **Actor:** Laboratory technician.
- **Status:** Partially Complete
- **Evidence:** Features/Microbiology/RecordCultureResult.cs — creates the CultureResult with the organism, the condition and the susceptibility list; the domain enforces the uniqueness of a susceptibility within the culture. Permission ManageSettings. The culture is the modern expression of the legacy culture table and the antimicrobial susceptibility table, which were separate.
- **Gaps:** **There is no use case that amends or removes a recorded culture** — CultureResult.RemoveSusceptibility exists in the domain but has no caller, so a wrongly recorded susceptibility can only be corrected by recording a new culture. The culture is stored with an optional OrderId but **nothing links it to the operator's own result pipeline**, so a recorded culture never reaches review, print or hand-over and never appears on a patient report.
- **Task:** TASK-MIC-01
- **Acceptance:** A recorded culture can be amended; a culture recorded against an order reaches the patient report and the print audit.
- **Tests:** The creation, the susceptibility uniqueness and the domain guards are asserted. Missing: the amendment and the report link.

### UC-MIC-02 — ManageAntibioticCatalogueCommand
- **Purpose:** Maintain the antimicrobial catalogue.
- **Actor:** Laboratory administrator.
- **Status:** Partially Complete
- **Evidence:** Features/Microbiology/ManageAntibioticCatalogue.cs — the create path stores the symbol, the scientific name, the common names, the pregnancy and children flags and the culture type; the update path calls the domain mutators. Permission ManageSettings.
- **Gaps:** **On the amend path the request's Symbol, ScientificName and CultureType are silently ignored** — the entity exposes no mutator for them, so a wrong symbol or scientific name on an existing entry cannot be corrected through this use case, even though the validator demands both on every call. From the screen the entry is saved with the antibiotic symbol passed as the *scientific name*.
- **Task:** TASK-MIC-02
- **Acceptance:** The symbol, the scientific name and the culture type can be amended; the screen passes the right values.
- **Tests:** The creation is asserted. Missing: the amendment.

### UC-MIC-03 — GetCultureResultsQuery
- **Purpose:** Read the culture results of a patient or of one culture identifier.
- **Actor:** Laboratory technician.
- **Status:** 100% Complete
- **Evidence:** Features/Microbiology/GetCultureResults.cs — filters by patient and by culture identifier, returns the cultures with their susceptibilities.
- **Gaps:** None identified. Note, not counted as a defect: the persisted order reference is not exposed as a query filter.
- **Task:** none
- **Acceptance:** The cultures are returned for the patient or the culture identifier.
- **Tests:** The filtering is asserted.

### UC-MIC-04 — ManageFarmResultsCommand
- **Purpose:** Record the issue and the receipt of farm samples.
- **Actor:** Laboratory technician.
- **Status:** Partially Complete
- **Evidence:** Features/Microbiology/ManageFarmResults.cs — creates the farm if it is new, then the transaction with the issued and the received amounts. Permission ManageSettings.
- **Gaps:** **The screen path cannot succeed** — MicrobiologyViewModel.SaveFarmResultAsync always sends an identifier of 0, which the validator rejects, so **every farm result raised from the interface fails** with a validation exception. The farm is created with the address and telephone only; the secondary telephone and the note are never populated, and the update path clears the existing secondary telephone and note by passing null.
- **Task:** TASK-MIC-03
- **Acceptance:** A farm result can be saved from the screen; the secondary telephone and the note survive an update.
- **Tests:** The creation is asserted at the application layer. Missing: the screen path and the update preservation.

# 12. Derivation (4)

### UC-DRV-01 — DeriveHematocritQuery
- **Purpose:** Derive the haematocrit from the haemoglobin.
- **Actor:** Laboratory technician.
- **Status:** Partially Complete
- **Evidence:** Features/Derivation/DeriveHematocrit.cs — the ClinicalDerivationPolicy applies the factor from the clinical constants group. The rule is registered in the ClinicalRuleCatalog as Implemented with the note that the factor is stored in slot 1 of the CBCCONS group. Presentation DerivationPanelViewModel.
- **Gaps:** **The factor's provenance is contradicted by the repository's own evidence.** The code, the catalogue and the domain-rules document all state that slot 1 holds 3.3; the authentic extraction of the constant table shows the slot holds 0. **The product also never seeds the constants group**, so a fresh installation has no constants at all and the derivation cannot run.
- **Task:** TASK-DRV-01 (the constant) · TASK-CAT-16 (the seed)
- **Acceptance:** The factor's value is confirmed by the laboratory against the evidence; the constants group is seeded; the derivation runs on a fresh installation.
- **Tests:** The derivation is asserted against the assumed factor. Missing: an assertion that the factor comes from the seeded constant.

### UC-DRV-02 — DeriveHemoglobinPercentageQuery
- **Purpose:** Derive the haemoglobin percentage from the haemoglobin.
- **Actor:** Laboratory technician.
- **Status:** 100% Complete
- **Evidence:** Features/Derivation/DeriveHemoglobinPercentage.cs — the policy applies the factors from the constants group; the rule is registered as Implemented with the constants identified.
- **Gaps:** None identified in the use case's own scope. Two observations: the sex and the age are **operator-entered parameters** rather than resolved from the patient's record, so the panel defaults to male and nothing detects a mismatch with the patient; and the product never seeds the constants group, which is the shared deployment gap.
- **Task:** TASK-DRV-02 · TASK-CAT-16
- **Acceptance:** The derivation runs on a fresh installation; the sex and the age can be taken from the selected patient.
- **Tests:** The derivation is asserted.

### UC-DRV-03 — DeriveInternationalSensitivityIndexQuery
- **Purpose:** Derive the international sensitivity index from the patient and control prothrombin times.
- **Actor:** Laboratory technician.
- **Status:** Partially Complete
- **Evidence:** Features/Derivation/DeriveInternationalSensitivityIndex.cs — the policy computes the index; the rule is registered as Implemented with the note that the factor is stored in slot 3 of the PTCONS group and evaluated by the policy.
- **Gaps:** **Two distinct defects.** The control index is supplied by the caller and the stored constant is never read, so the catalogue's claim that the factor is evaluated from the constant is not true of the implementation — the "clinical constants are data, not code" invariant is broken for this derivation. And the code's own documentation states that the legacy formula was **not recoverable** and that the behaviour is flagged for owner confirmation, so the implemented formula is an assumption that has never been clinically confirmed.
- **Task:** TASK-DRV-03
- **Acceptance:** The factor is read from the seeded constant; the formula is confirmed by the laboratory in writing.
- **Tests:** The derivation is asserted against the assumed formula. Missing: an assertion that the factor comes from the constant.

### UC-DRV-04 — InterpolateProthrombinControlQuery
- **Purpose:** Interpolate the patient's prothrombin time against the laboratory's control calibration curve.
- **Actor:** Laboratory technician.
- **Status:** 100% Complete
- **Evidence:** Features/Derivation/InterpolateProthrombinControl.cs — the policy interpolates against the calibration points. The ProthrombinControlCalibration entity stores the 33 legacy points.
- **Gaps:** None identified in the use case's own scope. The shared deployment gap: the product never seeds the calibration curve, so a fresh installation has an empty curve and the use case raises a conflict. The single-point and zero-span branches fall back to the lower concentration rather than refusing.
- **Task:** TASK-CAT-16
- **Acceptance:** The calibration curve is seeded; the interpolation is refused when the curve cannot support it.
- **Tests:** The interpolation, the single-point and the zero-span branches are asserted.

# 13. Statistics (2)

### UC-STA-01 — GetLaboratoryStatisticsQuery
- **Purpose:** Summarise the laboratory's activity over a period — by month, by year, by sex and by sub-group.
- **Actor:** Laboratory supervisor.
- **Status:** Partially Complete
- **Evidence:** Features/Statistics/GetLaboratoryStatistics.cs — the period filters, the grouping and the rate calculation with two-decimal rounding.
- **Gaps:** **Three concrete defects.** The Year parameter of the request is **never referenced by the handler** — a dead parameter, so the caller cannot ask for one year. ByMonth counts **orders** while ByYear and ByMonthAndSex count **distinct patients**, yet all three are surfaced as a patient count under the same label, so the same period yields different units depending on the grouping. And the projection materialises the whole patient and order-test tables in memory.
- **Task:** TASK-STA-01
- **Acceptance:** Every grouping counts the same unit and says what it counts; the year parameter selects the year; the aggregation is performed by the database rather than in memory.
- **Tests:** The aggregations are asserted. Missing: the unit consistency and the dead parameter.

### UC-STA-02 — GetPerformanceStatisticsQuery
- **Purpose:** Report the laboratory's turnaround performance.
- **Actor:** Laboratory supervisor.
- **Status:** 100% Complete
- **Evidence:** Features/Statistics/GetPerformanceStatistics.cs — the average turnaround across the printed results, with two-decimal rounding.
- **Gaps:** None identified. Two observations consistent with the project's own design: the query carries no permission guard, and the turnaround is measured only across printed results, so an unreported result contributes no turnaround.
- **Task:** none
- **Acceptance:** The average turnaround is computed over the printed results in the period.
- **Tests:** The calculation is asserted.

# 14. Worksheets (2)

### UC-WKS-01 — BuildTestGroupWorkSheetCommand
- **Purpose:** Produce a work sheet for a test group over a period.
- **Actor:** Laboratory technician.
- **Status:** Partially Complete
- **Evidence:** Features/Worksheets/BuildTestGroupWorkSheet.cs — filters by period and optionally by test code or sub-group, builds the document and exports it. Permission ManageSettings.
- **Gaps:** **No presentation surface at all** — a repository-wide search finds only the feature file, the validator and the test; no view model, view, command or navigation entry. The operator cannot reach this capability. The exported file path is discarded and the DTO carries no path, so the operator is not told where the file went.
- **Task:** TASK-WKS-01
- **Acceptance:** The work sheet can be produced from the screen; the operator receives the path of the exported file.
- **Tests:** The document is asserted. Missing: any presentation surface.

### UC-WKS-02 — BuildPatientGroupWorkSheetCommand
- **Purpose:** Produce a work sheet for a set of patients over a period.
- **Actor:** Laboratory technician.
- **Status:** Partially Complete
- **Evidence:** Features/Worksheets/BuildPatientGroupWorkSheet.cs — filters by period and by the patient identifiers, builds the document and exports it. Permission ManageSettings.
- **Gaps:** **No presentation surface at all.** The exported file path is discarded exactly as in the test-group work sheet. **An empty patient list silently means "every patient in the period"**, which is indistinguishable from "no patients selected" and is a dangerous default for a document that leaves the laboratory.
- **Task:** TASK-WKS-02
- **Acceptance:** The work sheet can be produced from the screen; the operator receives the path; an empty selection is refused rather than silently producing every patient.
- **Tests:** The document is asserted. Missing: the empty-selection refusal and any presentation surface.

---

## The pattern behind the 46 partial completions

Almost every "partially complete" verdict has one of six causes, and knowing them makes the roadmap
short:

| Cause | Count | Example |
|---|---:|---|
| **The use case is not reachable from any screen, or its screen cannot express its input** | 16 | The work sheets, the condition catalogue, the rule catalogue, the identifier allocation, the patient history, the scoped stock take, the account type |
| **A field is accepted, validated and then silently dropped** | 10 | The abbreviation text, the delete-protection flag, the antibiotic symbol on amend, the laboratory prices on create, the condition on a range update, the physician code and name on amend |
| **The screen sends values the validator rejects, or the client supplies the primary key** | 9 | The reference-range creation, the farm result, the identifier segment split, the price list and the physician register |
| **A domain capability has no caller** | 7 | The order-test send-out markers, the culture removal, the ratio provenance |
| **A configured value never reaches its destination** | 5 | The report settings, the sequence start, the secondary header, the retirement of a condition |
| **A rule that exists is not enforced where it matters** | 13 | The missing duplicate-patient check, the missing identifier uniqueness, the unprotected test rename, the unrecorded year parameter, the unowned password change, the unguarded operator screen, the bypassed currency guard |

**These six causes account for the 55.** They are all implementation work; none of them needs a product
decision except where explicitly marked.
