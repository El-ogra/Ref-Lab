# 03 — End-to-End Workflow Assessment

**Repository assessed at:** c61ed014ea07bf4394361dd1d0e34f0142aa3a4b (branch main)
**Method:** read-only inspection of the actual implementation — request records, handlers, validators,
domain entities and rules, EF configurations, the report renderer and exporter, the presentation
surfaces, and the test files. Where a conclusion could not be established, it is marked as such.
**Legacy reference:** version **1.605**. The earlier program (1.00) is a separate product and is not mixed in.

---

## 0. How this document is written

Each workflow is described end to end: what the operator does, what the application does, what is stored,
which rules apply, what the operator receives, and then — separated — what is implemented, what is not, and
what must be built. The separation matters, because a laboratory system can be structurally complete and
still be missing a behaviour the technologist needs at the bench.

**Evidence convention.** Each finding cites a file path and, where useful, a method name. Findings marked
**Not established** mean the available evidence does not settle the question — not that the behaviour is
absent.

---

## 1. Workflow A — Patient registration and patient management

### 1.1 What the operator does

On the reception screen (Views/ReceptionView.xaml, ViewModels/ReceptionViewModel.cs) and the patient work
screen (Views/PatientWorkView.xaml, ViewModels/PatientWorkViewModel.cs), the operator registers a patient,
searches for an existing one, opens the order, and attaches the laboratory identifier.

### 1.2 What happens inside the application

| Step | Implementation | Evidence |
|---|---|---|
| Register | RegisterPatientCommand → RegisterPatientHandler creates the Patient and, optionally, the PatientOrder | src/RefLab.Application/Features/Patients/RegisterPatient.cs |
| Search | SearchPatientsQuery → a paged query over the patient record by name and phone | src/RefLab.Application/Features/Patients/SearchPatients.cs; PageRequest.MaximumPageSize = 200 |
| Open | GetPatientOrderQuery returns the order with its tests; GetPatientHistoryQuery returns the history rows | Patients/GetPatientOrder.cs, Patients/GetPatientHistory.cs |
| Identifier | AllocateOrderIdentifierQuery composes the 13-character identifier from five segments; AttachOrderIdentifierCommand **persists** it on the order | Patients/AllocateOrderIdentifier.cs, Patients/AttachOrderIdentifier.cs; OrderIdentifier.FromSegments |
| Barcode | GeneratePatientBarcodeCommand produces the barcode symbology configured on the test | Patients/GeneratePatientBarcode.cs |
| Picture | AttachPatientPictureCommand attaches an image to one of 15 slots | Patients/AttachPatientPicture.cs; PatientPicture.SlotCount = 15 |
| History | PatientHistory holds 20 slots, addressed by selector 1 and 2 | Patients/PatientHistory.cs; SlotCount = 20 |
| Follow-up | FollowUpCaseQuery lists open cases with their audit trail | Patients/FollowUpCase.cs |

### 1.3 What is stored

The patient record (demographics, contact details, age and unit, sex, physiological condition, referral,
reception note), the order (the 13-character legacy identifier, request date, pricing method, amounts,
referring party, treating physician), the order's test rows, the history rows, the pictures, and the barcode.

### 1.4 Business rules applied

The domain enforces them: the order identifier must be exactly 13 characters
(InvalidOrderIdentifierException); the urine-analysis test code is immutable
(TestNumberImmutableException); the patient condition code is matched case-insensitively against the
physiological-condition catalogue; the order must belong to a patient and a test must carry a positive code
and an analyte name (InvalidPatientOrderException in OrderTest.Create).

### 1.5 What the operator receives

A registered patient with an allocated identifier and a barcode, an order that can accept tests, and a
searchable patient list.

### 1.6 Implemented

All eleven steps above exist, are wired to the presentation layer, and are covered by tests. The patient
record carries the six legacy life-cycle fields on the order-test row and the full audit set (created,
edited, previous, printed and handed-over by whom and when).

### 1.7 Missing or incomplete — and this one is a genuine gap

**Duplicate-patient prevention is not implemented.** A search of the whole application and domain for
duplicate handling returns checks for exactly four entities — the test definition, the physiological
condition, the operator and the send-out request — and **none for the patient**. Registering the same
person twice therefore produces two independent patient records, and a technologist searching by name will
see both.

**Why this is a real gap and not a legacy carry-over.** In the legacy 1.605 product the patient was keyed by
the 13-character identifier, so two records for one person could not exist under the same identifier; the
duplicate was structurally impossible. The modern normalisation moved the identifier from the patient to the
**order** — the patient is now keyed by a Guid — and with it the structural guarantee was lost. The legacy
product also had no explicit duplicate check; it relied on the key. So the modern system has neither the
key guarantee nor a check.

**Additional gap — the identifier is entered, not allocated.** The operator types or scans a 13-character
value into the identifier field; the presentation layer splits it into the five positional segments and the
domain validates the layout. The application does not generate the identifier. Two consequences follow, and
both are carried as tasks:
- Nothing prevents the same identifier being attached to two different orders.
- The identifier column carries **no uniqueness constraint** — ConfigureOrderIdentifier maps it with a
  length and a required flag and no unique index, and the model snapshot has no index on it.

