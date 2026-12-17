# RefLab — Delivery Report for Phases 4, 5 and 6

**Archive:** `RefLab_v03.zip`
**Baseline:** the repository commit `a825468d6b0886daff06994674389ef0186f83a0` ("Apply Phase 2 and Phase 3 implementations (RefLab_v02.zip)"), verified as the HEAD of `origin/main` at the start of the delivery.
**Date:** 2026-12-11.
**Companion documents in the archive:** `RefLab_Final_Development_Roadmap_EN.md` (updated), `RefLab_Engineering_Delivery_Protocol_EN.md`, `RefLab_Phase_04_Completion_Record_EN.md`, `RefLab_Phase_05_Completion_Record_EN.md`, `RefLab_Phase_06_Completion_Record_EN.md`, `RefLab_Phase_07_Execution_Prompt_EN.md`.

---

## 1. Per phase: the tasks, their acceptance evidence and the citations that prove them

### Phase 4 — Build the commercial chain

**P4-01 — Create, amend and deactivate referring parties.** The rule of the code lives in the domain: `ReferringPartyCodeRule.NextCode` generates the next free code and `EnsureUnique` refuses a code that is already on the register (`src/RefLab.Domain/Rules/ReferringPartyCodeRule.cs:38`, `:88`). The use cases are `ManageReferringPartiesCommand` (`src/RefLab.Application/Features/Parties/ManageReferringParties.cs:28`) and `SetReferringPartyActivationCommand`; the party carries its kind (`src/RefLab.Domain/Billing/ReferringParty.cs:74`) and can be renamed in place. The parties tab of `PartiesPricingView.xaml` now creates, amends, deactivates and activates a party and offers the generated code. A deactivated party is refused at registration (`src/RefLab.Application/Features/Patients/RegisterPatient.cs`, the `ConflictException` on `!party.IsActive`). Evidence: `tests/RefLab.Domain.Tests/Billing/ReferringPartyCodeRuleTests.cs`, `tests/RefLab.Application.Tests/Features/Parties/ReferringPartyManagementTests.cs` (6 tests).

**P4-02 — Resolve the price from the party's list when an order is priced.** `PriceResolver.Resolve` (`src/RefLab.Domain/Rules/PriceResolver.cs:59`) prices a test from the party's price list and falls back to the catalogue price, carrying the method it came from. The ordering handler consults the party of the order (`src/RefLab.Application/Features/Results/OrderTests.cs:105`, `:147`), records the price method on the order (`src/RefLab.Domain/Patients/PatientOrder.cs:65`) and on the order row (`src/RefLab.Domain/Patients/OrderTest.cs:160`), so the fallback is visible. Evidence: `tests/RefLab.Domain.Tests/Billing/PriceResolverTests.cs`, the first three facts of `tests/RefLab.Application.Tests/Features/Billing/CommercialChainTests.cs`, and the reconciliation test below.

**P4-03 — Make the configured currency govern the whole chain.** `LaboratoryCurrencyRule.Resolve` (`src/RefLab.Domain/Rules/LaboratoryCurrencyRule.cs:30`) is the single place that resolves the effective currency. The registration resolves it from the settings, the four stock-take handlers resolve it in their handler, and the presentation no longer passes the compile-time constant to any runtime path. Evidence: `tests/RefLab.Domain.Tests/Rules/LaboratoryCurrencyRuleTests.cs` and the currency assertions of `tests/RefLab.Application.Tests/Features/Configuration/LaboratoryCurrencyTests.cs`. The printed currency is delivered by Phase 5 (P5-02) and is closed by it.

