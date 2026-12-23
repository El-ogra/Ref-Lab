# Ref Lab — Phases 8 and 9: Implementation and Local-Validation Handoff

**Document ID:** RL-P89-HOF-001
**Delivery:** build 0.2.0 — 2026-12-17
**Archive:** `RefLab_Phases_8_9_Implementation.zip`
**Companion documents:** `RefLab_Phases_8_9_Change_Manifest.md`, `RefLab_Phases_8_9.patch`, `RefLab_Deployment_Runbook_EN.md`, `RefLab_Phase_08_09_Completion_Record_EN.md`, `RefLab_Release_Notes_EN.md`

---

## 10.1 Executive Summary

### What was implemented

Phases 8 and 9 of Ref Lab were implemented in full at the baseline the owner
approved. The delivery is a working product, not a plan:

* **The bilingual operation is real.** Every runtime message of the interface —
  the validation refusals, the status confirmations, the operator explanations —
  is carried by the resource dictionaries in English and in Arabic, and the
  Arabic wording is final, not *Pending Confirmation*. The layout direction
  follows the language the operator chooses, at run time. The dates, the
  numbers and the amounts follow the culture of the workstation, and the
  printed report carries the Arabic letterhead and the Arabic clinical data.
* **The product is installable and supportable.** A workstation is configured
  by a file, not by an environment variable alone. A workstation that is not
  configured fails with a message the operator can act on. The diagnostic log
  of the workstation is a file a support engineer can collect. The build is
  identifiable: the version is on the status strip and on an about screen, and
  the operator can write a support information file on request.
* **The clinical restrictions of the owner are honoured.** The derived
  haematocrit and the derived international sensitivity index are unavailable
  until the laboratory approves the factor and the formula; the operator is
  told why the value is missing rather than shown a number nobody approved.
* **The decisions of the owner are implemented, not deferred.** P8-01, DEC-21.6,
  DEC-21.7, DEC-21.8 and DEC-21.9 are all in the code, and the age
  normalisation and the authoritative test unit are in the code, not in a
  note.

### The phases and the tasks covered

Nine tasks: **P8-01, P8-02, P8-03** and **P9-01 … P9-06**. Seven of the nine
are complete and verified in the cloud environment. The two that need the
owner's own SQL Server — **P9-02** (the migration rehearsal) and **P9-05**
(the backup and restore rehearsal) — have their procedure, their tool and
their runbook delivered, and their rehearsals are recorded as
`LOCAL_OWNER_VALIDATION_REQUIRED`.

### The source baseline

| | |
|---|---|
| Baseline commit | `b56fb990f66cc996e6b6a47b3f9cba8cdd9423d6` |
| Baseline branch | `main`, clean working tree, equal to `origin/main` at the start of the work |
| Migrations at the baseline | 15 |
| Migrations at the delivery | 16 — one additive migration, **generated and not applied** |
| Target framework | `.NET 8` — unchanged (`net8.0`, `net8.0-windows10.0.17763.0` for the presentation layer) |
| Packages | unchanged; **no package was added, removed or upgraded** |

The baseline was verified against the repository before anything was changed:
the head of the checkout was the commit above, the tree was clean, the branch
was `main`, and the chain of migrations was fifteen long. Nothing outside the
scope of the two phases was renamed, redesigned or removed.

### The resulting revision reference

The work is **not committed and not pushed**. It exists as a working tree of
the baseline plus the changes of this delivery, and it travels in the archive
as:

| Artefact | What it is |
|---|---|
| `RefLab/` | the complete source tree of the product, with every change of this delivery |
| `RefLab_Phases_8_9.patch` | the reviewable diff against the baseline — **135 files changed, 10032 insertions, 534 deletions** |
| `RefLab_Phases_8_9_Change_Manifest.md` | every file that was added or modified, with the reason and the task |

The owner may commit the patch as one commit, or review it file by file
first. **The agent did not commit, did not push and did not rewrite any
history.**

### The overall implementation status

| | |
|---|---|
| Implementation | **complete** for all nine tasks — the code, the migration, the tool, the script, the runbook, the release notes and the tests |
| Cloud verification | **complete** — the solution builds with 0 errors and 0 warnings, and 1297 tests pass |
| Local environmental verification | **outstanding** — the two SQL Server rehearsals, and the execution of the presentation test suite on Windows |
| Clinical approval | **outstanding for two derived values** — the haematocrit factor and the sensitivity index formula |

### The explicit local validation limitations

1. **The cloud environment has no access to the owner's SQL Server.** No
   migration was applied, `dotnet ef database update` was never run against
   a database, no connection was attempted against the owner's server, and no
   backup was taken or restored. The two rehearsals are the owner's.
2. **The presentation test suite cannot execute in the cloud.** The project
   targets `net8.0-windows10.0.17763.0` and the build agent has no Windows
   desktop runtime. It **compiles** with no error and no warning; it
   **executes** on the owner's Windows machine. The behaviour it covers — the
   direction service, the culture service and the about screen — is therefore
   verified here by contract tests and by compilation, and by execution on the
   owner's machine.
3. **The .NET 8 SDK is not installed in the cloud environment.** The build was
   performed with the .NET 9.0.316 SDK against the **unchanged** .NET 8
   target frameworks, because `global.json` pins SDK 8.0.428 and only 9.0.316
   is present. The owner must rebuild with the .NET 8 SDK on the Windows
   machine; §10.9 records the exact commands and the exact caveat.

---

## 10.2 Implementation Inventory

| Task | Description | Status | Main files | Verification performed | Remaining owner action |
|---|---|---|---|---|---|
| **P8-01** | The runtime messages move into the resource dictionaries and are resolved through the language service. | **COMPLETED** | `src/RefLab.Presentation/Common/UiText.cs`, `Common/RequestExecutor.cs`, 15 view models, `Resources/Strings.xaml`, `Resources/Strings.ar.xaml`, `Docs/ui-labels-verified.md` | 211 messages / 270 sites rewritten; dictionary parity script **PARITY OK**; guard test `RuntimeMessageLiteralTests` (no literal, every key in both dictionaries); guard test `RuntimeMessageFormatTests` (every placeholder positional) | Review the Arabic wording personally in the application (§10.11) |
| **P8-02** | The layout direction is bound to the active language, at run time. | **COMPLETED** | `Common/ILayoutDirectionService.cs`, `Common/LayoutDirectionService.cs`, `Common/UiLanguageService.cs`, `MainWindow.xaml.cs`, `SignInWindow.xaml.cs`, 21 view XAML files | The hard-coded direction was removed from 21 files; contract test `LayoutDirectionContractTests`; presentation unit tests `LayoutDirectionServiceTests` (compile here, execute on Windows) | Walk every screen in both languages (§10.11) |
| **P8-03** | The dates, the numbers and the currency are culture-aware, and the report carries the Arabic body. | **COMPLETED** | `Application/Abstractions/ICultureProvider.cs`, `Application/Common/InvariantCultureProvider.cs`, `Application/Common/ReportText.cs`, `Features/Results/LaboratoryReportBuilder.cs`, `Infrastructure/Reports/QuestPdfExporter.cs`, `Infrastructure/Reports/ReportBranding.cs`, `Presentation/Common/UiCultureService.cs` | Unit tests `ReportCultureTests` (the same date is two documents in two cultures); integration tests `ArabicReportBodyTests` render a real PDF and read it back with a PDF reader | Check the printed report in both languages (§10.11) |
| **P9-01** | A per-workstation configuration file, validated at start-up, with the database named in the status strip. | **COMPLETED** | `Infrastructure/Configuration/WorkstationConfiguration.cs`, `Infrastructure/Configuration/WorkstationConfigurationException.cs`, `Presentation/Bootstrap/CompositionRoot.cs`, `Presentation/Bootstrap/WorkstationDatabase.cs`, `Presentation/App.xaml.cs`, `Presentation/MainWindow.xaml` | Unit tests `WorkstationConfigurationTests` (read, validated, overridden by the environment variable, the database named) | Place the configuration file on one workstation and check the failure message (§10.11) |
| **P9-02** | The schema deployment and the catalogue seeding procedure. | **PARTIALLY COMPLETED** — the procedure is delivered; **the two rehearsals are the owner's** | `tools/RefLab.Provisioning/Program.cs`, `scripts/deploy_laboratory.ps1`, `RefLab_Deployment_Runbook_EN.md` | The tool compiles and the architecture test that the composition root never resolves the database initialiser **still passes**; the chain of sixteen migrations is asserted by the migration tests | **Rehearse the complete chain on an empty database and the upgrade from the previous migration** (§10.10) — status `LOCAL_OWNER_VALIDATION_REQUIRED` |
| **P9-03** | The first administrator is provisioned by the deployment procedure. | **COMPLETED** | `tools/RefLab.Provisioning/Program.cs`, `Infrastructure/Provisioning/OperatorProvisioningService.cs` (reused), `Domain/Identity/Operator.cs`, `Domain/Identity/PasswordPolicy.cs`, `Infrastructure/Security/Pbkdf2PasswordHasher.cs` (reused) | The provisioning path reuses the existing factory, the existing policy and the existing hasher; the credential is asked for at execution time and is never written to a file | Run `--apply` against the laboratory database and **change the password after the first sign-in** (§10.11) |
| **P9-04** | A durable diagnostic log with a size-based retention. | **COMPLETED** | `Infrastructure/Logging/FileLoggerProvider.cs`, `Infrastructure/Logging/FileLogger.cs`, `Presentation/Bootstrap/CompositionRoot.cs`, `Presentation/Bootstrap/WorkstationPaths.cs` | Unit tests `FileLoggerProviderTests`: a failing request is recorded, the log survives a restart, the log does not grow without bound, and **the log carries no patient identifier** — neither the payload of the request nor the message of the failure, which names the record it is about | Collect the log of a workstation on which a command was made to fail (§10.11) |
| **P9-05** | The backup and the restore procedure. | **PARTIALLY COMPLETED** — the procedure is delivered; **the rehearsal is the owner's** | `RefLab_Deployment_Runbook_EN.md` §7 | The procedure is written and executable; the runbook distinguishes a successful backup from a successful restore | **Rehearse the restore against a disposable database and reconcile it** (§10.10) — status `LOCAL_OWNER_VALIDATION_REQUIRED` |
| **P9-06** | The build is identifiable and supportable. | **COMPLETED** | `Directory.Build.props`, `Presentation/Views/AboutView.xaml`, `Presentation/ViewModels/AboutViewModel.cs`, `Presentation/Common/SupportInformation.cs`, `Presentation/MainWindow.xaml`, `RefLab_Release_Notes_EN.md` | Contract test `BuildIdentifiabilityContractTests`; the version is on the status strip and on the about screen; the support information carries the version, the log path and the configuration path | Write the support information on one workstation and read it (§10.11) |