### 1.8 What must be built

| Task | Content |
|---|---|
| **TASK-PAT-01** | Duplicate-patient detection on registration: a case-insensitive match on name plus phone, surfacing an existing record for confirmation rather than silently creating a second one. Acceptance: registering a patient whose name and phone match an existing record returns the existing patient or raises a conflict; a patient with a different phone registers normally |
| **TASK-DB-03** | A uniqueness constraint on the order identifier — **behind the owner decision on accession re-use** |
| **TASK-DB-02** | A reconciliation report over the existing identifiers, produced before the constraint is applied |

---

## 2. Workflow B — Laboratory requests and test selection

### 2.1 What the operator does

The catalogue panel (Views/Controls/CataloguePanelControl.xaml) searches the test catalogue, selects one or
more tests, and orders them onto the patient's order. The order-tests command is Results/OrderTests.cs.

### 2.2 What happens inside the application

The catalogue panel filters tests by sub-group and by free text, supports multi-selection, and the ordering
command resolves each selected test against the TestDefinition catalogue, creates an OrderTest row per test,
and attaches a **frozen reference snapshot** to each row.

### 2.3 What is stored

One OrderTest row per selected test, carrying the test code, the analyte names, the sub-group code, the
arrangement number, the main-test code, the request date, the creating operator, and the reference snapshot
that was in force at the moment of ordering.

### 2.4 Business rules applied

- The domain refuses a test with no order, a non-positive code, an empty analyte name, or no creating operator.
- The reference range is **frozen onto the row** at ordering time. Classification later compares against
  the frozen snapshot, never against the live range table — this reproduces the legacy behaviour exactly and
  is a correctness property worth protecting.
- Pricing is carried on the test row and the order.

### 2.5 Implemented

Test selection, group selection, ordering, arrangement ordering, the frozen reference snapshot, and pricing
are all implemented and covered.

### 2.6 Missing or incomplete

| Finding | Detail |
|---|---|
| **No test-cancellation capability** | There is no cancellation concept. An order can be closed and amended in place. The prior recommendation was to mark the order cancelled and keep every result — that remains the recommendation, and it is **owner-gated** |
| **Removal of a test is unguarded** | PatientOrder.RemoveTest has no guard, so a printed or handed-over test can be removed from an order. This is a defect independent of the cancellation decision |
| **The catalogue is empty in a new installation** | The ordering workflow depends on the test catalogue, which is **not seeded**. A fresh installation can register a patient and create an order but has nothing to order. This is the single largest functional-content gap |
| **Request status tracking is coarse** | The order status is derived from the delivery state (Open, InProgress, Completed, Delivered). There is no per-test cancellation or amendment state on the request |

### 2.7 What must be built

**TASK-CAT-01** (seed the 48 sub-groups), **TASK-CAT-02** (seed the 609 tests, the 1,152 reference ranges,
the units, the conversions, the abbreviations and the constants), **TASK-RES-06** (cancellation behaviour,
owner-gated), **TASK-RES-07** (the guard on removing a test from a printed order).

---

## 3. Workflow C — Result entry and result management

This is the workflow with the most detailed legacy behaviour, and RefLab reproduces more of it than any
other area. It also contains the most important single clinical gap in the project.

### 3.1 What the operator does

The operator opens the patient's pending request, sees the ordered tests, enters a result for each, and
moves each result through review, print and hand-over.

### 3.2 The result value model

**One value object carries every kind of result** — src/RefLab.Domain/ValueObjects/ResultValue.cs:

| Property | Meaning |
|---|---|
| Text | The source of truth — always present |
| NumericValue | The derived decimal, null when the text is not a number |
| Unit | The unit recorded with the value |
| IsNumeric | Whether a numeric value could be derived |

There is therefore **one result-entry mechanism**, and it covers three result kinds:

| Result kind | Representation | Evidence |
|---|---|---|
| **Numeric** | Text that parses to a number; NumericValue populated | ResultValue.Create / FromNumber |
| **Text** | Text with no numeric value | ResultValue.Create with a non-numeric string |
| **Qualitative** | A text token such as "Positive" or "Negative" — indistinguishable from any other text at the model level | The model has no qualitative concept of its own |

**Multiple parameters within one test** are supported through four additional slots:
OrderTest.AdditionalResults is initialised as a four-element array and SetAdditionalResult accepts a slot
index of 0 to 3, rejecting anything else (InvalidPatientOrderException). This reproduces the legacy
composite capability of a primary result plus four numbered components exactly.

### 3.3 The result life cycle

Derived from six persisted flags, in this precedence:

    Delivered  →  Printed  →  Reviewed  →  Entered  →  NotEntered

The flags are IsGiven, IsResultPrinted, IsResultReviewed and IsResultFinished, with IsSentOut and IsSent
carrying the send-out state separately. The transitions are guarded:

- A result that has been reviewed **cannot be amended** — EnterResult throws InvalidPatientOrderException.
- A result **must be entered before it can be reviewed** — ConfirmReviewed throws otherwise.
- Printing and hand-over **require prior review** — RequireReviewed throws ResultNotReviewedException.
- Send-out **must be dispatched before it can be settled** — InvalidSendOutStateException.

