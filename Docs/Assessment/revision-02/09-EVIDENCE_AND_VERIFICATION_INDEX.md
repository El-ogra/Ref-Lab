# 09 — Evidence and Verification Index

**Purpose:** the evidence supporting each major conclusion of this assessment, so that every claim can be
checked without re-running the investigation.
**Repository assessed at:** c61ed014ea07bf4394361dd1d0e34f0142aa3a4b (branch main)
**Method:** read-only inspection. No build, no test execution, no database operation, no configuration
change. Where a conclusion could not be established from the source, it is recorded as such rather than
asserted.

---

## 1. How the evidence was gathered

| Evidence channel | What it produced |
|---|---|
| **Direct source reading** | The request records, handlers, validators, domain entities, rules policies, EF configurations, the report renderer and exporter, the presentation view models and XAML, and the migration scripts |
| **Targeted repository search** | Duplicate handling, concurrency tokens, transactions, execution strategies, change tracking, prohibited capabilities, analyzer integration, dependency inventory, branch residue, culture-switching calls |
| **Existing test files** | Read to establish what is actually **asserted**, as distinct from what is merely mentioned by name |
| **The supplied documentation package and the consolidated analysis archive** | The legacy 1.605 catalogue, reference-range and store contents, used to measure the content and to separate the two legacy program versions |
| **The repository's own legacy evidence corpus** | The legacy branch model, the legacy deployment, and the separation of version 1.605 from version 1.00 |

**Limits stated plainly.** No test was executed, so no claim is made that any test passes. The counts of
tests, guards and use cases are counts of source artefacts. The performance and load observations are
derived from reading the query shapes, not from measurement.

---

## 2. Evidence for each major conclusion

### 2.1 The use-case inventory is 79, and the drift guard is wrong

| Claim | Evidence |
|---|---|
| 79 use cases exist | src/RefLab.Application/Features — 79 files each declaring exactly one request record and one matching handler, across 14 feature areas |
| The guard expects 78 | scripts/generate_use_case_inventory.py line 27: EXPECTED_TOTAL = 78 |
| The generator exits non-zero on a mismatch | The same file, line 325: if len(entries) != EXPECTED_TOTAL: return 1 |
| The generated inventory is two commits stale | Docs/USE_CASE_INVENTORY.md was last regenerated at commit 67cbbc2 and reports 74; the tracked backup reports 70; the generated index reports 79 |
| The count was independently reproduced | The generator's own three regular expressions and its directory walk were replicated read-only against the source: 79 — 52 commands, 27 queries, 14 areas |

### 2.2 The accession number is stored transposed

| Claim | Evidence |
|---|---|
| The layout is positions 1-2 leading, 3-4 person key, 5-9 middle, 10-12 display code, 13 trailing | src/RefLab.Domain/ValueObjects/OrderIdentifier.cs — LeadingSegment, PersonKey, MiddleSegment, DisplayCode, TrailingCharacter properties; FromSegments validates each length against the position it names |
| The domain concatenates in that order | The same file — string.Concat(leadingSegment, personKey, middleSegment, displayCode, trailingCharacter) |
| The screen passes the first two segments swapped | src/RefLab.Presentation/ViewModels/PatientWorkViewModel.cs, AllocateIdentifierAsync, the AttachOrderIdentifierCommand call — value.Substring(2, 2) as the leading segment and value.Substring(0, 2) as the person key |
| The stored value differs from the typed value | Direct computation: typed 1511032410037 becomes stored 1115032410037 |
| The existing test does not cover the screen path | tests/RefLab.Application.Tests/Features/Patients/OrderIdentityTests.cs calls the command directly with correctly ordered segments; the presentation test file covers only the print commands |

### 2.3 A qualitative result can never be flagged abnormal

| Claim | Evidence |
|---|---|
| Classification requires a numeric result | src/RefLab.Domain/Rules/ResultClassificationPolicy.cs — "if (result is null or !result.IsNumeric or snapshot is null) return null;" |
| The policy documents this as intended | The same file — "A classification is impossible — and null is returned — when the result is not numeric" |
| The result value has no qualitative concept | src/RefLab.Domain/ValueObjects/ResultValue.cs — Text is the source of truth; NumericValue is null when the text is not a number; IsNumeric derives from it |
| The classification reaches the report | src/RefLab.Application/Features/Results/LaboratoryReportBuilder.cs — the result row carries classification.ToString(), empty when null |
| The affected disciplines exist | The 47 legacy discipline result tables include pregnancy, TORCH, hepatitis serology, Widal, CRP, drugs of abuse, ABO, and the qualitative elements of urinalysis |