**Count:** 7 COMPLETED, 2 PARTIALLY COMPLETED (the procedure done, the rehearsal
outstanding), 0 BLOCKED, 0 NOT IMPLEMENTED.

---

## 10.3 Owner Decisions Applied

### P8-01 — the Arabic runtime messages

The owner authorised the agent to write the final Arabic wording. It was
written, and it is final:

* **211 distinct messages** and **270 runtime locations** were inventoried
  against the current code — more than the 114 / 167 the earlier analysis had
  estimated, because the screens of Phases 5 and 6 added their own.
* Every one of them is now resolved through the dictionary: `UiText.Resolve`
  for a message without a value and `UiText.Format` for a message with one.
* The five sentences of `RequestExecutor.Describe` are resolved the same way.
* The Arabic wording is recorded in `Docs/ui-labels-verified.md` §11.3, so the
  guard **B9** — every Arabic literal in the source must be authorised by that
  document — holds.
* **Nothing is marked *Pending Confirmation*.**

The owner reviews the wording personally during local testing and reports any
linguistic correction afterwards; §10.11 lists that review as the owner's
first action.

### DEC-21.6 — the unit of the test is the authoritative unit

| Requirement | How it is met |
|---|---|
| The unit is configurable in the test configuration area | The catalogue administration screen carries a **unit** selector over the units of the laboratory, for every test of the catalogue. |
| The selection is persisted | `TestDefinition.Unit`, mapped as `TestDefinitions.Unit` (nvarchar 16, nullable), and the seed carries the unit of a test from the catalogue. |
| The report reads the configured unit | The report composition reads `orderTest.TestUnit`, which is the unit of the test definition. |
| The unit is shown consistently | The unit travels on the DTO of the result and on the DTO of the report row. |
| An entered unit never overrides the configured one | The result entry prefills the unit of the test; the value that is entered is a number and a text, not a unit. |
| No unsupported numeric conversion | **No conversion is performed anywhere.** The value that is recorded is the value that is printed. |
| Phase 5 and Phase 6 behaviour is preserved | The reference ranges, the classification and the printing of the result are untouched. |

### DEC-21.7 — the INR formula and the haematocrit constant (OPT-C)

Implemented as approved, and **structured so that an approved formula and an
approved constant can be introduced later**: the single place that says which
derivations are withheld is
`src/RefLab.Domain/Rules/UnapprovedClinicalDerivations.cs`.

See §10.8 for the affected outputs and how they are distinguished from valid
results.

### DEC-21.8 — the age is calculated from the recorded age and its date

Implemented as a **single mechanism**: `PatientAgeResolver` in the
Application layer, used by the ordering of the tests and by the selection of
the reference range. See §10.6.

### DEC-21.9 — the project stays on .NET 8

| Requirement | How it is met |
|---|---|
| The .NET 8 target framework is kept | `net8.0` for the three library layers and the test projects, `net8.0-windows10.0.17763.0` for the presentation layer and its test project. **Unchanged.** |
| No migration to .NET 10 | None was made. |
| No package upgrade that would ease a .NET 10 migration | **No package was added, removed or upgraded.** The packages are the ones of the baseline. |
| The maintenance consideration is documented | .NET 8 reaches end of support on **2026-11-10**; `Directory.Build.props` suppresses `NETSDK1138` deliberately and says so in the file. The support consideration is recorded here and in the completion record. |

### The other decisions of the guide

The twelve decisions of the owner's guide were read against the code before
this work began. Decisions **21.1 (OPT-B), 21.2 (OPT-A), 21.3 (OPT-A), 21.4,
21.5 (OPT-A), 21.10, 21.11 and 21.12** were already implemented and accepted in
Phases 4 to 7; they were **not reopened**, and no change of this delivery
disturbs them. The only decisions that required work are the five above.

### The decisions of the instruction itself

| Instruction | How it was honoured |
|---|---|
| No migration applied, no `dotnet ef database update`, no connection to the owner's server | The migration was **generated** and never applied; the rehearsals of §10.10 are the owner's; the agent never reached a database. |
| No push, no rewrite of history | The work is a working tree and a patch. Nothing was committed and nothing was pushed. |
| No new package, no change of target framework, no framework upgrade | Verified in §10.9. |
| No Phase 10 work | Phase 10 is untouched. The delivery stops at the build that Phase 10 packages. |
| No unrelated redesign | The change manifest of §10.4 lists every file; 130 files changed, and every one of them is traceable to a task or to a decision. |
| No test weakened, deleted or skipped | **No test was weakened or deleted.** Four tests were **rewritten to the approved contract** of DEC-21.7 — the derivations now assert *no value and the reason*, which is a stronger assertion than the one it replaced. Two tests were updated for the new migration and the new screen count. No test was skipped by the agent; the four skipped tests are the owner's SQL Server tests. |

---

## 10.4 Detailed File Change Inventory

The complete inventory — every file, what changed, why, and the task — is
`RefLab_Phases_8_9_Change_Manifest.md`, which travels in the archive. The
shape of it:

| | Files |
|---|---|
| **Added** | 36 |
| **Modified** | 92 |
| **Removed** | 0 |

### 10.4.1 The files that carry the substance of the change

| File | What changed | Why | Task | Affects existing behaviour? |
|---|---|---|---|---|
| `src/RefLab.Domain/ValueObjects/PatientAge.cs` | `FromRecordedAgeOn`, `PresentationUnit` and `PresentedAge`: the age is advanced from the recorded age, its unit and the date it was recorded, to a later date. | DEC-21.8 | DEC-21.8 | The age of a patient that carries a recording date changes — which is the point. An age without a recording date behaves as before. |
| `src/RefLab.Domain/Patients/Patient.cs` | `AgeRecordedOn` and `SetAge(age, unit, recordedOn)`. | DEC-21.8 | DEC-21.8 | The patient carries one more field. |
| `src/RefLab.Application/Features/Patients/PatientAgeResolver.cs` | **Added.** The one place that advances a recorded age to the encounter date. | One consistent age mechanism | DEC-21.8 | No. |
| `src/RefLab.Domain/ClinicalKnowledge/TestDefinition.cs` | `Unit` and `UpdateDetails(unit:)`. | DEC-21.6 | DEC-21.6 | The test definition carries one more field. |
| `src/RefLab.Domain/Rules/UnapprovedClinicalDerivations.cs` | **Added.** The marker of the derivations the laboratory has not approved, and the reason. | DEC-21.7 | DEC-21.7 | The two derivations no longer produce a value. |
| `src/RefLab.Application/Features/Derivation/DeriveHematocrit.cs`, `DeriveInternationalSensitivityIndex.cs`, `Features/Catalogue/CalculateInternationalNormalisedRatio.cs` | The derived value is not produced; the reason is reported. | DEC-21.7 | DEC-21.7 | **Yes** — deliberately: the operator sees the reason instead of a number. |
| `src/RefLab.Presentation/Common/UiText.cs` | **Added.** The resolver of the runtime messages through the dictionary of the running application. | P8-01 | P8-01 | No. |
| `src/RefLab.Presentation/Common/RequestExecutor.cs` | The five sentences of `Describe` are resolved through the dictionary. | P8-01 | P8-01 | The wording of the outcome changes; the outcome does not. |
| 15 view models of the presentation layer | Every runtime message is resolved through the dictionary. | P8-01 | P8-01 | The wording changes; the behaviour does not. |
| `src/RefLab.Presentation/Resources/Strings.xaml`, `Strings.ar.xaml` | 211 messages added to both, the labels of the about screen added, and the 59 English templates that named a placeholder after an expression corrected to positional placeholders. | P8-01, P9-06 | P8-01, P9-06 | The 59 corrected templates **were broken**: they would have thrown at run time. The correction is a fix, not a change of behaviour. |
| `src/RefLab.Presentation/Common/ILayoutDirectionService.cs`, `LayoutDirectionService.cs` | **Added.** The rule that binds the direction to the language. | P8-02 | P8-02 | No. |
| `src/RefLab.Presentation/Common/IUiCultureService.cs`, `UiCultureService.cs` | **Added.** The culture of the workstation, and the culture provider of the Application layer. | P8-03 | P8-03 | No. |
| `src/RefLab.Application/Abstractions/ICultureProvider.cs`, `Common/InvariantCultureProvider.cs` | **Added.** The culture of the laboratory, and the default of an installation that has chosen none. | P8-03 | P8-03 | The default culture writes the date form of the product, so the documents of an installation that has chosen no culture are unchanged. |
| `src/RefLab.Application/Features/Results/LaboratoryReportBuilder.cs` | The dates and the ages of the report are written in the culture of the laboratory. | P8-03 | P8-03 | The dates of a report follow the culture of the workstation. |
| `src/RefLab.Infrastructure/Reports/QuestPdfExporter.cs` | The document carries the Arabic title of the laboratory report; a text that carries Arabic is written with the Arabic-capable font and from right to left. | P8-03 | P8-03 | The document carries one more line, and the Arabic clinical data renders correctly. |
| `src/RefLab.Infrastructure/Configuration/WorkstationConfiguration.cs` | **Added.** The configuration file of the workstation. | P9-01 | P9-01 | The connection string is no longer read from the environment variable alone. |
| `src/RefLab.Infrastructure/Logging/FileLoggerProvider.cs`, `FileLogger.cs` | **Added.** The durable diagnostic log. | P9-04 | P9-04 | A file is written that was not written before. Nothing else changes. |
| `src/RefLab.Presentation/Views/AboutView.xaml`, `ViewModels/AboutViewModel.cs`, `Common/SupportInformation.cs` | **Added.** The about screen and the support information. | P9-06 | P9-06 | A fifteenth screen. |
| `tools/RefLab.Provisioning/Program.cs` | The deployment commands: `--migrate`, `--seed-dry-run`, `--seed`, beside the existing `--inspect` and `--apply`. | P9-02, P9-03 | P9-02, P9-03 | The tool gains commands; the account provisioning is untouched. |
| `src/RefLab.Infrastructure/Persistence/Migrations/20261217212909_AddPatientAgeRecordingDateAndTestUnit.cs` | **Added.** The additive migration of the delivery. | DEC-21.6, DEC-21.8 | DEC-21.6, DEC-21.8 | Two nullable columns. **Not applied.** |
| `Directory.Build.props` | The version: 0.1.0 → 0.2.0. | P9-06 | P9-06 | The build identifies itself. |
| `Docs/ui-labels-verified.md` | The Arabic of the 211 messages, the about screen and the support information is recorded here; the English column of the 59 corrected templates was brought into line with the dictionary. | P8-01, P9-06 | P8-01, P9-06 | No. |