Each amendment records the editing operator and the moment; the previous operator and moment are retained,
so the row carries a full amendment trail.

### 3.4 What the operator receives

The result with its derived classification, its reference range text, its unit, the state, and the audit
trail.

### 3.5 Implemented

Numeric, text and qualitative entry; multi-slot parameters; the frozen reference snapshot; the complete
five-state lifecycle with its guards; per-test comments; the sample-taken-outside-the-laboratory flag;
result case printing; the print number; and the hand-over record. The combined enter-and-issue action
reuses the same report builder as the standalone print, so the two paths cannot diverge.

### 3.6 The critical gap — qualitative results are never flagged abnormal

**The classification policy returns null for any result that is not numeric.** From
src/RefLab.Domain/Rules/ResultClassificationPolicy.cs:

    if (result is null || !result.IsNumeric || snapshot is null)
    {
        return null;
    }

and its own documentation states: *"A classification is impossible — and null is returned — when the result
is not numeric, when no reference snapshot was frozen, or when the snapshot defines no limits at all."*

**The operational consequence.** A qualitative result that is clinically **positive** — a positive urine
pregnancy test, a positive TORCH IgM, a positive hepatitis marker, a positive Widal titre, a positive
Monospot or Rose Waller, a positive drugs-of-abuse screen — is entered as text. It is therefore classified
as null, and the report prints an **empty classification cell**. On the printed report a positive
qualitative result is visually indistinguishable from an unremarkable one.

This is not a legacy artefact. The legacy system stored qualitative results as text in the per-discipline
tables in exactly the same way, and no evidence establishes that it flagged them either. But the legacy
system had a **per-discipline screen and a per-discipline report**, so a qualitative panel had a form and a
layout designed around it. RefLab's unified model gives it neither.

**Scope.** Every discipline whose result is qualitative rather than numeric. The microbiology cultures are
partly protected, because a culture result has its own model (CultureResult) — but the discipline-level
qualitative panels — pregnancy, TORCH, hepatitis serology, Widal, CRP, drugs of abuse, ABO/blood group,
and the qualitative elements of urinalysis — are not.

**This is the highest-value clinical finding in the assessment, and it is a genuine defect rather than a
missing production capability.**

### 3.7 Two further findings

| Finding | Detail |
|---|---|
| **No failure-result representation** | A failed test cannot be distinguished from a valid result. The legacy system stored failure as text in the result field. RefLab has no defined representation — owner-gated |
| **The unit comes from the operator on each entry** | EnterResult builds the result from the request value and the request unit, not from the unit configured on the test definition. Nothing reconciles the two, so a unit can be recorded that does not match the catalogue. **Not established** whether the laboratory always wants the catalogue unit |

### 3.8 What must be built

**TASK-RES-01** — a qualitative-result classification: a mechanism by which a defined set of qualitative
outcomes (at minimum positive and negative) carries an abnormal flag, so that a positive result is visibly
flagged on the report. Acceptance: entering a configured positive outcome produces a High classification
and the printed report shows it.
**TASK-RES-02** — a unit reconciliation rule, or an owner decision that the operator's unit is authoritative.
**TASK-RES-08** — the failure representation, owner-gated.

---

## 4. Workflow D — Reference ranges and patient-specific normal values

This area was singled out for particular care. The full mechanism is below.

### 4.1 Where reference ranges are stored

The ReferenceRange table, 18 columns, owned by the ClinicalKnowledge aggregate. Each row carries: the test
code, the test short name, the sub-group code, the sex scope, the age band (lower age, upper age, age
unit in Days / Months / Years), the low and high limits, the two exception markers, the free-text range
description, the unit, the range type, the physiological condition code, and the pregnancy-smoking factor.

The legacy catalogue holds **1,152 such rows**, covering **319 distinct test codes** and **469 distinct
range descriptions**, in **50 distinct units**.

### 4.2 How a range is associated with a test

By test code and sub-group code. The schema carries a composite index on test code, sub-group code and sex
scope, and the unique physiological-condition index in the fifth migration.

### 4.3 How the application selects the range

Through **one** selection policy for the whole system:
src/RefLab.Domain/Rules/ReferenceRangeSelector.cs. The band kinds are Condition, AgeBand, Sex and
SexCondition. The documented precedence, implemented in the selector, is:

1. A range qualified by the patient's physiological condition wins over one that is not.
2. Then the most sex-specific range wins (SexCondition and Sex over AgeBand).
3. Then the narrowest age band wins.
4. Then the lowest identifier wins, so the selection is always deterministic.

The selected range is then **frozen onto the order row** as a ReferenceSnapshot, capturing the age band, the
interval and the reference range type. Result classification compares against that frozen snapshot.

### 4.4 Whether the patient's actual demographics are used

**Yes.** The selection is driven by the patient's sex, the patient's age with its unit, and the patient's
physiological condition code. The range therefore differs by age and by sex, which covers the paediatric
and adult distinction, and the condition qualifier covers a patient-specific band such as pregnancy.