### 2.4 Duplicate-patient prevention is absent

| Claim | Evidence |
|---|---|
| Four entities have duplicate detection | src/RefLab.Application/Features/Catalogue/CreateTestDefinition.cs:42, Configuration/CreatePhysiologicalCondition.cs:67, Identity/CreateOperator.cs:60, SendOut/CreateSendOutRequest.cs:47 |
| The patient does not | A repository-wide search for duplicate handling returns no patient check; RegisterPatient.cs creates the patient unconditionally |
| The legacy guarantee was structural, not checked | The legacy patient was keyed by the 13-character identifier, so one person could not have two records under it. The modern normalisation moved the identifier to the order |

### 2.5 Concurrency detection is absent but the error path is complete

| Claim | Evidence |
|---|---|
| No concurrency token exists | Search of src/ and tests/ for IsConcurrencyToken, ConcurrencyToken, rowversion, [Timestamp], ConcurrencyStamp, DbUpdateConcurrencyException and IsRowVersion — zero hits |
| The application exception exists | src/RefLab.Application/Common/ConcurrencyException.cs |
| The operator-facing message is already wired | src/RefLab.Presentation/Common/RequestExecutor.cs — ConcurrencyException => "The record was modified by another user. Reload and try again." |
| The write pattern determines the severity | src/RefLab.Infrastructure/Persistence/RefLabDbContext.cs — IUnitOfWork.Update maps to base.Set<T>().Update(entity), which marks every property modified; src/RefLab.Application/Features/Results/EnterResult.cs:71 uses it |
| The context is process-long by design | tests/RefLab.Integration.Tests/Integration/ExecutionModelTests.cs — "the whole application shares one long-lived RefLabDbContext for as long as the process runs", pinned by three tests |

### 2.6 The application is a SQL Server application; LocalDB is a default value

| Claim | Evidence |
|---|---|
| The provider is unconditionally SQL Server | src/RefLab.Infrastructure/InfrastructureServiceCollectionExtensions.cs — AddPersistenceLayer calls options.UseSqlServer(connectionString, ...) |
| The connection string is a runtime parameter | src/RefLab.Presentation/Bootstrap/CompositionRoot.cs — BuildHost(string? connectionString) and ResolveConnectionString |
| The fallback is documented as a development aid | src/RefLab.Infrastructure/Persistence/RefLabDbContextFactory.cs — "The fallback is a local Express edition string and is only ever used to shape the model." |
| The schema is never applied automatically | The same file registers DatabaseInitializer; the composition root never resolves it; PresentationLayerBoundaryTests asserts the composition root contains neither DatabaseInitializer nor MigrateAsync |

### 2.7 Each use case is atomic

| Claim | Evidence |
|---|---|
| One save per use case | 46 SaveChangesAsync calls across 46 feature files; no feature file contains more than one |
| The unit of work is single-instruction | src/RefLab.Application/Abstractions/IUnitOfWork.cs — Add, Update, Remove, SaveChangesAsync |
| No explicit transaction is used | Search for BeginTransaction, TransactionScope, IsolationLevel and UseTransaction — zero hits, which is the correct outcome given one save per use case |

### 2.8 Nine laboratory settings do not reach the produced report

| Claim | Evidence |
|---|---|
| The renderer hard-codes A4 and a 2 cm margin | src/RefLab.Infrastructure/Reports/QuestPdfReportRenderer.cs — page.Size(PageSizes.A4); page.Margin(2, Unit.Centimetre) |
| The exporter does the same, independently | src/RefLab.Infrastructure/Reports/QuestPdfExporter.cs — the same two calls, in its own document composition |
| The settings exist and are persisted | src/RefLab.Domain/Configuration/LaboratorySettings.cs — PaperSize, the four margins, BackgroundColour, LayoutText, GlobalHeaderSecondaryText, ReportLogoPath, LogoWidthPx, LogoHeightPx, HeadingMode |
| They are not carried into the render request | src/RefLab.Application/Common/ReportModels.cs — ReportRenderRequest carries neither paper size, nor margins, nor background colour, nor layout text, nor the secondary header |
| Three are carried but never rendered | LogoWidthPx, LogoHeightPx and ReportLogoPath are on the request and on the document, and appear nowhere in either composition |
| Heading mode is honoured in one path only | LaboratoryReportBuilder filters by it; PrintPatientResultReport does not |