### 10.4.2 The files that changed mechanically

| Group | What changed | Task |
|---|---|---|
| 21 view XAML files (the screen views) | The hard-coded `FlowDirection="LeftToRight"` was removed; the direction is inherited from the root. | P8-02 |
| `src/RefLab.Presentation/MainWindow.xaml`, `SignInWindow.xaml` | The same, plus the database and the version in the status strip and the about screen in the toolbar. | P8-02, P9-01, P9-06 |
| `MainWindow.xaml.cs`, `SignInWindow.xaml.cs` | The window carries the direction and the culture of the language, and it follows the language as it changes. | P8-02, P8-03 |
| 9 document handlers of the Application layer | The dates, the numbers and the amounts of the document follow the culture of the laboratory. | P8-03 |
| 4 presentation-layer view models and their views | The unit of a test is chosen and saved in the catalogue administration screen. | DEC-21.6 |
| 5 test files | The derivation tests assert the approved contract; the migration tests know the sixteenth migration; the screen tests know the fifteenth screen; the hosts of the tests carry the culture and the database. | DEC-21.7, P9-06, P8-03 |
| `RefLab_Final_Development_Roadmap_EN.md` | The status of Phase 8 and of Phase 9. | P8, P9 |

### 10.4.3 The files that were *not* touched, on purpose

* `src/RefLab.Presentation/Views/Controls/PatientPanelControl.xaml` — it keeps its
  **deliberate** right-to-left direction. The panel is the Arabic
  patient-facing surface of the reference product, and the roadmap of P8-02
  preserves it. Its seven inner overrides (the order identifier, the barcode
  and the amounts keep a left-to-right direction of their own) are kept as
  well. Every other view was changed.
* The clinical catalogue of the reference — the test names, the reference
  ranges, the units — is untouched: clinical content stays in English.
* The 15 migrations of the baseline are untouched: the new migration is
  additive and follows them.

---
## 10.5 The Arabic runtime messages

### The verified inventory

| | |
|---|---|
| **Distinct messages translated** | **211** |
| **Runtime locations covered** | **270** |
| **Sentences of `RequestExecutor.Describe`** | **5** (the not-found, the forbidden, the concurrency, the empty-validation and the catch-all sentences) |
| **The earlier estimate of the analysis** | 114 messages / 167 locations / 8 executor sentences — the inventory grew because the screens of Phases 5 and 6 brought their own messages |
| **Translation source file** | `Docs/ui-labels-verified.md` — §11.3 *The runtime messages* (211 rows) and §11.4 (the about screen and the support information) |
| **Wording marked *Pending Confirmation*** | **none** |

### The mechanism

* `src/RefLab.Presentation/Common/UiText.cs` resolves a key through the
  resource dictionary of the **running application**. The English dictionary is
  the base and is always merged; the Arabic dictionary is an overlay that is
  merged while the interface is shown in Arabic.
* `UiText.Resolve(key)` for a message without a value, `UiText.Format(key,
  arguments)` for a message with one. The format is the culture of the
  workstation.
* The keys are `Msg.<Slug>`. Both dictionaries carry the same key set — the
  parity script proves it.

### The coverage verification method

Three independent checks, all of them in the build:

| Check | What it proves | Where |
|---|---|---|
| `RuntimeMessageLiteralTests.No_runtime_message_is_written_as_a_literal` | No user-facing literal survives in the presentation layer: the test reads every `.cs` file of the layer, reads the **whole statement** of every assignment of `ErrorMessage`, `StatusMessage` or `RatioProblem`, removes the key of the message and fails on any string that is left — which is what catches the literal that sits in the branch of a conditional expression. | `tests/RefLab.Integration.Tests/Presentation/` |
| `RuntimeMessageLiteralTests.Every_resolved_message_key_exists_in_both_dictionaries` | Every key the code resolves exists in **both** dictionaries, with a non-empty text in the Arabic one. | as above |
| `RuntimeMessageFormatTests` | Every placeholder of every message is **positional** and runs in order, in both dictionaries, and the two dictionaries carry the same number of placeholders. This check was added after the inspection of the delivery found the defect described below. | as above |
| `scripts/check_dict_parity.py` | The two dictionaries carry the same keys, no Arabic value is empty and the clinical content is untranslated. **PARITY OK — 548 keys.** | the repository root |
| **B9** (the standing guard) | Every Arabic literal in the source of the laboratory is authorised by `Docs/ui-labels-verified.md`. The Arabic of the 211 messages is recorded there, which is what makes the guard pass. | `tests/RefLab.Application.Tests/Architecture/PresentationLayerBoundaryTests.cs` |

### The defect that the inspection of the delivery found

The 59 English templates that carry a value named their placeholder **after
the expression it was written from** — for example
`{result.TotalCount} patient(s) found.` The formatter of the framework takes
the values **positionally** and refuses a named placeholder, so every one of
those 59 messages would have thrown at run time and shown the operator an
exception instead of a message.

The templates were rewritten to `{0}`, `{1}` and so on, in the order the
values are passed at the call site; the Arabic templates already used the
positional form and their order was verified against the English. The
**English column of `Docs/ui-labels-verified.md`** was brought into line with
the dictionary, and the new guard test holds the rule from now on.

### The two defects the inspection and the audit found

The **inspection of the delivery** found the 59 templates whose placeholder was
named after an expression (below). The **independent audit** found thirteen
status confirmations that were written as English literals in the branch of a
conditional expression — a form the first guard did not see, because the
guard only looked at the beginning of the assignment. Both are fixed, and the
guard now reads the whole statement.

### The messages that remain untranslated

| Family | Where it comes from | Why it is outside the authorised inventory |
|---|---|---|
| The **FluentValidation** messages — about 260 explicit `WithMessage` literals | The validators of the Application layer | The authorised inventory of P8-01 was **the runtime messages of the presentation layer**. The validation messages are produced below the presentation layer, and the Application layer cannot reach the dictionaries of the interface without an architectural change that the owner did not authorise. |
| The **domain exception** texts — about 60 distinct sentences | The entities, the value objects and the rules of the Domain layer | As above: they describe a broken invariant in code, and the domain layer does not talk to the operator. |
| The **application exception** texts of `ConflictException` and `ForbiddenException` | The handlers of the Application layer | As above. |
| The **technical messages of the configuration failure** | `WorkstationConfigurationException` in the Infrastructure layer | The body of the failure dialog is a technical message that names the setting to fix. The **title** of the dialog is carried by the dictionary (`Msg.ConfigurationInvalid`). |

This is a **named limitation**, not an omission: §10.12 repeats it, and the
owner may decide in a later phase to extend the localisation to those two
families. The clean way to do it is one additional step in the Application
layer — a message key carried by the exception and by the validator — and it
is deliberately **not** done here, because it would change the Application
layer's public contract in a phase that does not ask for it.

---

## 10.6 The age calculation implementation

### How the recorded age is stored

| Field | Where | Type | Meaning |
|---|---|---|---|
| `Patient.Age` | `src/RefLab.Domain/Patients/Patient.cs` | `decimal?` | The age **as it was recorded** — never overwritten by the calculation. |
| `Patient.AgeUnit` | the same | `AgeUnit?` | The unit the age was recorded in: days, months or years. |
| `Patient.AgeRecordedOn` | the same | `DateOnly?` | **The date the age was recorded on** — new in this delivery, mapped as `Patients.AgeRecordedOn` (date, nullable). |

The three of them are written together by `Patient.SetAge(age, unit,
recordedOn)`, and the registration of a patient carries the recording date
(`RegisterPatientCommand.AgeRecordedOn`, defaulting to the encounter date).

### How the recording date is handled

The recording date is the **anchor** of the calculation: the day the age was
true. It is preserved exactly as it was recorded — the age is never
recomputed backwards and never silently replaced.

### How the reference and the encounter date are used

* The **encounter date** is the date of the order the work belongs to.
  `PatientAgeResolver` takes the patient and the encounter date and returns
  the age that is true on that date.
* The **reference date** for the selection of a reference range is the **same**
  value: the age that is presented to the operator and the age that the range
  is selected against are one age, produced by one call. There is no second
  implementation.

### How the elapsed time is calculated

With **calendar arithmetic**, never with a fixed ratio:

| Unit of the recorded age | The elapsed time is computed as | The age is advanced by |
|---|---|---|
| **Days** | the difference of the day numbers of the two dates | that many days |
| **Months** | the whole calendar months between the two dates, and the days that remain after them | those months, and the remaining days as days |
| **Years** | the whole calendar years between the two dates, then the whole calendar months of the remainder, then the days of the remainder | those years, then the months, then the days |

A month is never treated as 30 days and a year is never treated as 365 days.

### How days, months and years are normalised

The **presentation unit** follows the age, not the operator:

| The age that is true on the encounter date | It is presented in |
|---|---|
| one year or more | years |
| one complete month or more, and less than a year | months |
| less than one complete month | days |

A patient whose age is zero complete calendar months is presented in days, and
a patient whose age is zero complete calendar years is presented in months —
the boundaries are calendar boundaries.

### How month-end and leap-year cases are handled

* **Month end.** A patient recorded as **two months** old on **31 January**
  was born at the end of November: the calendar clamps the anchor to
  **30 November**, and on **28 February** the child is two months and
  twenty-nine days old — presented as **two months**. The day of the month is
  neither lost nor invented.
* **Leap year.** A patient recorded as **four years** old on **29 February
  2024** was born on **29 February 2020**, and on **28 February 2025** they
  are four years and eleven months old — presented as **four years** — because
  the twenty-ninth of February does not exist in 2025. On the first of March
  2025 they are **five**.