### 4.5 Whether the range is applied automatically

**Yes, at ordering time.** The snapshot is attached to the order-test row when the test is ordered, and the
report prints the range text from that frozen snapshot — so the range shown beside a result is the range
that was in force when the test was requested, not the range as it stands today.

### 4.6 How abnormal results are identified

By ResultClassificationPolicy, against the frozen snapshot:

- Critical is checked **first** and **strictly** — a value below the low critical limit or above the high
  critical limit is critical whatever its normal classification would be.
- The normal interval is compared **inclusively** — a value exactly equal to a limit lies inside the
  interval.
- A non-numeric result, an absent snapshot, or a snapshot with no limits yields **null** (no classification).

The reference-range text and the classification both reach the printed report.

### 4.7 How the range appears on the report

The single-test report prints a "REFERENCE RESULT" block with the patient's sex, age and the range text
("Normal range for test"), and a result row carrying the result, the unit, the range text, the
classification and the critical-range text. The patient-level report prints the range text and the
classification on every result row.

### 4.8 Do specialised test engines have their own reference-range logic?

**No — and this is a deliberate design decision.** RefLab has exactly **one** reference-range selector, and
it applies to every test in the catalogue. There is no per-discipline range logic, no per-discipline
validation, and no per-discipline result-entry screen. The legacy product had all three, one per discipline,
with the comparison logic inside per-discipline code that was never recovered.

**Consequence to be honest about.** The unified rule is deterministic, is documented, and is preferable to
47 divergent unverified rules. But it has **never been checked against any discipline-specific clinical
requirement**, because no discipline-specific requirement was recovered from the legacy evidence. The
modern system therefore has one coherent rule in place of many unrecovered ones — an improvement in
structure, with an unquantified clinical risk that only the laboratory can close.

### 4.9 Scenarios not yet implemented or verified

| Scenario | State | Evidence |
|---|---|---|
| The pregnancy-smoking factor | **Carried but deliberately unused in selection** | ReferenceRange.PregnancySmokingFactor exists; the selector does not consult it. A recorded fidelity gap, not an oversight |
| The age-unit mismatch | **Unresolved in the evidence** | The band stores Days / Months / Years as an enum. Whether a patient's age in years is compared correctly against a band expressed in months was not established by this inspection |
| The band boundary | A value exactly on the edge of an age band | The selector's precedence is documented and deterministic; the boundary rule itself was not established |
| No matching range | The selector returns null and no snapshot is attached | The result then has no classification and the report prints no range text. This is the safe behaviour, but the operator receives no indication that a range was missing |
| A qualitative range | **Not applicable in the modern model** | A range carries numeric limits; a qualitative result cannot be compared against it. See the qualitative gap in section 3.6 |
| Paediatric versus adult ranges | **Supported** | Achieved by the age band; the catalogue content is what makes it real |
| Per-test versus per-parameter ranges | **Supported** | A range is bound to a test code, so each parameter is its own test with its own ranges |
| Units differing per test | **Supported** | The unit is stored on the range and on the test definition |

### 4.10 The conclusion for this workflow

The mechanism is complete and well designed. What is missing is **content and verification**: the
catalogue that makes the mechanism real is not seeded, and the precedence rule has not been reviewed
against the laboratory's own clinical expectations. Both are tasks, and the second needs the laboratory.

---

## 5. Workflow E — Reports, printing and result delivery

### 5.1 The pipeline

    OrderTest (one test)  ──┐
    PatientOrder + Patient ─┤
    LaboratorySettings ──────┴─▶ LaboratoryReportBuilder ─▶ IReportRenderer ─▶ ReportDocument ─▶ IPdfExporter ─▶ PDF file
                                                    (shared by both print paths)

- **LaboratoryReportBuilder** (Results/LaboratoryReportBuilder.cs) prepares the data and calls no service.
  Its own documentation states the purpose: the document is identical whether issued alone or issued with
  the result entry, so a combined operation cannot produce a different document from the separate one.
- **QuestPdfReportRenderer** (Infrastructure/Reports/) composes a ReportDocument.
- **QuestPdfExporter** (Infrastructure/Reports/) writes the PDF to a destination directory on the local
  filesystem and returns the file name and full path.

### 5.2 What the report contains

| Element | Single-test report | Patient report |
|---|---|---|
| Branding (Arabic system name, Arabic report title, English line, currency) | Yes | Yes |
| Logo | **Yes — the exporter renders it** | Yes |
| Title | "LABORATORY REPORT" + the test name | "LABORATORY REPORT" |
| Patient line | Name, order identifier, sex, age, request date, reporting date | Same |
| Reference range text | Yes | Yes, per row |
| Abnormal classification | Yes | Yes, per row |
| Critical range text | Yes | No |
| Result case print | No | Yes, per row |
| Operator comment | Yes | **No** |
| Sample-taken-outside-lab note | Yes | **No** |
| Sex and age block | Yes ("REFERENCE RESULT" section) | No — carried on the patient line instead |
| Section grouping | One section per test | **One section per clinical sub-group**, ordered by sub-group code |
| Print sequence number | **No** | **No** |