### 2.9 The two report compositions have diverged

| Claim | Evidence |
|---|---|
| The exporter builds its own document | src/RefLab.Infrastructure/Reports/QuestPdfExporter.cs — Document.Create(...) inside ExportAsync, from the ReportDocument record |
| The renderer also builds one | src/RefLab.Infrastructure/Reports/QuestPdfReportRenderer.cs — Document.Create(...) inside RenderLaboratoryReport |
| They differ | The exporter renders the logo and places the header, footer and signature inside the content column; the renderer places the signature in the page footer and renders no logo |
| The exported PDF therefore does not come from the renderer | The exporter never calls the renderer; the handler calls the renderer and then the exporter |

### 2.10 The catalogue is empty

| Claim | Evidence |
|---|---|
| The catalogue content is known exactly | The exported live rows — 609 tests over 38 columns; 48 sub-groups; 1,152 reference ranges over 18 columns covering 319 test codes and 469 range descriptions in 50 units; 70 units; 167 conversion factors; 650 abbreviations |
| The sub-group codes are not contiguous | Codes 1-35, 37-45, 47-50; 36 and 46 do not exist |
| All 48 Arabic sub-group names are empty | Every arname value in the exported rows is empty |
| No seed exists in the repository | No seeding artefact is present in the repository |

### 2.11 The specialised workflows are schema-capable but data-empty

| Claim | Evidence |
|---|---|
| 47 discipline result tables existed in the legacy store | Measured from the documentation package data dictionary — 48 tables appear in all four operational stores, of which one is the order-and-result row, leaving 47 discipline tables, with 39 carrying the 8-to-40-column analyte shape |
| The modern model expresses the general case | src/RefLab.Domain/Patients/OrderTest.cs — AdditionalResults initialised as a four-element array; SetAdditionalResult accepts slots 0-3 |
| Four specialisations have their own model | CultureResult with Antibiotic and AntibioticSensitivity; the four result slots; RatioResult with EnterDerivedRatio; ProthrombinControlCalibration with the interpolation policy |
| The catalogue that would populate them does not exist | See 2.10 |

### 2.12 The prohibited capabilities are absent, and the guard scope is narrower than the exclusion

| Claim | Evidence |
|---|---|
| No SMS capability | Search of src/ returns only a documentation comment and the guard token itself |
| No e-mail, HTTP client or sharing portal | Search of src/ for SmtpClient, MailMessage, HttpClient, Result.com, NATIGH.COM — zero hits in src/ |
| No analyzer or instrument capability | Search of src/ and tests/ for analyzer, analyser, instrument, HL7, ASTM, serial-port, bidirectional, laboratory-interface and transmission patterns — zero hits; the apparent matches were the substring "mid" inside ordinary identifiers such as FarmId and MiddleSegment |
| No dependency could introduce one | The complete list of 20 package references contains no messaging, HTTP, e-mail, HL7, serial or instrument library |
| The existing delivery guard is presentation-layer only | tests/RefLab.Application.Tests/Architecture/PresentationLayerBoundaryTests.cs:162 — guard B5 scans the presentation layer's source files |
| The existing branch guard is presentation-layer only | The same file, line 181 — guard B6 |
| Two positive branch assertions do exist | tests/RefLab.Application.Tests/Features/Patients/PatientRecordsTests.cs:35 (no BranchCode property) and tests/RefLab.Infrastructure.Tests/Persistence/MigrationTests.cs:160 (no "Branches" in the migration script) |
| The legacy product did have an analyser catalogue | The documentation package table catalogue — instrument, 20 columns, 5 owning functions, 8 SQL statements; the exported rows are empty; the repository's legacy corpus records that the instrument table has no test-linkage column |

### 2.13 The two legacy program versions are separate

| Claim | Evidence |
|---|---|
| The target is 1.605 | The supplied package — the reference executable, FileVersion 1.605, 76,292,096 bytes, SHA-256 c54ce6c8c98a679efc5ab485bc4b313b452026d6a40f9bda36eca7ea18df93c0, 231 MSVBVM60 imports |
| The earlier program is separate | The repository's legacy corpus — 59,150,336 bytes, SHA 12828D0A…, file version 1.00, 186 MSVBVM60 imports, a 93-table and 1,527-column patient store |
| The branch model belongs to 1.605 only | Docs/KB/legacy/architecture/DEPLOYMENT.md section 11 — "Multi-engine deployment, installer, licensing, installation media, branch model, Branch_Data.mdb: V2 ONLY" |
| The legacy central-database model existed | The same file, section 9 — "SQL Server installed once in the laboratory; database on the master computer only" |
| The five-store topology is the 1.605 deployment | The documentation package — the live patient store, the branch-configuration store, the previous-revision backup store, the system copy of the branch database, and the small operational store |

