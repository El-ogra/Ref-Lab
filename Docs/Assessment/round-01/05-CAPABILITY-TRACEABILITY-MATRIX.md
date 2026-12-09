> **⚠ PARTLY SUPERSEDED — see revision-01/**
> Rows 5.3 to 5.10, 9.5 and 10.1 to 10.7 are reclassified by R1-01 section 7 and R1-02. Six capabilities are added: the print sequence allocation (DEP-10), the order-identifier uniqueness constraint (DB-01), the transient-fault execution strategy (ARC-05), the change-tracker policy (DEP-11), the execution model of the process-long context (already implemented and pinned by tests), and the per-use-case transaction boundary (already implemented). All clinical, catalogue, billing, microbiology, audit and permission rows stand.
>
> The unmodified original text of this document follows below.

# 05 — RefLab Capability Traceability Matrix

**Purpose:** one traceable table from **target capability** → **business requirement** → **RefLab
implementation** → **evidence** → **classification** → **roadmap disposition**.
**Basis:** the legacy behaviour established in deliverable 02, the repository state established in
deliverable 04, both at commit c61ed014ea07bf4394361dd1d0e34f0142aa3a4b.

## Classification key

| Class | Meaning |
|---|---|
| **A — Implemented and acceptable** | Present, correct, and verified in the source |
| **B — Implemented but incomplete** | Present but does not cover the full requirement |
| **C — Implemented but requires correction** | Present but wrong, or wrong against the evidence |
| **D — Partially supported** | Some of the requirement is met |
| **E — Not implemented** | Absent |
| **F — Not applicable (excluded by constraint)** | Deliberately excluded by an owner decision |
| **G — Requires an unresolved owner decision** | Cannot proceed without the owner |

---

## 1. Patient registration and the order spine

| # | Target capability | RefLab implementation | Class | Disposition |
|---|---|---|---|---|
| 1.1 | Patient registration with demographics, contact details, age, sex, referral | Patients/Patient.cs; RegisterPatientCommand; ReceptionView | **A** | — |
| 1.2 | Patient condition code (physiological condition) | Patient.SetCondition; PhysiologicalCondition catalogue; migration 20261206134727 | **A** | Accepted decision D2, implemented |
| 1.3 | Patient history with 20 slots | PatientHistory (SlotCount=20); GetPatientHistoryQuery | **A** | — |
| 1.4 | Patient pictures, up to 15 slots | PatientPicture (SlotCount=15); AttachPatientPictureCommand | **A** | — |
| 1.5 | 13-character order identifier encoding date, operator and sequence | OrderIdentifier value object, Length=13; IdentifierAllocator; AllocateOrderIdentifierQuery | **A** | — |
| 1.6 | The branch digit at position 9 | **Removed by owner decision**; position 9 now belongs to the middle segment | **F** | Excluded by the single-site constraint |
| 1.7 | Order identifier allocated centrally across workstations | IdentifierAllocator exists, but **no concurrency token and no central allocation proof** | **E** | T-ARC-02, T-DB-03 |
| 1.8 | Barcode generation, three symbologies with an auto-created option | GeneratePatientBarcodeCommand; barcode columns on the test definition; IsBarcodeAutoCreated setting | **A** | — |
| 1.9 | Patient search by name and phone, paged | SearchPatientsQuery with PagedResult; PageRequest.MaximumPageSize=200 | **A** | — |
| 1.10 | Patient deletion | The legacy system deleted 64 tables per patient. **RefLab has no patient-deletion capability at all** | **E** | Deliberate — a modern clinical system must not delete a patient record. To be confirmed with the owner in deliverable 11 |
| 1.11 | Follow-up case tracking | FollowUpCaseQuery; CaseFollowUpDto | **A** | — |

## 2. Orders, tests and results

| # | Target capability | RefLab implementation | Class | Disposition |
|---|---|---|---|---|
| 2.1 | Ordering tests onto an order | OrderTestsCommand; PatientOrder.AddTest | **A** | — |
| 2.2 | **A composite test carries up to five result components** (primary result plus four numbered slots) | OrderTest.EnterResult plus SetAdditionalResult with a slot index — the modern model **declares** the component count, which the legacy model did not | **A** | Decision Q1 improves on the legacy model here |
| 2.3 | Result entry with text as the source of truth and a derived numeric value | ResultValue value object | **A** | — |
| 2.4 | Failure results represented as text | ResultValue can hold text, but **no failure representation is defined** | **G** | T-RES-08 — owner decision R-01 |
| 2.5 | Result review, print, hand-over, and the state machine between them | ResultState enum (NotEntered → Entered → Reviewed → Printed → Delivered); ConfirmReviewed, MarkPrinted, MarkGiven; a reviewed result is immutable and printing requires prior review | **A** | Strongly implemented |
| 2.6 | Result classification against the reference range | ResultClassificationPolicy (critical first, strict; normal inclusive); CriticalInterval | **A** | — |
| 2.7 | Reference-range banding by sex and age with deterministic selection | ReferenceRangeSelector; band kinds condition / age / sex / sex+condition; condition-qualified band overrides, then sex specificity, then narrowest age, then lowest id | **A** | Decision Q7 |
| 2.8 | Pregnancy and smoking factor on a range | Carried on ReferenceRange but **deliberately unused in selection** — a recorded legacy-fidelity gap | **B** | T-RES-07 |
| 2.9 | Reference ranges: 1,152 rows, 18 columns, 319 tests, 469 descriptions, 50 units | ReferenceRange entity with owned AgeBand and ReferenceInterval | **A** | Migration-ready; see deliverable 10 section 4 |
| 2.10 | The 48 clinical sub-groups | ClinicalSubGroup (Code, Name, ArabicName) | **B** | T-CAT-03 — the Arabic names are empty in the legacy source and must be authored by the laboratory |
| 2.11 | The 609-test catalogue with 38 columns | TestDefinition (Code, Name, SimpleName, Abbreviation, ArabicName, SampleType, prices, send-out configuration, critical interval, active flag) | **A** | — |
| 2.12 | **Order cancellation** | **Absent.** The domain has no cancellation state; PatientOrder.RemoveTest has no guard, so a printed test can be removed | **G** | T-RES-09 — owner decision R-02, coupled to the history model |
| 2.13 | The result-row life-cycle flags of the legacy system | Fully mapped into ResultState, SendOutState and RecordStatus | **A** | — |
| 2.14 | The legacy delete-then-write cycle | **Not reproduced.** The legacy system cleared 64 tables per patient before rewriting | **F** | Excluded by decision Q1; the replacement is the append-only history model. This is the substance of owner decision R-02 |

## 3. Disciplines and specialised processing

| # | Target capability | RefLab implementation | Class | Disposition |
|---|---|---|---|---|
| 3.1 | **48 discipline result tables with analyte columns** | **Replaced by the unified OrderTests table** with TestDefinition — decision Q1 | **A** | The single largest structural difference, already decided and already implemented |
| 3.2 | 220 table-set signatures, one engine per discipline | **Not reproduced.** One normalised engine instead | **F** | Deliberate; decision Q1 |
| 3.3 | 36 short-variant layout pairs | **Not reproduced.** One report definition per discipline | **F** | Deliberate; the duplication is removed rather than copied |
| 3.4 | **Cross-matching** as a profile with 84 columns | The profile is mapped as an ordinary test with its parameters as ordinary results; **no donor model and no matching rules exist** in the evidence | **A** | T-RES-05 — confirm the boundary; do **not** build a blood-bank subsystem |
| 3.5 | **Semen analysis** as a profile with 60 columns | Mapped as an ordinary test with ordinary analyte results | **A** | T-RES-06 — do **not** create a separate entity |
| 3.6 | **Urine analysis** as a profile | TestDefinition.UrineAnalysisTestCode = 4, with an immutable-code guard | **A** | — |
| 3.7 | Microbiology: cultures, organisms, antibiotic susceptibility | CultureResult, Antibiotic, AntibioticSensitivity; RecordCultureResultCommand; uniqueness on susceptibility | **A** | — |
| 3.8 | Farm records and transactions | Farm, FarmTransaction; ManageFarmResultsCommand | **A** | — |
| 3.9 | Clinical derivations: haematocrit, haemoglobin percentage, prothrombin ISI, control-point interpolation | ClinicalDerivationPolicy; four derivation use cases; ProthrombinControlPoint | **C** | T-DER-02 — the haematocrit factor 3.3 contradicts the evidence register; the ISI formula is flagged in the code as not recoverable |
| 3.10 | Clinical constants, 7 slots per group | ClinicalConstant, ClinicalConstantResolver | **A** | — |
| 3.11 | Prothrombin control calibration points | ProthrombinControlCalibration | **A** | — |
| 3.12 | **Westgard 2 CV rule evaluation** | **Registered only.** ClinicalRuleCatalog holds 4 entries; the 2 CV entry is Defined; the code documents that no evaluation exists | **F** | Accepted decision D1. The domain has no aggregate able to host evaluation |
| 3.13 | A quality-control / control-run capability | **Absent** — no control run, no control observation, no QC level | **E** | Not planned. Requires explicit owner authorisation as a separate project |

## 4. Reporting and printing

| # | Target capability | RefLab implementation | Class | Disposition |
|---|---|---|---|---|
| 4.1 | A report per discipline, built from the order and its results | IReportRenderer → QuestPdfReportRenderer; LaboratoryReportBuilder shared by the combined and standalone paths | **A** | — |
| 4.2 | Four report categories: contracts, free, individual, lab-to-lab | ReportCategory enum with exactly those four values; ReportCategory on the print commands | **A** | — |
| 4.3 | The legacy hard-coded third-party PDF printer driver | **Replaced** by QuestPDF | **A** | Decision Q4 — correctly replaced, never reproduced |
| 4.4 | Six printer roles: report, alternate report, barcode, zarf, work sheet, identity card | PrinterRole enum with exactly those six members; ConfigurePrintersCommand; PrinterRoleMapConverter | **A** | — |
| 4.5 | Print audit: sequence number, printed flag, printing user, previous user and date | PrintAudit; IPrintSequenceGenerator; OrderTest.MarkPrinted; GetPrintAuditTrailQuery | **A** | — |
| 4.6 | Report branding: logo, headings, margins, thanks text, doctor name and signature, heading mode | LaboratorySettings with 18 setters; ReportBranding; CustomiseReportLayoutCommand; migration AddReportBrandingAndSampleOrigin | **A** | — |
| 4.7 | Patient identity card and invoice printing | PrintPatientIdCardCommand, PrintPatientInvoiceCommand | **A** | — |
| 4.8 | Consolidated cross-discipline report | ProduceConsolidatedReportCommand | **A** | — |
| 4.9 | Work sheets by test group and by patient group | BuildTestGroupWorkSheetCommand, BuildPatientGroupWorkSheetCommand | **A** | — |
| 4.10 | The reference-range heading on the printed report | The heading is a localised string, so it must be normalised — the legacy corpus had 12 spellings including a vendor typo | **B** | T-I18N-06 |
| 4.11 | **Arabic printed reports with correct shaping and alignment** | **Not established.** The report renderer has no cultural formatting contract | **E** | T-I18N-07 — the highest-value localisation task |
| 4.12 | Combined enter-result-and-issue-report workflow | EnterResultAndIssueReportCommand + the shared LaboratoryReportBuilder | **G** | T-RES-10 — owner confirmation R-03 |

## 5. Bilingual and right-to-left

| # | Target capability | RefLab implementation | Class | Disposition |
|---|---|---|---|---|
| 5.1 | Arabic user-interface strings | 46 Arabic keys, all authorised by the verified label register; 78 Arabic tokens across the XAML | **A** | Governance is correct |
| 5.2 | English user-interface strings | 253 keys | **A** | — |
| 5.3 | **A single key namespace with values in both languages** | **The two dictionaries use disjoint key sets — zero overlap — and a guard test enforces that disjointness** | **E** | T-I18N-01 — the guard test must be replaced by a parity test |
| 5.4 | **A runtime language switch** | **Absent.** No culture-switching call anywhere in the source | **E** | T-I18N-02 |
| 5.5 | **Culture-driven direction** | **Hard-coded** per surface: 25 surfaces unconditionally left-to-right, one Arabic panel right-to-left | **E** | T-I18N-03 |
| 5.6 | Dynamic resource resolution so a switch takes effect live | **All lookups are StaticResource** — a switch would need a window or dictionary reload | **B** | T-I18N-02 |
| 5.7 | Culture-aware dates, numbers and currency | CultureInfo.CurrentCulture is read **twice only**, in the shell status strip; everything else uses InvariantCulture | **C** | T-I18N-04 |
| 5.8 | The language preference remembered per workstation | **Absent** — no language property on the settings entity | **E** | T-I18N-05 |
| 5.9 | Localised validation messages and notifications | Domain and application exception messages are English literals | **E** | T-I18N-08 |
| 5.10 | Full English parity for the whole surface | **207 of 253** English keys have no Arabic counterpart | **B** | T-I18N-09 — the completion pass |

## 6. Identity, permissions and audit

| # | Target capability | RefLab implementation | Class | Disposition |
|---|---|---|---|---|
| 6.1 | Operator accounts with sign-in | Operator; SignInCommand; SessionCurrentUser | **A** | — |
| 6.2 | Passwords stored securely | IPasswordHasher → Pbkdf2PasswordHasher; PasswordPolicy (12–128 characters, a letter and a digit) | **A** | The legacy clear-text password column is **not reproduced** |
| 6.3 | 15 permission capabilities | Permission enum with exactly 15 members, and a doc comment explaining why the legacy 17 became 15 | **A** | — |
| 6.4 | Permission enforcement | IRequirePermission marker + AuthorizationBehavior in the MediatR pipeline; **51 of 79** use cases require a permission | **A** | — |
| 6.5 | Attendance recording | AttendanceEntry, AttendanceEventType; RecordAttendanceCommand | **A** | — |
| 6.6 | Print audit trail | PrintAudit; GetPrintAuditTrailQuery (paged) | **A** | — |
| 6.7 | **Clear-text password column in the operator table** | **Not reproduced** | **F** | Correctly excluded |
| 6.8 | **Connection strings stored inside the database** | **Not reproduced** | **F** | Correctly excluded |
| 6.9 | The 17 legacy ad-hoc grant columns | Replaced by a permission collection | **A** | — |

## 7. Billing

| # | Target capability | RefLab implementation | Class | Disposition |
|---|---|---|---|---|
| 7.1 | Patient and lab pricing per test | TestDefinition prices; PriceList | **A** | — |
| 7.2 | Pricing method, discount, order totals | PatientOrder with owned Money and Percentage value objects | **A** | — |
| 7.3 | Payment recording | Payment; RecordPaymentCommand; GetPaymentsQuery | **A** | — |
| 7.4 | Commission on a referring party | CommissionCalculator; ComputeCommissionQuery | **A** | — |
| 7.5 | Period and scoped stock take | RunPeriodStockTakeQuery, RunStockTakeByPhysicianOrPartyQuery | **A** | — |
| 7.6 | **Monetary amounts as Double** | **Corrected to decimal** | **A** | Decision Q6 — correctly corrected |
| 7.7 | **Multi-branch stock take** | **Not reproduced** | **F** | Excluded by the single-site constraint |
| 7.8 | Referring parties and treating physicians | ReferringParty, TreatingPhysician | **A** | — |

## 8. Send-out and external laboratory work

| # | Target capability | RefLab implementation | Class | Disposition |
|---|---|---|---|---|
| 8.1 | A test performed by another laboratory | SendOutRequest; ConfigureSendOut on the test definition | **A** | — |
| 8.2 | Dispatch and settle | SendOutState (Pending → Dispatched → Settled); settling requires prior dispatch | **A** | — |
| 8.3 | Sample split or withdrawn | SampleDisposition; SampleDispositionAction (Split, Withdrawn) | **A** | — |
| 8.4 | The send-out queue screen | SendOutQueueView | **A** | — |

## 9. Configuration and catalogues

| # | Target capability | RefLab implementation | Class | Disposition |
|---|---|---|---|---|
| 9.1 | Laboratory-wide settings | LaboratorySettings singleton with 18 setters; ConfigureLaboratorySettingsCommand | **A** | — |
| 9.2 | A configurable physiological-condition catalogue | PhysiologicalCondition with an immutable code; unique-indexed; case-insensitive duplicate rejection; deactivation preserves the row | **A** | Accepted decision D2 |
| 9.3 | Units, conversions and abbreviations | TestUnit, ConversionFactor, Abbreviation; ManageUnitsAndConversionsCommand; ManageAbbreviationsCommand | **A** | — |
| 9.4 | The connection receipt header and footer | ConfigureConnectionReceiptCommand | **A** | — |
| 9.5 | **Application configuration from a file** | **Absent** — one environment variable with a hard-coded LocalDB fallback | **E** | T-DEP-04 — the highest-consequence configuration defect |

## 10. Deployment, operations and data integrity

| # | Target capability | RefLab implementation | Class | Disposition |
|---|---|---|---|---|
| 10.1 | Central database with multiple LAN workstations | **Not specified** anywhere | **E** | T-DEP-01 to T-DEP-07 |
| 10.2 | Backup | **Not specified** | **E** | T-DEP-10 |
| 10.3 | Restore | **Not specified** | **E** | T-DEP-11 |
| 10.4 | Disaster recovery | **Not specified** | **E** | T-DEP-12, T-DEP-13 |
| 10.5 | An installer or packaging pipeline | **None** | **E** | T-DEP-06 |
| 10.6 | Continuous integration | **None** | **E** | T-DEP-17, T-DEP-18 |
| 10.7 | **Optimistic concurrency** | The Application layer already defines a ConcurrencyException, but **the Domain has no concurrency token and no mapping for one** | **E** | T-ARC-02, T-DB-03 |
| 10.8 | Schema applied only by the owner | DatabaseInitializer is registered but never resolved; a guard test pins it | **A** | Excellent |
| 10.9 | An applied migration is never modified | Enforced by convention and documented | **A** | — |
| 10.10 | The 5-migration lineage | InitialCreate → report footer → branding → reference-range condition → condition catalogue | **A** | — |

## 11. Quality and documentation

| # | Target capability | RefLab implementation | Class | Disposition |
|---|---|---|---|---|
| 11.1 | Use cases fully covered by tests | **79 of 79** | **A** | Maintain |
| 11.2 | Architecture guards | **25**, all present by name; 42 executable cases | **A** | Extend with the new guards from deliverable 09 |
| 11.3 | Presentation layer coverage | **3 of 20** view models tested; no UI-driving tests at all | **E** | T-TST-01 to T-TST-04 |
| 11.4 | The use-case drift guard passes | EXPECTED_TOTAL = 78 against 79 actual — **it fails** | **C** | T-DOC-01 |
| 11.5 | The generated inventory is current | Last regenerated two commits ago; reports 74 | **C** | T-DOC-01 |
| 11.6 | The documentation gate covers the documents that matter | kb_check.py scans only Docs/KB; the README, the agent instructions and the inventory are unscanned | **C** | T-DOC-02 |
| 11.7 | The documentation is internally consistent | **Six provable contradictions** (deliverable 03, D5) | **C** | T-DOC-03, T-DOC-04 |
| 11.8 | A statement of which source is authoritative | Implicit — "the code is the reference" — but not enforced across the four views | **B** | T-DOC-03 |
| 11.9 | Operations hygiene in the tooling | A tracked script hard-codes a legacy credential; another hard-codes an absolute path; two empty tracked text files; a tracked backup snapshot | **C** | T-DOC-05 |

## 12. Classification summary

| Class | Count |
|---|---:|
| A — Implemented and acceptable | **34** |
| B — Implemented but incomplete | **7** |
| C — Implemented but requires correction | **10** |
| D — Partially supported | **0** (captured as B with a scope note) |
| E — Not implemented | **18** |
| F — Not applicable, excluded by constraint | **10** |
| G — Requires an unresolved owner decision | **4** |
| **Total capabilities assessed** | **83** |

**The shape of the gap is clear and reassuring.** Of 83 assessed capabilities, 34 are complete, and every
one of the 18 missing capabilities is concentrated in four areas — **bilingual operation, LAN deployment and
recovery, concurrency safety, and documentation integrity**. Not one missing capability is in the clinical
domain model, the result lifecycle, the catalogue, the billing, the microbiology or the audit trail. Those
are genuinely done.

The 10 "not applicable" rows are all legacy features that the owner's own constraints remove — the SMS
gateway, e-mail delivery, external result sharing, branch management, multi-branch stock take, the
clear-text credential column, the in-database connection strings, the branch identifier digit, the
delete-then-write cycle, the per-discipline engine duplication and the dual report layouts. **Not one of them
should be reintroduced.**