### 5.3 What is implemented

- A report is generated for a single result or for a whole patient order, both from one shared builder.
- Printing requires prior review; the patient report refuses to print when no test carries a result, and
  requires every printed test to have been reviewed.
- The report shows the patient identity, the order identifier, the result, the unit, the reference range,
  the abnormal classification, and — on the single-test report — the critical range and the comments.
- The laboratory logo, the branding, the header, the footer, the doctor's signature, the doctor's name and
  the thanks line all reach the document.
- A print audit row is written for every printed test, carrying the operator, the moment, the category and
  the sequence number, and the order-test row is marked printed.
- The report is written to a local file and the path is returned to the operator.

### 5.4 Findings — the gaps are in the configuration and in the specialisation, not in the mechanism

| # | Finding | Classification |
|---|---|---|
| **E1** | **Nine configurable laboratory settings have no effect on the produced report.** The renderer and the exporter both hard-code A4 and a 2 cm margin. The paper size, the four margins, the background colour, the layout text, the secondary header text, the report logo path and the logo dimensions are either never carried into the render request or carried and never rendered. The heading mode is honoured in the single-test path and ignored in the patient path | **Partially complete** — the settings are configurable and the document is produced, but the configuration does not reach the document |
| **E2** | **Two divergent document layouts exist.** The renderer composes one document, and the exporter then **re-composes the PDF independently** from the report record. The exporter adds the logo and the header text inside the content column and places the signature block at the end of the content rather than in the page footer, while the renderer places it in the page footer. The exported PDF therefore does not come from the renderer's composition | **Verified defect in the design** — a change applied to one of the two will not reach the document |
| **E3** | **The print sequence number is not printed on the report.** It is recorded in the print audit, but the document carries no print number, so a paper report cannot be traced to its audit row without the file name | **Partially complete** |
| **E4** | **The report file name carries the title and a timestamp, not the patient or the order identifier.** Retrieval of a previously issued report is a directory listing | **Partially complete** |
| **E5** | **No preview.** The workflow exports a file and prints it; there is no in-application preview | **Partially complete** — acceptable for the stated workflow, but the operator cannot check a report before it is issued |
| **E6** | **No reprint or correction path.** A corrected result would be amended and reprinted with a new sequence number, with no link between the two issues and no marking of the earlier one | **Not implemented** — owner-gated alongside the cancellation decision |
| **E7** | **The patient report ignores the heading mode and omits the comments** that the single-test report prints | **Verified defect** — the two paths of the same report do not agree |
| **E8** | **The report is one generic column of sections.** There are no per-discipline layouts, no multi-page design, no page numbering and no section pagination control. The legacy product had 126 report layouts, of which 68 were full forms and 58 were short variants, in 36 discipline pairs | **Different implementation — deliberate.** The unified model replaced the per-discipline layouts with one generic layout. The cost is that the printed report is a plain table, not a laboratory-formatted document |
| **E9** | **The Arabic on the printed report is the branding block only.** The branding prints the Arabic system name and report title right-to-left with a registered Arabic-capable font; the patient line, the section names, the table headers and the values are English and left-to-right. The report dates are formatted with InvariantCulture in a fixed yyyy-MM-dd form and do not vary with the language | **Not implemented** — part of the bilingual workstream |
| **E10** | **If no Arabic-capable font is found, the Arabic lines are omitted from the document entirely** rather than rendered as replacement characters | **Verified behaviour, correctly defensive** — but it means a workstation without the font produces a report with no Arabic at all, which the installation procedure must prevent |

### 5.5 What must be built

**TASK-RPT-01** — reconcile the two document compositions into one, so that the renderer is the single
authority and the exporter writes what the renderer produced.
**TASK-RPT-02** — carry the laboratory configuration into the document: paper size, margins, background
colour, layout text, the secondary header, the report logo and its dimensions, and apply the heading mode
in both report paths.
**TASK-RPT-03** — print the print sequence number on the report and name the file with the order
identifier, so that a paper report traces to its audit row.
**TASK-RPT-04** — a reprint and correction path, owner-gated with the cancellation decision.
**TASK-I18N-07** — the culture-aware report renderer.

---

## 6. Workflow F — Laboratory configuration and administrative settings

### 6.1 What is configurable through the application