### 2.14 The bilingual state

| Claim | Evidence |
|---|---|
| No runtime language switch | Search of src/ for SetCulture, DefaultThreadCurrentCulture, CurrentUICulture, SetCurrentCulture, ApplicationLanguages and any language service — zero hits |
| The dictionaries are disjoint by design and by guard | Resources/Strings.xaml and Resources/Strings.ar.xaml — 253 and 46 keys, zero overlap; PresentationLayerBoundaryTests:400 asserts the disjointness |
| The direction is hard-coded | 26 FlowDirection declarations across the XAML; 25 unconditional LeftToRight; only the Arabic patient panel is RightToLeft |
| All lookups are static | 296 StaticResource references across the 26 XAML files; no DynamicResource |
| Formatting is invariant | CultureInfo.CurrentCulture is read twice, both in ViewModels/ShellViewModel.cs (lines 68 and 79) |
| The Arabic on a printed report is the branding only | Infrastructure/Reports/ReportBranding.cs applies the Arabic lines with DirectionFromRightToLeft; the renderer and exporter render the patient line, section names and cells with the default style |
| The Arabic is governed | Guard B9 at PresentationLayerBoundaryTests:235 asserts every Arabic string in the source is authorised by the verified label source |

---

## 3. Artefacts inspected and their hashes

| Artefact | SHA-256 (first 16) | Role |
|---|---|---|
| Batch_1_merged_20261206_021921.zip | b6d36e8bc07e5e3 | The consolidated analysis archive — read for the catalogue, the reference ranges, the store topology and the version separation |
| RefLab_Reference_System_Documentation.zip | 3a042cd9023baa618 | The documentation package — read for the engine map, the report inventory, the data dictionary and the open questions |
| AGENT_NEW_PROMPT.md | 610e932d1f4f713d | The mission brief |
| AGENT_HANDOFF.md | ed6b3e9254dc630a | The project handoff |

---

## 4. What could not be established

Recorded so that no reader mistakes silence for absence.

| Question | Why it is open |
|---|---|
| Whether the age-unit comparison is correct when a patient's age in years meets a band expressed in months | The band stores an age-unit enum and the selector compares against it, but the comparison rule was not established by this inspection. **TASK-CAT-04** must settle it |
| The exact rule at an age-band boundary | The precedence is documented and deterministic; the boundary rule itself was not established |
| Whether the legacy system flagged qualitative results | The legacy stored them as text in the per-discipline tables; no evidence establishes any flagging, and no flagging is established for the modern system either |
| The legacy per-discipline validation algorithms | Never recovered from the analysis. The modern single rule is therefore unverified against any discipline-specific clinical expectation |
| Whether the report sequence start setting was ever honoured | The setting is persisted and configurable; the generator uses an in-memory counter and never reads it. Whether the legacy honoured it was not established |
| Actual runtime behaviour | **No build, test or application execution took place.** Every statement about behaviour is derived from reading the source |
| Performance under load | The query shapes were read, not measured. The follow-up register handler materialises the whole patient and order-test tables in memory; the consequence for a large register is a reasoned expectation, not a measurement |

---

## 5. Where each deliverable's conclusions come from

| Deliverable | Principal evidence |
|---|---|
| 01 — Executive completion assessment | All of sections 2.1 to 2.14 |
| 02 — Complete use-case inventory | The request records, handlers, validators, domain entities, presentation surfaces and test files of all 79 use cases |
| 03 — End-to-end workflow assessment | Sections 2.2 to 2.11, plus the workflow walkthroughs |
| 04 — Requirements traceability matrix | The use-case inventory, the 83-capability assessment, and the evidence index |
| 05 — Product exclusions register | Section 2.12 |
| 06 — Consolidated implementation roadmap | The confirmed gaps from the use-case inventory and the workflow assessment, plus the technical findings of sections 2.5 to 2.9 |
| 07 — Owner decisions and information | The gaps that require a product, clinical or content decision |
| 08 — Next implementation task | Section 2.2 |
| 09 — This document | — |