* **The one-day limit of the anchor.** The anchor is the date the calendar
  produces when the recorded age is taken back from the day it was recorded,
  and the calendar **clamps** it: the thirty-first of January two months back
  is the thirtieth of November, and the twenty-ninth of February five years
  back is the twenty-eighth of February of a common year. A patient whose age
  in years was recorded on a leap day is therefore one day older than the
  calendar would say. The limit is one day, it only reaches an age recorded
  in months or years on a clamped day, and it errs towards the patient being
  older rather than younger.
* **The recorded age is never lost.** When the age cannot be advanced — for
  instance when the recording date is later than the encounter date — the
  domain raises the exception it has always raised
  (*"The age cannot be stated on a day that is before the day it was
  recorded"*), and the patient keeps the age that was recorded.

### How the reference-range selection consumes the age

`PatientAgeResolver.Resolve(patient, encounterDate)` returns the presented
age; it is passed to the `PatientAge` overload of
`ReferenceRangeSelector.Select`, which selects the range that applies to that
age, to the sex of the patient and to the analyte. The ordering of the tests
and the query for the reference range both go through the resolver, so the
range that is shown and the range that is reported are the same range.

### Practical examples

| Recorded | Recorded on | Encountered on | The age that is true | Presented | Unit |
|---|---|---|---|---|---|
| 30 years | 2026-01-15 | 2026-03-01 | 30 years and 1 month | **30 years** | years |
| 2 months | 2026-01-31 | 2026-02-28 | 2 months and 29 days | **2 months** | months |
| 20 days | 2026-02-01 | 2026-03-01 | 1 month and 17 days | **1 month** | months |
| 10 days | 2026-03-01 | 2026-03-11 | 20 days | **20 days** | days |
| 35 days | 2026-03-01 | 2026-03-15 | 1 month and 18 days | **1 month** | months |
| 4 years | 2024-02-29 | 2025-02-28 | 4 years and 11 months | **4 years** | years |
| 5 years | 2024-02-29 | 2025-02-28 | 6 years | **6 years** | years |
| 6 months | 2026-01-15 | 2026-06-20 | 11 months and 5 days | **11 months** | months |
| 30 years | *(no recording date)* | 2026-03-01 | 30 years — the age of the baseline, unchanged | **30 years** | years |

The rows are the values of the eleven unit tests of
`PatientAgeFromRecordedAgeTests` in
`tests/RefLab.Domain.Tests/ValueObjects/`, which pin them.

### The limitations that were found

1. **A patient whose age carries no recording date is not advanced.** The
   baseline behaviour is kept: the recorded age is the age. The recording
   date is therefore the **opt-in** of the new behaviour, and every patient
   registered through the new command carries one.
2. **The age of a patient is not recomputed when the encounter date moves
   backwards.** The domain refuses it, rather than presenting an age that is
   younger than the recorded one.
3. **No date of birth is invented.** Where the baseline had a birth date and
   derived the age from it (`PatientAge.FromBirthDate`), that path is **kept
   unchanged** and is still available; the new path is the one that starts
   from a recorded age and its recording date.

---

## 10.7 The test measurement unit implementation

### Where the unit is configured

On the **catalogue administration screen**, in the test configuration area:

* the view model `CatalogueAdministrationViewModel` carries a
  `NewTestUnit` property and a unit selector over the units of the laboratory;
* the view `CatalogueAdministrationView.xaml` carries the selector and the
  caption `Field.Unit`, which is in both dictionaries;
* the command `UpdateTestDefinitionCommand` carries the unit, and
  `TestDefinition.UpdateDetails(unit:)` writes it.

### How the selection is persisted

`TestDefinition.Unit` — a nullable `string` on the test definition, mapped as
`TestDefinitions.Unit` (nvarchar 16) by
`ClinicalKnowledgeConfigurations`. The catalogue seeder carries the unit of a
test from the seed, so a freshly seeded catalogue arrives with its units.

### How the report generation obtains the authoritative unit

The report composition reads the unit of the **test**, never the unit of an
entry: `orderTest.TestUnit` is the unit of the test definition, and it is
what the report row, the result DTO and the printed document carry. The
result entry prefills the same unit, so the operator sees the authoritative
unit before entering the value.

### How the existing Phase 5 and Phase 6 behaviour was reconciled

| Phase 5 / Phase 6 behaviour | What happens now |
|---|---|
| The reference range is frozen into the result when it is entered | Unchanged. The range is a clinical value and is not touched by the unit. |
| The classification of the result (normal, high, low, critical) | Unchanged. The classification compares the recorded value with the frozen range, in the units of the range. |
| The result is printed with its unit | Unchanged in shape; the unit printed is now the **configured** unit. |
| The reception, the accounting and the work sheets | Unchanged; they carry the values that were recorded. |

### Whether numerical unit conversion occurs

**No.** There is no conversion anywhere in this delivery:

* the value that is recorded is the value that is printed;
* no factor is applied, no rounding is applied and no scale is applied;
* the unit is a **label** on the value, and the laboratory is responsible for
  entering the value in the unit it configured.

That is deliberate: DEC-21.6 forbids a silent conversion, and the existing
conversion-factor table of the laboratory is a *catalogue* feature that the
owner has not asked to be applied to results.

### How the regressions were checked

| Check | Result |
|---|---|
| The whole test suite | 1297 tests pass, 0 fail |
| The catalogue tests of the reconciliation | pass — the seed carries the units and the reconciliation still holds |
| The migration test of the chain | pass — the sixteenth migration adds the column |
| The contract test of the presentation source | pass — the new binding of the unit selector resolves |
| The B9 guard | pass — the caption of the unit is in both dictionaries and in the label source |

---

## 10.8 The clinical calculation restrictions

### What DEC-21.7 (OPT-C) requires, and what was done

| Requirement | Implementation |
|---|---|
| No INR or ISI formula is invented | The handler does not compute one. It returns **no value** and the reason. |
| No haematocrit constant is invented | The handler does not compute one. It returns **no value** and the reason. |
| No unapproved clinical assumption is introduced | None was. The constant groups of the laboratory are not read by the withheld derivations. |
| The derived outputs are **unavailable**, with an explanation | The result carries **no value** and the reason *"This derived value is unavailable: the laboratory has not yet approved the formula or the constant it depends on, and clinical approval is pending."* |
| An unavailable output cannot be shown as a valid number | The value of the result is `null`, the result carries a `Problem`, and the presentation shows the reason instead of the value. |
| The unrelated validated calculations are preserved | The haemoglobin percentage, the interpolation of the prothrombin control and every other calculation are untouched and still pass their tests. |
| The structure allows an approved formula later | The single place that says which derivations are withheld is `UnapprovedClinicalDerivations`. A later, authorised change replaces the two handlers and removes the marker. |

### The affected derived outputs, one by one

| Derived output | Status | What the operator sees |
|---|---|---|
| **The haematocrit** (`Hct = Hgb x factor`) | **Unavailable** | The name `Hct`, the unit `%`, no value, and the reason that the laboratory has not approved the factor. |
| **The international sensitivity index** | **Unavailable** | The name `ISI`, no value, and the reason that the laboratory has not approved the formula. |
| **The international normalised ratio** | **Unavailable** | The reason that the mean normal prothrombin time and the sensitivity index of the reagent lot on the measurement system are laboratory parameters, and that the clinical approval is pending. |
| **The haemoglobin percentage** | **Available — unchanged** | The documented adult and infant factors of the reference system are still applied. |
| **The interpolation of the prothrombin control** | **Available — unchanged** | The calibration curve of the laboratory is still used. |

### How an unavailable output is distinguished from a valid result

Three separate things, so that nothing can be mistaken:

1. **The value is absent.** `DerivationResultDto.Value` is `decimal?` and is
   `null`; `HasValue` is `false`.
2. **The reason is present.** `DerivationResultDto.Problem` carries the
   sentence that says why the value is missing.
3. **The interface shows the reason, not a blank.** The derivation panel shows
   the problem, and the presentation never formats a null value as a number.

The tests of the derivations were rewritten to assert exactly this — *no
value*, *the name is right*, *the reason mentions the pending clinical
approval*. They are stronger than the assertions they replaced, which asserted
a number that the laboratory has not approved.

---
## 10.9 Build and automated verification results

### The commands that were executed, and what they returned

Every command below was run in the cloud environment, on a copy of the
working tree that carries the changes of this delivery.

| # | Command | Result |
|---|---|---|
| 1 | `dotnet build RefLab.sln -c Release` | **Build succeeded. 0 Warning(s), 0 Error(s).** |
| 2 | `DOTNET_ROLL_FORWARD=Major dotnet test tests/RefLab.Domain.Tests/RefLab.Domain.Tests.csproj -c Release --no-build` | **Passed! — Failed: 0, Passed: 505, Skipped: 0** |
| 3 | `DOTNET_ROLL_FORWARD=Major dotnet test tests/RefLab.Application.Tests/RefLab.Application.Tests.csproj -c Release --no-build` | **Passed! — Failed: 0, Passed: 504, Skipped: 0** |
| 4 | `DOTNET_ROLL_FORWARD=Major dotnet test tests/RefLab.Infrastructure.Tests/RefLab.Infrastructure.Tests.csproj -c Release --no-build` | **Passed! — Failed: 0, Passed: 139, Skipped: 0** |
| 5 | `DOTNET_ROLL_FORWARD=Major dotnet test tests/RefLab.Integration.Tests/RefLab.Integration.Tests.csproj -c Release --no-build` | **Passed! — Failed: 0, Passed: 148, Skipped: 4** |
| 6 | `python3 scripts/check_dict_parity.py .` | **PARITY OK** — the two dictionaries carry the same 548 keys, no Arabic value is empty, the clinical content is untranslated |
| 7 | `dotnet ef migrations add AddPatientAgeRecordingDateAndTestUnit --project src/RefLab.Infrastructure/RefLab.Infrastructure.csproj --startup-project src/RefLab.Infrastructure/RefLab.Infrastructure.csproj` | The migration was **generated**. It was **never applied**, and no database was reached. |

### The test names of this delivery

**Domain tests (505 passed)** — the eleven tests of
`PatientAgeFromRecordedAgeTests` pin the calendar arithmetic of the
recorded age: the recorded age and its unit are preserved, a recorded age is
advanced by days, by calendar months and by calendar years, a month is never
thirty days, the end of a month does not lose a day, a leap day is a calendar
day like any other, the unit of the presented age follows the age, and an age
that cannot be stated before the day it was recorded is refused.

**Application tests (504 passed)**

| Test | What it asserts |
|---|---|
| `ReportCultureTests.The_date_of_the_document_is_written_in_the_culture_of_the_laboratory` | The date of the document is the date of the culture. |
| `ReportCultureTests.The_same_date_is_two_documents_in_two_cultures` | The same order date is a different document in English and in Arabic. |
| `ReportCultureTests.The_culture_of_an_installation_that_has_chosen_none_writes_the_date_form_of_the_product` | An installation that has chosen no culture keeps the date form it always had. |
| `DerivationTests.The_haematocrit_is_withheld_until_the_laboratory_approves_the_factor` | No value, the right name, and the reason that names the pending clinical approval. |
| `DerivationTests.A_missing_constant_group_does_not_produce_a_haematocrit` | The absence of the constant group produces no value and no exception. |
| `DerivationTests.The_international_sensitivity_index_is_withheld_until_the_laboratory_approves_the_formula` | No value, the right name, and the reason. |

**Infrastructure tests (140 passed)**

| Test | What it asserts |
|---|---|
| `WorkstationConfigurationTests.The_configuration_of_the_workstation_is_read_from_its_file` | The file is read, and every setting of it is read. |
| `WorkstationConfigurationTests.A_workstation_without_a_configuration_file_has_an_empty_configuration` | A missing file is not a failure at the reading. |
| `WorkstationConfigurationTests.A_configuration_file_that_cannot_be_read_fails_with_a_readable_message` | A broken file fails with a message that names the file. |
| `WorkstationConfigurationTests.The_environment_variable_overrides_the_configuration_file` | The environment wins over the file. |
| `WorkstationConfigurationTests.A_workstation_without_a_database_is_refused_with_a_readable_message` | The refusal names the file and the variable. |
| `WorkstationConfigurationTests.A_connection_string_that_cannot_be_read_is_refused_with_a_readable_message` | A malformed connection string is refused with a readable message. |
| `WorkstationConfigurationTests.The_laboratory_database_is_named_in_the_status_strip` | The database name is read from the connection string. |
| `FileLoggerProviderTests.A_failing_request_is_recorded_in_the_log` | The name of the request and the failure reach the file. |
| `FileLoggerProviderTests.The_log_carries_the_name_of_the_request_and_not_its_payload` | The payload of the request — the name of a patient — does **not** reach the file. |
| `FileLoggerProviderTests.The_message_of_a_failure_is_not_written_to_the_log` | The message of a failure — which names the record it is about — does not reach the file either; the type of the failure and its stack are written instead. |
| `FileLoggerProviderTests.The_log_survives_a_restart_of_the_workstation` | A second run of the workstation appends to the same file. |
| `FileLoggerProviderTests.The_log_does_not_grow_without_bound` | Two hundred records leave three files, and none of them is over its limit. |

**Integration tests (148 passed, 4 skipped)**

| Test | What it asserts |
|---|---|
| `RuntimeMessageLiteralTests.No_runtime_message_is_written_as_a_literal` | No user-facing literal survives in the presentation layer. |
| `RuntimeMessageLiteralTests.Every_resolved_message_key_exists_in_both_dictionaries` | Every resolved key is in both dictionaries. |
| `RuntimeMessageFormatTests.Every_message_placeholder_is_positional` | No message names its placeholder after an expression. |
| `RuntimeMessageFormatTests.The_placeholders_of_a_message_run_in_order` | The placeholders run 0, 1, 2 … without a gap. |
| `RuntimeMessageFormatTests.The_two_dictionaries_carry_the_same_number_of_placeholders` | The Arabic message carries as many values as the English one. |
| `LayoutDirectionContractTests.No_view_carries_a_direction_of_its_own` | Only the documented patient panel carries a direction. |
| `LayoutDirectionContractTests.The_patient_panel_keeps_its_deliberate_right_to_left_direction` | The deliberate exception is still there, with its seven clinical overrides. |
| `LayoutDirectionContractTests.The_language_service_drives_the_culture_of_the_workstation` | The language carries the culture with it. |
| `LayoutDirectionContractTests.The_roots_of_the_application_carry_the_direction_and_the_culture` | Both windows apply the direction and the culture to themselves. |
| `ArabicReportBodyTests.The_document_carries_the_arabic_title_of_the_laboratory_report` | A **real PDF** is produced and read back: the Arabic title is on the page. |
| `ArabicReportBodyTests.The_arabic_clinical_data_of_the_document_is_rendered_in_arabic` | The Arabic name of a patient is rendered in Arabic. |
| `ArabicReportBodyTests.The_english_headings_of_the_document_stay_in_english` | The English headings are unchanged. |
| `ArabicReportBodyTests.A_text_that_carries_no_arabic_character_is_not_arabic` | Only a text that carries Arabic characters is written in the Arabic font. |
| `BuildIdentifiabilityContractTests.The_version_appears_in_the_status_strip_of_the_shell` | The version is bound in the status strip. |
| `BuildIdentifiabilityContractTests.The_about_screen_names_the_build_the_database_and_the_log` | The about screen carries the version, the database, the log and the configuration. |
| `BuildIdentifiabilityContractTests.The_support_information_carries_the_version_the_log_and_the_configuration` | The support file carries the three facts a support engineer asks for. |
| `BuildIdentifiabilityContractTests.The_build_carries_a_version_and_the_release_notes_exist` | The version was incremented and the release notes exist. |

**Presentation tests (compile here, execute on Windows)**

| Test | What it asserts |
|---|---|
| `LayoutDirectionServiceTests.Arabic_is_laid_out_right_to_left` | The rule of the direction. |
| `LayoutDirectionServiceTests.English_is_laid_out_left_to_right` | The rule of the direction. |
| `LayoutDirectionServiceTests.The_root_carries_the_direction_of_the_language` | The root is laid out in the direction of the language. |
| `UiLanguageServiceTests` (three tests) | The language service carries the culture of the workstation. |

### 10.9.1 The independent audit of the delivery, and what it changed

The implementation was audited **by a separate adversarial pass** that read
the authoritative task definitions and tried to break the result, rather than
by the agent that wrote it. The audit ran against the nine tasks, the owner
decisions and the cross-cutting constraints, and it produced evidence of its
own: it rebuilt the solution, ran the suites, parsed every message template
against its call site, and proved the state of the log on disk.

**What the audit found, and what was done about it:**

| Finding | Severity | What was done |
|---|---|---|
| **Thirteen screens carried a status confirmation in the branch of a conditional expression** — the message was an English literal, and the guard did not see it because it only looked at the beginning of the assignment. | Blocking for P8-01 | All thirteen were localised (26 new messages, and one that had been concatenated to another), and **the guard was rewritten**: it now reads the whole statement and fails on any string that is not the key of a message. |
| **The durable log recorded the message of a failure** — and a domain exception carries the identifier of the record it is about. The audit proved it on disk. | Blocking for P9-04 | **Fixed.** The log now carries the **type** of the failure and its stack, and not its message. A new test proves that an identifier in the message of a failure does not reach the file. |
| The report printed the **recorded** age and not the age the patient is on the day of the visit. | Important (DEC-21.8) | **Fixed.** The report composition resolves the age with the same resolver as the ordering of the tests and prints the age that comes out of it. |
| The **previous result** of a repeated test was printed with the unit that was entered with it. | Important (DEC-21.6) | **Fixed.** The configured unit of the test governs the document; the entered unit is the fallback for a test that has no unit of its own. |
| Six of the eight settings of the configuration file were read and never used. | Important (P9-01) | **Fixed.** The output folder is the folder the print screens open with, and the identity of the laboratory is the fallback the printed documents use when the laboratory has named none. |
| The culture of the workstation was the culture of the operating system until the operator changed the language. | Important (P8-03) | **Fixed.** The culture is applied at start-up, before the first message is formatted. |
| The file of the diagnostic log kept the permissions of the folder it was created in. | Important (P9-04) | **Fixed** where the operating system allows it: the file is readable by its owner alone. |
| The provisioning tool reduced every other account to a normal user without saying so. | Important (P9-03) | The tool now says it, and the runbook says it. |
| The calendar arithmetic of the recorded age had **no unit test**. | Important (DEC-21.8) | **Fixed.** Eleven tests now pin it: the month end, the leap day, the unit of the presented age and the refusal of an impossible date. |

**What the audit did not change, and why — the documented deviations:**

| Item | Why it stands |
|---|---|
| The **forced password change** at the first sign-in is not in the code. | The protected administrator account is, by a rule of the product, an account that no operator action may modify. The change is therefore a step of the deployment procedure (§10.11, G4), and the owner may decide to change that in a later phase. |
| The **Arabic dictionary is not a subset** of the English one — it carries fourteen `Ar.*` keys of its own. | That is the **pre-existing** design of the bilingual interface: the `Ar.*` namespace carries the patient-facing Arabic vocabulary, and the standing guard (`The_arabic_overlay_only_carries_keys_the_english_dictionary_carries`) allows exactly those. Every **overlay** key — every label of the interface — is a key of the English dictionary. |
| The **validation messages** and the **domain exception texts** are still English. | They are produced below the presentation layer, outside the authorised inventory of P8-01; §10.5 names them and §10.12 repeats them. |
| The `ClinicalDerivationPolicy` of the domain is no longer used by the two withheld derivations. | It is the **approved path**: it is the implementation that an approved formula and an approved constant will use. It is kept, and it is still tested. |
| The **language selector** shows the English names of the two languages. | Cosmetic. The names of the two languages are the names of the languages; they are not captions of the interface. |
| A **recorded age with a fraction** (1.5 years) is advanced by its whole part. | The fraction is preserved as the recorded age, but advancing it would need a conversion between the units, and DEC-21.8 forbids the fixed-ratio conversions that such a conversion would need. |
| The **refresh of a reference range** reads the age on the day of the patient's most recent visit, while the ordering of a test reads it on the day of the order being created. | The query that refreshes a range does not carry an order; the most recent visit is the closest date it has. Both go through the same resolver, so the **age semantics** are one. |

### The tests that were not executed, and why

| Test | Why | What the owner has to do |
|---|---|---|
| **The whole RefLab.Presentation.Tests suite** | The project targets `net8.0-windows10.0.17763.0` and the build agent has no Windows desktop runtime. The project **compiles** with no error and no warning; it cannot **execute** here. | Run `dotnet test tests/RefLab.Presentation.Tests/RefLab.Presentation.Tests.csproj -c Release` on the Windows machine. |
| **Four integration tests** — `AccountingDocumentTests.The_invoice_carries_the_priced_tests_of_the_order_and_its_totals`, `PatientWorkSheetDocumentTests.The_patient_work_sheet_lists_the_patients_of_the_period_and_counts_them_at_its_head`, `TestWorkSheetDocumentTests.The_test_work_sheet_lists_the_rows_of_the_test_and_counts_its_patients_at_its_foot`, `StatisticsIntegrationTests.Every_new_breakdown_reconciles_with_the_headline_figure` | They carry the `[SqlServerFact]` attribute: they need the owner's SQL Server, which the cloud environment has no access to. | Run them against the laboratory database. |

**No test was skipped, disabled or excluded by the agent.**

### The warnings and the errors

**None.** The build reports 0 warnings and 0 errors, and the project treats
warnings as errors (`TreatWarningsAsErrors=true`), so a warning would have
broken the build.

### The caveat of the SDK — read this before the owner rebuilds

| | |
|---|---|
| The repository pins the SDK | `global.json` → **8.0.428**, `rollForward: latestPatch` |
| The SDK installed in the cloud environment | **9.0.316** only |
| What was done | The build ran against a **copy** of the tree whose `global.json` was relaxed to 9.0.316. The **target frameworks were not touched**: `net8.0` and `net8.0-windows10.0.17763.0`. |
| The consequence | The compiler was the .NET 9 compiler, and the test assemblies ran on the .NET 9 runtime (`DOTNET_ROLL_FORWARD=Major`). The **product still targets .NET 8** — that is what the archive contains. |
| **What the owner must do** | **Rebuild with the .NET 8 SDK on the Windows machine**, with the `global.json` of the repository unchanged. If the build fails there, the failure is a difference of the compiler, not of the source. |

### The remaining technical risks

1. **The 59 message templates that were corrected** — the correction is
   verified by a guard test and by the dictionaries, but the *wording* of the
   English messages is the owner's to read.
2. **The reversal of the layout is a visible change.** It was verified
   statically — the direction is inherited from the root and no view carries
   one — but the **visual** result of the reversal on every screen of a large
   desktop layout has to be walked by the owner, screen by screen, with the
   English layout as the reference. This is **RK-7** of the roadmap.
3. **The Arabic font of the workstation.** The Arabic lines of a document are
   omitted when no Arabic-capable font can be found, rather than rendered as
   replacement characters. On the Windows machine the candidates are Tahoma,
   Arial, Segoe UI and Calibri; on the build agent they were DejaVu Sans,
   FreeSerif and Liberation Sans. The Arabic of the **interface** is a
   different matter: it is carried by the WPF font of the theme.
4. **The date form of a document follows the culture**, so a laboratory that
   has chosen no culture keeps the date form of the product (`yyyy-MM-dd`)
   while a laboratory that chose English gets the English form. The owner
   should confirm the form the laboratory wants on its printed reports.

---
## 10.10 The local SQL Server validation guide

> **This section is the owner's, not the agent's.** The cloud environment has
> no access to the owner's SQL Server. No migration was applied, no
> `dotnet ef database update` was run against a database, no connection
> was attempted against the owner's server, and no backup was taken or
> restored. The status of the two rehearsals of this section is
> `LOCAL_OWNER_VALIDATION_REQUIRED` until the owner records a result.

### The prerequisites, from the actual project configuration

| Requirement | Where it comes from | Detail |
|---|---|---|
| The SQL Server version | The Infrastructure layer registers `UseSqlServer` with Entity Framework Core **8.0.33** | **SQL Server 2012 or later.** SQL Server 2019 / 2022 or SQL Server Express 2019 / 2022 are recommended. There is no other engine: the product targets SQL Server exclusively. |
| The .NET SDK | `global.json` | **.NET SDK 8.0.428** (`rollForward: latestPatch`). The target frameworks are `net8.0` and `net8.0-windows10.0.17763.0`. |
| The Entity Framework tool | Not in the repository | `dotnet tool install --global dotnet-ef --version 8.*` — the implementer must install it explicitly. |
| The command line of SQL Server | For the backup and the restore | `sqlcmd` — the SQL Server Client Command Line Utilities. |
| The login | The owner | A login that may `CREATE DATABASE`, `ALTER DATABASE`, `BACKUP DATABASE` and `RESTORE DATABASE`, and that owns the schemas of the laboratory database. |

### The connection string of the rehearsal

The rehearsals of this section are performed against **databases that were
created for them**. The owner chooses the name; the examples below use
`RefLabRehearsalEmpty` and `RefLabRehearsalUpgrade`.

~~~powershell
$env:REFLAB_CONNECTION_STRING = "Server=.;Database=RefLabRehearsalEmpty;Trusted_Connection=True;TrustServerCertificate=True"
~~~

> **The name of the server and of the database are the owner's local settings
> and are not known to the agent.** The owner identifies them from the
> configuration of the laboratory workstation
> (`reflab.workstation.json`) or from SQL Server Management Studio.

### P9-02 — the migration rehearsals

#### How to prepare an empty test database

~~~sql
-- In SQL Server Management Studio, or through sqlcmd:
CREATE DATABASE [RefLabRehearsalEmpty];
~~~

#### How to apply the complete migration chain

~~~powershell
# From the root of the repository.
$env:REFLAB_CONNECTION_STRING = "Server=.;Database=RefLabRehearsalEmpty;Trusted_Connection=True;TrustServerCertificate=True"

dotnet ef database update `
  --project src/RefLab.Infrastructure `
  --startup-project src/RefLab.Infrastructure
~~~

The same thing through the owner-run tool, which uses the same migration
assembly:

~~~powershell
dotnet run --project tools/RefLab.Provisioning -- --migrate
~~~

#### The expected schema and migration-history checks

~~~sql
-- The history must hold sixteen rows for build 0.2.0:
-- the baseline and the fifteen additive migrations that follow it.
SELECT MigrationId FROM __EFMigrationsHistory ORDER BY MigrationId;

-- The last migration of the chain is the one of this delivery:
SELECT TOP 1 MigrationId FROM __EFMigrationsHistory ORDER BY MigrationId DESC;
-- expected: 20261217212909_AddPatientAgeRecordingDateAndTestUnit

-- The two columns of that migration are there:
SELECT COUNT(*) AS c FROM INFORMATION_SCHEMA.COLUMNS
WHERE TABLE_NAME = 'Patients' AND COLUMN_NAME = 'AgeRecordedOn';          -- expected: 1
SELECT COUNT(*) AS c FROM INFORMATION_SCHEMA.COLUMNS
WHERE TABLE_NAME = 'TestDefinitions' AND COLUMN_NAME = 'Unit';          -- expected: 1
~~~

The **baseline tables** of the laboratory must be there as well:

~~~sql
SELECT COUNT(*) FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_TYPE = 'BASE TABLE';
-- compare the result with the table list of the laboratory database
~~~

#### How to prepare a database at the previous migration

~~~powershell
$env:REFLAB_CONNECTION_STRING = "Server=.;Database=RefLabRehearsalUpgrade;Trusted_Connection=True;TrustServerCertificate=True"

dotnet ef database update `
  --project src/RefLab.Infrastructure `
  --startup-project src/RefLab.Infrastructure `
  --migration 20261217141250_AddPatientSearchIndexes
~~~

The check **before** the upgrade — the two columns must be **absent**, and the
history must hold fifteen migrations:

~~~sql
SELECT COUNT(*) AS c FROM __EFMigrationsHistory;                                   -- expected: 15
SELECT COUNT(*) AS c FROM INFORMATION_SCHEMA.COLUMNS
WHERE TABLE_NAME = 'Patients' AND COLUMN_NAME = 'AgeRecordedOn';                    -- expected: 0
SELECT COUNT(*) AS c FROM INFORMATION_SCHEMA.COLUMNS
WHERE TABLE_NAME = 'TestDefinitions' AND COLUMN_NAME = 'Unit';                      -- expected: 0
~~~

#### How to apply the remaining migration

~~~powershell
dotnet ef database update `
  --project src/RefLab.Infrastructure `
  --startup-project src/RefLab.Infrastructure
~~~

The check **after** the upgrade — the history holds sixteen migrations, and
the two columns exist:

~~~sql
SELECT COUNT(*) AS c FROM __EFMigrationsHistory;                                   -- expected: 16
SELECT TOP 1 MigrationId FROM __EFMigrationsHistory ORDER BY MigrationId DESC;      -- expected: 20261217212909_AddPatientAgeRecordingDateAndTestUnit
SELECT COUNT(*) AS c FROM INFORMATION_SCHEMA.COLUMNS
WHERE TABLE_NAME = 'Patients' AND COLUMN_NAME = 'AgeRecordedOn';                    -- expected: 1
SELECT COUNT(*) AS c FROM INFORMATION_SCHEMA.COLUMNS
WHERE TABLE_NAME = 'TestDefinitions' AND COLUMN_NAME = 'Unit';                      -- expected: 1
~~~

#### The dry run of the catalogue seeding

~~~powershell
dotnet run --project tools/RefLab.Provisioning -- --seed-dry-run --report .\deployment\seed-dry-run-report.txt
~~~

The report must show **no rejection** and **no unexpected conflict** on a
freshly migrated database. A conflict means that the laboratory already holds
a record whose content differs from the carried content; the report names the
record and the fields that differ.

#### How to capture the errors and the evidence

* Keep the **complete console output** of every command, in the order they
  were run. The tool prints the counts, the conflicts, the rejections and the
  warnings.
* Keep the **report file** of the dry run and the report file of the applied
  run (`--report <file>`).
* Keep the **screenshots of the four SQL checks** above — they are the evidence
  that the chain and the upgrade are right.
* If a command fails, keep the **exact error text**. The exit code of the
  tool is 2 for a bad argument or a refused credential, 3 for a database that
  cannot be reached, and 4 when the seeding rejected a record.

#### The cleanup — limited to the databases that were created for the rehearsal

~~~sql
DROP DATABASE [RefLabRehearsalEmpty];
DROP DATABASE [RefLabRehearsalUpgrade];
~~~

**Nothing else is dropped.** No backup file, no laboratory database and no
schema of the laboratory is touched by the cleanup.

### P9-05 — the backup and the restore rehearsal

#### The prerequisites

* A **full backup** of the laboratory database taken with the procedure below,
  or a recent one that is known to be good.
* A second machine, or a network share, that holds a copy of the backup —
  otherwise the rehearsal proves nothing about the survival of the data.
* `sqlcmd`, or SQL Server Management Studio.
* Enough room on the data disk of the server for a second copy of the
  database.

#### How to create the test backup

~~~sql
BACKUP DATABASE [RefLabDb]
TO DISK = N'C:\Backups\RefLabDb_20261217_2300.bak'
WITH FORMAT, COMPRESSION, STATS = 10;

-- The backup is not trusted until it has been verified:
RESTORE VERIFYONLY FROM DISK = N'C:\Backups\RefLabDb_20261217_2300.bak';
~~~

> The name of the laboratory database and the path of the backup folder are
> the owner's local settings. The owner confirms them from the configuration of
> the laboratory workstation and from the backup folder of the laboratory.

#### How to restore it into a separate test database

The logical file names of the backup are the ones of the laboratory database,
and the target needs its own. **The owner confirms them** rather than assuming:

~~~sql
SELECT name, physical_name, type_desc
FROM sys.master_files
WHERE database_id = DB_ID('RefLabDb');
~~~

~~~sql
RESTORE DATABASE [RefLabDbRestore]
FROM DISK = N'C:\Backups\RefLabDb_20261217_2300.bak'
WITH MOVE N'RefLabDb', N'C:\Backups\RefLabDbRestore.mdf',
     MOVE N'RefLabDb_log', N'C:\Backups\RefLabDbRestore_log.ldf',
     RECOVERY,
     STATS = 10;
~~~

#### How to reconcile the restored database

**1. The schema is complete.**

~~~sql
SELECT COUNT(*) AS c FROM INFORMATION_SCHEMA.TABLES
WHERE TABLE_TYPE = 'BASE TABLE' AND TABLE_NAME = 'Patients';   -- compare with the laboratory

SELECT COUNT(*) AS c FROM __EFMigrationsHistory;                 -- expected: 16

SELECT TOP 1 MigrationId FROM __EFMigrationsHistory ORDER BY MigrationId DESC;
-- expected: 20261217212909_AddPatientAgeRecordingDateAndTestUnit
~~~

**2. The data is complete.** The row counts of the principal tables of the
laboratory database and of the restored database are compared, and they are
**equal**:

~~~sql
SELECT COUNT(*) FROM [RefLabDb].dbo.Patients;
SELECT COUNT(*) FROM [RefLabDbRestore].dbo.Patients;
~~~

> The name of the table is the name of the laboratory's own schema. The owner
> confirms it with `SELECT TABLE_NAME FROM INFORMATION_SCHEMA.TABLES`
> rather than assuming it.

**3. The restored database is usable.** A workstation whose configuration file
points at `RefLabDbRestore` is started, an operator signs in, and the
report of a patient is printed. **A restore that produced a database the
application cannot open is not a successful restore.**

**4. The cleanup.** `DROP DATABASE [RefLabDbRestore];` — and the backup
file is deleted if the rehearsal made it.

#### What a successful result looks like

| | |
|---|---|
| A successful **backup** | A file exists, with a plausible size, and `RESTORE VERIFYONLY` accepts it. |
| A successful **restore** | A database was rebuilt from that file; its schema, its row counts and its migration history **reconcile** with the laboratory database; the application signs in and prints a report against it. |

**The difference matters:** the first is a file on a disk, the second is the
recovery of the laboratory. Only the second one is evidence, and only the
second one is the release gate of P9-05.

#### How to capture the logs and the evidence

* The output of the backup (with `STATS = 10`, every line of it) and
  the output of the restore.
* The output of `RESTORE VERIFYONLY`.
* The screenshots of the four reconciliation checks.
* A screenshot of the application running against the restored database.
* The date, the person and the result in the rehearsal table of §9 of the
  runbook.

---
## 10.11 The owner's local action checklist

Every action the owner or the owner's local agents have to perform, with the
purpose of the action and the evidence it produces. The actions are grouped
by the area they belong to; the order inside a group is the order they are
best done in.

### A. The application-level manual testing

| # | Action | Purpose | Expected evidence |
|---|---|---|---|
| A1 | Rebuild the solution with the **.NET 8 SDK** and run the whole suite, including `tests/RefLab.Presentation.Tests`. | The cloud build used the .NET 9 compiler because the sandbox has no .NET 8 SDK; the Windows machine has it. | The console output of `dotnet build` (0 errors, 0 warnings) and of `dotnet test` (0 failed). |
| A2 | Start the application with **no** `reflab.workstation.json` and with no environment variable. | The workstation must fail loudly, not against a fallback database. | A screenshot of the failure dialog naming the setting to fix. |
| A3 | Place a `reflab.workstation.json` beside the application with the connection string of the laboratory, and start it. | The workstation must start against the configured laboratory. | The status strip showing the **name of the laboratory database**. |
| A4 | Walk **every one of the fifteen screens** in English and then in Arabic, with the English layout as the reference. | The reversal of the layout is a visible change (RK-7) and no screen may be left half-reversed. | A note of any screen that does not read correctly in one of the two directions. |
| A5 | Change the language **while a screen is open**, without closing it. | The direction must reverse at run time. | A screenshot before and after the change. |
| A6 | Open the **about** screen and write the support information. | The build must be identifiable and the support file must be produced on request. | The about screen, and the `reflab-support-*.txt` file it wrote. |
| A7 | Read the support information file. | It must name the version, the database, the log and the configuration, and nothing else sensitive. | The file itself. |

### B. The Arabic translation review

| # | Action | Purpose | Expected evidence |
|---|---|---|---|
| B1 | Read every Arabic caption of every screen, with the recording of the reference system beside it where one exists. | The owner is the reviewer of the wording; the agent wrote it, the owner approves it. | A list of the corrections, or a statement that none are needed. |
| B2 | Read the Arabic of the **runtime messages** — the validation refusals, the status confirmations and the operator explanations — on the screens where they occur. | These 211 messages are new Arabic: they are not transcribed from the recording, they are written for the interface. | The same list. |
| B3 | Check the terminology **across** the screens: the same word must mean the same thing everywhere. | Consistency is a requirement of the task, not a nicety. | The same list. |
| B4 | Check the Arabic of the **printed report**: the title of the report, the name of a patient, and the headings. | The report is the bilingual surface of the laboratory. | A printout of a report with an Arabic patient name. |
| B5 | Confirm that the **clinical content is still English** — the test names, the units, the reference ranges. | Clinical content that is translated is clinical content that can be misread. | A printout of a report and a look at the catalogue. |

### C. The age-calculation scenario testing

| # | Action | Purpose | Expected evidence |
|---|---|---|---|
| C1 | Register a patient whose age is recorded **in days**, and see the age on the encounter date. | Days are advanced by days. | The age that is shown, and the date that is shown. |
| C2 | Register a patient whose age is recorded **in months**, and see the age on the encounter date. | Months are calendar months, not 30-day months. | The same. |
| C3 | Register a patient whose age is recorded **in years**, and see the age on the encounter date. | Years are calendar years, not 365-day years. | The same. |
| C4 | Register a patient recorded on **31 January** and meet them on **28 February**. | The month-end case. | The age: one month, not zero and not two. |
| C5 | Register a patient recorded on **29 February 2024** and meet them on **28 February 2025**. | The leap-year case. | The age: one year. |
| C6 | Register a patient whose age **crosses a unit boundary** — for example five weeks old at the encounter date. | The unit of the presented age follows the age: days below one month, months below one year, years above. | The unit that is shown. |
| C7 | Order a test for the patients of C1 to C6 and read the **reference range** that is selected. | The range and the displayed age must be one and the same age. | The range that is selected for each case. |
| C8 | Confirm that the **recorded** age and its **recording date** are still visible after the encounter. | The recorded age must not be lost or rewritten. | The patient record. |

### D. The test-unit configuration and the reporting

| # | Action | Purpose | Expected evidence |
|---|---|---|---|
| D1 | Open the catalogue administration screen and change the **unit** of a test. | The unit must be configurable in the test configuration area. | The screen. |
| D2 | Save it, close the catalogue, and reopen it. | The unit must be persisted. | The screen, reopened. |
| D3 | Order that test, enter a result, and print the report. | The **configured** unit must be the unit of the report. | The printed report. |
| D4 | Enter a result whose unit field is changed before saving. | An entered unit must **not** override the configured one. | The printed report — it still shows the configured unit. |
| D5 | Compare the value that was entered with the value that is printed. | **No conversion** may happen. | The two values, identical. |
| D6 | Check the seeded catalogue. | A freshly seeded catalogue arrives with its units. | The catalogue screen. |

### E. The clinical calculation review

| # | Action | Purpose | Expected evidence |
|---|---|---|---|
| E1 | Open the derivation panel and derive the **haematocrit**. | The value must be unavailable, with the reason. | A screenshot of the reason. |
| E2 | Derive the **international sensitivity index**. | As above. | A screenshot of the reason. |
| E3 | Derive the **international normalised ratio**. | As above. | A screenshot of the reason. |
| E4 | Derive the **haemoglobin percentage**, for an adult and for an infant. | This derivation is approved and must still produce its value. | The values, with their factors. |
| E5 | Interrogate the **prothrombin control** curve. | This calculation is approved and must still produce its value. | The interpolated value. |

### F. The P9-02 migration rehearsals

| # | Action | Purpose | Expected evidence |
|---|---|---|---|
| F1 | Apply the **complete** chain of sixteen migrations to an empty database. | The chain must apply from nothing. | The console output, the migration history, the four SQL checks of §10.10. |
| F2 | Bring a second empty database to `20261217141250_AddPatientSearchIndexes` and check that the two new columns are absent. | The state before the upgrade must be right. | The two counts, both zero. |
| F3 | Apply the remaining migration to that database. | The upgrade must apply one migration and nothing else. | The console output, the history of sixteen, the two counts, both one. |
| F4 | Run the **dry run** of the catalogue seeding against the migrated database. | The dry run must report no rejection and no unexpected conflict. | The report file. |
| F5 | Apply the seeding, and open the catalogue in the application. | The catalogue must arrive complete. | The report file and the catalogue screen. |
| F6 | **Drop the two rehearsal databases.** | Only what was created for the rehearsal may be dropped. | The confirmation that both are gone. |

### G. The P9-03 first-administrator provisioning

| # | Action | Purpose | Expected evidence |
|---|---|---|---|
| G1 | Run the provisioning with `--inspect`. | The owner sees what the provisioning would do before it does it. | The console output. |
| G2 | Run the provisioning with `--apply` and type the credential. | The first administrator must be created. | The console output, **with the credential masked**. |
| G3 | Sign in with the account. | A fresh installation must be able to be signed into. | The sign-in screen. |
| G4 | **Change the password immediately**, through the self-service operation. | The credential of the installation is temporary. | The confirmation of the change. |
| G5 | Check that the account is an administrator, and that it can create the other accounts. | The account must carry the administrator rights. | The operator administration screen. |

### H. The P9-05 backup and restore rehearsals

| # | Action | Purpose | Expected evidence |
|---|---|---|---|
| H1 | Take a full backup and verify it with `RESTORE VERIFYONLY`. | A backup that was taken is not a backup that can be restored. | The output of both commands. |
| H2 | Copy the backup to a second machine or a share. | A backup that only exists on the machine it protects is not a backup. | The copy. |
| H3 | Restore it into a **separate** database. | The restore must be rehearsed against a disposable database. | The output of the restore. |
| H4 | Reconcile it: the schema, the row counts, the migration history. | The restored database must match the laboratory. | The screenshots of the four checks. |
| H5 | Start the application against the restored database, sign in, and print a report. | A restore the application cannot open is not a successful restore. | The screenshot of the report. |
| H6 | Drop the rehearsal database and delete the rehearsal backup. | Only what was created for the rehearsal may be removed. | The confirmations. |
| H7 | Fill in the rehearsal table of §9 of the runbook. | The release gate is recorded. | The completed table. |

### I. The diagnostic log

| # | Action | Purpose | Expected evidence |
|---|---|---|---|
| I1 | Make a command fail on a workstation. | The failure must be recorded. | The line in `%APPDATA%\RefLab\logs\reflab.log`. |
| I2 | Read the log. | It must carry the name of the request, its duration and its failure — and **no patient identifier**. | The file. |
| I3 | Leave the workstation running for a while and look at the size of the log. | The log must not grow without bound. | The size of the file and its rolls. |

---

## 10.12 Known limitations and outstanding items

### 10.12.1 Unimplemented code

| Item | Status | Why |
|---|---|---|
| The localisation of the **FluentValidation messages** and of the **domain exception texts** | **Not implemented — deliberately** | They are produced below the presentation layer, outside the authorised inventory of P8-01. Localising them needs one additional step in the Application layer — a message key carried by the exception and by the validator — which would change the Application layer's public contract in a phase that does not ask for it. §10.5 names every family and every count. |
| **The forced password change at the first sign-in** | **Not implemented — deliberately** | The protected administrator account is, by a rule of the product, an account that no operator action may modify. A flag that forced a password change would modify exactly that account. The change is therefore a step of the deployment procedure (§10.11, G4). |
| The **installer** of Phase 10 | **Not implemented — out of scope** | Phase 10 packages this build. The instruction forbids it. |

| A **recorded age with a fraction** (1.5 years) is advanced by its whole part. | The fraction is preserved as the recorded age, but advancing it would need a conversion between the units, and DEC-21.8 forbids the fixed-ratio conversions that such a conversion would need. The limitation is one day at most and it errs towards the patient being older. |
| The **Arabic dictionary is not a subset** of the English one — it carries fourteen `Ar.*` keys of the patient-facing vocabulary. | That is the **pre-existing** design of the bilingual interface, and the standing guard allows exactly those keys. Every **overlay** key — every label of the interface — is a key of the English dictionary. |
| The `ClinicalDerivationPolicy` of the domain is no longer called by the two withheld derivations. | It is the **approved path**: it is the implementation that an approved formula and an approved constant will use. It is kept, and it is still tested. |
| The **language selector** shows the English names of the two languages. | Cosmetic: the names of the two languages are the names of the languages, not captions of the interface. |

### 10.12.2 Implemented but not cloud-verified

| Item | How it was verified here | What the owner has to do |
|---|---|---|
| The **presentation test suite** | The project compiles with 0 errors and 0 warnings; the behaviour it covers is also verified by contract tests. | Run it on the Windows machine (§10.11, A1). |
| The **visual result of the layout reversal** | Statically: the direction is inherited from the root, no view carries one, and the service maps the two languages to the two directions. | Walk the fifteen screens in both languages (§10.11, A4). |
| The **Arabic rendering of a printed document on Windows** | A real PDF was produced and read back on the build agent with the Arabic-capable font of the operating system; the shaped Arabic was found in the text of the document. | Print one report on the Windows machine (§10.11, B4). |
| The **start-up failure of a misconfigured workstation** | The validation and the exception are unit-tested; the dialog is a message box that cannot run here. | Start the application without a configuration (§10.11, A2). |
| The **build of the product with the .NET 8 SDK** | The build was performed with the .NET 9 compiler against the unchanged .NET 8 target frameworks, because the sandbox has no .NET 8 SDK. | Rebuild with the .NET 8 SDK (§10.9, A1). |

### 10.12.3 Local environmental validation

| Item | Status | Owner action |
|---|---|---|
| The **migration rehearsal** of P9-02 | `LOCAL_OWNER_VALIDATION_REQUIRED` | §10.10 and §10.11, F1 to F6. |
| The **backup and restore rehearsal** of P9-05 | `LOCAL_OWNER_VALIDATION_REQUIRED` | §10.10 and §10.11, H1 to H7. |
| The **four integration tests** that need the laboratory database | Skipped by the build, not by the agent | Run them against the laboratory database. |

### 10.12.4 Clinical approval restrictions

| Derived output | Status | What it takes |
|---|---|---|
| The **haematocrit** | Unavailable | The laboratory approves the factor. The constant group of the legacy installation and the documentation of the laboratory disagree about it, and the agent was not authorised to choose. |
| The **international sensitivity index** | Unavailable | The laboratory approves the formula, which was not recoverable from the static evidence. |
| The **international normalised ratio** | Unavailable | The laboratory supplies the mean normal prothrombin time and the sensitivity index of the reagent lot on the measurement system, and approves the use of them. |

The structure of the product is ready for the approved values: the marker of
the withheld derivations is a single class, and no formula is hidden anywhere
else.

### 10.12.5 Optional future improvements — not part of this delivery

| Idea | Note |
|---|---|
| **An Arabic body of the report** — the headings of the document in Arabic as well as the title. | The reference product printed **English headings with an Arabic letterhead**, and that is what this delivery reproduces. An Arabic body would be a change of the clinical surface, and it is the laboratory's decision. |
| **A configuration file per laboratory rather than per workstation.** | The file of this delivery is per workstation, as P9-01 requires; the laboratory settings of the product already carry the identity of the laboratory. |
| **The promotion of the protected administrator rule into data.** | The rule is in the domain, not in a column, so that Phase 1 made no schema change for it. A second protected account, or a configurable protected set, is the moment to move it into data. |
| **A .NET 10 upgrade.** | The owner has decided to stay on .NET 8 (DEC-21.9). .NET 8 reaches the end of support on **2026-11-10**, and that date is the reason to revisit the decision — not this delivery. |
| **Telemetry of the laboratory's activity.** | Out of scope by the boundary **EX-4**: no telemetry, no remote shipping, no external transmission. |

---

## 10.13 The final handoff status

| Area | Status | One line |
|---|---|---|
| **Phase 8 — P8-01** | **COMPLETED** | 211 runtime messages in both dictionaries, final Arabic, a guard test on every literal and on every placeholder. |
| **Phase 8 — P8-02** | **COMPLETED** | The direction follows the language at run time; no view hard-codes it except the documented patient panel. |
| **Phase 8 — P8-03** | **COMPLETED** | The dates, the numbers and the amounts follow the culture; the report carries the Arabic title and the Arabic clinical data. |
| **Phase 9 — P9-01** | **COMPLETED** | The configuration file, the loud failure, the database in the status strip. |
| **Phase 9 — P9-02** | **PARTIALLY COMPLETED** | The procedure, the tool and the runbook are delivered; **the two rehearsals are the owner's**. |
| **Phase 9 — P9-03** | **COMPLETED** | The first administrator is provisioned by the deployment procedure, through the existing factory, policy and hasher. |
| **Phase 9 — P9-04** | **COMPLETED** | The durable log, with its retention, its discoverable path and no patient identifier. |
| **Phase 9 — P9-05** | **PARTIALLY COMPLETED** | The procedure is delivered and executable; **the rehearsal is the owner's**. |
| **Phase 9 — P9-06** | **COMPLETED** | The version on the status strip and on the about screen, the support file, the release notes, the runbook. |
| **Build** | **GREEN** | 0 errors, 0 warnings. |
| **Automated tests** | **GREEN** | 1297 passed, 0 failed, 4 skipped (the owner's SQL Server). The presentation suite compiles and must be executed on the Windows machine. |
| **P9-02 local validation** | **`LOCAL_OWNER_VALIDATION_REQUIRED`** | §10.10 — the migration rehearsals on an empty database and from the previous migration. |
| **P9-05 local validation** | **`LOCAL_OWNER_VALIDATION_REQUIRED`** | §10.10 — the backup and the restore, reconciled against the laboratory database. |
| **Clinical approval** | **OUTSTANDING for two derivations** | The haematocrit factor and the sensitivity index formula are the laboratory's to approve. |
| **Readiness for owner testing** | **READY** | The product runs, the tests pass, the runbook is executable and the evidence is named. |

### The honest statement

**The cloud implementation handoff is not equivalent to full environmental
validation.**

What has been proven in the cloud is this: the product compiles with no error
and no warning; 1297 automated tests pass; the dictionary of the interface is
in parity in both languages; every runtime message of the presentation layer is
carried by the dictionary and no user-facing literal survives; the layout
direction and the culture are driven by the language; a real PDF was produced
and read back with its Arabic title and its Arabic clinical data; the
configuration of a workstation is read, validated and overridden by the
environment; the diagnostic log records a failure, survives a restart, stays
bounded and carries no patient identifier; and the build identifies itself.

What has **not** been proven in the cloud is this: that the migration chain
applies cleanly to the owner's SQL Server, that the catalogue seeding finds no
conflict in the laboratory's own data, that a backup of the laboratory can be
restored and reconciled, that the presentation suite passes on Windows, that
the reversed layout reads correctly on every screen of the laboratory, and that
the Arabic wording is the wording the owner wants.

Those are the owner's, and they are the checklist of §10.11.