| Area | Setting | Use case | Reaches the report? |
|---|---|---|---|
| Laboratory | Paper size | ConfigureLaboratorySettings | **No** |
| Laboratory | Report sequence start | ConfigureLaboratorySettings | **No** — the generator uses its own in-memory counter |
| Laboratory | Barcode auto-created | ConfigureLaboratorySettings | Yes — in the barcode workflow |
| Laboratory | Work-sheet printed | ConfigureLaboratorySettings | Yes — in the work-sheet workflow |
| Laboratory | History display mode | ConfigureLaboratorySettings | Yes — in the patient panel |
| Laboratory | Default account type | SetDefaultAccountType / ConfigureLaboratorySettings | Yes — in the billing workflow |
| Reports | Global header text | ConfigureReportHeaderFooter | Yes |
| Reports | Report footer text | ConfigureReportHeaderFooter | Yes |
| Reports | Doctor name and signature | ConfigureReportHeaderFooter | Yes |
| Reports | Thanks text | ConfigureReportHeaderFooter | Yes |
| Reports | Laboratory logo path | CustomiseReportLayout | **Partly — the laboratory logo is rendered; the report logo path is not** |
| Reports | Logo dimensions | CustomiseReportLayout | **No** |
| Reports | Heading mode | CustomiseReportLayout | **Only in the single-test report** |
| Reports | Margins, background colour, layout text | CustomiseReportLayout | **No** |
| Reports | Connection receipt header and footer | ConfigureConnectionReceipt | Yes |
| Printers | Six printer roles | ConfigurePrinters | Yes — the role map is stored and converted |
| Catalogue | Test definitions, sub-groups, reference ranges, units, conversions, abbreviations | 11 catalogue use cases | Yes |
| Catalogue | Physiological conditions | 3 configuration use cases | Yes |
| Users | Operators, permissions, passwords | 6 identity use cases | — |
| Database connection | The connection string | **Not configurable through the application** — an environment variable or the composition-root argument | — |

### 6.2 What is hard-coded

- The database provider — SQL Server, in InfrastructureServiceCollectionExtensions.
- The A4 page size and the 2 cm margin — in both the renderer and the exporter.
- The laboratory currency — EGP, in the branding, and pinned by a guard test.
- The report heading labels — "REFERENCE RESULT", "Comment", "LABORATORY REPORT", "Issued on:", "Sent to:" —
  in LaboratoryReportBuilder and in the print handlers.
- The reference-range heading — a single string, shared by every report.
- The Arabic font candidates — a fixed list of nine paths in ReportBranding.

### 6.3 What is missing

| Area | Finding |
|---|---|
| **Language** | **There is no language setting.** The laboratory settings entity has no language property, and no configuration surface exists. The bilingual workstream must add one, and must decide where the preference is stored |
| **Identifier and sequence settings** | The report sequence start is configurable but unused. There is no setting for the identifier layout, and the identifier layout is fixed in the domain — which is correct, because it is an operational protocol |
| **Result-entry configuration** | **None.** There is no setting for how results are entered, no default unit, no result-type definition, and no qualitative-outcome catalogue. This is the direct counterpart of the qualitative gap |
| **Application configuration** | No configuration file exists; the connection string comes from an environment variable or the composition-root argument |
| **Audit settings** | The print audit and the attendance record exist. There is no setting for retention, and no setting controlling what is audited |

### 6.4 What must be built

**TASK-CFG-01** — carry the laboratory configuration into the produced report (the same task as
TASK-RPT-02, and they should be implemented together).
**TASK-CFG-02** — a language setting and a persisted preference.
**TASK-CFG-03** — a result-type and qualitative-outcome configuration, which is the prerequisite for
TASK-RES-01.
**TASK-CFG-04** — a per-workstation configuration file, with a loud failure in packaged builds.

---

## 7. Workflow G — Specialized laboratory workflows

**This section answers the question directly: a generic result-entry screen is not sufficient for every
specialisation, and the modern system must say so explicitly rather than imply coverage.**

### 7.1 The legacy specialization surface

The legacy 1.605 product carried **47 discipline result tables**, each holding analytes as columns, each
with its own result-entry form and its own report layout, in 36 full and short-variant layout pairs and 22
distinct reporting-discipline titles. The tables and their analyte shapes:

| Legacy table | Cols | Analyte shape | Specialisation |
|---|---:|---|---|
| crossmat | 84 | donabo1..donabo10 | Donor/antibody slots — cross matching |
| stool | 61 | t01..tNN | Numbered slots |
| semen | 60 | Concentration, Consistency, Epithelial, Liquefaction, Reaction | Named qualitative parameters |
| urine | 60 | t01..tNN | Numbered slots |
| prostaticx | 53 | Crystal01, Crystal1t, Crystal2t | Crystal type plus amount |
| cultures | 35 | bact, colony, condition, cryst | Culture and sensitivity |
| cbc | 29 | Blast, Juvenile, Myelocytes, NRBCWBC, PDW, Promyelocyte | Differential count |
| glucosetolerance | 25 | FBG, FBGA, FBGG, bg1, bg15, bg15a | Glucose curve over time |
| trace | 25 | sAluminium, sArsenic, sCadmium | Element panel |
| csft | 24 | Lishman, PH, SG, Viscos, aspect | Cerebrospinal-fluid indices |
| bonemar | 23 | T01..T06 | Numbered slots |
| electrolytes | 20 | csfcl, csfmg, scaion | Sample type by analyte matrix |
| hepatitis | 20 | havigg, havigm, hbcigg | Marker by immunoglobulin class |
| immunology | 19 | AMA, ANA, ANCA, ASMA | Autoantibody panel |
| stone | 19 | Ammon, Carb, calc, color, consis | Stone analysis |
| fertlity | 17 | Androstendione, DHEA, E1, E2 | Hormone panel |
| postcoitalt | 17 | T001..T010 | Numbered slots |
| hormones | 16 | PTH, Calcitonin, Thyroglobulin | Hormone panel |
| pt | 16 | bleeding, clotting, clottingm, bleedings | Clotting times, low and high |
| suprarenal | 16 | ACTH10PM, Cortisol10PM | Analyte by time point |
| widal | 16 | bruc1a, bruc1b, bruc2a | Titre dilutions |
| kidney | 15 | Creatu, Microalbu, Bencejp | Renal panel |
| liver | 15 | ASTALT, Alp, alb, dirbil | Hepatic panel |
| vitamins | 15 | VitaminA, VitaminB12 | Vitamin panel |
| drugs | 14 | Digoxin, Lithium, Methotrexate | Drug levels |
| tumors | 14 | AFP, CA125, CEA, NSE | Tumour markers |
| pancreas | 13 | Insulin120, Gastrin, Glucagon | Analyte by timing |
| torch | 13 | CMVIgG, HerpesIgGI | Marker by class |
| abuse | 12 | Alcohol, Amphetamine, Cocaine | Drugs of abuse |
| cultureanti | 12 | Sensitivity, Sensitivityvalue, anticomname | Antimicrobial susceptibility |
| sugar | 12 | FBG, PBG, RBG, act1 | Glucose profile |
| coagfactors | 11 | FactII, FactIX, FactV | Factor assays |
| crp | 11 | Monospot, Rosewaller, VDRL | Named qualitative tests |
| lipids | 11 | cholest, hdl, ldl | Lipid profile |
| renalfailure | 11 | creatbef, creataft, kre, hgbre | Renal failure profile |
| bloodgases | 10 | PaO2, PaCO2, BaseExcess, HCO3 | Blood gases |
| immunoglobulin | 10 | IgA, IgD, IgE, IgG | Immunoglobulin panel |
| bilh | 9 | amob, bilh, fasc | Bilirubin panel |
| cardiac | 9 | Troponin, TroponinT, ckmb, cktotal | Cardiac markers |
| iron | 9 | iron, Ferritin, STransferrin, Saturation | Iron studies |
| abo | 8 | abo, direct, indirect | Blood group |
| hgbectrophoresis | 8 | A1, A2, C, F, S | Haemoglobin fractions |
| proelectrophoresis | 8 | Albumin, Alpha1, Alpha2, Beta, Gamma | Protein fractions |
| zn | 8 | Numberbacilli, Stainfilm | Acid-fast stain |
| pregnancy | 6 | bhcg, serum, urine | Qualitative, two specimen types |
| tuberculint | 6 | Diameter, Dose, Resultr | Mantoux |
| esr | 5 | Fhour, Shour | One-hour and two-hour |

### 7.2 What RefLab implements of that surface

| Legacy specialisation | RefLab representation | Verdict |
|---|---|---|
| Culture and sensitivity | **A dedicated model** — CultureResult, Antibiotic, AntibioticSensitivity, with the organism, the susceptibility list and its uniqueness rule | **Genuinely specialised and implemented** |
| Numbered multi-parameter tests (stool, urine, post-coital, bone marrow) | The **four additional result slots** on OrderTest | **Implemented — the mechanism exists; the catalogue content does not** |
| Derived ratios | EnterDerivedRatioCommand and the RatioResult value object | **Implemented** |
| Prothrombin control calibration | ProthrombinControlCalibration and the interpolation policy | **Implemented** |
| Send-out to another laboratory | A dedicated model and a three-state workflow | **Implemented** |
| **All remaining 41 disciplines** | Each analyte becomes an ordinary test in the catalogue, within a sub-group | **The mechanism is general enough; the content is not seeded** |

### 7.3 The conclusion on specialization

**RefLab has deliberately collapsed the 47 discipline tables into one normalised model.** Every legacy
analyte cell becomes a test in the catalogue, and every discipline panel becomes a set of tests sharing a
sub-group. That is decision Q1, it is already implemented, and it is the right call: it removes the
structural bloat while preserving the clinical data.

**But the specialisation survives only as a data problem, and that data does not exist yet.** The catalogue
holds no tests. So today:

- The CBC differential, the glucose curve, the hepatitis marker-by-class matrix, the cross-matching donor
  slots, the crystal analysis, the Mantoux measurement and the rest of the 47 disciplines have **no
  representation at all** — not as a special model, and not as catalogue rows.
- The disciplines that RefLab *did* model specially (culture, multi-slot, ratios, prothrombin control) work
  structurally, but cannot be exercised without catalogue content either.

**The honest statement:** RefLab's specialised coverage is **schema-capable but data-empty**. The
architecture can express every specialisation the legacy system had; none of them is populated. The
single highest-leverage task in the entire project is therefore **the catalogue seed**, because it is the
prerequisite that makes the ordinary disciplines, the multi-slot disciplines and the specialised models all
usable at the same time.

### 7.4 The specialisation that RefLab cannot express