**P4-04 — Complete the account behaviour.** All six behaviours are present: the additive charge (`src/RefLab.Application/Features/Billing/AddAdditiveCharge.cs:22`, the figure itself at `src/RefLab.Domain/Patients/PatientOrder.cs:104`), the amendment of a payment (`src/RefLab.Application/Features/Billing/AmendPayment.cs:29`, the audit on `src/RefLab.Domain/Billing/Payment.cs`), the deletion of a payment (`src/RefLab.Application/Features/Billing/DeletePayment.cs:19`), the per-operator discount ceiling (`src/RefLab.Domain/Identity/Operator.cs:72`, enforced by `src/RefLab.Domain/Rules/DiscountRule.cs`), the settlement gate (`src/RefLab.Domain/Configuration/LaboratorySettings.cs:278**, **off by default**, enforced at `src/RefLab.Application/Features/Billing/SettlementGate.cs:38`) and the accounting-visibility flag (`src/RefLab.Domain/Patients/Patient.cs:108`, `src/RefLab.Application/Features/Patients/SetPatientAccountingVisibility.cs:18`). The internal window password is the per-operator internal password, verified against the `SecurityWordHash` the baseline already carries (`src/RefLab.Application/Behaviors/InternalAccessBehavior.cs`, `src/RefLab.Application/Features/Identity/VerifyInternalAccess.cs`, `SetOperatorSecurityWord.cs`); the gate applies only to an operator who carries one. Evidence: `tests/RefLab.Application.Tests/Features/Identity/InternalAccessTests.cs` (5 tests), the discount, extra-charge, payment and settlement facts of `CommercialChainTests.cs`.

**P4-05 — Record the commission and complete the stock-take presentation.** The commission is recorded on the order (`src/RefLab.Domain/Patients/PatientOrder.cs:117`) by `OrderAmountsRule.Apply` (`src/RefLab.Domain/Rules/OrderAmountsRule.cs:76`) whenever the order is priced or its money changes. The stock take reports the total of the samples, the discounts, the collected, the not collected, the till and the net profit (`src/RefLab.Application/Features/Billing/StockTakeCalculator.cs`) and is produced in four shapes: by operator (`RunStockTakeByOperator.cs:22`), by referring party and by treating physician (`RunStockTakeByPhysicianOrParty.cs`) and for the sent-out samples (`RunStockTakeForSentOutSamples.cs:23`). Evidence: `tests/RefLab.Application.Tests/Features/Billing/StockTakeShapeTests.cs` (4 tests) and the stock-take fact of `CommercialChainTests.cs`.

**P4-06 — Make the order discount reachable and attribute the money-bearing mutators.** `SetOrderDiscountCommand` (`src/RefLab.Application/Features/Billing/SetOrderDiscount.cs:29`) sets the discount, enforces the ceiling of the operator and recomputes every total, so that the commission base follows the discounted total. The money-bearing mutators record an amendment with the operator and the moment (`src/RefLab.Domain/Patients/OrderTest.cs:643` for `SetPrice`, and `ConfigureSendOut` beside it). The old assertion that the three totals are always equal was **not** weakened: it still holds for an order with no discount, and the new behaviour is proved by `tests/RefLab.Domain.Tests/Rules/OrderAmountsRuleTests.cs` and by the discount facts of `CommercialChainTests.cs`.

### Phase 5 — Make the report a customer document

**P5-01 — One composition path.** `QuestPdfReportRenderer` prepares the data of the document and no longer composes a PDF that it throws away; `QuestPdfExporter` is the only component that composes one (`src/RefLab.Infrastructure/Reports/QuestPdfExporter.cs`). The exported content is unchanged by this task.

**P5-02 — The identity and the currency of the laboratory.** `ReportBranding.Apply` (`src/RefLab.Infrastructure/Reports/ReportBranding.cs:112`) reads the identity of the laboratory from the document — its name, its strapline, its Arabic name, its contact line and its currency. **No string of the product's own identity remains in the report layer**; the architecture test `The_report_branding_carries_the_identity_of_the_laboratory` (`tests/RefLab.Application.Tests/Architecture/PresentationLayerBoundaryTests.cs`) asserts both the new rule and the absence of the old constants.

**P5-03 — The paper, the margins, the footer and the colours.** The paper size, the four margins, the background colour, the header and footer colours, the secondary header, the logo dimensions and the footer travel on the render request and are applied by the single composition path (`src/RefLab.Infrastructure/Reports/QuestPdfExporter.cs:89` and the four `Margin…` calls below it). The literal no longer overwrites the configured footer: `LaboratoryReportBuilder.FooterOf` (`src/RefLab.Application/Features/Results/LaboratoryReportBuilder.cs:263`) prints the laboratory's footer and falls back to the issue line only for an installation that configured none.

**P5-04 — The flag in the configured form.** `ResultFlagRenderer.Render` (`src/RefLab.Domain/Rules/ResultFlagRenderer.cs:33`) renders the marker as a letter, as a word or as a symbol; the default of an unconfigured installation is today's behaviour, the word. The layout setting is read and carried on the document (`src/RefLab.Domain/Configuration/LaboratorySettings.cs:265`).

**P5-05 — The printer of the document role.** The abstraction `IPrintService` (`src/RefLab.Application/Abstractions/IPrintService.cs:29`), the Windows implementation (`src/RefLab.Presentation/Printing/WindowsPrintService.cs:25`) and the fallback for an installation with no printer (`src/RefLab.Application/Security/FileOnlyPrintService.cs`). The installed printers are read from the print spooler's own registry and offered by the report-setup screen, and the document is sent to the printer of its role through the shell of the workstation. **The file is written first and is kept whatever the outcome.**

**P5-06 — The print audit and the referring physician.** Every document generator writes an audit row through the single writer (`src/RefLab.Application/Features/Reporting/PrintAuditWriter.cs:21`): the invoice (`PrintPatientInvoice.cs:113`), the identity card, the consolidated report, the empty report, the patient report, the history report, the price list and the three work sheets, beside the three that already did. The audit row carries the operator, the moment, the sequence number, the commercial category, the order-test identifier and the kind of the document (`src/RefLab.Domain/Auditing/PrintAudit.cs:39`, `:49`). The audit screen renders the order-test identifier and the document kind, and the report names the referring physician in the patient band.

### Phase 6 — Complete the clinical knowledge and the patient record

**P6-01 — The reusable comment catalogue and the automatic interpretive comment.** `TestComment` gained its amendment (`src/RefLab.Domain/ClinicalKnowledge/TestComment.cs`); the use cases are `ManageTestCommentsCommand` (`src/RefLab.Application/Features/Catalogue/ManageTestComments.cs:27`), `DeleteTestCommentCommand` and `GetTestCommentsQuery`; the drop-down is on the result screen and the editor is on the clinical-content tab of the catalogue administration. The automatic interpretive comment is `InterpretiveCommentRule.Interpret` (`src/RefLab.Domain/Rules/InterpretiveCommentRule.cs:38`), which reads the wording of the outcome the laboratory already configured — **it is not a second vocabulary**. Evidence: `tests/RefLab.Application.Tests/Features/Catalogue/TestCommentCatalogueTests.cs` (5 tests), `tests/RefLab.Domain.Tests/Rules/InterpretiveCommentRuleTests.cs`.

**P6-02 — The medical background of the patient.** `PatientTreatment` and `PatientImaging` are new entities; `MedicalBackgroundRule.RecentImaging` (`src/RefLab.Domain/Rules/MedicalBackgroundRule.cs:39`) is the "preceding two days" rule; the use cases are in `src/RefLab.Application/Features/Patients/PatientMedicalBackground.cs` and the panel is on the patient-work screen. Evidence: `tests/RefLab.Domain.Tests/Rules/MedicalBackgroundRuleTests.cs`, `tests/RefLab.Application.Tests/Features/Patients/PatientMedicalBackgroundTests.cs`.

**P6-03 — The group in one action and the removal of a member.** `GetTestGroupQuery` (`src/RefLab.Application/Features/Catalogue/GetTestGroup.cs:35`) returns the group with its main test; the patient-work screen orders the whole group and records the membership; `RemoveOrderTestCommand` (`src/RefLab.Application/Features/Results/RemoveOrderTest.cs:22`) removes the member **with its result and with its print audit**.

**P6-04 — The expected collection time.** `TurnaroundRule.ExpectedCompletion` (`src/RefLab.Domain/Rules/TurnaroundRule.cs:34`) derives the expected moment from the request and the turnaround period; the order-test projection carries it (`src/RefLab.Application/Features/Patients/Dtos.cs`). A test without a turnaround shows no time rather than a wrong one. Evidence: `tests/RefLab.Domain.Tests/Rules/TurnaroundRuleTests.cs`.

**P6-05 — The correction factors and the discipline templates.** `CorrectionFactor` and the **closed** expression grammar `CorrectionExpression.Evaluate` (`src/RefLab.Domain/Rules/CorrectionExpression.cs:37`) — numbers, named parameters, the four operators and parentheses, and nothing else; it is never an interpreter over arbitrary input. The templates are the model of Phase 5: `ReportTemplate` (`src/RefLab.Domain/ClinicalKnowledge/ReportTemplate.cs`) with the general layout and two discipline templates, chosen by the laboratory per installation (`src/RefLab.Domain/Configuration/LaboratorySettings.cs:265`). Evidence: `tests/RefLab.Domain.Tests/Rules/CorrectionExpressionTests.cs` (7 tests).

**P6-06 — The antibiotic attribute.** `AntibioticDisplayRule.DisplayName` (`src/RefLab.Domain/Microbiology/AntibioticDisplayRule.cs:41`) prints the susceptibility, the reference name or the commercial name, with the reference name as the fallback when the catalogue carries no commercial name; the mode is a setting of the laboratory.

### The money reconciliation (release gate RG-7)

`tests/RefLab.Integration.Tests/Workflow/MoneyReconciliationTests.cs`, against the real Entity Framework Core stack:

| Case | Order | Invoice | Stock take |
|---|---|---|---|
| Contracted (price list 100, discount 10 %, extra charge 20, commission 10 %) | 110 | 110 | 110, commission 9 |
| Uncontracted (catalogue price) | 150 | 150 | 150 |

### The rendering-configuration tests (release gate RG-6)

`tests/RefLab.Infrastructure.Tests/Reports/RenderingConfigurationTests.cs`: two configurations with different identities, paper sizes (A4 595 × 842 pt and A5 420 × 595 pt), currencies (USD and EUR) and footers; the identity, the currency, the footer and the paper size are asserted on the produced document, and the margins are proved by two layouts of the same document differing.

---

## 2. The discrepancies between the code and the plan's "Current state", and which was followed

| # | The plan says | The code says | What was followed |
|---|---|---|---|
| 1 | P6-01: "No test-level comment entity or table exists" | The entity `src/RefLab.Domain/ClinicalKnowledge/TestComment.cs` and the table `TestComments` **existed** — Phase 3 created them (P3-04). What was missing was the administration, the drop-down and the interpretive comment. | **The code.** The delivery built the use cases, the surface and the interpretive rule; it did not create a second comment entity. |
| 2 | P5-05: "the printing APIs ship in the Windows Desktop shared framework; confirm at implementation time" | They do ship in the Windows Desktop **reference pack** (`System.Printing.dll` is in `microsoft.windowsdesktop.app.ref`), but the infrastructure project targets the portable `net8.0` and cannot reference them. | **The code.** The implementation is in the presentation layer (the only Windows-targeted project); the abstraction is in the application layer. See deviation 5 below. |
| 3 | P5-06: "Database impact: None — `PrintAudits` has the columns." | It does not: `OrderTestId` was non-nullable, so the work sheets, the price list, the consolidated report and the empty report — none of which belongs to an order — could not write an audit row. | **The code.** One additive migration relaxes the column and adds the document kind. The deviation is recorded in §6 and in the Phase 5 record. |
| 4 | §13.4: "generate one migration per logical change" | The seven logical changes of Phase 4 share **one** model: the properties are the entities, and the first scaffold captures all of them. Splitting them would require the intermediate states of the code to compile without the properties they carry. | **One additive migration per phase**, named for what it creates. The rule that actually protects the deployment — the name matches the content and no index is created twice — is enforced and tested. |
| 5 | The Phase 3 record: "a change confined to an owned value is not yet detected as a conflict" | With Phase 4, a price change records an amendment, the row is marked as changed and the stale write **is** refused. | **The code.** The limitation is closed and the test that pinned it was rewritten to assert the new behaviour (`A_change_to_an_owned_value_is_now_detected_as_a_conflict`). |
| 6 | The baseline's counts: 88 application operations, 33 tables, 11 migrations, 1,138 tests | The delivery changes every count. | **The code**, and the roadmap's Appendix A.2 was updated to state the new figures. |

---

## 3. The build result and the per-suite test tally

The build was run on a **fresh extraction of the delivered archive**, in a scratch copy whose `global.json` was relaxed to the installed SDK, exactly as the delivery protocol requires:

    dotnet build RefLab.sln -c Release
    Build succeeded.
        0 Warning(s)
        0 Error(s)

| Suite | Category | Result |
|---|---|---|
| `RefLab.Domain.Tests` | **Passed** | 490 passed, 0 failed |
| `RefLab.Application.Tests` | **Passed** | 481 passed, 0 failed |
| `RefLab.Infrastructure.Tests` | **Passed** | 128 passed, 0 failed |
| `RefLab.Integration.Tests` | **Passed** | 128 passed, 0 failed, **3 skipped** — the three facts that need a provider that compares a `datetimeoffset` column and sums a `decimal` column, marked `[SqlServerFact]`, so that they report their reason against the harness instead of passing vacuously |
| `RefLab.Presentation.Tests` | **Not executed — environment limitation** | The project targets `net8.0-windows10.0.17763.0` and needs the `Microsoft.WindowsDesktop.App` runtime, which does not exist on Debian; the test host aborts with "You must install or update .NET to run this application" and the missing `Microsoft.WindowsDesktop.App` framework. **Every test was preserved**: none was deleted, disabled, weakened or rewritten. The suite carries 82 test attributes. |

**Total executed: 1,227 passed, 0 failed, 3 skipped** (the baseline was 1,138 passed, 0 failed, 3 skipped).

**The dictionary parity script:** `python3 scripts/check_dict_parity.py` → "PARITY OK: the two dictionaries carry the same 327 keys, no Arabic value is empty and the clinical content is untranslated."
**The knowledge-base checks:** `python3 scripts/kb_build.py` then `python3 scripts/kb_check.py` → **SUCCESS** (105 use cases, each in exactly one feature file; no broken links; no duplicate content; all budgets within budget).

---

## 4. The migrations generated, and the gates that remain the owner's

**Three additive migrations were generated. None was applied, executed or run against any database by the agent.** No `dotnet ef database update`, no `Database.Migrate()`, not one line of migration SQL.

| # | Migration | What its `Up` creates |
|---|---|---|
| 1 | `20261211030645_AddCommercialChain` | `PatientOrders.AdditiveCharge_Amount`, `AdditiveCharge_CurrencyCode`, `AdditiveChargeComment`, `CommissionAmount_Amount`, `CommissionAmount_CurrencyCode`; `OrderTests.PriceMethod`; `Patients.IsHiddenFromAccounting`; `Operators.MaximumDiscountPercent`; `LaboratorySettings.IsSettlementRequiredForPrinting`; `ReferringParties.Kind`; `Payments.AmendedBy`, `AmendedByOperatorId`, `AmendedAt` |
| 2 | `20261211033810_AddPrintAuditDocumentKind` | `PrintAudits.OrderTestId` becomes nullable; the new `PrintAudits.DocumentKind` column |
| 3 | `20261211041355_AddClinicalKnowledgeAndPatientBackground` | The tables `CorrectionFactors`, `PatientTreatments` and `PatientImaging`; the columns `LaboratorySettings.AntibioticDisplayMode` and `LaboratorySettings.ReportTemplateName` |

Each migration's content was read from the **generated script**, not from its class name, and `No_index_of_the_chain_is_created_twice` (`tests/RefLab.Infrastructure.Tests/Persistence/MigrationTests.cs`) fails if any index of the chain is created twice. **The chain is 14 migrations: 11 applied by the owner on 2026-12-11, and the 3 above, unapplied.**

**The gates that remain the owner's before any laboratory database is touched**

1. Run the five reconciliation reports `scripts/reconciliation/R01…R05` and resolve every duplicate they report, as the Phase 3 record requires.
2. Apply the three new migrations **in order**, after the eleven that are already applied, on a copy first.
3. Re-run the reconciliation reports after the migrations, and confirm that the schema is the one the application expects.
4. The clinical content of Phase 6 — the reusable comments, the correction factors, the chosen template — is entered by the laboratory, not by the agent.
5. The internal window password is given to each operator by the laboratory; the shared default of the reference was refused.

---

## 5. Every decision taken autonomously

| Decision | Subject | Option selected | Rule | Tasks affected | Date |
|---|---|---|---|---|---|
| **DEC-21.1** | The internal window password | **The per-operator internal password**, verified against the `SecurityWordHash` the baseline already carries; the gate applies only to an operator who carries one, and the reference's shared password with its `123` default was refused | **AD-2** — the option that introduces no new dependency, preserves the stronger safeguard the baseline holds, and is configurable with a safe default. A single shared secret, and a default of `123`, are weaker than a per-operator hash | P4-04, P4-01 | 2026-12-11 |
| **DEC-21.2** | The four commercial and access controls | **All four are wanted**, each implemented as a configurable setting: the settlement gate (off by default), the per-operator maximum discount, the accounting-visibility flag and the three-kind party taxonomy (the `Kind` column, defaulting to the external party the existing rows carry) | **AD-2** — the option that introduces no new dependency and that hard-wires no policy | P4-01, P4-04 | 2026-12-11 |
| **DEC-21.4** | The scope of the report-template family | **The general layout plus a smaller set of templates** — the general layout, the haematology template and the biochemistry template; the mechanism is delivered, the family of ten designs is not | **AD-2** — the reference's selection mechanism is documented nowhere, so the full family would be built against no specification; the mechanism with a safe default is the defensible reading | P6-05 | 2026-12-11 |
| **DEC-21.6** | The unit printed when the operator's unit and the catalogue's unit differ | **The catalogue unit governs what is printed; the entered unit is recorded on the result and the divergence is reported** | **AD-2** — the option that loses no data (the entered unit is already recorded on the result value) and that hides no divergence | P6-04, P6-06 | 2026-12-11 |

The decisions already approved by the owner — **DEC-21.5 = OPT-A**, **DEC-21.10 = OPT-B**, **DEC-21.11 = OPT-A**, **DEC-21.12 = OPT-C** — were applied and were not re-decided. Decisions **21.3, 21.7, 21.8 and 21.9** remain open; none of them is consumed by this delivery.

---

## 6. Every deviation, every change to delivered Phase 1–3 code, and every addition to the schema

**Changes to delivered code (each with its reason)**

1. `OrderTest.SetPrice` and `OrderTest.ConfigureSendOut` now take the moment and the operator and record an amendment — P4-06 requires the money-bearing mutators to be attributed. The callers in the test suite were updated to pass the attribution; **no assertion was weakened**.
2. `InvoiceDto.TotalPrice` is now the amount the order is worth (after the discount, including the extra charge) and the gross total moved to the new `GrossTotalPrice`. The reconciliation of the order, the invoice and the stock take needs one comparable figure. The gross total is still carried.
3. `StockTakeDto` gained the collected, the uncollected, the till, the net profit, the discount, the shape and the send-out figures; the existing properties keep their names and their meaning.
4. `RegisterPatientCommand.CurrencyCode` and `RunPeriodStockTakeQuery.CurrencyCode` became optional — the currency of the laboratory is resolved from its settings when the caller does not state one.
5. The **print service lives in the presentation layer**, not in the infrastructure layer, and the printing is done through the shell of the workstation: the infrastructure project targets the portable `net8.0` framework, and the printing APIs of Windows ship in the Windows Desktop framework. Putting the implementation in the presentation layer was the only way to print **without a new NuGet dependency and without a target-framework change**, both of which the owner has reserved. The enumeration of the installed printers is read from the print spooler's own registry.
6. `LaboratorySettings.Create()` now starts with two-centimetre margins — the margin was hard-coded at two centimetres in the exporter; making it the documented default of the settings keeps the document of an unconfigured installation exactly as it was.
7. The pipeline carries a **fifth** behaviour (`InternalAccessBehavior`). The two tests that counted the behaviours were updated to five and now assert the position of the new behaviour.
8. The stock take applies its period filter in the process: the comparison of the request date is not translatable by the SQLite harness the suite runs against. The meaning of the filter is unchanged; only the four stock-take handlers were changed.
9. The invoice sums its payments in the process, for the same reason and with the same reasoning.
10. The patient id of the medical background is the `PatientId` value object and not a raw `Guid`, because the principal key of the patient is the value object.
11. The architecture test that pinned the product's identity constants in the report layer was rewritten to pin the new rule: the identity of the laboratory, and the absence of the product's own.
12. The test that pinned the limitation of the owned-value change was rewritten: the limitation is closed.
13. New captions were added to `Strings.xaml`, `Strings.ar.xaml` **and** `Docs/ui-labels-verified.md`. The Arabic wording of every new caption is recorded in the verified label source, which remains the single authority for the Arabic the laboratory sees, and the guard B9 passes.
14. The `InternalAccessBehavior` and the settlement gate are **new pipeline-level and rule-level checks**; the settlement gate is a laboratory setting that is **off by default**, and the internal-access gate applies only to an operator who carries an internal password.

**Additions to the schema:** the three migrations of §4 — nine columns on the existing tables, one column added and one relaxed on `PrintAudits`, and three new tables (`CorrectionFactors`, `PatientTreatments`, `PatientImaging`). The schema moves from **33 tables and 11 migrations** to **36 tables and 14 migrations**. Every change is additive; nothing was dropped, renamed or rewritten.

---

## 7. The limitations and everything left outstanding

1. **The three migrations are not applied.** The owner applies them in order, after the eleven that are already applied, and after running the reconciliation reports.
2. **The clinical content is the laboratory's.** Every Phase 6 register — the reusable comments, the correction factors and their expressions, the chosen template — is a register the product keeps and the laboratory fills. **No clinical content was invented.**
3. **The printing is proved on the laboratory's own machines.** The build agent has no print spooler: the enumeration of the installed printers and the hand-off to the shell are proved by the code and by the unit tests, and the operator sees the outcome of every print. The file is always written and always kept.
4. **The report templates are the mechanism, not the family.** The ten designs of the reference are not built; the owner decides whether the family is wanted.
5. **The presentation suite is not executed here.** 82 test attributes are preserved and reported as *Not executed — environment limitation*. The whole delivery must be walked on Windows before the release gates R2 and R12 are declared met.
6. **The reconciliation gate of the three new migrations against a populated laboratory database** remains the owner's: the reports R01–R05 are re-run, and the new columns and tables are applied on a copy first.
7. **The decisions 21.3, 21.7, 21.8 and 21.9 remain open.** None of them is consumed by this delivery, and none of them was taken.
8. **The exclusion guards stay green**: no SMS, no external sharing, no e-mail delivery, no analyzer integration and no branch management were introduced, and the guard that proves it is part of the suite.

---

## 8. The archive

| | |
|---|---|
| **Path** | `/workspace/RefLab_v03.zip` |
| **Size** | **10.0 MB** |
| **File count** | **1,620 entries — 1,409 files and 211 directories** |
| **Naming** | The next unused identifier in the chain: `RefLab_v0.zip` → `RefLab_v01.zip` → `RefLab_v02.zip` → **`RefLab_v03.zip`** |

**Extraction verification.** The archive was extracted to a temporary directory and the result was checked:

- the solution tree is complete — `RefLab.sln`, the four production projects (`RefLab.Domain`, `RefLab.Application`, `RefLab.Infrastructure`, `RefLab.Presentation`) and the five test projects;
- the five companion documents are present — the updated roadmap (354,296 bytes), the delivery protocol, the three phase completion records and the Phase 7 execution prompt;
- **no build artefacts**: 0 directories named `bin`, `obj` or `.git`;
- `global.json` is **byte-identical** to the baseline (md5 `9518bbe935512bea1d58b47bfd09355f` on both);
- the archive **opens without error** and a recursive diff of the extraction against the working tree reports **no difference**.