| Legacy capability | RefLab | Task |
|---|---|---|
| A per-discipline result-entry screen with its own layout | Not reproduced — one generic grid | Deliberate; the cost is the generic printed layout (E8) |
| A per-discipline validation algorithm | Not reproduced — one reference-range rule | Deliberate; see section 4.8 |
| A per-discipline report layout | Not reproduced — one generic layout | Deliberate |
| **A qualitative result carrying an abnormal flag** | **Cannot be expressed today** — the classification requires a numeric value | **TASK-RES-01** and **TASK-CFG-03** |
| A blood-bank donor register and matching rules | **Not reproduced** — and the legacy evidence establishes no donor model, no matching rules and no dedicated blood-bank workflow | Deliberate; the cross-matching profile is an ordinary test with ordinary parameters |
| A semen-analysis parameter model | Not reproduced as a separate entity — the parameters are ordinary analyte results | Deliberate |
| A Westgard rule evaluation | **Not implemented** — the rule is registered only, and the domain has no aggregate able to host it | Accepted decision |

---

## 8. Workflow H — Bilingual operation

**The requirement is established and is not an open question.** The table below is the implementation state.

| Surface | State | Evidence |
|---|---|---|
| Arabic user-interface strings | **Implemented** — 46 keys, every one traceable to the verified Arabic label register, enforced by guard B9 | Resources/Strings.ar.xaml; PresentationLayerBoundaryTests.B9 |
| English user-interface strings | **Implemented** — 253 keys | Resources/Strings.xaml |
| A single key namespace with both language values | **Not implemented** — the two dictionaries use disjoint key sets, and guard *The_arabic_and_english_dictionaries_use_disjoint_key_sets* asserts that disjointness | Resources/Strings.xaml, Resources/Strings.ar.xaml; PresentationLayerBoundaryTests:400 |
| A runtime language switch | **Not implemented** — no culture-switching call exists anywhere in src/ | Search across src/ returns zero hits |
| Culture-bound layout direction | **Not implemented** — 26 hard-coded FlowDirection declarations, 25 unconditionally left-to-right | Views/*.xaml, MainWindow.xaml, SignInWindow.xaml |
| Live switching of the visible strings | **Not implemented** — all 296 lookups are StaticResource, resolved once at load | Across the 26 XAML files |
| Culture-aware dates, numbers and currency | **Not implemented** — CurrentCulture is read twice, both in the shell status strip; everything else uses InvariantCulture | ViewModels/ShellViewModel.cs:68 and :79 |
| Localised validation, error and notification messages | **Not implemented** — domain and application exception messages are English literals | src/RefLab.Domain/Exceptions/, src/RefLab.Application/Common/ |
| Localised printed reports | **Partially implemented** — the branding block prints Arabic right-to-left with a registered Arabic font; the patient line, the section names and every table value are English and left-to-right; the report dates are fixed yyyy-MM-dd | Infrastructure/Reports/ReportBranding.cs, QuestPdfReportRenderer.cs, QuestPdfExporter.cs |
| A language setting and a remembered preference | **Not implemented** — the laboratory settings entity has no language property | src/RefLab.Domain/Configuration/LaboratorySettings.cs |
| Mixed Arabic and English data | **Not established** — the dictionary-based approach has no mechanism for a mixed-direction string; the patient panel resets specific fields to left-to-right, which implies the case was considered for that panel only | Views/Controls/PatientPanelControl.xaml |

**Summary.** The Arabic surface that exists is well made and correctly governed. Everything that makes the
application *bilingual* rather than *dual-surface* — the switch, the shared key namespace, the
culture-bound direction, the culture-aware formatting, the localised messages, the Arabic report body and
the remembered preference — is pending.

---

## 9. Workflow completeness summary

| Workflow | Mechanism implemented | Content present | Verified by tests | Principal gap |
|---|---|---|---|---|
| A — Patient registration | **Yes** | n/a | Yes | No duplicate-patient prevention; no identifier uniqueness |
| B — Requests and test selection | **Yes** | **No** — the catalogue is empty | Yes | The catalogue seed; no cancellation; unguarded test removal |
| C — Result entry and management | **Yes** | n/a | Yes | **Qualitative results are never flagged abnormal**; no failure representation; no unit reconciliation |
| D — Reference ranges | **Yes** | **No** — 1,152 ranges not seeded | Partly | The catalogue seed; the unused pregnancy factor; the age-unit boundary not established |
| E — Reports and printing | **Yes** | n/a | Partly | Nine settings do not reach the document; two divergent layouts; no print number on the report; no reprint path; Arabic body not implemented |
| F — Configuration | **Yes** | n/a | Yes | No language setting; no result-type configuration; no configuration file |
| G — Specialised workflows | **Schema-capable** | **No** | Partly | The catalogue seed — the prerequisite for every specialisation |
| H — Bilingual | **Partly** | Partly | No | The whole localisation workstream |

**The single conclusion that matters most:** the *mechanism* of RefLab is largely complete and well
designed; the *content* is not there. The catalogue — 609 tests, 48 sub-groups, 1,152 reference ranges,
units, conversions, abbreviations, constants and the price list — is the prerequisite for workflows B, D and
G, and it is measured exactly and ready to load.

**The second conclusion:** the *clinical* gap that no amount of content fixes is the qualitative result,
which cannot carry an abnormal flag because the classification policy requires a numeric value. That is
TASK-RES-01, and it needs TASK-CFG-03 before it can be implemented.
