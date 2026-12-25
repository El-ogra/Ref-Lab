# RefLab — Final Development Roadmap

**Document type:** The single authoritative development plan for all subsequent implementation work on RefLab.
**Baseline commit:** `a825468d6b0886daff06994674389ef0186f83a0` — "Apply Phase 2 and Phase 3 implementations (RefLab_v02)" — verified as HEAD of `origin/main` and as the latest commit in both the local and the remote repository. The earlier commit `993e8d0` was **amended** by the owner to carry the hand-repair of the Phase 3 migrations and was force-pushed; that hash is no longer reachable from `origin/main`, and every statement in this document is made against `a825468`.
**Companion document:** `RefLab_Engineering_Delivery_Protocol_EN.md` — governs *how* work is performed and delivered. This roadmap governs *what* is built and *in what order*.
**Prepared by:** the planning agent, on a read-only review of the repository at the baseline commit. This document is a planning and governance artefact: it changes no code, applies no migration and touches no database.
**Regenerated:** 2026-12-11 at the request of the project owner. **Third pass, same day:** Phases 4, 5 and 6 were delivered together in the archive RefLab_v03.zip; this revision records their completion, the three migrations they generated, the four decisions that were taken autonomously, and the instruments they added. First pass: the three delivered phases, the two defects corrected by hand, the defect found in the Phase 3 migration set, and the final unified-deployment phase. **Second pass, same day:** the owner repaired the Phase 3 migration set by hand and applied it, so this revision records **F-56 as closed**, **P3-06 as complete**, and Phase 3 as fully complete in both source and applied schema. Nothing else in the programme has changed.

---

## 1. Executive Summary

RefLab at the baseline commit is a **clinically well-modelled laboratory information system whose operator-facing product is materially behind its own domain**. The domain rules are correct, in several respects safer than the reference system they were derived from; the persistence model is coherent; the security primitives are sound; the build is warning-free and 1,138 tests pass. What is missing is the layer between the domain and the operator: screens that render without working, completed operations with no control to invoke them, a commercial price rule that is maintained but never applied, and a report whose identity, paper size and currency are configured and then ignored.

The development objective of this programme is therefore **not** to add new clinical capability, and **not** to modernise the code. It is to close the gap between the intended behaviour of the reference laboratory system — as specified by the three supplied English reference documents — and the behaviour RefLab actually delivers at the baseline commit.

### 1.1 The findings that determine the remaining programme

**One finding that shaped this programme has since been closed.** The defect in the Phase 3 migration set (F-56, §7.9) was repaired by hand on 2026-12-11, the whole chain of eleven migrations then applied cleanly by the owner, and it is therefore recorded as **closed** in §7.9 and in §13.5. It is not listed below. The findings that remain **open** are:
1. **The commercial price rule does not exist in practice.**
2. **The report pipeline is configured and then overridden.**
3. **The account behaviour the reference documents is incomplete.**
4. **There is no installable product.**

### 1.1a What the three delivered phases have already achieved

The programme is no longer at the beginning. Three phases are complete, committed and tested:

| Phase | Delivered | Effect on the product |
|---|---|---|
| **Phase 1** — Repair the inert screens, the unsafe financial operations and the authorisation gaps | Seventeen tasks: the reception screen was given its view model, six unbound commands were given controls, the method sheet began to load, the hand-over refuses to close an unpaid order, the account type is written from its own field, the abbreviation text can be amended, sign-in failures are made indistinguishable and throttled, laboratory-wide reads are gated, and the protected administrator account is established. | Every one of the fourteen screens now performs its intended function, and the financial operations refuse the states that lose money. |
| **Phase 2** — Make the completed application operations reachable | Nine tasks: the twenty unreachable application operations were given surfaces, the combined enter-and-issue workflow was exposed, the work sheets, the invoice, the identity card and the empty report became producible, the clinical-knowledge administration was exposed, the patient history was captured and reported, the derived value was written back, and the clinical-profile creation defect was repaired. | The whole of the implemented capability is now reachable by an operator. |
| **Phase 3** — Persistence foundations | Six tasks — P3-01 to P3-06: a concurrency token on the patient, the order and the test; a database-backed series for the report numbers and the receipt numbers; unique indexes over the receipt number, the price-list key, the accession number and the barcode; the operator identity mapped onto the audit trail; the rounding evidence recorded; and the two migrations that carried a copy-paste defect repaired by hand. **The owner then applied all eleven migrations, in order and without failure, on 2026-12-11**, so the accession-number and the barcode indexes are physically present in the schema and the deployment path is open. | The laboratory can run on more than one workstation: one series of report numbers, one series of receipt numbers, and a stale write that is refused rather than silently won. |

### 1.2 Programme shape

The work divides into **ten sequential phases** (§17). **Phases 1, 2 and 3 are complete, committed at `a825468`, and tested.** What remains is:

| Phase | Name | State |
|---|---|---|
| **1** | Repair the inert screens, the unsafe financial operations and the authorisation gaps | **Complete** — `RefLab_v0.zip` |
| **2** | Make the completed application operations reachable | **Complete** — `RefLab_v01.zip` |
| **3** | Persistence foundations: concurrency, atomic sequences and schema convergence | **Complete** — `RefLab_v02.zip`, with the migration set repaired and applied at `a825468` |
| **4** | Build the commercial chain | **Complete** — `RefLab_v03.zip` |
| **5** | Make the report a customer document | **Complete** — `RefLab_v03.zip` |
| **6** | Complete the clinical knowledge and the patient record | **Complete** — `RefLab_v03.zip` |
| **7** | Complete search, statistics and attendance | Pending |
| **8** | Complete the bilingual operation and the right-to-left layout | Pending |
| **9** | Production readiness: configuration, diagnostics, backup and support | Pending |
| **10** | **Unified deployment: one installer, a server role and a client role** | Pending — the final phase |

Two properties are preserved throughout: **existing functionality is never replaced speculatively**, and **the four binding product exclusions are never implemented** (§7).

### 1.3 What this roadmap deliberately does not do

It does not replace the domain layer, the rule isolation, the MediatR and FluentValidation patterns, the EF Core model, the QuestPDF renderer, the security primitives, or the localisation mechanism. All are sound and all are load-bearing. It does not upgrade the framework, introduce a charting or reporting framework, or add a messaging, e-mail, sharing or device-communication dependency. Every such proposal is either refused outright or recorded as an owner decision (§20, §21).

---

## 2. Scope and Development Objective

### 2.1 Objective

Develop RefLab so that its **actual functionality, user experience, workflows, business rules and operational behaviour closely match the reference laboratory system** described in the three supplied English reference documents, while preserving the safety properties, the domain correctness and the architectural discipline already present in the baseline.

### 2.2 In scope

- Making implemented operations reachable and correctly wired.
- Repairing screens that render but do not perform their intended function.
- Repairing bindings that resolve incorrectly or silently.
- Implementing reference behaviours that are absent, where the reference documents specify them.
- Correcting existing functionality that produces incorrect results.
- Enforcing business rules in the domain and the application layer rather than only in the UI.
- Making financial operations safe and consistent.
- Completing validation, reporting, feedback and operational controls.
- Making the product installable, configurable, supportable and safe for more than one workstation.

### 2.3 Out of scope

- Framework, UI-framework, ORM or provider replacement.
- Broad architectural rewrites.
- Any of the four binding product exclusions (§6).
- Features that neither the reference documents nor the baseline project supports.

### 2.4 The two questions this programme must answer for every function

Every function encountered during implementation must be assessed against two questions:

1. **What does the reference system do here?** (from the three supplied English documents)
2. **What does RefLab actually do here?** (from the source at the baseline)

The gap between them — in either direction — is the work. A function absent from RefLab that the reference specifies is a gap to close. A function present in RefLab that behaves differently from the reference is a defect to correct. A function present in RefLab that the reference does not specify is judged on its own correctness, not on parity. **A function that merely happens to be unreachable is not by itself a defect** — its purpose must be understood against the reference before it is scheduled, and this is enforced in §17.

---

## 3. Source-of-Truth and Evidence Policy

**Two baselines are named in this document, and the difference between them matters.** The **assessment baseline** is `e9b996add357019ba50ab3f407d8159c2a22b041` ("After version 1") — the commit on which the original review was performed, and the commit against which **the findings of §7 to §12 are stated**. The **current baseline** is `a825468d6b0886daff06994674389ef0186f83a0` ("Apply Phase 2 and Phase 3 implementations (RefLab_v02)") — the commit that carries Phases 1, 2 and 3, and the commit against which **§3.1, §3.3, §4, §13, §14 and Appendix A.2 are stated**. It replaces the earlier `993e8d0`, which the owner **amended** to carry the hand-repair of the two Phase 3 migrations and force-pushed; `993e8d0` is no longer reachable from `origin/main`. A finding quoted in §7 therefore describes the product *as it was found*, and the current state of the same finding is carried by the Action column, by §7.9 and by the phase completion records. Where this roadmap and any historical assessment differ, **this roadmap governs**.

### 3.1 What was verified

| Item | Verified value | Method |
|---|---|---|
| Repository | `https://github.com/El-ogra/Ref-Lab.git` | Fresh clone, read-only |
| Baseline commit | `a825468d6b0886daff06994674389ef0186f83a0` | `git rev-parse HEAD`, `git rev-parse origin/HEAD` and `git rev-parse origin/main` returned the identical hash; `git log -1` = "Apply Phase 2 and Phase 3 implementations (RefLab_v02)", 2026-12-10. The earlier `993e8d0` was amended and force-pushed and is no longer reachable from `origin/main` |
| Working tree | Unmodified — this roadmap changed no file in the repository | `git status --short` empty at the end |
| Delivered archives | `RefLab_v0.zip` (Phase 1), `RefLab_v01.zip` (Phase 2), `RefLab_v02.zip` (Phase 3) | Appendix B |
| Migrations applied | **11 applied by the owner** on 2026-12-11, in chronological order and without failure, to a LocalDB development database that was dropped and recreated from scratch. A development agent still applies none. | `Persistence/Migrations/`; the owner's own action |
| Solution | `RefLab.sln`, 4 production projects, 5 test projects | `find -name '*.csproj'` |
| Build | **Succeeded, 0 Warning(s), 0 Error(s)** | `dotnet build RefLab.sln -c Release` on a scratch copy with the `global.json` SDK pin relaxed from the unavailable 8.0.428 to the installed 9.0.316 |
| Tests | **1,138 passed, 0 failed, 3 skipped** — Domain 446, Application 445, Infrastructure 122, Integration 125 (3 skipped) | `dotnet test RefLab.sln -c Release --no-build` |
| Presentation tests | **Not executed** — `net8.0-windows10.0.17763.0` requires `Microsoft.WindowsDesktop.App`, unavailable on Debian | testhost aborted; reason recorded per the protocol |
| Schema | **33 tables**, **11 migrations** (6 baseline, 5 from Phase 3) | `Persistence/Configurations/*.cs`; `Persistence/Migrations/*.cs` |
| Screens | **14** screen keys, **22** XAML view files | `Navigation/ScreenKeys.cs`, `ScreenRegistry.cs` |
| Localisation | **276** English keys, **290** Arabic (276 shared + 14 Arabic-only); parity script passes | `python scripts/check_dict_parity.py` → "PARITY OK" |

### 3.2 What was used, and what was not

- **The source code at the baseline** established every statement about what exists, what is wired, what is broken, and what is missing.
- **The three supplied English reference documents** established the intended functional target.
- **The four binding exclusions** (§6) were identified from the single narrowly permitted inspection of owner-directed documentation.
- **No other repository documentation** was used as an implementation authority, planning authority, or source of requirements. Where this roadmap and any historical assessment differ, this roadmap governs.

### 3.3 Reproducibility of the counts in this roadmap

The following counts were recomputed directly from the source at the baseline and are reproducible:

| Measure | At the assessment baseline `e9b996a` | At the current baseline `a825468` |
|---|---|---|
| Application command/query types | 85 | **88** |
| Referenced by no file in `src/RefLab.Presentation/` | **20** | **0** |
| `[RelayCommand]` declarations across the view models | 84 | 114 |
| Bound in no XAML file | **8** (of which 1 is a panel command — see §7.1) | **0** |
| Unbound in their own hosting view | **6** | **0** |
| XAML `Command="{Binding ...}"` targets | 66 | 103 |
| Dangling XAML command bindings | **0** | **0** |
| Views whose view model is injected by the view's constructor | 13 of 14 screen views | **14 of 14** screen views |
| Document-producing handlers calling `IPdfExporter` | 10 | 13 |
| Document producers reachable from the presentation layer | **2** | **13** |
| Runtime message assignment sites using English literals | 85 | **140** |
| `FlowDirection="LeftToRight"` occurrences | 27, across 21 XAML files | 28, across 22 XAML files |

**The movements in bold are the measurable result of Phases 1 and 2**, and they are the strongest available evidence that those phases did what they were asked to do: **every application operation is now referenced by the presentation layer**, every view-model command is bound in a view, every screen view receives its view model through its constructor, and **every one of the thirteen document producers can be reached by an operator**. One movement runs the other way: the number of English runtime-message literals grew from 85 to 140 as the new Phase 2 surfaces were added. That is the price of the reachability, and it is the work of Phase 8 (F-31, P8-01).

---

## 4. Verified Current Implementation State

### 4.1 Architecture and stack

Four production projects and five test projects. .NET 8; WPF with `net8.0-windows10.0.17763.0` for the presentation project and its tests; CommunityToolkit.Mvvm 8.4.2; MediatR 12.5.0; FluentValidation 11.11.0; EF Core 8.0.33 with the SQL Server provider; QuestPDF 2026.9.1; xunit 2.9.3. `Directory.Build.props` sets `TreatWarningsAsErrors=true`, so the zero-warning build is an enforced constraint rather than a convention.

### 4.2 Domain layer — the strongest part, and to be preserved

Eleven rule types in `src/RefLab.Domain/Rules/`: `ClinicalConstantResolver`, `ClinicalDerivationPolicy`, `CoagulationProfileSelector`, `CommissionCalculator`, `HaematocritDerivation`, `HaematocritDerivationPolicy`, `IdentifierAllocator`, `InternationalNormalisedRatio`, `ProthrombinControlPoint`, `ReferenceRangeSelector`, `ResultClassificationPolicy`.

Three safety properties are stronger than the reference system and must not be weakened during the programme:

- `AgeBand.Contains` refuses to match when the patient's age unit differs from the band's unit, and refuses to match against an unrecorded age.
- `ReferenceRangeSelector` ranks candidates by sex specificity then band width and raises `AmbiguousReferenceRangeException` rather than choosing arbitrarily.
- `ReferenceSnapshot` freezes the range, the critical interval and the classification onto the order test at ordering time, so a later catalogue edit cannot rewrite an issued result.

`ResultClassificationPolicy.ClassifyQualitative` maps a textual result through the laboratory's own `TestOutcome` vocabulary (`Normal`, `Abnormal`, `Critical`, `Invalid`, `NeedsReview`).

The thirteen-character accession number is correct in both the domain and the presentation layer: `PatientWorkViewModel.AllocateIdentifierAsync` passes `value.Substring(0, 2)` and `value.Substring(2, 2)` in the correct order (`PatientWorkViewModel.cs:286-292`).

### 4.3 Application layer

85 command/query types across 14 feature areas, each with a MediatR handler. Four pipeline behaviours: validation, authorisation, logging, domain-exception mapping. `AuthorizationBehavior` enforces the `Permission` enum with administrator bypass. `Pbkdf2PasswordHasher` and a twelve-character `PasswordPolicy` are in place. `RequestExecutor` is the single MediatR channel out of the presentation layer, and the application layer performs no internal dispatch.

### 4.4 Presentation layer

19 view-model classes; 84 `[RelayCommand]` commands; 22 XAML view files. `ScreenRegistry` maps 14 screen keys to views; `ViewLocator` resolves each view from DI; `NavigationService` publishes the current view to the shell's `ContentControl Content="{Binding CurrentView}"`.

The localisation mechanism is correct and well designed: `UiLanguageService` merges `Strings.ar.xaml` as an overlay on top of the always-present English base and removes it again on switch, so a key the Arabic file does not carry keeps its English text rather than losing its caption. `scripts/check_dict_parity.py` passes.

### 4.5 Infrastructure and persistence

33 tables; 11 migrations (`20261110103458_InitialCreate` → `20261210125649_AddUniqueIndexOnPatientOrdersBarcode`). `QuestPdfExporter` is the single live PDF composition path. `PrintSequenceGenerator` is a process-local counter seeded at 1984. `ClinicalCatalogueSeeder` ships with the baseline and embeds `clinical-catalogue.json` carrying **503 tests, 1,152 reference ranges, 48 sub-groups, 70 units, 167 conversion factors, 650 abbreviations and 2 clinical constants**, with a dry-run mode and a conflict report.

### 4.6 The gap, stated precisely

The domain models the reference system. The application implements it. The presentation exposes a fraction of it. **Every phase in this programme is, at bottom, work on that fraction.**

---

## 5. Reference-System Functional Expectations

The three supplied English reference documents are the specification. Their intent, summarised for planning purposes, is as follows. This section states what the programme is building *towards*; it is not a list of current-state claims.

| Reference area | Expected behaviour | Roadmap coverage |
|---|---|---|
| Patient registration | Name mandatory; sex, age and unit recorded; optional telephone, address, national ID, treating physician, notes; medical background (treatments, conditions, imaging) recorded and displayed on the result and delivery screens | §4.2 (present), Phase 6 (medical background) |
| Test ordering | Tests and whole groups added to the patient in one action, with a group member removable; the reference range matched and frozen at ordering | Phase 6 (group ordering) |
| Result entry | Value, unit, comment and the "taken outside the laboratory" flag; a reusable comment catalogue offered per test; automatic interpretive text per outcome state | Phase 6 (comments, interpretive text) |
| Review, print, hand over | States entered → reviewed → printed → handed over; a reviewed result not amendable; a report requires a reviewed result | §4.2 (present); Phase 1 (hand-over safety) |
| Abnormal flagging | Flag rendered as a letter, a word or a symbol set; optional colour on the flag text, the cell or the whole row | Phase 5 (flag rendering modes) |
| Patient history | Previous result of the same test inserted automatically; manual selection from previous visits; a switch to disable; a separate history report; a history covering several patients | Phase 6 |
| Consolidated report | One document carrying a selected, reorderable set of **one patient's** tests, transferred by double-click or a green arrow | Phase 2 (new operation) |
| Empty report | A document carrying the patient's data only | Phase 2 |
| Work sheets | A patient work sheet for a period, a test work sheet for a period, and a period census | Phase 2 |
| Report layout | Ten designs; per-discipline templates; histograms; a scattergram; a graphical range bar; a layout selector ordering elements and differential components independently | Phase 6 (documented) / §20 (deferred pending owner decision) |
| Laboratory identity | The laboratory's own identity, header, footer, logo, doctor signature and thanks text on every document | Phase 5 |
| Paper and margins | A4 or A5; adjustable margins; the top margin raised to 8 cm for pre-printed stationery | Phase 5 |
| Printers | A separate printer designated for the report, the barcode, the receipt, the envelope and the card | Phase 5 |
| Pricing | A patient referred by a contracting party is charged from that party's price list; a patient with no list is charged the standard patient price | Phase 4 |
| Parties | One screen for the external parties and the laboratories, each created, amended and deleted; a party kind discriminator | Phase 4 |
| Account | Total, discount, net, paid, residue; an extra charge; a payment selectable, editable and deletable; a per-operator maximum discount; printing blocked until settlement; a patient hidden from accounting | Phase 4 |
| Search | By name, physician, sex, age, telephone, test, period and result state | Phase 7 |
| Statistics | Patient count by sex, referring party and account type; by year, month and month-and-sex; request rate; samples by year; operator production capacity; filterable and charted | Phase 7 |
| Attendance | Entry, break and exit recorded; overtime and lateness derived for the administrator | Phase 7 |
| Stock take | Samples total, discounts, collected, not collected, till and net profit; by operator, referring party, physician or sent-out samples; four report shapes | Phase 4 |
| Send-out | The full lifecycle with a distinct cost price and patient price; settlement by laboratory and period | Present (Phase 1 binds the disposition control) |
| Culture | Culture result with organism A/B/C, condition and colony count; susceptibility states; pregnancy and children restrictions; the report's antibiotic attribute selectable | Phase 6 (attribute selection) |
| Turnaround | The test's turnaround period determines the expected collection time | Phase 6 |
| Correction factors | A per-parameter correction, literal or expression | Phase 6 |
| Internal window password | A second gate on the operator-administration and stock-take windows | Phase 4 (owner decision — §21) |
| Bilingual operation | Arabic and English with a user-visible switch and complete right-to-left support | Phase 8 |

---

## 6. Four Binding Product Exclusions

These are **absolute owner constraints**. They are not gaps to be closed. They are recorded here in a form a new agent can respect without access to any historical document.

| ID | Excluded capability | Boundary the agent must respect |
|---|---|---|
| **EX-1** | **SMS messaging and SMS result notification** | No SMS may be sent and no result may be delivered by SMS. No SMS gateway integration, no SMS sender/template/recipient/group data, no SMS configuration key, no messaging, push or telephony package reference. |
| **EX-2** | **Multiple branches and multi-branch laboratory management** | The product serves one laboratory site. No branch entity, no branch column, no branch identifier, no branch-scoped configuration, reporting or administration, no branch-switching workflow. Multiple workstations on one network are **not** branches and remain permitted and required. |
| **EX-3** | **Direct laboratory-analyzer integration and automatic analyzer result transmission** | No analyzer protocol driver, no analyzer connection configuration, no automatic ingestion of analyzer results, and no bidirectional transmission to an analyzer. |
| **EX-4** | **External result-sharing portals and equivalent external result-delivery platforms** | No Result.com-style integration, no external sharing portal, no external result-sharing API, and no e-mail, HTTP or portal-based result delivery. |

### 6.1 Obligations on every agent

- Preserve all four exclusions; never implement them; never reintroduce them under another name or through indirect functionality.
- Never add a database structure, screen, command, query, workflow or integration whose purpose is to deliver an excluded function.
- Avoid dependencies that would effectively reintroduce an excluded function — for example a messaging, e-mail, HTTP-sharing or device-communication package added for an unrelated purpose.
- Check proposed work against these exclusions **before** implementation, and report any potential conflict before proceeding.

### 6.2 The distinction that governs the backlog

A function absent from RefLab and **not** one of these four is a gap to be closed. A function that **is** one of these four is a gap that must be left open, and any agent that proposes to build one is wrong. The four exclusions are never counted as missing functionality, never appear in the findings as defects, and never justify a task.

---
## 7. Consolidated Findings

*Every finding was verified directly against the source at the assessment baseline. "Confirmed behaviour" is what the code does; "expected behaviour" is what the three reference documents specify. Confidence is the certainty that the finding is real, not the severity of its effect.*

**How to read the Action column.** The Action column names the phase in which a finding is scheduled. Phases 1, 2 and 3 are complete, so a finding scheduled into one of them is work that has been carried out — **except** where that phase's own completion record reports a limitation or an item it did not deliver, and **except for F-56**, which was discovered after Phase 3 was delivered, was repaired by hand on 2026-12-11 and is **closed** (§7.9). The findings that remain **open** are those scheduled into Phase 4 or later. Each phase's completion record is the authority on what that phase actually delivered.

### 7.1 Findings — screens that render but do not work

| ID | Finding | Confirmed behaviour | Expected reference behaviour | Gap and impact | Evidence | Confidence | Action |
|---|---|---|---|---|---|---|---|
| **F-01** | **The reception screen has no view model and is therefore inert.** | `ReceptionView.xaml.cs` declares only `public ReceptionView() => InitializeComponent();` — no view-model parameter and no `DataContext` assignment. It is the only screen view that does this. `ViewLocator` resolves it from DI; `NavigationService.SwitchTo` publishes it to the shell's `ContentControl Content="{Binding CurrentView}"` without setting a DataContext, so the view inherits `ShellViewModel`. `ReceptionView.xaml` binds 19 members, of which the DataContext-level ones (`Cases`, `AuditTrail`, `SelectedCase`, `From`, `To`, `OpenOnly`, `LoadCommand`) do not exist on `ShellViewModel`. The row- and column-level bindings are correct and would resolve once the DataContext is right. | The reception desk shows the period's cases with each case's state and next action, and the print-audit trail for the selected case. | The view model is complete and correct — it sends `FollowUpCaseQuery`, `GetPatientOrderQuery` and `GetPrintAuditTrailQuery`, exposes all 19 members, and its two commands are bound. **Only the wiring is missing.** Impact: one of fourteen screens renders empty, its Refresh button is bound to a null command, and the laboratory's print-audit trail is never displayed anywhere in the product. The `d:DataContext="{d:DesignInstance Type=vm:ReceptionViewModel}"` design-time declaration masks the defect in the designer. | `src/RefLab.Presentation/Views/ReceptionView.xaml.cs:9`; `src/RefLab.Presentation/Navigation/NavigationService.cs` `SwitchTo`; `src/RefLab.Presentation/Navigation/ViewLocator.cs`; `src/RefLab.Presentation/Views/ReceptionView.xaml`; `src/RefLab.Presentation/ViewModels/ShellViewModel.cs`; `src/RefLab.Presentation/ViewModels/ReceptionViewModel.cs:62,91` | **High** | **Yes — Phase 1** |
| **F-02** | **The method-sheet and critical-values panel never loads.** | `MethodSheetPanelViewModel.LoadAsync(int testCode)` is `[RelayCommand] public`, generating `LoadCommand`. The panel is correctly instantiated at `PatientWorkView.xaml:223` with `DataContext="{Binding MethodSheet}"`, so the view model *is* wired — but `LoadCommand` is bound in no XAML and called from no code, so `MethodSheet` stays `null`, `HasContent` stays false, and the panel renders empty. | The reference's working screen shows the analysis description and the clinical notes of the analyte under entry beside the result field, together with the critical values. | Two implemented queries — `GetMethodSheetQuery` and `GetCriticalValuesQuery` — are never issued, and the analyst never sees the method sheet or the critical limits of the analyte they are entering a result for. | `src/RefLab.Presentation/ViewModels/Panels/MethodSheetPanelViewModel.cs:44-48`; `src/RefLab.Presentation/Views/Panels/MethodSheetPanelView.xaml`; `src/RefLab.Presentation/Views/PatientWorkView.xaml:223`; `src/RefLab.Application/Features/Results/GetMethodSheet.cs`, `GetCriticalValues.cs` | **High** | **Yes — Phase 1** |
| **F-03** | **The derivation panel's Clear command is bound nowhere.** | `DerivationPanelViewModel.ClearCommand` is generated and bound in no XAML file in the solution. The panel itself is correctly wired (`PatientWorkView.xaml:226`, `DataContext="{Binding Derivation}"`) and its four derivation commands are bound. | **The reference documents no "clear" action for the derivation panel.** | **This is not a parity gap.** It is a convenience command that no screen exposes. Impact is negligible; the correct disposition is to bind a Clear button or to delete the command, and to record it as such rather than as a defect. | `src/RefLab.Presentation/ViewModels/Panels/DerivationPanelViewModel.cs`; `src/RefLab.Presentation/Views/Panels/DerivationPanelView.xaml` | **High** | **Yes — Phase 1 (disposition decision)** |
| **F-04** | **The results-grid column headers are transposed relative to their content.** | In `ResultsGridControl.xaml`, the column headed `Column.Status` ("Status") binds `ClassificationText` — the abnormality classification — and the column headed `Column.Name` ("Name") binds `State` — the workflow state. All eight column bindings resolve correctly against `OrderTestDto`, and `ItemsSource="{Binding Tests}"` resolves against `PatientWorkViewModel.Tests`. | The reference's result grid carries the columns Result · Value · Unit · Flag · Reference ranges, with the work state reported separately. | Operator-facing mislabelling: the column showing "Ordered / Entered / Reviewed / Printed" is headed "Name", and the column showing "Low / High / Normal" is headed "Status". Low severity but visible on the busiest screen. | `src/RefLab.Presentation/Views/Controls/ResultsGridControl.xaml`; `src/RefLab.Presentation/Resources/Strings.xaml:109,129`; `src/RefLab.Application/Features/Patients/Dtos.cs:98-126` | **High** | **Yes — Phase 1** |

### 7.2 Findings — implemented operations with no user-facing control

| ID | Finding | Confirmed behaviour | Expected reference behaviour | Gap and impact | Evidence | Confidence | Action |
|---|---|---|---|---|---|---|---|
| **F-05** | **Six commands exist in working screens but have no control that invokes them.** | Per hosting view: `AccountingViewModel.ComputeCommissionCommand`, `AccountingViewModel.SetDefaultAccountTypeCommand`, `PatientWorkViewModel.AllocateIdentifierCommand`, `PatientWorkViewModel.AttachPictureCommand`, `PatientWorkViewModel.SaveAdditionalResultCommand`, `SendOutQueueViewModel.RecordDispositionCommand`. Each is generated by `[RelayCommand]` and each is absent from its own view's XAML. | The reference offers a commission calculation, the default account type, the accession-number allocation, the patient picture, an additional differential result, and a recorded sample withdrawal — all operator-facing. | Six documented operator functions are unreachable. Note that `ComputeCommissionQuery` and `SetDefaultAccountTypeCommand` *are* dispatched from the accounting screen's other code paths, so these are missing **controls**, not missing logic; the other four have no dispatch at all. | `src/RefLab.Presentation/ViewModels/AccountingViewModel.cs:147,202`; `PatientWorkViewModel.cs:258,466,554`; `SendOutQueueViewModel.cs:153`; hosting XAML files under `src/RefLab.Presentation/Views/` | **High** | **Yes — Phase 1** |
| **F-06** | **Twenty application operations are complete, tested and reachable from no screen.** | 20 of the 85 command/query types in `src/RefLab.Application` are referenced by no file in `src/RefLab.Presentation`: `AllocateOrderIdentifierQuery`, `BuildPatientGroupWorkSheetCommand`, `BuildTestGroupWorkSheetCommand`, `CalculateInternationalNormalisedRatioQuery`, `CreatePhysiologicalConditionCommand`, `EnterDerivedRatioCommand`, `EnterResultAndIssueReportCommand`, `GetClinicalRuleDefinitionsQuery`, `GetPatientHistoryQuery`, `GetPhysiologicalConditionsQuery`, `GetReferenceRangeForPatientQuery`, `ManageCoagulationProfilesCommand`, `ManageHaematocritProfilesCommand`, `ManageTestOutcomesCommand`, `PrintPatientIdCardCommand`, `PrintPatientInvoiceCommand`, `PrintPatientResultReportCommand`, `ProduceConsolidatedReportCommand`, `ProduceEmptyReportCommand`, `UpdatePhysiologicalConditionCommand`. The application layer performs no internal dispatch, so these are operator-unreachable rather than internally used. | The reference provides the work sheets, the patient invoice, the identity card, the empty report, the consolidated report, the patient history, the reference-value refresh, the derived-value write-back, the qualitative-outcome and coagulation-profile catalogues and the combined enter-and-issue workflow. | A quarter of the implemented capability cannot be invoked. Every one of these operations corresponds to a documented reference function or to a clinical-knowledge surface the baseline's own domain model requires to be maintainable. | Recomputed over `src/RefLab.Application/Features/`; `src/RefLab.Presentation/Common/RequestExecutor.cs` is the only MediatR channel out of the presentation layer | **High** | **Yes — Phase 2** |
| **F-07** | **Eight of the ten document producers cannot be reached from the product.** | Ten handlers call `IPdfExporter.ExportAsync`: the patient result report, the price list, the patient invoice, the patient ID card, the consolidated report, the empty report, the combined enter-and-issue report, and the two work-sheet generators. Only `PrintResultReportCommand` (one presentation reference) and `PrintPriceListCommand` (two) are reachable. | The reference prints the report, the receipt, the card, the work sheets, the history and the consolidated report. | The laboratory can issue one document. It cannot issue a receipt, a card, an empty report, a consolidated report or a work sheet. The newest operation in the baseline — `EnterResultAndIssueReportCommand`, the combined enter-and-issue workflow — has no user interface at all. | `grep -rl IPdfExporter src/RefLab.Application` → 10 handler files; per-command reference counts in `src/RefLab.Presentation` | **High** | **Yes — Phase 2** |

### 7.3 Findings — financial and data-integrity defects

| ID | Finding | Confirmed behaviour | Expected reference behaviour | Gap and impact | Evidence | Confidence | Action |
|---|---|---|---|---|---|---|---|
| **F-08** | **An order can be handed over and marked complete with nothing paid, and the payment number can be issued twice.** | `HandOverResultsCommand.Amount` is `decimal? = null`. The handler marks every test given, closes the order and marks it complete regardless of the amount. The payment number is computed in memory as `Select(payment => payment.Number).DefaultIfEmpty(0).Max() + 1`, so two concurrent hand-overs take the same number. | The reference settles the account before the results are delivered, and the receipt carries a safe number. | The order's completion state and the invoice can disagree — the laboratory believes the case is closed while nothing has been collected. Under concurrency, two payments carry the same sequential number. | `src/RefLab.Application/Features/Results/HandOverResults.cs:22,76-95`; `src/RefLab.Domain/Billing/Payment.cs` | **High** | **Yes — Phase 1** |
| **F-09** | **The accounting screen writes the payment comment into the default account type.** | `await _executor.SendAsync(new SetDefaultAccountTypeCommand(Comment));` — `Comment` is the payment's comment field on the same view model. | The default account type is a laboratory setting set on its own. | Setting the laboratory's default account type stores whatever the operator last typed as a payment comment. The account-type setting is therefore effectively unwritable. | `src/RefLab.Presentation/ViewModels/AccountingViewModel.cs:206` | **High** | **Yes — Phase 1** |
| **F-10** | **The negotiated price list never affects what a patient is charged.** | `OrderTestsHandler` sets every test's price from `definition.PatientPrice`. `PriceList` appears nowhere in `OrderTests.cs` and is read only by `PrintPriceListHandler`. `PatientOrder.PriceMethod` and `ReferringParty.PriceMethod` are stored and never assigned. The referring party is not consulted during ordering. | A patient referred by a contracting party is charged from that party's price list; a patient referred by a physician with no list is charged the standard patient price; the account shows the price actually charged. | The price list is maintained and printed and then ignored at the moment of pricing. A laboratory that believes its negotiated prices govern its billing is wrong, and the printed price list is misleading evidence. | `src/RefLab.Application/Features/Results/OrderTests.cs:126`; `src/RefLab.Application/Features/Parties/ManagePriceLists.cs`; `src/RefLab.Application/Features/Parties/PrintPriceList.cs`; `src/RefLab.Domain/Billing/PriceList.cs`; `src/RefLab.Domain/Billing/ReferringParty.cs:80` | **High** | **Yes — Phase 4** |
| **F-11** | **An abbreviation's text can never be amended.** | The handler calls only `abbreviation.UpdateMeaning(request.Meaning)`. `request.Text` is accepted by the command and required by the validator, and is dropped on update. | A catalogue entry's text is amended through the same screen that creates it. | A mistyped abbreviation can have its expansion corrected but never its text, so the screen's edit form misrepresents what it saved. | `src/RefLab.Application/Features/Catalogue/ManageAbbreviations.cs:40-58` | **High** | **Yes — Phase 1** |
| **F-12** | **Sign-in is distinguishable for an unknown operator name and for a wrong password, and failures are neither logged nor throttled.** | An unknown name raises `NotFoundException(nameof(Operator), normalizedName)`; a wrong password raises `ForbiddenException("The operator name or the password is incorrect.")`; an inactive account raises a third, distinct message. Three different exception types and three different messages. The handler records no failure and applies no delay or counter. | The reference shows one permission message and does not distinguish failure modes to the caller. | The operator roster can be enumerated by anyone who can reach the sign-in screen, and repeated guessing is unthrottled. The distinction is observable in the message the operator sees. | `src/RefLab.Application/Features/Identity/SignIn.cs:53-70` | **High** | **Yes — Phase 1** |
| **F-13** | **The `AllocateOrderIdentifierQuery` record declares its two leading segments in the opposite order to the command it mirrors.** | `AttachOrderIdentifierCommand(OrderId, LeadingSegment, PersonKey, MiddleSegment, DisplayCode, TrailingCharacter)` declares leading-then-person. `AllocateOrderIdentifierQuery(PersonKey, LeadingSegment, MiddleSegment, DisplayCode, TrailingCharacter)` declares person-then-leading. The handler compensates by passing `request.LeadingSegment` and `request.PersonKey` explicitly to `IdentifierAllocator.Allocate(leadingSegment, personKey, …)`. | The accessor identifier's positions 1–2 and 3–4 are positional protocol and are not interchangeable. | **A latent defect, not a live one.** The handler is correct today. But the query is one of the twenty unreachable operations (F-06), and any caller that constructs it positionally — which is how the presentation layer constructs every other command — silently transposes positions 1–2 and 3–4, reproducing exactly the accession transposition that has just been corrected. Wiring the query into the screen is therefore a task that can reintroduce a data-integrity defect. | `src/RefLab.Application/Features/Patients/AllocateOrderIdentifier.cs:23-25,41-45`; `src/RefLab.Application/Features/Patients/AttachOrderIdentifier.cs:26-32`; `src/RefLab.Domain/Rules/IdentifierAllocator.cs:33-38`; `src/RefLab.Domain/ValueObjects/OrderIdentifier.cs:89-110` | **High** | **Yes — Phase 2 (before the query is exposed)** |

### 7.4 Findings — reporting defects

| ID | Finding | Confirmed behaviour | Expected reference behaviour | Gap and impact | Evidence | Confidence | Action |
|---|---|---|---|---|---|---|---|
| **F-14** | **The paper size and the margins are hard-coded.** | `QuestPdfExporter.cs:50` sets `page.Size(QuestPDF.Helpers.PageSizes.A4)` and `:51` sets `page.Margin(2, Unit.Centimetre)`. `QuestPdfReportRenderer.cs:40` hard-codes A4 again. `LaboratorySettings.PaperSize`, `LeftMargin`, `RightMargin`, `TopMargin` and `BottomMargin` are editable and persisted and are read by nothing. | The paper size is A4 or A5; the margins are adjustable; the top margin may be raised to 8 cm for pre-printed stationery. | A laboratory that configures A5 receives A4. Pre-printed letterhead cannot be used because the top margin is fixed at 2 cm. | `src/RefLab.Infrastructure/Reports/QuestPdfExporter.cs:50-51`; `src/RefLab.Infrastructure/Reports/QuestPdfReportRenderer.cs:40`; `src/RefLab.Domain/Configuration/LaboratorySettings.cs:86,163-172` | **High** | **Yes — Phase 5** |
| **F-15** | **The laboratory's own identity on printed output is a constant in the report layer.** | `ReportBranding` holds `EnglishSystemName = "real lab system"`, `ArabicSystemName`, `EnglishTagline` and `CurrencyCode = "EGP"` as constants. `LaboratorySettings` carries `GlobalHeaderText`, `GlobalHeaderSecondaryText`, `ReportFooterText`, `LabLogoPath`, `ReportLogoPath`, `LogoWidthPx`, `LogoHeightPx`, `DoctorName`, `DoctorSignature`, `ThanksText`, `BackgroundColour` and `DefaultCurrencyCode` — all editable, all persisted, none of them read by the renderer. | Every document carries the laboratory's own identity, its header and footer, its logo and its doctor's signature. | Two laboratories cannot be served by the same build. The customer-facing identity of the product is the reference product's identity. | `src/RefLab.Infrastructure/Reports/ReportBranding.cs`; `src/RefLab.Domain/Configuration/LaboratorySettings.cs:101-190` | **High** | **Yes — Phase 5** |
| **F-16** | **The configured currency reaches nothing at all.** | `LaboratorySettings.DefaultCurrencyCode` is written and read back into DTOs but consumed by nothing. New orders are created with the compile-time constant `LabCurrency.Code = "EGP"`; both stock-take queries are passed the same constant; the report prints the hard-coded `ReportBranding.CurrencyCode`. | The receipt's currency is configurable; the account, the stock take and the document agree on it. | Changing the currency in the settings changes nothing — not the order, not the stock take, not the document. | `src/RefLab.Presentation/Common/LabCurrency.cs:39`; `src/RefLab.Presentation/ViewModels/PatientPanelViewModel.cs:145`; `src/RefLab.Presentation/ViewModels/AccountingViewModel.cs:174,192`; `src/RefLab.Infrastructure/Reports/ReportBranding.cs` | **High** | **Yes — Phase 5** |
| **F-17** | **The configured report footer is overwritten by a literal.** | The builders put `$"Issued on: {reportingDate}    Sent to: {patient.Name}"` into the footer slot, replacing `LaboratorySettings.ReportFooterText`. | The report footer is the laboratory's own configurable footer. | The configured footer never appears on a document; a customer cannot put its own contact rule or address on the report. | `src/RefLab.Application/Features/Results/LaboratoryReportBuilder.cs:134`; `src/RefLab.Application/Features/Results/PrintPatientResultReport.cs:178` | **High** | **Yes — Phase 5** |
| **F-18** | **The report pipeline has two divergent compositions, and one of them is discarded.** | `QuestPdfReportRenderer.RenderLaboratoryReport` builds a QuestPDF `Document` at line 36 and then returns a plain `ReportDocument` DTO at line 134 — the composed document is thrown away. `QuestPdfExporter.ExportAsync` composes the PDF independently. The two layouts already disagree: the exporter places the logo and the signature in the content column, the renderer places the signature in the page footer. | One document composition. | Every renderer change must be made in two places that are already out of step, and the discarded composition makes "the renderer" a misleading term of art for the next agent. | `src/RefLab.Infrastructure/Reports/QuestPdfReportRenderer.cs:36,134,151`; `src/RefLab.Infrastructure/Reports/QuestPdfExporter.cs:47-146` | **High** | **Yes — Phase 5** |
| **F-19** | **The report sequence is a process-local counter and the configured origin is ignored.** | `PrintSequenceGenerator` holds `private long _next = 1984;` and returns `Interlocked.Increment(ref _next) - 1`. It is registered as a singleton, so each process keeps its own series. `LaboratorySettings.ReportSequenceStart` is never applied. The generator's own comment states that the counter "is held in memory until Phase 4 persists it alongside the laboratory settings". | The report numbering is a single series for the laboratory, shown on the printed document. | Two workstations on one database issue overlapping report numbers, so the print audit cannot distinguish two documents. This is the single blocker to running the product on more than one workstation. | `src/RefLab.Infrastructure/Reports/PrintSequenceGenerator.cs:16-19`; `src/RefLab.Domain/Configuration/LaboratorySettings.cs:89` | **High** | **Yes — Phase 3** |
| **F-20** | **The print audit is written by only three of the ten document generators, and the audit screen cannot tie a sequence number to an order.** | `PrintAudit` rows are created by three handlers; the seven other generators write no audit row. `AuditView.xaml` renders the audit without the `OrderTestId` that `PrintAuditDto` carries. | Every issued document writes an audit record; the administrator can establish who printed what, how many times and when. | The "who printed what" trail is incomplete across the document families, and on the audit screen a sequence number cannot be traced to a visit. | `src/RefLab.Domain/Auditing/PrintAudit.cs`; `src/RefLab.Application/Features/Auditing/Dtos.cs:9-19`; `src/RefLab.Presentation/Views/AuditView.xaml:35-38` | **Medium** | **Yes — Phase 5** |
| **F-21** | **The treating physician never appears on any printed document.** | `PatientOrder.TreatingPhysicianCode` is set at registration and read by the billing and stock-take queries, but appears in no report builder and no renderer. | The report's patient band carries "Referred By". | The issued document does not name the clinician who requested the work — a material omission on a clinical report and on a commercial one. | set at `src/RefLab.Application/Features/Patients/RegisterPatient.cs:117`; absent from `LaboratoryReportBuilder.cs`, `PrintPatientResultReport.cs`, `QuestPdfExporter.cs`; present in `RunStockTakeByPhysicianOrParty.cs` | **High** | **Yes — Phase 5** |

### 7.5 Findings — configuration, workflow and clinical gaps

| ID | Finding | Confirmed behaviour | Expected reference behaviour | Gap and impact | Evidence | Confidence | Action |
|---|---|---|---|---|---|---|---|
| **F-22** | **Sixteen laboratory settings are persisted and read by nothing.** | Beyond the paper, margins, identity, currency and footer already listed: `LayoutText`, `BackgroundColour`, `GlobalHeaderSecondaryText`, `ReportLogoPath`, `LogoWidthPx`/`LogoHeightPx` (the logo is rendered with `.FitArea()`), `HistoryDisplayMode`, `IsWorkSheetPrinted`, `IsBarcodeAutoCreated`, `DefaultAccountType`, `ReportSequenceStart` and both `ConnectionReceiptHeader`/`ConnectionReceiptFooter` are editable and consumed by nothing. | Each documented setting affects the product. | The administration screen gives the operator the appearance of control that does not exist. The largest single cause of the "configured but ignored" class. | `src/RefLab.Domain/Configuration/LaboratorySettings.cs`; consumption search across `src/`; `src/RefLab.Application/Features/Configuration/`; `src/RefLab.Application/Features/Reporting/` | **High** | **Yes — Phase 5 and Phase 6** |
| **F-23** | **The patient history is never written and never appears in a report.** | `PatientHistory.Create` has **no production call site** — the only references are the entity, the DTO projection and the read handler. The `PatientHistories` table therefore stays empty, `GetPatientHistoryQuery` is unreachable, and the report builder never includes a previous result. | A repeated test's previous result is inserted into the current report automatically; the behaviour can be switched off; previous results can be selected by hand; the history can be issued as its own document; a history may cover several patients. | The reference's longitudinal clinical function is entirely absent: the capture does not exist, so there is nothing for the presentation to show. **The capture and the presentation must be built together.** | `src/RefLab.Domain/Patients/PatientHistory.cs:61-68`; `src/RefLab.Application/Features/Patients/GetPatientHistory.cs`; `src/RefLab.Infrastructure/Persistence/Configurations/PatientConfigurations.cs:214-220` | **High** | **Yes — Phase 6** |
| **F-24** | **The patient search supports two of the eight documented criteria.** | `SearchPatientsQuery(string? Name, string? Phone, PageRequest Page)` filters by a name substring and by a phone-or-mobile substring, then pages. | Search by name, treating physician, sex, age, telephone or card number, test, within a date period, and by the state of the work — not entered, not reviewed, not printed, not handed over. | The reference's result-state filters are the laboratory's work-control mechanism and are entirely absent. | `src/RefLab.Application/Features/Patients/SearchPatients.cs` | **High** | **Yes — Phase 7** |
| **F-25** | **The statistics omit two documented breakdowns and any per-operator measure, and present no chart.** | `LaboratoryStatisticsDto` carries `ByMonth`, `BySex`, `BySubGroup`, `ByYear`, `ByMonthAndSex`, `RequestRates` and `SamplesByYear`. `PerformanceStatisticsDto` carries laboratory-wide reviewed, printed, handed-over and critical counts and an average turnaround. There is no referring-party breakdown, no account-type breakdown and no per-operator series; the screen renders tables only. | Patient count by sex, referring party and account type; per-operator production capacity; filterable and groupable by period, case status, patient type and account; presented as charts with counts and percentages. | Three documented statistical products are missing. | `src/RefLab.Application/Features/Statistics/Dtos.cs:19-31,54`; `src/RefLab.Application/Features/Statistics/GetLaboratoryStatistics.cs`, `GetPerformanceStatistics.cs`; `src/RefLab.Presentation/Views/StatisticsView.xaml` | **High** | **Yes — Phase 7** |
| **F-26** | **The attendance register cannot be read back, and the screen records only one of the four events.** | `RecordAttendanceCommand` accepts all four event types and the handler implements all four. `AuditViewModel.RecordAttendanceAsync` always sends `AttendanceEventType.StartedWork`, and the `Attendance` collection is populated only with the entry just recorded — there is no query that lists the register. | The administrator sees each operator's entry and exit times and can establish overtime and lateness. | The figure the reference's attendance register exists to produce cannot be derived, because the register cannot be read. | `src/RefLab.Application/Features/Auditing/RecordAttendance.cs:53-66`; `src/RefLab.Presentation/ViewModels/AuditViewModel.cs:66-75` | **High** | **Yes — Phase 7** |
| **F-27** | **The turnaround period is stored and never used.** | `TestDefinition.TestTime` and `OrderTest.Timeout`/`TakeTime` are stored; no rule derives an expected completion time and nothing displays one. | Each test carries a turnaround period and the program computes the time at which the patient's result is expected. | The laboratory cannot tell the operator when a result is due. | `src/RefLab.Domain/ClinicalKnowledge/TestDefinition.cs`; `src/RefLab.Domain/Patients/OrderTest.cs` | **Medium** | **Yes — Phase 6** |
| **F-28** | **Ordering a test group is not offered as one action.** | `OrderTestsCommand.GroupMembers` carries a test-code-to-main-test mapping that no screen populates, and `CreateTestGroupCommand` moves tests into a group without recording a main test. | A whole group is added to a patient in one action; an individual member can be removed again. | The model can express group membership, but the bench efficiency the reference describes — a renal profile as one action — is not available. | `src/RefLab.Application/Features/Results/OrderTests.cs:22`; `src/RefLab.Application/Features/Catalogue/CreateTestGroup.cs`; `src/RefLab.Domain/Patients/OrderTest.cs` | **High** | **Yes — Phase 6** |
| **F-29** | **There is no reusable per-test comment catalogue, and the automatic interpretive comment has no administration surface.** | No test-level comment entity or table exists; `ReferenceRange.LowComment`/`HighComment` cover only the range case and the per-result comment is free text. The qualitative outcome vocabulary that `ResultClassificationPolicy.ClassifyQualitative` consumes is maintained by `ManageTestOutcomesCommand`, which is unreachable (F-06). | A comment registered against a test is offered in a drop-down under the report and inserted on selection; an automatic interpretive text is defined per parameter and per outcome state. | Two distinct reference mechanisms are absent: the operator-selectable comment catalogue and the administration surface for the automatic interpretive text. | `src/RefLab.Domain/ClinicalKnowledge/ReferenceRange.cs`; `src/RefLab.Application/Features/Catalogue/ManageTestOutcomes.cs`; `src/RefLab.Domain/Rules/ResultClassificationPolicy.cs:102-138` | **High** | **Yes — Phase 6** |
| **F-30** | **The culture report's antibiotic attribute is not selectable.** | `Antibiotic` carries the scientific name, the common names and the susceptibility, and the catalogue is editable, but nothing lets the operator choose which attribute the report prints. | The culture report may show the susceptibility, the reference name or the commercial name for each element, selected in the report. | Low impact: the data is present and the choice is cosmetic. | `src/RefLab.Domain/Microbiology/Antibiotic.cs`; `src/RefLab.Application/Features/Microbiology/` | **Medium** | **Yes — Phase 6 (Low priority within the phase)** |
| **F-31** | **The bilingual operation covers static captions only.** | `FlowDirection="LeftToRight"` appears 27 times across 21 XAML files, including the shell and every screen view; only `Views/Controls/PatientPanelControl.xaml` is right-to-left, and no code path sets direction. 85 assignment sites set `ErrorMessage` or `StatusMessage` to English literals, and all of `RequestExecutor.Describe` returns English sentences. | A user-visible language switch with complete right-to-left support, and localised validation and status messages. | The dictionary mechanism itself is correct and in parity — the overlay guarantees no caption is lost — but the two runtime behaviours the reference demonstrates are absent. | `src/RefLab.Presentation/Common/UiLanguageService.cs`; `src/RefLab.Presentation/Common/RequestExecutor.cs`; 27 XAML `FlowDirection` occurrences; 85 message assignment sites | **High** | **Yes — Phase 8** |

### 7.6 Findings — deployment, operability and shared-database correctness

| ID | Finding | Confirmed behaviour | Expected reference behaviour | Gap and impact | Evidence | Confidence | Action |
|---|---|---|---|---|---|---|---|
| **F-32** | **There is no installation or configuration path.** | The connection string is read only from `REFLAB_CONNECTION_STRING` with a LocalDB fallback; there is no configuration file, no installer and no first-run setup. `DatabaseInitializer.MigrateAsync` exists and is registered but never invoked — an architecture test enforces that it is not invoked. | The database server the client uses is part of the settings; the status strip names the database; a database backup is part of the settings. | A customer cannot be given the product. Every workstation must be configured by environment variable before it can start. | `src/RefLab.Presentation/Bootstrap/CompositionRoot.cs:60-80`; `src/RefLab.Infrastructure/Persistence/DatabaseInitializer.cs`; `tests/RefLab.Application.Tests/Architecture/PresentationLayerBoundaryTests.cs:362-363` | **High** | **Yes — Phase 9** |
| **F-33** | **The clinical catalogue is never loaded into a database, and no administrator account exists.** | `ClinicalCatalogueSeeder.SeedAsync` implements a dry-run-capable, conflict-reporting seed of the embedded catalogue and is invoked from the test suite only. No code path provisions an operator: sign-in requires an existing operator row, and the only operator-creation path is behind the sign-in screen. | A fresh installation has a usable catalogue and a way in. | A fresh database has nothing to order and no account to sign in with. | `src/RefLab.Infrastructure/Persistence/Seeding/ClinicalCatalogueSeeder.cs`; `src/RefLab.Application/Features/Identity/SignIn.cs`; `src/RefLab.Infrastructure/Persistence/Seeding/SeedData/clinical-catalogue.json` | **High** | **Yes — Phase 9** |
| **F-34** | **There is no optimistic concurrency anywhere.** | `ConcurrencyException` is defined and mapped to an operator-facing message, but no handler throws it and no entity carries a concurrency token. | Two workstations on one database behave correctly. | Two operators editing the same order silently overwrite each other; the last write wins with no signal. | `src/RefLab.Application/Common/ConcurrencyException.cs`; `src/RefLab.Presentation/Common/RequestExecutor.cs:77`; no row-version in `src/RefLab.Infrastructure/Persistence/Configurations/` | **High** | **Yes — Phase 3** |
| **F-35** | **A failed operation leaves no durable diagnostic trace.** | `LoggingBehavior` logs every request name, its duration and its failure through `ILogger`. No durable sink is configured: the default host builder's console and debug providers are not observable in a WPF application launched from a shortcut, and no file sink exists. | — | A support engineer at a customer site has no evidence to work from. | `src/RefLab.Application/Behaviors/LoggingBehavior.cs`; `src/RefLab.Presentation/Bootstrap/CompositionRoot.cs`; no file-logging registration in `src/` | **Medium** | **Yes — Phase 9** |
| **F-36** | **No backup, restore or export capability exists.** | A search across `src/` finds no backup, restore, import or export operation. | A database backup is part of the reference's settings chapter. | The laboratory cannot protect or recover its data. | absence across `src/` | **Medium** | **Yes — Phase 9** |
| **F-37** | **Twenty-eight requests carry no permission requirement, and several of them expose laboratory-wide sensitive data to any signed-in operator.** | **85** request types in `src/RefLab.Application`; **57** declare `IRequirePermission` and **28** do not — **25 read-only queries plus 3 state-mutating commands**. *(Counts established by reflection over the compiled assembly, which is authoritative: a static regex over source mis-counts multi-line record declarations.)* The material ones: `GetPrintAuditTrailQuery` reads the whole laboratory's print audit, including the report sequence numbers the domain itself calls a confidentiality mechanism; `GetPaymentsQuery` reads the whole payment ledger while **writing** a payment requires `ManageAccounting`; `SearchPatientsQuery`, `GetPatientOrderQuery`, `GetPatientHistoryQuery`, `GetCultureResultsQuery`, `GetSendOutQueueQuery` and `FollowUpCaseQuery` read patient PHI; `GetLaboratoryStatisticsQuery` and `GetPerformanceStatisticsQuery` read laboratory-wide performance. Of the three ungated mutating commands, `SignInCommand` must be callable unauthenticated and `ChangeOwnPasswordCommand` is correctly designed — the target operator is taken from the session, never from the caller, and the current password is verified — so neither is a defect. **`RecordAttendanceCommand` is the only ungated write not justified by design.** | The reference restricts the follow-up and administration detail to the administrator, and states that the system settings are not searchable by ordinary operators. | A signed-in operator with **zero** permissions can read the laboratory-wide print audit, the payment ledger, the patient register, the medical history and the performance statistics. Reading cash is ungated while writing it is gated. This is an authorisation-granularity gap, not an authentication bypass: the navigation service refuses to open any screen before sign-in. | `src/RefLab.Application/Features/Auditing/GetPrintAuditTrail.cs:12`; `Features/Billing/GetPayments.cs:14`; `Features/Patients/SearchPatients.cs:12`, `GetPatientOrder.cs:12`, `GetPatientHistory.cs:11`; `Features/Microbiology/GetCultureResults.cs:14`; `Features/SendOut/GetSendOutQueue.cs:14`; `Features/Statistics/`; `Features/Auditing/RecordAttendance.cs:14`; `src/RefLab.Domain/Auditing/PrintAudit.cs:14-17`; `src/RefLab.Presentation/Navigation/NavigationService.cs` `SwitchTo` | **High** | **Yes — Phase 1** |

### 7.7 Findings — security and access control (runtime-verified)

*Established by reflection over the compiled application assembly and by nine passing scratch tests against the real MediatR pipeline. The full evidence is in the delivered security audit (Appendix C).*

| ID | Finding | Confirmed behaviour | Impact | Confidence | Action |
|---|---|---|---|---|---|
| **F-38** | **Sign-in leaks the operator roster through a timing oracle.** The handler throws at `SignIn.cs:55` **before** it reaches the password verification at `:58`, so an unknown name performs **zero** PBKDF2 derivations while a wrong password performs the full 210,000-iteration PBKDF2-HMAC-SHA256. | `src/RefLab.Application/Features/Identity/SignIn.cs:55,58`; `src/RefLab.Infrastructure/Security/Pbkdf2PasswordHasher.cs:27`. Verified: 0 versus 1 `Verify` calls. | An unauthenticated caller can distinguish a valid operator name from an invalid one by response time alone, even if the message text is unified. | **High** | **Yes — Phase 1** |
| **F-39** | **The administrator bypass is dead code and the administrator flag confers no runtime authority.** `Operator.Has(permission) => IsAdministrator \|\| _permissions.Contains(permission)` is **never called anywhere in `src/`**. The enforced path is `SessionCurrentUser.HasPermission` -> `_permissions.Contains(permission)`, with no administrator term. `UpdateOperatorCommand` also cannot set `IsAdministrator`, so no existing account can become one. | `src/RefLab.Domain/Identity/Operator.cs:141`; `src/RefLab.Infrastructure/Session/SessionCurrentUser.cs:29`; `src/RefLab.Presentation/Common/OperatorSession.cs:28-32`; `src/RefLab.Application/Features/Identity/UpdateOperator.cs:15`. Verified by execution: an administrator with zero explicit grants is denied by the real behaviour. | Fail-closed, so no privilege escalation — but the model shown to the administrator (the flag, `Operator.Has`, the UI) is **not** the model that is enforced. An administrator who has not been explicitly granted all fifteen permissions is denied everything. | **High** | **Yes — Phase 1 (P1-13). Resolved by the owner: DEC-21.11 = OPT-A** |
| **F-40** | **There is no last-administrator guard, and no supported recovery path.** `UpdateOperatorHandler` deactivates any operator unconditionally; `AssignOperatorPermissionsHandler` revokes every grant not submitted, and an empty set is accepted with `ConfirmClearAll`. An operator holding `ManageOperators` can also deactivate themselves. | `src/RefLab.Application/Features/Identity/UpdateOperator.cs:52`; `Features/Identity/AssignOperatorPermissions.cs:87-93`. Verified by two passing scratch tests: the only administrator was deactivated, and the only administrator's permissions were cleared to an empty set. | A single `ManageOperators` holder can permanently remove all administrative access to the laboratory. Because F-39 means the flag confers nothing and no command can grant it, **there is no recovery path except direct database intervention.** | **High** | **Yes — Phase 1 (Critical)** |
| **F-41** | **Two permissions are never enforced on any request.** `Permission.SearchPatients` (ordinal 3) and `Permission.ViewStatistics` (ordinal 13) are declared, shown in the permission picker, grantable and revocable — and enforce on **zero** requests. | Reflection over the compiled assembly: both enforce on 0 requests. `src/RefLab.Domain/Identity/Permission.cs:36,66`. | The permission picker offers the administrator a control that does nothing — false assurance about access control. | **High** | **Yes — Phase 1** |
| **F-42** | **Permission denials are never logged.** MediatR executes open behaviours in registration order, first registered = outermost, and the order is validation -> **authorization** -> logging -> domain-exception. The authorization behaviour therefore throws *outside* the logging behaviour, and the refusal is never recorded. | `src/RefLab.Application/ApplicationServiceCollectionExtensions.cs:28-31`; `Behaviors/LoggingBehavior.cs:47-55`. Verified: a capturing logger recorded zero entries for a permission denial. | Failed authorisation attempts — the events a support engineer or an auditor would most want — are invisible. | **High** | **Yes — Phase 1** |
| **F-43** | **Payment records carry no operator identity.** `Payment.Create` takes no operator, `PaymentDto` has no operator field, and `RecordPaymentHandler` does not even inject `ICurrentUser`. The hand-over payment is likewise unattributable. | `src/RefLab.Domain/Billing/Payment.cs:62-93`; `Application/Features/Billing/RecordPayment.cs:34-39`; `Features/Billing/Dtos.cs:9-21`; `Features/Results/HandOverResults.cs:74-84`. | Cash taken at the desk has no audit trail. Registration, result entry, review, print and hand-over all record the operator; the money intake is the one that does not. | **High** | **Yes — Phase 1 (P1-15) and Phase 3. Resolved by the owner: DEC-21.12 = OPT-C** |
| **F-44** | **There is no permission-based gating in the presentation layer at all.** A search for `HasPermission` and `Permission.` across `src/RefLab.Presentation/` returns zero hits. Every screen is visible and navigable to every signed-in operator; only the in-process action is refused, after the click, as a generic error. | `src/RefLab.Presentation/` — no hits. | The operator sees controls they cannot use, and the refusal arrives late and generically. Combined with F-37 the screens themselves disclose which data exists. | **Medium** | **Yes — Phase 8** |

### 7.8 Findings — business rules and data integrity (runtime-verified)

*Established by reading the source with `path:line` on every claim, and by probe tests executed against the real EF Core stack. The full evidence is in the delivered business-rule audit (Appendix D).*

| ID | Finding | Confirmed behaviour | Impact | Confidence | Action |
|---|---|---|---|---|---|
| **F-45** | **The order discount is unreachable, so the discount is always zero.** `SetAmounts` is called once and passes `order.Discount` into itself; nothing ever writes `Discount`. `TotalPriceAfterDiscount == TotalPrice == CommissionBaseAmount` always. The project's own `OrderAmountsTests.cs:34-36` asserts this behaviour. | `src/RefLab.Application/Features/Results/OrderTests.cs:156-166`; `tests/RefLab.Application.Tests/.../OrderAmountsTests.cs:34-36`. | The reference's discount is an account-level figure reported in the stock take. RefLab carries the field and never sets it, so a laboratory cannot discount an account at all — and the stock take's discount figure is structurally always zero. | **High** | **Yes — Phase 4** |
| **F-46** | **A payment may exceed the balance, and a negative payment is possible at the domain level.** No balance check exists anywhere; `Money.Create` and `Payment.Create` have no sign guard. | `src/RefLab.Application/Validation/BillingValidators.cs:93-107`; `src/RefLab.Domain/ValueObjects/Money.cs:43-56`; `Domain/Billing/Payment.cs:62-91`. | A negative or over-payment can be persisted. The money model's arithmetic is sound; the *bounds* are not enforced. | **High** | **Yes — Phase 1** |
| **F-47** | **Eight `OrderTest` mutators carry no release guard** and can be called after a result has been reviewed, printed or handed over — including `AttachReferenceSnapshot`, which reclassifies an already-reported result against a new range. | `src/RefLab.Domain/Patients/OrderTest.cs:345,361,426,434,441,450,457,472` (the guarded mutators are `:371-379`, `:404-409`). | The result lifecycle's *write* side is less protected than its *read* side. A reviewed result can still have its price, state or reference snapshot changed. | **High** | **Yes — Phase 1** |
| **F-48** | **Seven `OrderTest` mutators write without audit attribution.** `SetPrice` — the one that changes money — leaves no trace, while `RecordAmendment` is used by the review and print paths. | `src/RefLab.Domain/Patients/OrderTest.cs:414-472` versus `RecordAmendment` at `:490`. | The order's own amendment history does not cover the changes that matter commercially. | **High** | **Yes — Phase 4** |
| **F-49** | **Creating a haematocrit or coagulation profile throws `DbUpdateConcurrencyException`.** The handlers call `Add` and then `Update`, which flips the EF state to `Modified` and issues an UPDATE against a row that was never inserted. | `src/RefLab.Application/Features/Catalogue/ManageLaboratoryProfiles.cs:160-162,271-273`. **Executed and confirmed.** | The clinical-knowledge administration screens that Phase 2 exposes cannot create a profile. | **High** | **Yes — Phase 2** |
| **F-50** | **The 902-test suite cannot detect F-49.** The application tests use a fake `DbContext` whose `UpdateEntity` is a list operation, so it cannot model EF's state machine; the integration suite, which uses real EF, has **zero** coverage of those two commands. | `tests/RefLab.Application.Tests/Fakes/` (fake context); `tests/RefLab.Integration.Tests/` — no coverage of the profile commands. | A green suite is **not** evidence that a handler works against EF. This is a systemic gap in the test strategy, not one test. | **High** | **Yes — Phase 1 and §14.4** |
| **F-51** | **Three state-mutating commands have no validator.** `ManageHaematocritProfilesCommand`, `ManageCoagulationProfilesCommand` and `ManageTestOutcomesCommand` are accepted with no FluentValidation validator. | `src/RefLab.Application/Features/Catalogue/ManageLaboratoryProfiles.cs:90,199`; `Features/Catalogue/ManageTestOutcomes.cs:62`; 78 of the 83 request records have one. | Clinical content can be persisted unvalidated. | **High** | **Yes — Phase 2** |
| **F-52** | **The accession number and the barcode carry no uniqueness protection** — no unique index, no domain check — although the code's own documentation states the identifier is "issued once and never changes". | `src/RefLab.Infrastructure/Persistence/Migrations/20261110103458_InitialCreate.cs:445,461`; `src/RefLab.Application/Features/Patients/AttachOrderIdentifier.cs:66-72`. | Two patients can be filed under one accession number, and the barcode on the specimen label then points at the wrong visit. Depends on the owner decision in §21.5. | **High** | **Yes — Phase 3** |
| **F-53** | **The document is written to disk before the database save commits.** The print paths export the PDF and then save; the file/DB atomicity is described in the code comments as a transaction, but no explicit transaction exists anywhere in the solution. | `src/RefLab.Application/Features/Results/PrintResultReport.cs` and `EnterResultAndIssueReport.cs`; 50 `SaveChangesAsync` call sites, one per handler, and zero `BeginTransaction`/`TransactionScope`. | A failed save leaves an orphaned PDF on disk that no audit row accounts for. | **Medium** | **Yes — Phase 5** |
| **F-54** | **Enums are stored as integers with no string conversion**, while the permission set is stored as a comma-joined name list whose unrecognised names are **silently dropped** on deserialize. | `src/RefLab.Infrastructure/Persistence/Converters/PersistenceConverters.cs:162-180`; no `HasConversion<string>()` anywhere. | A corrupted permission string quietly *reduces* authority with no error. | **Medium** | **Yes — Phase 3** |
| **F-55** | **Rounding is inconsistent and is untested against the real provider.** Clinical values round explicitly to two decimals away from zero at twelve call sites, none of them in a money path; money rounds nowhere; `Percentage.Apply` yields values such as §4.16625` that the database silently rounds. The whole test suite runs on SQLite, which ignores the declared column scale. | 12 rounding call sites; money is uniformly `decimal(18,4)` with explicit `HasPrecision`; SQLite in-memory in both test suites. | A rule written from the test evidence could be wrong against SQL Server. | **Medium** | **Yes — Phase 3 (measure) and Phase 6 (rules)** |

### 7.9 Findings introduced or confirmed by the review of the three delivered phases

| ID | Finding | Evidence | Impact | Confidence | Action |
|---|---|---|---|---|---|
| **F-56** | **The Phase 3 migration set could not be applied: two migrations carried the same copy-paste error.** The delivered set created `IX_PriceLists_TestSimpleName_PriceListName` on `PriceLists` twice — once in the fourth migration (`AddUniqueIndexOnPatientOrdersLegacyIdentifier`) and once in the fifth (`AddUniqueIndexOnPatientOrdersBarcode`) — so the chain failed on the second occurrence and the accession-number unique index was never created. **Both migrations were repaired by hand on 2026-12-11**: the fourth now creates `IX_PatientOrders_LegacyIdentifier` over `PatientOrders.LegacyIdentifier` and the fifth creates `IX_PatientOrders_Barcode` over `PatientOrders.Barcode`, each unique and filtered to the rows that carry a value. | `src/RefLab.Infrastructure/Persistence/Migrations/20261210125644_AddUniqueIndexOnPatientOrdersLegacyIdentifier.cs` and `20261210125649_AddUniqueIndexOnPatientOrdersBarcode.cs`, method `Up`, at commit `a825468` | **Resolved.** The chain applies, and the owner applied all eleven migrations in order on 2026-12-11 to a development database dropped and recreated from scratch, with no failure. DEC-21.5 = OPT-A (the accession number is unique, always) is now physically in the schema, and the deployment path is open. | **High** | **CLOSED — 2026-12-11.** The permanent guard of §13.3 and VG-16 remains. |
| **F-57** | **Seven test methods in one file asserted against a stub that had not been cleared.** The stub mediator accumulates every request it is given, so an assertion of the form *no request was sent* failed against the requests that the arrangement itself had produced. The tests were corrected by clearing the stub immediately before the action under test. | `tests/RefLab.Presentation.Tests/ViewModels/PatientWorkViewModelTests.cs` — six sites now begin the action with `mediator.Sent.Clear();`, affecting three `PrintCommand` tests and three `EnterResultAndIssueReportCommand` tests | The tests are now correct. The defect was in the test, not in the product. | **High** | **Yes — the safeguard of §14.5** |
| **F-58** | **One presentation test looked for a command by a name that does not exist.** The patient-report test searched the stub for `ProducePatientConsolidatedReportCommand`, while the operation delivered in Phase 2 is named `ProducePatientReportCommand`. The assertion was relaxed to match the operation by the stable part of its name. | `tests/RefLab.Presentation.Tests/ViewModels/PatientWorkViewModelTests.cs:490` — the assertion is now `item.GetType().Name.Contains("PatientReport")` | The test was passing against nothing. It now matches the operation, and a missing operation is reported rather than hidden. | **High** | **Yes — the safeguard of §14.5** |
| **F-59** | **The presentation test suite cannot be executed on the build agent, so neither defect was caught by the agent that wrote the tests.** The project targets `net8.0-windows10.0.17763.0` and needs the `Microsoft.WindowsDesktop.App` runtime, which does not exist on Debian. | `tests/RefLab.Presentation.Tests/RefLab.Presentation.Tests.csproj`; the test host aborts with `You must install or update .NET to run this application`; 82 test attributes are preserved and reported as not executed | A defect class that only a Windows agent can see is caught only by the owner. The safeguards of §14.5 make the next one visible without Windows. | **High** | **Yes — §14.5 and RG-12** |

---
## 8. Functional Gap Analysis

*Reference behaviours that RefLab does not deliver. "Present / Partial / Absent" is measured against the source at the baseline.*

| Reference function | State | Gap | Roadmap |
|---|---|---|---|
| Register a patient with demographics | **Present** | — | — |
| Patient medical background (treatments, conditions, imaging) | **Partial** | The condition catalogue exists and `Patient.ConditionCode` is consumed by `ReferenceRangeSelector`, but the create/update/list operations are unreachable and there is no patient-side record or display | Phase 6 |
| Order a single test | **Present** | — | — |
| Order a whole group in one action | **Partial** | The membership model exists; the one-action interaction and the `GroupMembers` population do not | Phase 6 |
| Remove a test from an ordered group | **Absent** | No operation removes an individual member of an added group | Phase 6 |
| Enter a result with value, unit, comment and the outside-laboratory flag | **Present** | — | — |
| Reusable per-test comment catalogue offered as a drop-down | **Absent** | No entity, table, operation or control | Phase 6 |
| Automatic interpretive comment per parameter and outcome state | **Partial** | The outcome vocabulary and the classification policy exist; the vocabulary has no administration surface | Phase 6 |
| Review, print and hand over as separate states | **Present** | — | — |
| Abnormal flag rendering as letter, word or symbol set, with optional colour | **Absent** | The classification is rendered as a plain word; no flag mode or colour option exists | Phase 5 |
| Patient history inserted into a repeated test's report | **Absent** | No capture path exists at all | Phase 6 |
| History printed as a document of its own | **Absent** | No operation | Phase 6 |
| History covering several patients | **Absent** | No operation | Phase 6 (with the history work) |
| Consolidated report — one patient, a selected and reordered set of tests | **Absent** | `ProduceConsolidatedReportCommand` produces a **period-wide listing of every patient's results**, a different function. It must be kept under its own name, not renamed to claim the documented function | Phase 2 |
| Empty report | **Present, unreachable** | Complete operation and handler; no control | Phase 2 |
| Patient work sheet for a period | **Present, unreachable** | Complete operation; no control; the documented count headers are absent | Phase 2 |
| Test work sheet for a period | **Present, unreachable** | Complete operation; no control; the documented per-test patient count is absent | Phase 2 |
| Period census of tests performed | **Absent** | No operation | Phase 2 |
| Patient invoice / receipt | **Present, unreachable** | Complete operation; no control; the compact and itemised variants are absent; the configured receipt header and footer are not applied | Phase 2 and Phase 5 |
| Patient identity card | **Present, unreachable** | Complete operation; no control | Phase 2 |
| Barcode on the report, the receipt and the specimen label | **Partial** | The barcode is generated, stored and carried into the report; the specimen label and the receipt do not exist; the reference's two barcode variants and its sticker size are absent | Phase 5 and Phase 6 |
| Referring parties created, amended and deactivated | **Absent** | `ReferringParty` has a factory and rich mutators; the application layer offers only a read | Phase 4 |
| Party kind discriminator (physician / sent-out / contracting) | **Absent** | `ReferringParty` has no kind | Phase 4 (owner decision, §21) |
| Price list applied at billing | **Absent** | See F-10 | Phase 4 |
| Price list printed | **Present** | Reachable from the parties screen | — |
| Treating physicians managed | **Present** | Reachable | — |
| Extra charge on the account | **Absent** | No additive-charge concept on the order | Phase 4 |
| A payment amended or deleted | **Absent** | No operation | Phase 4 |
| Maximum discount percentage per operator | **Absent** | No field on `Operator` | Phase 4 (owner decision) |
| Printing blocked until settlement | **Absent** | No gate | Phase 4 (owner decision) |
| A patient hidden from the accounting | **Absent** | No flag on `Patient` | Phase 4 (owner decision) |
| Commission computed on a referring party's terms | **Present, unreachable** | `ComputeCommissionQuery` is complete; the control is missing | Phase 1 |
| Commission recorded in a ledger | **Absent** | The commission is computed and displayed but not persisted | Phase 4 |
| Stock take by period, operator, party, physician and sent-out samples | **Partial** | `RunPeriodStockTakeQuery` and `RunStockTakeByPhysicianOrPartyQuery` exist; the collected / not collected / till / net-profit presentation and the four report shapes are absent | Phase 4 |
| Send-out lifecycle: create, dispatch, settle | **Present, partially unreachable** | Complete; the sample-withdrawal control is missing | Phase 1 |
| Sample withdrawal and separation | **Partial** | `SplitOrWithdrawSampleCommand` exists; the control is missing | Phase 1 |
| Culture result and susceptibility entry | **Present** | Reachable | — |
| Antibiotic pregnancy and children restrictions | **Present** | Reachable | — |
| Culture report attribute selection | **Absent** | See F-30 | Phase 6 |
| Operator administration with granular permissions | **Present** | Reachable; the handler refuses an accidental empty permission set | — |
| Internal window password on the operator and stock-take windows | **Absent** | `Operator.SecurityWordHash` exists and is mapped; no verification path exists | Phase 4 (owner decision) |
| Attendance: entry, break, exit | **Partial** | All four events are implemented; the screen sends only one and the register cannot be read back | Phase 7 |
| Overtime and lateness | **Absent** | No derivation exists | Phase 7 |
| Patient search by the eight documented criteria | **Partial** | Name and phone only | Phase 7 |
| Statistics: referring party, account type, per-operator capacity | **Partial** | Absent | Phase 7 |
| Statistics presented as charts | **Absent** | Tables only | Phase 7 (owner decision, §21) |
| Amend a patient's registered data | **Absent** | No amend-patient command exists; `Permission.EditPatient` is in practice only *attach a patient picture* | Phase 6 |
| Remove a test from an existing order | **Absent** | `PatientOrder.RemoveTest` exists as a domain method with no application command and no caller | Phase 6 |
| Set a discount on a patient's account | **Absent** | The order carries a discount field that nothing ever writes; the totals and the stock take's discount figure are therefore structurally zero | Phase 4 |
| An operator maximum discount, a settlement gate, an accounting-visibility flag | **Absent** | Reference behaviours with real operational consequences; each becomes a configurable setting | Phase 4 (owner decision §21.2) |
| Amendment of the patient's data and removal of a test from a visit | **Absent** | The reference documents two routes to amend a patient and to add or remove a test on an existing visit | Phase 6 |
| Laboratory settings affecting the output | **Partial** | Sixteen settings are persisted and ignored | Phase 5 and Phase 6 |
| Paper size, margins, header, footer, logo, colours | **Partial** | Persisted; not applied | Phase 5 |
| Per-document printer designation | **Partial** | Persisted; nothing prints — every "print" writes a PDF file to a directory the operator nominates | Phase 5 |
| Report layout selection and per-discipline templates | **Absent** | `LayoutText` is stored and read by nothing | Phase 5 (structure) and §20 (templates) |
| Report numbering as one laboratory-wide series | **Absent** | Process-local counter | Phase 3 |
| Turnaround period and expected collection time | **Absent** | See F-27 | Phase 6 |
| Correction factors (literal and expression) | **Absent** | No mechanism | Phase 6 |
| Gestation table, semen analysis, blood-picture template | **Absent** | No mechanism | Phase 6 / §20 |
| Arabic and English with a visible switch | **Present** | The overlay mechanism and the runtime switch both work | — |
| Right-to-left layout | **Absent** | See F-31 | Phase 8 |
| Localised runtime messages | **Absent** | 140 English literals (85 at the assessment baseline) | Phase 8 |
| Installation, schema deployment, catalogue seeding, first administrator | **Absent** | See F-32, F-33 | Phase 9 |
| Backup and restore | **Absent** | See F-36 | Phase 9 |
| Multi-workstation correctness | **Absent** | See F-19, F-34 | Phase 3 |
| Version, build and support information | **Absent** | `Version` is `0.1.0`; there is no about screen and no version in the shell | Phase 9 |

---

## 9. Technical Defect Analysis

*Confirmed defects in code that exists. Each is a behaviour the source specifies incorrectly, not merely an absence.*

### 9.1 Presentation defects

| Defect | Root cause | Consequence |
|---|---|---|
| The reception screen renders empty | `ReceptionView.xaml.cs` has no view-model parameter and no `DataContext` assignment, and `NavigationService` does not assign one | 19 bindings resolve against the wrong object; the Refresh command is null; the print-audit trail is never shown |
| The method sheet never loads | `LoadCommand` on the method-sheet view model is bound nowhere | `MethodSheet` stays null; the panel renders empty; two implemented queries are never issued |
| Six operator functions have no control | The `[RelayCommand]` properties are absent from their hosting views | Commission, default account type, identifier allocation, patient picture, additional result and sample disposition cannot be invoked |
| Results-grid headers are transposed | `Column.Status` heads the classification column and `Column.Name` heads the state column | The busiest screen mislabels two columns |
| Twenty operations cannot be invoked | No presentation reference | A quarter of the capability is invisible |
| Eight of ten document producers unreachable | As above | Only one document can be issued |
| 27 hard-coded `FlowDirection` attributes | Set per control in XAML rather than driven by the active language | The interface cannot become right-to-left |
| 140 runtime message literals | Messages bypass the resource dictionaries | The bilingual switch does not reach the messages the operator actually reads |

### 9.2 Application and domain defects

| Defect | Root cause | Consequence |
|---|---|---|
| Hand-over completes an unpaid order | `Amount` is optional and the handler closes the order unconditionally | Order state and invoice disagree |
| Payment numbers can collide | `MAX() + 1` computed in memory | Duplicate sequential numbers under concurrency |
| The default account type stores a payment comment | The wrong view-model field is passed | The setting is effectively unwritable |
| The price list is never read at pricing | `OrderTestsHandler` uses `definition.PatientPrice` only | Negotiated prices do not govern billing |
| An abbreviation's text can never be amended | The handler calls `UpdateMeaning` only | The edit form misrepresents what it saved |
| Sign-in distinguishes three failure modes | Three exception types and three messages; no logging, no throttle | Operator roster enumeration; unthrottled guessing |
| `AllocateOrderIdentifierQuery` declares its segments transposed | The record's positional order differs from the command and from `IdentifierAllocator.Allocate` | A latent trap for the task that exposes it (§7.3, F-13) |
| The report sequence is process-local | An in-memory counter registered as a singleton | Overlapping report numbers across workstations |
| No concurrency token exists | `ConcurrencyException` is declared but never thrown | Silent last-write-wins on shared records |
| The print audit is written by 3 of 10 generators | Each generator creates its own audit inconsistently | An incomplete "who printed what" trail |
| Twenty-six requests carry no permission | `IRequirePermission` is not declared on them | Laboratory-wide financial, audit and performance data readable by any signed-in operator |
| The attendance register cannot be read back | No query lists `AttendanceEntry` | Overtime and lateness cannot be derived |

### 9.3 Reporting and configuration defects

| Defect | Root cause | Consequence |
|---|---|---|
| A4 and 2 cm margins are hard-coded | `page.Size(PageSizes.A4)` and `page.Margin(2, Unit.Centimetre)` | A5 and pre-printed stationery are unusable |
| The laboratory identity is a constant | `ReportBranding` holds fixed strings | Two laboratories cannot share a build |
| The configured currency reaches nothing | A compile-time constant is used at order, stock take and report | Changing the currency changes nothing |
| The configured footer is overwritten | A literal replaces `ReportFooterText` | The laboratory's footer never appears |
| Two divergent compositions, one discarded | The renderer composes a document it does not return | Every renderer change is made twice, in two layouts that already differ |
| The treating physician is never printed | The field is set but never read by a renderer | The report does not name the referrer |
| Sixteen settings are ignored | Persisted and read by nothing | The administration screen offers control that does not exist |

---

## 10. Business-Rule and Data-Integrity Analysis

### 10.1 The money chain

| Stage | Intended (reference) | Actual (baseline) | Verdict |
|---|---|---|---|
| Catalogue price | Each test carries a patient price and a lab-to-lab price | Present on `TestDefinition` | **Sound** |
| Contracted price | A patient referred by a contracting party is charged from that party's price list | `PriceList` is never read when pricing | **Broken** (F-10) |
| Order price | The sum of the prices of the tests on the order | `Money.Create(definition.PatientPrice, order.CurrencyCode)` per test | **Sound in structure, wrong in source** |
| Order total | Sum of the ordered tests | `ApplyOrderAmounts(order)` recomputes on every change | **Sound** |
| Discount | An account-level figure, possibly operator-bounded | `TotalPriceAfterDiscount`, `Discount` and `Discount100` exist; no operator ceiling exists | **Partial** (F-10 area) |
| Commission base | What the patient actually owes | `CommissionBaseAmount` recomputed from the order | **Sound** |
| Commission | Computed on the referring party's rate over the commission base | `CommissionCalculator` exists and is shared by the account, the commission screen and the stock take; **the command is unreachable** | **Implemented but unreachable** (F-05) |
| Extra charge | An amount prefixed with `+` added to the account | No concept exists | **Absent** |
| Payment | One or more payments; the account shows the amount already paid | `RecordPaymentCommand` records amount, type, counterparty, comment and a sequential number | **Sound, with a sequence defect** (F-08) |
| Settlement | Net then OK; the receipt shows total, discount, net, paid, residue | `HandOverResultsCommand` closes the order regardless of payment | **Broken** (F-08) |
| Stock take | Samples total, discounts, collected, not collected, till, net profit | `RunPeriodStockTakeQuery` returns order count, gross, discounted and commission | **Partial** |

### 10.2 The result lifecycle

`OrderTest` carries `IsResultFinished`, `IsResultReviewed`, `IsResultPrinted`, `IsGiven` and the classification and the frozen reference snapshot. `RequireReviewed()` is called by the print path before a document is produced, and by hand-over before results are given. **The read side of this ordering is correct and must be preserved: `RequireReviewed()` is enforced before a document is produced and before results are given.** The *write* side is not equally protected. Eight `OrderTest` mutators carry no release guard and can be called after review, print or hand-over — including `AttachReferenceSnapshot`, which reclassifies an already-reported result against a new range (F-47) — and seven mutators write without audit attribution, including `SetPrice` (F-48). Hand-over also does not check settlement (F-08), and the print sequence is not atomic with the audit write (F-19, Phase 3).

### 10.3 Referential integrity and uniqueness

The 33 tables are mapped through explicit EF Core configurations, one file per aggregate area. Every table has an explicit `ToTable` name. The aggregate boundaries are clean: a patient owns orders, an order owns order tests, and the payments, print audits, attendance entries and send-out requests hang off the order or the operator.

Exactly **six** unique indexes exist: `Operators.Name`, `ReferringParties.Code`, `TreatingPhysicians.Code`, `Antibiotics.Symbol`, `Farms.Name` and `PhysiologicalConditions.Code`. The domain additionally enforces the order identifier's segment lengths, the password policy, the reference-range ambiguity guard and the age-unit refusal.

Uniqueness that is **not** enforced anywhere — no unique index and no domain rule — includes the payment number, the order identifier, the barcode, the patient name, the price-list logical key, the culture results and the (order, test) pair. The payment-number and identifier gaps are the material ones and are scheduled in Phase 3 (F-52, §21.5); the price-list key is scheduled in Phase 4 with the party work.

Referential integrity is carried by **ten** foreign keys, and cascade from `PatientOrders` destroys result rows, print audits and payment receipts. Three columns carry no foreign key at all: `PatientOrders.ReferringPartyId`, `AttendanceEntries.OperatorId` and `CultureResults.OrderId`. The application layer never deletes, so the cascade is currently latent rather than active.

### 10.4 Validation coverage

**78 of the 83 request records carry a FluentValidation validator**, they are all wired automatically from the application assembly, and the domain enforces its own invariants independently of the validators. This is a genuine strength and must not be weakened.

The gaps are real and specific. **Five requests have no validator**, and three of them mutate state: `ManageHaematocritProfilesCommand`, `ManageCoagulationProfilesCommand` and `ManageTestOutcomesCommand` (F-51). Two handlers accept a value and then drop it (F-11) or receive the wrong one (F-09). And, critically, **the application test suite's fake `DbContext` cannot model EF's state machine** - which is why a handler that is broken against EF (F-49) still passes a green suite (F-50).

---

## 11. User Interface and Workflow Analysis

### 11.1 Screen inventory and current state

| # | Screen | View model | Requests dispatched | Principal gap |
|---|---|---|---|---|
| 1 | Sign in | `SignInViewModel` | `SignInCommand` | Failure modes distinguishable (F-12) |
| 2 | Patient work | `PatientWorkViewModel` | 14 | Method sheet never loads (F-02); three commands unbound (F-05); results-grid headers transposed (F-04) |
| 3 | Test catalogue | `TestCatalogueViewModel` | 2 | — |
| 4 | Catalogue administration | `CatalogueAdministrationViewModel` | 9 | The create and edit forms for the catalogue's own inputs are not rendered |
| 5 | Send-out queue | `SendOutQueueViewModel` | 5 | Sample-disposition command unbound (F-05) |
| 6 | Microbiology | `MicrobiologyViewModel` | 4 | Report attribute not selectable (F-30) |
| 7 | Accounting | `AccountingViewModel` | 7 | Two commands unbound (F-05); wrong field sent (F-09); unpaid hand-over (F-08); currency constant (F-16) |
| 8 | Parties and pricing | `PartiesPricingViewModel` | 4 | Referring parties cannot be created (F-10 area) |
| 9 | Report setup | `ReportSetupViewModel` | 4 | Every setting it writes is ignored downstream (F-22) |
| 10 | Laboratory settings | `LaboratorySettingsViewModel` | 3 | As above |
| 11 | Operator administration | `OperatorAdministrationViewModel` | 6 | — |
| 12 | Statistics | `StatisticsViewModel` | 2 | Missing breakdowns, no per-operator measure (F-25) |
| 13 | Audit | `AuditViewModel` | 2 | Register cannot be read back (F-26) |
| 14 | Reception | `ReceptionViewModel` | 3 | **The screen never receives its view model** (F-01) |

### 11.2 The panel and control layer

Three user controls are hosted inside `PatientWorkView.xaml` and each is given an explicit nested `DataContext` — `CataloguePanelControl DataContext="{Binding Catalogue}"`, `PatientPanelControl DataContext="{Binding Patient}"`, and `ResultsGridControl` with no override so it inherits `PatientWorkViewModel`. Two panels are hosted with an explicit nested DataContext — `MethodSheetPanelView DataContext="{Binding MethodSheet}"` and `DerivationPanelView DataContext="{Binding Derivation}"`.

**This is correct wiring.** `CataloguePanelViewModel` sends no application request by design: it is the selection buffer the bench gesture writes into, and `PatientWorkViewModel.OrderTestsAsync` reads `Catalogue.SelectedTests`. The only defect in this layer is the unbound method-sheet load (F-02).

### 11.3 Navigation

`ScreenRegistry` maps all 14 screen keys to views; `ViewLocator` resolves each from DI; `NavigationService` refuses to open any screen other than Sign in before a session exists, keeps a back stack, and notifies the previous and arriving screens when they implement `INavigationAware`. The shell's toolbar exposes all 14 screens. **Navigation is sound.** The only navigation-adjacent defect is the missing DataContext assignment (F-01), which is a view-construction defect rather than a navigation defect.

---

## 12. Security and Access-Control Findings

### 12.1 What is already sound and must be preserved

| Property | Evidence |
|---|---|
| Passwords are stored as PBKDF2 hashes | `src/RefLab.Infrastructure/Security/Pbkdf2PasswordHasher.cs` |
| A password policy of at least twelve characters with at least one letter and one digit | `src/RefLab.Domain/Identity/PasswordPolicy.cs` |
| Fifteen granular permissions enforced by a MediatR behaviour on every permission-bearing command | `src/RefLab.Application/Behaviors/AuthorizationBehavior.cs`; `src/RefLab.Domain/Identity/Permission.cs` |
| Administrators bypass the per-permission checks | **This is wrong at the enforcement point — see F-39.** The domain defines `Operator.Has(permission) => IsAdministrator \|\| _permissions.Contains(permission)`, but that method is **never called anywhere in `src/`**. The enforced path is `AuthorizationBehavior` → `SessionCurrentUser.HasPermission` → `_permissions.Contains(permission)`, which has **no administrator term**. |
| A self-service password change that cannot be aimed at another account | `ChangeOwnPasswordCommand` takes the target from the session, never from the caller, and verifies the current password |
| An accidental empty permission submission is refused rather than applied | `AssignOperatorPermissionsCommand.ConfirmClearAll` |
| Every mutating operation records the signed-in operator and the moment | `OrderTest`, `PrintAudit`, `AttendanceEntry`, `Payment` |
| No screen can be opened before sign-in | `NavigationService.SwitchTo` session gate |

### 12.2 Findings

| ID | Finding | Severity | Disposition |
|---|---|---|---|
| **F-12** | Sign-in distinguishes an unknown name, a wrong password and an inactive account by three different exception types and three different messages; failures are neither recorded nor throttled | **High** — operator-roster enumeration and unthrottled guessing | Phase 1 |
| **F-37** | Twenty-six requests carry no permission requirement; among them `GetPrintAuditTrailQuery`, `GetPaymentsQuery`, `GetLaboratoryStatisticsQuery`, `GetPerformanceStatisticsQuery` and `FollowUpCaseQuery` expose laboratory-wide audit, financial and performance data, and `RecordAttendanceCommand` mutates persistent state, to any signed-in operator | **Medium–High** — authorisation granularity, not authentication bypass | Phase 1 |
| **F-35** | Every request, duration and failure is logged through `ILogger` with no durable sink, so no diagnostic trace survives on the workstation | **Medium** | Phase 9 |
| — | The logged payload is the request *name*, not its contents, so no patient identifier is written by the logging behaviour as it stands | — | Preserve this property in Phase 9 when a file sink is added |

| **F-38** | **Sign-in leaks the operator roster through a timing oracle.** The handler throws at `SignIn.cs:55` **before** the password verification at `:58`, so an unknown name performs zero PBKDF2 derivations where a wrong password performs 210,000 iterations. | **High** — unauthenticated enumeration even if the message text is unified | Phase 1 (P1-07) |
| **F-39** | **The administrator bypass is dead code.** `Operator.Has(...)` is never called in `src/`; enforcement is a plain set-membership test with no administrator term; and no command can set `IsAdministrator` on an existing account. | **High** — fail-closed, but the model shown is not the model enforced | Phase 1 (P1-13) — **DEC-21.11 approved: OPT-A** |
| **F-40** | **No last-administrator guard and no recovery path.** The final administrator can be deactivated or stripped of every permission; because the flag confers nothing and cannot be granted, the laboratory can be locked out of administration permanently. | **High** — the most consequential access-control defect | Phase 1 (P1-11) |
| **F-41** | **Two permissions are never enforced on any request** — `SearchPatients` and `ViewStatistics` are grantable and revocable but enforce on zero requests. | **Medium-High** — false assurance in the permission picker | Phase 1 (P1-08) |
| **F-42** | **Permission denials are never logged.** Authorisation is registered outside the logging behaviour, so a `ForbiddenException` is thrown past the logger. | **Medium** — failed authorisation is invisible | Phase 1 (P1-14) |
| **F-43** | **Payment records carry no operator identity.** `Payment.Create` takes no operator, the DTO has no operator field, and the handler does not inject `ICurrentUser`. | **Medium-High** — cash at the desk is unattributable | Phase 1 (P1-15) and Phase 3 — **DEC-21.12 approved: OPT-C** |
| **F-44** | **No permission-based gating in the presentation layer.** Every screen is visible and navigable to every signed-in operator; the refusal arrives after the click. | **Medium** | Phase 8 |

**Also confirmed sound, and worth recording:** PBKDF2-HMAC-SHA256 at 210,000 iterations with a 16-byte random salt and a constant-time comparison; the `OperatorDto` never exposes the hash; the permission picker genuinely binds the operator's current permissions, so Apply cannot strip them; `ConfirmClearAll` is correct in both the domain and the handler; the pre-authentication navigation gate is three-layered; validation and conflict messages contain no patient identifiers; and the connection string carries no embedded password.

### 12.3 Explicitly not findings

The following were examined and found **correct**; they must not be re-raised as defects without new evidence:

- `ChangeOwnPasswordCommand` — the target operator comes from the session and the current password is verified.
- `AssignOperatorPermissionsCommand` — an empty submission is refused unless the caller explicitly confirms the removal.
- `Operator.Has` — the administrator bypass is deliberate and documented.
- The absence of a permission requirement on read-only queries that any operator legitimately needs.

---

## 13. Persistence and Database-Related Requirements

### 13.1 The current model

**33 tables and 11 migrations** — the 6 baseline migrations plus the 5 added by Phase 3 — explicit EF Core configurations under `src/RefLab.Infrastructure/Persistence/Configurations/`, an explicit `IAppDbContext`/`IUnitOfWork` abstraction so the application layer never sees a `DbSet`, and the SQL Server provider. The model is coherent and the database is treated as clean and fully compatible with the baseline.

### 13.2 Schema changes required by this programme

All schema changes were consolidated into **Phase 3**, so that the owner reviews and applies one coherent set. **That set is delivered** as five additive migrations, and **the owner has applied all eleven migrations of the repository, in order and without failure**, on 2026-12-11, to a development database that was dropped and recreated from scratch. The table below is therefore read as the *delivered and applied* change set and its state.

| Change | Purpose | Migration | State at the current baseline `a825468` |
|---|---|---|---|
| A concurrency token on `OrderTest`, `PatientOrder` and `Patient` | Satisfy F-34; two workstations must not overwrite each other | `20261210125519_AddPersistenceFoundations` — additive | **Delivered.** Implemented as a managed `Guid` token rather than a SQL Server row-version, because the whole suite runs on SQLite and SQLite has no row-version. The deviation is recorded in the Phase 3 completion record. |
| A persisted report-number series | Satisfy F-19; a single database-backed series for the laboratory | `20261210125519_AddPersistenceFoundations` — a new `LaboratorySequences` table | **Delivered.** The series lives in its own table rather than beside the settings row; the implementer's judgement is recorded in the Phase 3 completion record (§20.2, D-5). |
| A unique index on `Payment.Number` | Satisfy F-08; the sequential payment number must not repeat | `20261210125603_AddUniqueIndexOnPaymentsNumber` | **Delivered.** Reconciliation report `scripts/reconciliation/R01_Payments_Number_Duplicates.sql` is the owner's gate before it is applied. |
| New `LaboratorySettings` columns for the laboratory identity and appearance | Satisfy F-15 and F-22: laboratory name, strapline, Arabic counterpart, contact line, header and footer colours, flag-rendering mode, background colour, logo dimensions | `20261210125519_AddPersistenceFoundations` — additive | **Delivered.** |
| New operator-id columns beside the existing operator-name columns on the audited tables | Satisfy F-43 and F-47 under **DEC-21.12 = OPT-C (approved)**: the id is the stable reference, the name the readable snapshot | `20261210125519_AddPersistenceFoundations` — additive; the existing rows are backfilled as `unknown` | **Delivered.** |
| No change for the administrator model | **DEC-21.11 = OPT-A (approved)**: the `IsAdministrator` column already exists; the bypass is code, not schema | None | **Delivered.** P1-13 materialises it in the session. |
| A `TestComments` table | Satisfy F-29: the reusable per-test comment catalogue | `20261210125519_AddPersistenceFoundations` — additive | **Delivered.** |
| A unique index on the price-list logical key | Satisfy F-10 and §10.3` | `20261210125639_AddUniqueIndexOnPriceListsLogicalKey` | **Delivered.** Reconciliation report `R03_PriceLists_Logical_Key_Duplicates.sql` is the gate. The operator name was already unique at the assessment baseline; report `R02_Operators_Name_Duplicates.sql` is provided as a check. |
| A unique index on the accession number | Satisfy F-52 under **DEC-21.5 = OPT-A (approved)** | `20261210125644_AddUniqueIndexOnPatientOrdersLegacyIdentifier` | **Delivered and applied.** The migration was defective as first delivered (F-56) and was repaired by hand on 2026-12-11; it now creates `IX_PatientOrders_LegacyIdentifier`, unique, over the rows that carry a value. Reconciliation report `R04` is the owner's gate. |
| A unique index on the barcode | Satisfy F-52 | `20261210125649_AddUniqueIndexOnPatientOrdersBarcode` | **Delivered and applied**, unique, filtered over the rows that carry a value. Reconciliation report `R05_PatientOrders_Barcode_Duplicates.sql` is the gate. |

### 13.3 Migration discipline

- Migrations are **generated, never applied**, by any development agent (§11 of the delivery protocol).
- An applied migration is **never edited**; a new migration is created.
- Migration artefacts must be complete: implementation file, `Designer` file, updated `DbContextModelSnapshot`, the entity and configuration changes, and the tests.
- The existing naming convention (`<timestamp>_<PascalCaseDescription>`), namespace and file style must be followed exactly.
- The architecture test that forbids the composition root from resolving `DatabaseInitializer` must continue to pass.
- **A migration's content must match its name.** This is the permanent safeguard against the class of defect recorded as **F-56** — a copy-paste error that survived review because the migration's *name* was never checked against what its `Up` method actually creates. **F-56 itself is closed**: both migrations were repaired by hand on 2026-12-11 and the chain applied cleanly. What remains is the rule, which is never retired with the finding: every migration is verified by reading the **generated script**, not by reading the class name, and a test asserts that no index is created twice.
### 13.4 The exact procedure for adding a migration

Verified by inspection of the project files at the baseline:

| Step | Command or action |
|---|---|
| 1 | Install the EF tool globally, because the repository has **no** `.config/dotnet-tools.json`: `dotnet tool install --global dotnet-ef --version 8.*` |
| 2 | Scaffold the migration: `dotnet ef migrations add <Name> --project src/RefLab.Infrastructure/RefLab.Infrastructure.csproj --startup-project src/RefLab.Infrastructure/RefLab.Infrastructure.csproj` |
| 3 | **The startup project must be the Infrastructure project** (`net8.0`). The Presentation project's Windows-targeted framework is irrelevant to EF tooling, and the design-time factory `src/RefLab.Infrastructure/Persistence/RefLabDbContextFactory.cs` means **no live database is required to scaffold**. |
| 4 | Keep the namespace `RefLab.Infrastructure.Persistence.Migrations` and the `<yyyyMMddHHmmss>_<PascalCaseDescription>` filename and class convention. |
| 5 | **Update the tests that pin the migration chain.** This is the step most easily missed, and the migration tests fail in a confusing way if it is skipped: `MigrationTests.cs:69-81` holds a literal list of the additive migration names — **eleven** at the current baseline; `MigrationTests.cs:313` asserts `pending.Length >= 11` and `MigrationTests.cs:320-324` pins the last five names by index, so the indices shift when one is added; `MigrationTests.cs:79-147` asserts specific `ADD [...]` fragments; `MigrationTests.cs:104-106` forbids any `DROP COLUMN`, `DROP TABLE` or `RENAME COLUMN`; `MigrationTests.cs:158` asserts `HasPendingModelChanges()` is false, which is the guard that fires when the model changed without a migration. |
| 6 | If a new entity is added, update `RefLabDbContextTests.cs:69` (the table-count assertion, **33** since Phase 3) and the explicit type list in `PersistenceMappingTests.cs:56-108`. |
| 7 | `dotnet build -c Release` (0 warnings, 0 errors, because `TreatWarningsAsErrors=true`), `dotnet test`, then `python scripts/kb_build.py` and `python scripts/kb_check.py`. |

**The entity-key convention**, which any new entity must follow: identity is application-assigned, and every entity is configured with `.ValueGeneratedNever()`. The 33 tables are keyed as 16 surrogate `int`, 2 natural `int`, 9 `Guid`, 1 `Guid` value object (`Patient`), 1 `long`, 2 `string` natural keys and 2 composite — the two tables added by Phase 3 being `TestComments` (a surrogate `int` key) and `LaboratorySequences` (a natural `string` key on `Kind`). **Do not introduce database-generated identity.**

### 13.5 The Phase 3 migration set as committed, and its repair

The five migrations of Phase 3 are committed at `a825468`. Their content **as committed now** is:

| # | Migration | What its `Up` actually creates | State |
|---|---|---|---|
| 1 | `20261210125519_AddPersistenceFoundations` | The concurrency token on `Patients`, `PatientOrders` and `OrderTests`; the operator identifiers of the audit trail; the laboratory identity and appearance columns; the `TestComments` table; the seed of the two series; the backfill of the audit trail as `unknown` | Correct |
| 2 | `20261210125603_AddUniqueIndexOnPaymentsNumber` | `IX_Payments_Number` on `Payments.Number`, unique | Correct |
| 3 | `20261210125639_AddUniqueIndexOnPriceListsLogicalKey` | `IX_PriceLists_TestSimpleName_PriceListName` on `PriceLists`, unique | Correct |
| 4 | `20261210125644_AddUniqueIndexOnPatientOrdersLegacyIdentifier` | `IX_PatientOrders_LegacyIdentifier` on `PatientOrders.LegacyIdentifier`, unique, filtered over the rows that carry a value | Correct — **repaired by hand on 2026-12-11** (F-56) |
| 5 | `20261210125649_AddUniqueIndexOnPatientOrdersBarcode` | `IX_PatientOrders_Barcode` on `PatientOrders.Barcode`, unique, filtered over the rows that carry a value | Correct — **repaired by hand** (F-56) |

**What the defect was.** Applying the migrations in order created the price-list index twice. The second attempt failed with *"There is already an object named 'IX_PriceLists_TestSimpleName_PriceListName'"*, the accession-number index was never created, and the migration set therefore **stopped the deployment**; the owner's decision DEC-21.5 = OPT-A was not carried into the schema.

**What the repair achieved.** Both migrations that carried the error were repaired by hand on 2026-12-11, in place, because neither had ever been applied to any database. The fourth migration now creates `IX_PatientOrders_LegacyIdentifier` over `PatientOrders.LegacyIdentifier` and the fifth `IX_PatientOrders_Barcode` over `PatientOrders.Barcode`, each unique and filtered to the rows that carry a value, and each dropping its own index in `Down`. The owner then dropped and recreated the LocalDB development database and **applied all eleven migrations in chronological order with no failure**. The accession-number and the barcode indexes are now physically present in the schema, and F-56 is closed.

**The correction was task P3-06, and it is complete.** It was a correction of the *content* of migrations that had never been applied anywhere — the migrations of this repository are applied by the owner — so it was made by editing the migration files in place, **not** by adding a sixth migration. The house rule that an applied migration is never edited was therefore not engaged. The change is visible in the commit itself: `a825468` differs from its predecessor by exactly one file, `20261210125644_AddUniqueIndexOnPatientOrdersLegacyIdentifier.cs`.

**One caveat that remains, and it is a release matter, not a defect.** The chain has been applied once, to a **development** database that was empty when it was created. That proves the migrations apply in order; it does not prove that a **populated** laboratory database applies them without a duplicate blocking an index. The reconciliation reports `scripts/reconciliation/R01`…`R05` remain the owner's gate before the index migrations are applied to a laboratory database, and RG-13 keeps that as a release gate.


---

## 14. Testing and Regression Requirements

### 14.1 The existing instruments

| Instrument | Location | Enforces |
|---|---|---|
| Layer-boundary tests | `tests/RefLab.Application.Tests/Architecture/ApplicationLayerBoundaryTests.cs` | The application layer references no persistence or presentation framework and does not reference the infrastructure layer |
| Presentation-boundary tests | `tests/RefLab.Application.Tests/Architecture/PresentationLayerBoundaryTests.cs` | The presentation project declares no persistence or PDF package, uses one MVVM framework, exposes no persistence type, writes the WPF application type fully qualified, keeps the Arabic dictionary a subset of the English one, and keeps the composition root free of the database initialiser |
| Dictionary parity script | `scripts/check_dict_parity.py` | The two dictionaries carry the same keys |
| Domain, application, infrastructure and integration tests | `tests/` | 1,138 passing tests at the current baseline — Domain 446, Application 445, Infrastructure 122, Integration 125, plus 3 skipped |

### 14.2 The new instruments this programme requires

| Instrument | Introduced in | Purpose | State |
|---|---|---|---|
| **Screen-wiring test** | Phase 1 | Every registered screen view must take its view model by constructor injection, or set its `DataContext` explicitly. This is the test that prevents F-01 from recurring. | **Delivered** |
| **Command-reachability test** | Phase 1 | Every `[RelayCommand]` in a screen view model must be bound in that view model's hosting view, unless it is explicitly listed as an intentional internal helper. | **Delivered** — §3.3 measures 0 unbound commands |
| **Operation-reachability test** | Phase 2 | Every application command and query must be referenced by the presentation layer or be explicitly marked an internal helper. | **Delivered** — §3.3 measures 0 unreachable operations |
| **Money-reconciliation test** | Phase 4 | For a contracted and an uncontracted patient, the order total, the invoice total and the stock-take total agree. | **Delivered** — `tests/RefLab.Integration.Tests/Workflow/MoneyReconciliationTests.cs`, proved against the real Entity Framework Core stack |
| **Rendering-configuration tests** | Phase 5 | The exported page size, the margins, the identity lines, the currency and the footer are asserted for two configurations. | **Delivered** — `tests/RefLab.Infrastructure.Tests/Reports/RenderingConfigurationTests.cs`, over two configurations with different identities, paper sizes and currencies |
| **Multi-client concurrency test** | Phase 3 | Two service providers against one database allocate distinct report numbers, and a conflicting concurrent edit is refused. | **Delivered** |
| **Migration-content test** | Phase 3 (P3-06) | Every migration of the set creates the index its name claims, and no index is created twice — the permanent guard against the class of defect of F-56 | **Delivered** — the guard outlives the finding |
| **Localised-literal test** | Phase 8 | The build fails when a user-facing string is introduced as a literal in the presentation layer. | Pending |
| **Installer rehearsal** | Phase 10 | The server role and the client role are proved on clean machines, not by inspection. | Pending |

### 14.3 Rules that bind every phase

- Every new or modified behaviour receives unit tests, integration tests where applicable, and presentation or workflow tests where feasible.
- Business rules, validation and failure paths, and persistence behaviour are each tested explicitly.
- Tests are created even where they cannot be executed in Debian; they are preserved and the limitation is reported.
- No test is deleted, weakened, bypassed or rewritten to obtain a green result.
- No production code is changed solely to make a Windows-specific test executable on Linux.
- Every suite is reported as **Passed**, **Failed**, **Not executed — environment limitation** or **Blocked — other reason**. Unexecuted is never reported as passed.

### 14.4 The effectiveness of the existing test suite (F-50)

**A green suite is not, by itself, evidence that a handler works against EF Core.** The application tests substitute a fake `DbContext` whose `UpdateEntity` is a list operation, so it cannot model EF's entity-state machine. The integration suite, which does use real EF Core, has **zero** coverage of the clinical-profile commands. The consequence was found by execution: `ManageLaboratoryProfiles` calls `Add` and then `Update`, flipping the entity to `Modified` and issuing an UPDATE against a row that was never inserted - and it throws `DbUpdateConcurrencyException` every time (F-49), while the 902-test suite passes.

Three consequences for the programme:

1. **Every handler that writes through EF must be covered by an integration test, not only by an application test.** The rule is not to write more tests; it is that a handler which writes is not proven until a test has written it through EF.
2. **The fake `DbContext` must not be able to pass a handler that EF would reject.** Either the fake must model the state machine, or the affected handlers must be excluded from fake-based coverage and covered by the integration suite.
3. **The suite runs on SQLite, which ignores the declared column scale.** Money is `decimal(18,4)` with an explicit `HasPrecision`, but SQLite does not enforce it. Any rounding or precision rule must be verified against a real SQL Server instance before it is written into the domain (F-55).

### 14.5 The presentation-test defects, and the safeguards against recurrence

Seven test methods in one presentation test file were written incorrectly by the agent that delivered Phase 1, in two distinct ways, and were corrected by hand at the current commit: six asserted against a stub that had not been cleared, and one searched for a command by a name the product does not use. The corrections are recorded here because **the class of defect is the point, not the seven tests**.

| The defect | Why it escaped | The safeguard |
|---|---|---|
| An assertion of the form *no request was sent* was made against a stub that accumulates every request it is given | The stub is shared by the arrangement and by the assertion | Every test that asserts on the requests the stub carries now clears it immediately before the action under test. The clear is what makes the assertion mean what it says. |
| A test looked for a command by a type name that the product does not use | The command was renamed in a later phase, and the assertion was written to tolerate a missing command | A test that names a command must name the command the product actually sends, checked against the source rather than remembered. Where the name is deliberately not part of the contract, the test says so in its own text rather than in a silent branch. |
| The suite cannot run on the build agent | The project targets Windows | **RG-12** makes the presentation suite a release gate that the owner runs, and the suite is never deleted, disabled or weakened to make a Linux run pass. |

**The general rule for the remaining phases.** A test that asserts on a shared stub must clear the stub immediately before the action under test. A test that names a command must use the name the product sends. A test that is expected to be skipped on the build agent is marked with an attribute that states **why** it is skipped, so that a skip is never mistaken for a pass.

---
## 15. Dependencies and Implementation Risks

### 15.1 Programme-level dependencies

| Dependency | Blocks | Why |
|---|---|---|
| Phase 0 (roadmap and protocol frozen) | Everything | Every agent works from the same master plan |
| Phase 1 (screens repaired) | Phase 2 | The reception screen and the patient-work screen are where the new controls land |
| Phase 2 (operations reachable) | Phase 5 | The report pipeline is not final until every document producer is reachable |
| Phase 3 (schema convergence) | Phase 4, Phase 5 | The report sequence and the concurrency tokens are prerequisites for the money and reporting work being verifiable on a shared database |
| Phase 4 (commercial chain) | Phase 5 | The report prints the account's money, so the money must be right first |
| Phase 5 (report) | Phase 8 | Reversing a screen's direction while its composition is still changing is wasteful |
| Phase 6, Phase 7 | Phase 8 | Independent of the report; may run in parallel with it |

### 15.2 Risks

| ID | Risk | Likelihood | Impact | Mitigation |
|---|---|---|---|---|
| RK-1 | **Fixing the reception screen's DataContext exposes latent behaviour** that was never exercised, because the screen has never run | Medium | Medium | Phase 1 includes a manual walk-through of every binding on the screen, not only a constructor change |
| RK-1a | **Materialising the administrator bypass (DEC-21.11 = OPT-A, approved) widens the authority of every account that carries the flag** — including accounts that were never intended to be super-users | **High** | **High** | The existing operator rows are inspected before the bypass is enabled, and the inspection report is delivered with the phase record. The protected `developer` account is the intended administrator; every other account is reduced to a normal user (P1-17). |
| RK-1b | **Reducing the remaining accounts to normal users could remove access that somebody is relying on** | Medium | Medium | The before-and-after of every account is reported and the owner applies the reduction through the provisioning path; the agent never changes the owner's data unilaterally |
| RK-2 | **Wiring `AllocateOrderIdentifierQuery` re-introduces the accession transposition** because the record's positional order is transposed relative to the command (F-13) | High if unaddressed | **High** — silent data corruption | Phase 2 task P2-01 corrects the record's parameter order **before** the query is exposed, and adds a round-trip test |
| RK-3 | **A row-version concurrency token behaves differently on SQLite and SQL Server**; the test suite runs on SQLite, so the token may pass in CI and fail in production | High | High | Phase 3 requires the concurrency behaviour to be verified against a real SQL Server instance, and requires that this limitation be reported if no instance is available |
| RK-4 | **The payment-number uniqueness index fails to apply on existing data** with duplicates already present | Medium | Medium | The index is applied only after a reconciliation report has identified the duplicates, and the migration is additive with the reconciliation run first |
| RK-5 | **Consolidating the two report compositions changes an issued document** | Medium | High | The consolidation is behaviour-preserving: the exported PDF must be byte-comparable in its content columns before and after, and the change is verified by a rendering test |
| RK-6 | **Applying a contracted price changes what existing customers are charged** | Medium | High | The price rule applies only to newly created orders; existing orders keep the prices they were issued with; the reconciliation test proves the three documents agree |
| RK-7 | **Right-to-left reversal of a large desktop layout makes the interface unusable in one language** | Medium | Medium | Phase 8 is delivered screen by screen with the English layout as the reference, and the Arabic dictionary stays a subset of the English one |
| RK-8 | **A settlement gate enabled by mistake stops the laboratory printing** | Low if defaulted off | High | The setting defaults to off and is changed only deliberately |
| RK-9 | **The internal window password is implemented as the reference's shared three-digit default**, weakening the existing security model | Medium | High | It is an owner decision (§21); the implementation uses the per-operator `SecurityWordHash` the baseline already carries, never a shared constant |
| RK-10 | **Phase 9's deployment work is developed but never rehearsed**, so the first production day is the first rehearsal | Medium | High | The restore rehearsal and the clean-machine installation rehearsal are release gates, not best-effort activities |
| RK-11 | **The reference PDF evidence is unavailable to the implementing agent**, so a documented reference behaviour cannot be re-checked at implementation time | High | Medium | The three supplied English documents are embedded in the delivery context; where the reference is ambiguous, the roadmap states the default and the behaviour is configurable, never invented |
| RK-12 | **A charting library is introduced for the statistics** to satisfy the reference's chart presentation | Medium | Medium | The chart is an owner decision (§21); no new dependency is introduced without explicit approval |
| RK-13 | **A test cannot be executed on Debian and is silently weakened** to obtain a green run | Low | High | The delivery protocol forbids it; every suite is reported in one of the four categories |

---

## 16. Prioritised Development Work Packages

| Rank | Work package | Findings | Priority | Phase | State |
|---|---|---|---|---|---|
| 1 | **Repair the inert and unbound screens** | F-01, F-02, F-03, F-04, F-05 | **Critical** | 1 | **Complete** — `RefLab_v0.zip` |
| 2 | **Make the financial operations safe and correct** | F-08, F-09, F-11, F-12 | **Critical** | 1 | **Complete** — `RefLab_v0.zip` |
| 3 | **Restore authorisation granularity** | F-37, F-40, F-41, F-42, F-44 | High | 1 | **Complete** — `RefLab_v0.zip` |
| 3a | **Restore the security model's integrity** | F-38, F-39, F-40, F-41, F-42, F-43, F-44 | **Critical** | 1 | **Complete** — `RefLab_v0.zip` |
| 3b | **Restore the money and result-lifecycle guards** | F-45, F-46, F-47, F-48, F-49, F-50, F-51 | **High** | 1, 2, 4 | **Complete** — Phases 1, 2 and 4 delivered; the discount is reachable, the money-bearing mutators are attributed, and the limitation of the owned-value change is closed |
| 4 | **Make the completed operations reachable** | F-06, F-07, F-13 | High | 2 | **Complete** — `RefLab_v01.zip`; §3.3 measures 0 unreachable operations and 13 of 13 document producers reachable |
| 5 | **Establish the shared-database foundations** | F-19, F-34, §10.3` | High | 3 | **Complete** — `RefLab_v02.zip`; 11 migrations, all applied by the owner on 2026-12-11 |
| 5a | **Repair the Phase 3 migration set** | F-56 | **Blocking** | 3 (P3-06) | **CLOSED** — both migrations repaired by hand on 2026-12-11 and the whole chain applied cleanly |
| 6 | **Build the commercial chain** | F-10, F-16, §10.1` | High | 4 | **Complete** — `RefLab_v03.zip` |
| 7 | **Make the report a customer document** | F-14 to F-22 | High | 5 | **Complete** — `RefLab_v03.zip` |
| 8 | **Complete the clinical knowledge and the patient record** | F-23, F-27 to F-30 | Medium–High | 6 | **Complete** — `RefLab_v03.zip` |
| 9 | **Complete search, statistics and attendance** | F-24, F-25, F-26 | Medium | 7 | Pending |
| 10 | **Complete the bilingual operation** | F-31 | Medium | 8 | Pending; the runtime literals grew from 85 to 140 (§3.3) |
| 11 | **Make the product installable and supportable** | F-32, F-33, F-35, F-36 | **Critical** | 9 | Pending |
| 12 | **Deliver the unified deployment** | F-32, F-33 | **Critical** | 10 | Pending — the final phase |

---

## 17. Detailed Sequential Implementation Phases

**Ten phases.** Each is a coherent, executable work package. A future agent assigned to Phase N must have sufficient detail here to execute Phase N without reading the rest of this roadmap — while the complete roadmap remains authoritative and travels with every archive.

**Phase dependency rule.** A phase may not begin until every phase it depends on has been completed and accepted. The dependencies are:

    Phase 1  (no dependency)
    Phase 2  requires Phase 1
    Phase 3  requires Phase 1
    Phase 4  requires Phase 3
    Phase 5  requires Phase 2 and Phase 4
    Phase 6  requires Phase 2
    Phase 7  requires Phase 1
    Phase 8  requires Phase 5
    Phase 9  requires Phase 3
    Phase 10 requires Phase 9

**Standing constraints for every phase.** The four binding exclusions (§6) remain in force. Migrations are generated, never applied. No test is deleted or weakened. Existing functionality is preserved unless a specific, evidence-backed reason justifies changing it. No dependency, framework or architecture change is introduced without explicit owner approval.

---

### Phase 1 — Repair the inert screens, the unsafe financial operations and the authorisation gaps

**Status: COMPLETE — delivered as `RefLab_v0.zip` on 2026-12-10.** All seventeen tasks of this phase are complete and accepted. The phase made no schema change, and no migration was applied. The phase completion record is `RefLab_Phase_01_Completion_Record_EN.md`, which travels in the archive.

**Objective.** Make every existing screen perform its intended function, make every operator function that the baseline already implements reachable, remove the confirmed financial and authentication defects, restore the authorisation granularity, and establish the protected administrator account. **No database schema change.**

**Depends on:** nothing. **This is the first phase.**

**Two owner decisions are already approved and binding for this phase:** DEC-21.11 = **OPT-A** (materialise the administrator bypass) and DEC-21.12 = **OPT-C** (store the operator id and the operator name). See §21.1.

**The phase is executed in full.** Every one of the seventeen tasks in this phase is mandatory. Independence between tasks is a scheduling fact, not a licence to skip, defer or partially perform any of them: **Phase 1 is complete only when all seventeen tasks are complete and accepted.** A partial execution is not a phase, and no archive is produced for it.

**Phase-level acceptance criteria.** (a) All 14 screen views receive their view model. (b) Every `[RelayCommand]` in a screen view model is bound in its hosting view, or is explicitly documented as an intentional internal helper. (c) No order can be completed without its balance settled, and no negative or over-payment can be persisted. (d) A sign-in failure is indistinguishable to the caller **in message and in timing**, and repeated failures are throttled. (e) No operator operation can leave the laboratory without administrative access. (f) An authorisation refusal is recorded. (g) Every payment records the operator **id and name**. (h) No released result can be mutated. (i) The `developer` administrator account is established, is protected against every operator mutation, and every other account is reduced to a normal user. (j) The administrator bypass is materialised and the dead `Operator.Has()` is gone, so exactly one administrator model exists. (k) The screen-wiring, command-reachability and operation-reachability regression tests exist and pass. (l) Build 0/0; the full suite green on the suites that run in the environment; the presentation suite preserved and reported as not executed where the environment prevents it. (m) **All seventeen tasks are complete.**

---

#### P1-01 — Give the reception screen its view model

| Field | Detail |
|---|---|
| **Current state** | `ReceptionView.xaml.cs` has a parameterless constructor and never assigns a `DataContext`; the view inherits `ShellViewModel` and all 19 bindings resolve against the wrong object. The view model is complete and correct. |
| **Expected target behaviour** | The reception desk shows the period's cases with each case's state and next action, and the print-audit trail for the selected case; the Refresh button reloads. |
| **Problem** | F-01. One of fourteen screens renders empty. |
| **Required implementation** | Give `ReceptionView` a constructor taking `ReceptionViewModel` and assign `DataContext = viewModel`, exactly as `AuditView.xaml.cs:9-15` does. Add a registration-time guard. Extend `ScreenParityContractTests` to assert the constructor shape rather than the presence of the string "ReceptionViewModel" in the registration file. |
| **Probable files** | `src/RefLab.Presentation/Views/ReceptionView.xaml.cs`; `src/RefLab.Presentation/Bootstrap/PresentationServiceCollectionExtensions.cs`; `tests/RefLab.Integration.Tests/Presentation/ScreenParityContractTests.cs` |
| **Dependencies** | None. |
| **Database impact** | None. |
| **Unit tests** | A test asserting that every registered screen view type has a constructor whose first parameter is its expected view model, and that the view sets its `DataContext`. |
| **Integration tests** | Extend the screen parity contract test to assert the constructor shape for all 14 screen views. |
| **UI verification** | Open the reception screen: the cases grid populates for the default period, selecting a case populates the audit grid, Refresh reloads, and the "open cases only" toggle narrows the list. |
| **Regression tests** | The existing navigation and shell tests remain green; no other screen's behaviour changes. |
| **Acceptance criteria** | 1. Every screen view receives its view model. 2. The reception screen is functional as described. 3. The contract test fails if a future screen view omits the injection. |
| **Completion evidence** | The contract test output, a screenshot or a written walk-through of the screen, and the build and test summary. |
| **Risks** | RK-1. The screen has never run, so latent behaviour may surface. Walk every binding. |
| **Boundaries** | No new screen, no new command, no schema change. Do not add features to the reception screen in this task. |

---

#### P1-02 — Load the method sheet and the critical values

| Field | Detail |
|---|---|
| **Current state** | The panel is correctly wired (`PatientWorkView.xaml:223`, `DataContext="{Binding MethodSheet}"`) but `MethodSheetPanelViewModel.LoadCommand` is bound nowhere, so `MethodSheet` stays null and the panel renders empty. |
| **Expected target behaviour** | The analysis description, effect, usage and the critical values of the analyte under entry are shown beside the result field. |
| **Problem** | F-02. Two implemented queries are never issued. |
| **Required implementation** | Invoke the load when the selected test changes — from `PatientWorkViewModel.OnSelectedTestChanged`, which already exists — and bind a refresh control to the panel's own `LoadCommand`. Keep the load inside the application layer's existing query. |
| **Probable files** | `src/RefLab.Presentation/ViewModels/Panels/MethodSheetPanelViewModel.cs`; `src/RefLab.Presentation/ViewModels/PatientWorkViewModel.cs` (`OnSelectedTestChanged`, around line 413); `src/RefLab.Presentation/Views/Panels/MethodSheetPanelView.xaml` |
| **Dependencies** | None. |
| **Database impact** | None. |
| **Unit tests** | A view-model test asserting that selecting a test issues `GetMethodSheetQuery` for that test and populates `MethodSheet` and `CriticalValues`; a test for the empty-outcome path. |
| **Integration tests** | The existing application tests for `GetMethodSheetQuery` and `GetCriticalValuesQuery` remain green. |
| **UI verification** | Select a test in the results grid; the panel shows the method sheet and the critical values. Select a test with no method sheet; the panel shows its empty state without error. |
| **Regression tests** | The existing patient-work view-model tests remain green. |
| **Acceptance criteria** | 1. Selecting a test loads its method sheet and critical values. 2. A test with no method sheet renders the empty state. 3. `LoadCommand` is bound or is removed. |
| **Completion evidence** | Test output and a written UI walk-through. |
| **Risks** | An extra query per selection; acceptable given the panel is otherwise empty. |
| **Boundaries** | The method-sheet content itself is catalogue data and is not changed in this task. |

---

#### P1-03 — Give the six unreachable operator functions a control

| Field | Detail |
|---|---|
| **Current state** | `AccountingViewModel.ComputeCommissionCommand`, `AccountingViewModel.SetDefaultAccountTypeCommand`, `PatientWorkViewModel.AllocateIdentifierCommand`, `PatientWorkViewModel.AttachPictureCommand`, `PatientWorkViewModel.SaveAdditionalResultCommand` and `SendOutQueueViewModel.RecordDispositionCommand` are generated but absent from their hosting views. |
| **Expected target behaviour** | The reference offers a commission calculation, the default account type, the accession identifier, the patient picture, an additional differential result and a recorded sample withdrawal. |
| **Problem** | F-05. Six documented operator functions cannot be invoked. |
| **Required implementation** | Add the six controls to `AccountingView.xaml`, `PatientWorkView.xaml` and `SendOutQueueView.xaml`, following the existing action-button and action-row patterns in those files. Add the corresponding captions to `Resources/Strings.xaml` and `Strings.ar.xaml`, taking the Arabic from `Docs/ui-labels-verified.md` only. For the patient picture and the additional result, add the input the command already requires. |
| **Probable files** | `src/RefLab.Presentation/Views/AccountingView.xaml`; `src/RefLab.Presentation/Views/PatientWorkView.xaml`; `src/RefLab.Presentation/Views/SendOutQueueView.xaml`; `src/RefLab.Presentation/Resources/Strings.xaml` and `Strings.ar.xaml` |
| **Dependencies** | None. The six commands and their handlers already exist. |
| **Database impact** | None. |
| **Unit tests** | View-model tests asserting each command's guard behaviour and its dispatch (for example that `ComputeCommissionAsync` refuses an empty order selection). |
| **Integration tests** | The existing handler tests remain green. |
| **UI verification** | Each of the six controls is exercised: a commission is computed and displayed; the default account type is set; an identifier is allocated and attached; a picture is attached; an additional result is saved; a sample disposition is recorded. |
| **Regression tests** | The dictionary parity script passes after the new captions. |
| **Acceptance criteria** | 1. All six commands are bound in their hosting views. 2. All six are exercisable. 3. No dangling binding is introduced. 4. The dictionaries remain in parity. |
| **Completion evidence** | Test output, a written walk-through of the six controls, and the parity script output. |
| **Risks** | Low. The work is additive to the views. |
| **Boundaries** | The behaviour of the commands themselves is not changed in this task. |

---

#### P1-04 — Make the hand-over settle the account and make the payment number safe

| Field | Detail |
|---|---|
| **Current state** | `HandOverResultsCommand.Amount` is optional; the handler closes the order and marks it complete regardless. The payment number is `MAX() + 1` computed in memory. |
| **Expected target behaviour** | The patient's account is settled before the results are delivered; a receipt number is unique. |
| **Problem** | F-08. The order's completion state and the invoice can disagree; two concurrent hand-overs take the same payment number. |
| **Required implementation** | Make the hand-over refuse to complete an order whose balance is not settled, unless the supplied amount settles it, and report the outstanding balance to the operator. Allocate the payment number atomically — the unique index and the allocation belong in Phase 3 (P3-03); this task must at minimum stop the in-memory `MAX() + 1` from being the sole mechanism and must not introduce a second source of truth. Add the domain rule that computes an order's outstanding balance, in `src/RefLab.Domain/Rules/`. |
| **Probable files** | `src/RefLab.Application/Features/Results/HandOverResults.cs`; a new rule under `src/RefLab.Domain/Rules/`; `src/RefLab.Domain/Patients/PatientOrder.cs` |
| **Dependencies** | None. |
| **Database impact** | None in this task. The unique index is generated in Phase 3 (P3-03). |
| **Unit tests** | Hand-over refuses an unsettled order; hand-over with the exact amount settles and completes it; hand-over with more than the balance is refused; the outstanding-balance rule is tested against a paid, unpaid and over-paid order. |
| **Integration tests** | An integration test that registers a patient, orders a test, enters and reviews a result, and asserts that hand-over is refused until payment is recorded. |
| **UI verification** | The hand-over control reports the outstanding balance and refuses appropriately. |
| **Regression tests** | Existing billing and results handler tests remain green. |
| **Acceptance criteria** | 1. An order with a non-zero balance cannot be completed by hand-over. 2. The operator is told the outstanding amount. 3. The payment number is allocated by a mechanism that Phase 3 can make unique without a rewrite. |
| **Completion evidence** | Test output and the written UI behaviour. |
| **Risks** | This changes a live cash-desk workflow. The refusal message must be explicit. |
| **Boundaries** | No schema change in this task; the index is Phase 3. Do not add the settlement gate here — that is Phase 4 and an owner decision. |

---

#### P1-05 — Send the correct field to the default account type

| Field | Detail |
|---|---|
| **Current state** | `AccountingViewModel.cs:206` passes the payment's `Comment` into `SetDefaultAccountTypeCommand`. |
| **Expected target behaviour** | The default account type is set from its own field. |
| **Problem** | F-09. The setting is effectively unwritable. |
| **Required implementation** | Add a dedicated `DefaultAccountType` field to the accounting view model, bind it to a control, and send it. Do not reuse the payment comment field. |
| **Probable files** | `src/RefLab.Presentation/ViewModels/AccountingViewModel.cs`; `src/RefLab.Presentation/Views/AccountingView.xaml` |
| **Dependencies** | None. |
| **Database impact** | None. |
| **Unit tests** | A view-model test asserting that setting the default account type sends the account-type value and never the comment. |
| **Integration tests** | The existing `SetDefaultAccountType` handler test remains green. |
| **UI verification** | Set a default account type, then clear the payment comment and set the type again; the stored value is the account type. |
| **Regression tests** | Existing accounting view-model tests remain green. |
| **Acceptance criteria** | 1. The command receives the account type. 2. The payment comment is never sent to it. |
| **Completion evidence** | Test output. |
| **Risks** | Low. |
| **Boundaries** | `LaboratorySettings.DefaultAccountType` is also one of the settings read by nothing (F-22); consuming it is Phase 4 (P4-05). |

---

#### P1-06 — Amend the abbreviation text

| Field | Detail |
|---|---|
| **Current state** | The handler calls only `UpdateMeaning(request.Meaning)`; `request.Text` is dropped on update. |
| **Expected target behaviour** | A catalogue entry's text is amended through the screen that creates it. |
| **Problem** | F-11. The edit form misrepresents what it saved. |
| **Required implementation** | Add a `UpdateText` mutator to the `Abbreviation` domain entity with its own validation, and call it from the handler when the text differs. Keep the rule in the domain. |
| **Probable files** | `src/RefLab.Domain/ClinicalKnowledge/Abbreviation.cs` (confirm the exact path); `src/RefLab.Application/Features/Catalogue/ManageAbbreviations.cs` |
| **Dependencies** | None. |
| **Database impact** | None — the column already exists. |
| **Unit tests** | Amending the text persists it; amending the meaning persists it; both persist together. |
| **Integration tests** | The existing abbreviation handler tests remain green and are extended. |
| **UI verification** | Amend an abbreviation's text and confirm it on reload. |
| **Regression tests** | Existing catalogue tests remain green. |
| **Acceptance criteria** | 1. The text is amended and persisted. 2. The meaning continues to be amendable. |
| **Completion evidence** | Test output. |
| **Risks** | Low. |
| **Boundaries** | Confirm the entity's actual file path before editing; it was not verified in the baseline inspection. |

---

#### P1-07 — Make sign-in failures indistinguishable and throttle repeated attempts

| Field | Detail |
|---|---|
| **Current state** | Three failure modes produce three exception types and three messages; nothing is recorded and nothing is throttled. |
| **Expected target behaviour** | A failed sign-in is reported identically whatever the cause, and repeated attempts are slowed. |
| **Problem** | F-12. Operator-roster enumeration and unthrottled guessing. |
| **Required implementation** | Return one failure for every cause, with the same exception type and message. When the operator does not exist, still perform a hash verification against a dummy value so that the response time does not reveal the distinction. Add a per-operator and per-source failed-attempt counter with a short lockout, and record the failure for the audit trail. **Do not lock out a legitimate operator permanently.** |
| **Probable files** | `src/RefLab.Application/Features/Identity/SignIn.cs`; `src/RefLab.Infrastructure/Security/Pbkdf2PasswordHasher.cs` (for the dummy-verification support); the sign-in view model and view for the message |
| **Dependencies** | None. |
| **Database impact** | None for the message change. A failure counter may be in-memory per process, or persisted — if persisted, it belongs to the Phase 3 schema set. |
| **Unit tests** | Unknown name, wrong password and inactive account all produce the same exception type and message; a repeated failure is throttled; a successful sign-in after the threshold is refused and then allowed after the interval. |
| **Integration tests** | Sign-in succeeds with valid credentials; fails identically for each invalid case. |
| **UI verification** | The sign-in screen shows one message for every failure. |
| **Regression tests** | The existing identity handler tests remain green — note that tests asserting the *old* distinct messages must be updated, not deleted. |
| **Acceptance criteria** | 1. All three failure modes are indistinguishable by type, message and observable timing. 2. Repeated failures are throttled. 3. The failure is recorded. |
| **Completion evidence** | Test output and the written failure behaviour. |
| **Risks** | A throttle that is too aggressive locks out a legitimate operator at a busy bench. Prefer a short interval over a long lockout. |
| **Boundaries** | No change to the password policy, the hashing algorithm or the permission model. |

---

#### P1-08 — Restore authorisation granularity on laboratory-wide reads

| Field | Detail |
|---|---|
| **Current state** | 26 of 83 request records declare no permission. Among them, `GetPrintAuditTrailQuery`, `GetPaymentsQuery`, `GetLaboratoryStatisticsQuery`, `GetPerformanceStatisticsQuery` and `FollowUpCaseQuery` read laboratory-wide data, and `RecordAttendanceCommand` mutates state. |
| **Expected target behaviour** | The reference restricts the follow-up and administration detail to the administrator. |
| **Problem** | F-37. Any signed-in operator can read the laboratory-wide audit trail, the payment ledger and the performance statistics. |
| **Required implementation** | Attach `IRequirePermission` to the requests that expose laboratory-wide audit, financial and performance data, using the `Permission` values that already exist. Add an attendance permission if none of the 15 fits, **as an owner decision** (§21). Require authentication on the attendance write. |
| **Probable files** | `src/RefLab.Application/Features/Auditing/GetPrintAuditTrail.cs`; `Features/Billing/GetPayments.cs`; `Features/Statistics/`; `Features/Patients/FollowUpCase.cs`; `Features/Auditing/RecordAttendance.cs`; `src/RefLab.Domain/Identity/Permission.cs` (only if a new permission is approved) |
| **Dependencies** | None for the existing permissions. A new permission requires the owner decision in §21. |
| **Database impact** | None. |
| **Unit tests** | Each restricted request is refused for an operator without the permission and permitted for one with it; the administrator bypass still applies. |
| **Integration tests** | The existing `AuthorizationBehavior` tests remain green. |
| **UI verification** | An operator without the statistics permission sees a permission message rather than the data. |
| **Regression tests** | All 902 baseline tests remain green; tests that relied on the ungated behaviour are updated rather than removed. |
| **Acceptance criteria** | 1. Each laboratory-wide read is permission-gated. 2. The attendance write requires authentication. 3. The administrator bypass is unchanged. |
| **Completion evidence** | Test output and the list of newly gated requests. |
| **Risks** | Gating a request that the reference expects every operator to use would break a legitimate workflow; each gate must be checked against the reference's role description (§11 of the reference documents). |
| **Boundaries** | Do not change the `Permission` enum without the owner decision in §21. |

---

#### P1-09 — Correct the results-grid headers and dispose of the unbound derivation Clear command

| Field | Detail |
|---|---|
| **Current state** | In `ResultsGridControl.xaml` the column headed "Status" carries the classification and the column headed "Name" carries the workflow state. `DerivationPanelViewModel.ClearCommand` is bound nowhere in the solution. |
| **Expected target behaviour** | The grid's columns are labelled for what they show. |
| **Problem** | F-04 and F-03. |
| **Required implementation** | Correct the two header keys so that the classification column is headed for the flag or classification and the state column for the state; add or rename the dictionary entries in both `Strings.xaml` and `Strings.ar.xaml`. For the derivation Clear command, either bind a Clear button to it or delete the command — **the reference documents no clear action, so deleting it is the correct outcome**. Record the decision in the phase completion report. |
| **Probable files** | `src/RefLab.Presentation/Views/Controls/ResultsGridControl.xaml`; `src/RefLab.Presentation/Resources/Strings.xaml` and `Strings.ar.xaml`; `src/RefLab.Presentation/ViewModels/Panels/DerivationPanelViewModel.cs` |
| **Dependencies** | None. |
| **Database impact** | None. |
| **Unit tests** | The presentation contract test that checks dictionary parity remains green. |
| **Integration tests** | None required. |
| **UI verification** | The results grid's column headers match their content. |
| **Regression tests** | The dictionary parity script passes. |
| **Acceptance criteria** | 1. Each column header names what the column shows. 2. The derivation Clear command is bound or removed, with the decision recorded. |
| **Completion evidence** | Test and script output. |
| **Risks** | Renaming a dictionary key requires both dictionaries to be updated together. |
| **Boundaries** | The grid's columns and their content are not changed. |

---

#### P1-10 — Add the regression guards that prevent recurrence

| Field | Detail |
|---|---|
| **Current state** | No test asserts that a screen view receives its view model, that a screen command is bound, or that an application operation is reachable. |
| **Expected target behaviour** | The three defect classes of Phase 1 cannot return unnoticed. |
| **Problem** | The absence of the instruments that would have caught F-01, F-05 and F-06. |
| **Required implementation** | Add three tests to `tests/RefLab.Application.Tests/Architecture/`: a screen-wiring test, a command-reachability test and an operation-reachability test. The operation-reachability test must permit an explicit, reviewed allow-list of internal helpers so that it does not fail on a legitimately internal operation. |
| **Probable files** | `tests/RefLab.Application.Tests/Architecture/` (a new file, following the style of `ApplicationLayerBoundaryTests.cs` and `PresentationLayerBoundaryTests.cs`) |
| **Dependencies** | P1-01, P1-03 and Phase 2 must be complete for the reachability test to pass with an empty allow-list. |
| **Database impact** | None. |
| **Unit tests** | The three new tests, each with a deliberately broken sample asserted to fail. |
| **Integration tests** | None. |
| **UI verification** | Not applicable. |
| **Regression tests** | The whole suite remains green. |
| **Acceptance criteria** | 1. The screen-wiring test fails if a screen view omits its view model. 2. The command-reachability test fails if a screen command is unbound. 3. The operation-reachability test fails if an application operation is unreferenced. |
| **Completion evidence** | Test output showing each test failing against a deliberately broken sample and passing against the repaired code. |
| **Risks** | A reachability test can be brittle. Keep the allow-list explicit and reviewed. |
| **Boundaries** | The tests assert structure, not behaviour; behaviour is covered by the feature tests. |

#### P1-11 — Guard the last administrator  (Critical)

| Field | Detail |
|---|---|
| **Current state** | `UpdateOperatorHandler` deactivates any operator unconditionally; `AssignOperatorPermissionsHandler` revokes every grant not submitted, and an empty set is accepted with `ConfirmClearAll`. An operator holding `ManageOperators` can deactivate themselves. |
| **Expected target behaviour** | The laboratory can never be left without administrative access. |
| **Problem** | F-40. The final administrator can be deactivated or stripped of every permission, and — because F-39 means the flag confers nothing and no command can grant it — there is **no recovery path** except direct database intervention. Verified by two passing scratch tests. |
| **Required implementation** | Add a domain or application invariant: refuse to deactivate, or to remove `ManageOperators` from, an account that is the last active holder of administrative authority. Refuse self-deactivation. Apply the same guard to the permission-assignment path. |
| **Probable files** | `src/RefLab.Application/Features/Identity/UpdateOperator.cs`; `Features/Identity/AssignOperatorPermissions.cs`; a rule under `src/RefLab.Domain/Rules/` |
| **Dependencies** | P1-13 for the administrator model — the guard depends on what counts as administrative authority. |
| **Database impact** | None. |
| **Unit tests** | Deactivating the last administrative account is refused; clearing its permissions is refused; deactivating a non-administrative account is allowed; self-deactivation is refused; the refusal message names the reason. |
| **Integration tests** | The invariant holds through the real pipeline and the real EF context. |
| **UI verification** | The operator-administration screen shows the refusal rather than silently failing. |
| **Regression tests** | The whole suite remains green; the existing permission-assignment tests remain valid. |
| **Acceptance criteria** | 1. No sequence of operator operations can leave the laboratory without administrative access. 2. Each refusal is explicit and tested. 3. The gate VG-13 is satisfied. |
| **Completion evidence** | Test output, the invariant statement, and the written refusal behaviour. |
| **Risks** | The guard must be defined against the *effective* authority, not the flag, until P1-13 settles what the flag means. |
| **Boundaries** | No schema change. The administrator model itself is P1-13 and the owner decision in §21.11. |

#### P1-12 — Bound the payment amount  (High)

| Field | Detail |
|---|---|
| **Current state** | No balance check exists anywhere; `Money.Create` and `Payment.Create` have no sign guard; the payment validator does not compare the amount with the balance. |
| **Expected target behaviour** | The account cannot be settled by a negative payment, and a payment cannot exceed what is due. |
| **Problem** | F-46. A negative or over-payment can be persisted, and the resulting balance is meaningless. |
| **Required implementation** | Add a sign guard to the money value object and to the payment factory, and add a balance check to the payment path. Decide and document whether an over-payment is refused or recorded as a credit — this is a small product question and the safe default is to refuse. |
| **Probable files** | `src/RefLab.Domain/ValueObjects/Money.cs`; `src/RefLab.Domain/Billing/Payment.cs`; `src/RefLab.Application/Features/Billing/RecordPayment.cs`; `src/RefLab.Application/Validation/BillingValidators.cs` |
| **Dependencies** | P1-04 introduces the outstanding-balance rule that this check uses. |
| **Database impact** | None. |
| **Unit tests** | A negative amount is refused by the value object; a payment above the balance is refused; a payment equal to the balance is accepted; a payment below the balance leaves the expected residue. |
| **Integration tests** | The same, through the real pipeline. |
| **UI verification** | The accounting screen reports the refusal and shows the outstanding balance. |
| **Regression tests** | The whole suite remains green. |
| **Acceptance criteria** | 1. No negative payment can be persisted. 2. No over-payment can be persisted. 3. The balance residue is correct after any accepted payment. |
| **Completion evidence** | Test output. |
| **Risks** | A laboratory may legitimately accept an over-payment as a credit; that behaviour must be an explicit decision, not an accident. |
| **Boundaries** | The additive charge and the payment amend/delete are P4-04. |

#### P1-13 — Resolve the administrator model  (High)

| Field | Detail |
|---|---|
| **Current state** | `Operator.Has(permission) => IsAdministrator \|\| _permissions.Contains(permission)` is never called in `src/`. The enforced path is `SessionCurrentUser.HasPermission` -> `_permissions.Contains(permission)`, with no administrator term. `UpdateOperatorCommand` cannot set `IsAdministrator`. |
| **Expected target behaviour** | The product behaves as one thing: either the administrator flag grants authority, or it does not exist. |
| **Problem** | F-39. The model shown to the administrator — the flag, `Operator.Has`, the operator screen — is not the model that is enforced. |
| **Required implementation** | **The owner approved OPT-A on 2026-12-10.** Materialise the bypass into the session: an `IsAdministrator` account receives all fifteen permissions when the session is established, and `UpdateOperatorCommand` can set and clear the flag. Delete the dead `Operator.Has()` so the codebase holds exactly one administrator model, and make the operator-administration screen agree with what is enforced. |
| **Probable files** | `src/RefLab.Domain/Identity/Operator.cs`; `src/RefLab.Infrastructure/Session/SessionCurrentUser.cs`; `src/RefLab.Presentation/Common/OperatorSession.cs`; `src/RefLab.Application/Features/Identity/UpdateOperator.cs`; `src/RefLab.Presentation/ViewModels/OperatorAdministrationViewModel.cs` |
| **Dependencies** | **Resolved** — the owner decision §21.11 was approved as OPT-A on 2026-12-10. P1-11 depends on this outcome. |
| **Database impact** | None, unless the flag is removed from the persisted row — in which case a new migration is required and the existing column must be reconciled first. |
| **Unit tests** | The session reports the permissions an administrator actually receives; the session reports exactly the explicit grants for a non-administrator; the flag can be set and cleared if it is retained. |
| **Integration tests** | The real `AuthorizationBehavior` admits or refuses according to the chosen model. |
| **UI verification** | The operator screen shows the same authority the product enforces. |
| **Regression tests** | The whole suite remains green. |
| **Acceptance criteria** | 1. There is one administrator model, implemented and displayed identically. 2. No dead administrator bypass remains in the source. 3. An `IsAdministrator` account receives all fifteen permissions at sign-in, and an operator holding `ManageOperators` can grant and clear the flag. 4. The existing operator rows are inspected before the bypass is enabled and the inspection report is delivered with the phase record. |
| **Completion evidence** | The decision reference, the test output, and the written model. |
| **Risks** | Materialising the bypass widens authority for every account whose flag is set — the migration must check the existing data before the flag is honoured. |
| **Boundaries** | Do not change the `Permission` enum. The protected developer administrator account established in P1-17 is created under this model and must not be modified by any operator action. |

#### P1-14 — Record authorisation refusals  (Medium)

| Field | Detail |
|---|---|
| **Current state** | The behaviours are registered in the order validation, authorisation, logging, domain-exception. MediatR runs them in registration order, first registered = outermost, so the authorisation behaviour throws *outside* the logging behaviour and the refusal is never recorded. |
| **Expected target behaviour** | A refused operation leaves a record. |
| **Problem** | F-42. Failed authorisation — the event a support engineer and an auditor most want — is invisible. Verified: a capturing logger recorded zero entries for a denial. |
| **Required implementation** | Record the refusal. Either move the logging behaviour outside the authorisation behaviour in the registration order, or add a dedicated authorisation-failure log inside the authorisation behaviour. **The log must record the request type, the operator and the required permission — never the request payload.** |
| **Probable files** | `src/RefLab.Application/ApplicationServiceCollectionExtensions.cs:28-31`; `src/RefLab.Application/Behaviors/AuthorizationBehavior.cs`; `src/RefLab.Application/Behaviors/LoggingBehavior.cs` |
| **Dependencies** | None. |
| **Database impact** | None. |
| **Unit tests** | A refused request produces a log entry carrying the request type and the required permission. |
| **Integration tests** | The same, through the real pipeline. |
| **UI verification** | The operator still sees the same refusal message. |
| **Regression tests** | The whole suite remains green; the log still carries no patient identifier. |
| **Acceptance criteria** | 1. A refusal is recorded. 2. The record carries no patient data. 3. The gate VG-12 is satisfied. |
| **Completion evidence** | Test output showing the recorded refusal. |
| **Risks** | Changing the behaviour order changes which behaviour sees which exception. Verify that validation still precedes authorisation, so an unauthorised caller does not learn the request's shape from a validation message. |
| **Boundaries** | The durable file sink is P9-04. |

#### P1-15 — Attribute the payment to its operator  (High)

| Field | Detail |
|---|---|
| **Current state** | `Payment.Create` takes no operator, `PaymentDto` has no operator field, and `RecordPaymentHandler` does not inject `ICurrentUser`. The hand-over payment is likewise unattributable. |
| **Expected target behaviour** | Cash taken at the desk is attributable to the operator who took it, exactly as registration, result entry, review, print and hand-over already are. |
| **Problem** | F-43. The money intake is the one mutating operation with no audit trail. |
| **Required implementation** | **The owner approved OPT-C on 2026-12-10: store both the operator id and the operator name.** Add an operator id and an operator name to the payment, extend the DTO and both write paths, and apply the same pair to the audit attributes that already exist. The columns are added in Phase 3 (P3-04); the domain and the application changes are made here. |
| **Probable files** | `src/RefLab.Domain/Billing/Payment.cs`; `src/RefLab.Application/Features/Billing/RecordPayment.cs` and §Features/Results/HandOverResults.cs§; `src/RefLab.Application/Features/Billing/Dtos.cs` |
| **Dependencies** | **Resolved** — the owner decision §21.12 was approved as OPT-C on 2026-12-10. The schema change is Phase 3 (P3-04). |
| **Database impact** | The column is generated in Phase 3, not here. |
| **Unit tests** | A recorded payment carries the operator; the hand-over payment carries the operator. |
| **Integration tests** | The same, through the real pipeline and EF context. |
| **UI verification** | The payments list shows who took each payment. |
| **Regression tests** | The whole suite remains green. |
| **Acceptance criteria** | 1. Every payment records the operator id and the operator name. 2. The two write paths agree. 3. The audit identity is stored as a stable reference plus a readable snapshot, so a rename cannot break the historical chain and the `unknown` fallback can no longer be ambiguous. |
| **Completion evidence** | Test output and the written schema note for Phase 3. |
| **Risks** | The existing payments have no operator; the migration must backfill as unknown and record that it did. |
| **Boundaries** | The schema change belongs to Phase 3. |

#### P1-16 — Release-guard the order-test mutators  (High)

| Field | Detail |
|---|---|
| **Current state** | Eight `OrderTest` mutators carry no release guard and can be called after a result has been reviewed, printed or handed over — including `AttachReferenceSnapshot`, which reclassifies an already-reported result against a new range. |
| **Expected target behaviour** | A result that has been reviewed, printed or handed over cannot have its value, unit, price, state or reference snapshot changed except through the sanctioned amendment path. |
| **Problem** | F-47. The result lifecycle's read side is protected; its write side is not. |
| **Required implementation** | Add the release guard to each of the eight mutators, in the domain, in the same style as `RequireReviewed()`. The refresh use case in Phase 2 (P2-08) is the sanctioned path for a reference-snapshot change and must be updated to satisfy the new guard rather than to bypass it. |
| **Probable files** | `src/RefLab.Domain/Patients/OrderTest.cs:345,361,426,434,441,450,457,472`; `src/RefLab.Application/Features/Catalogue/GetReferenceRangeForPatient.cs` |
| **Dependencies** | P2-08 must be implemented in the same release or immediately after, so that the refresh path is not blocked by the new guard. |
| **Database impact** | None. |
| **Unit tests** | Each mutator is refused after review, after print and after hand-over, and is accepted before review. |
| **Integration tests** | The same through the real pipeline. |
| **UI verification** | The result-entry screen cannot change a reviewed result. |
| **Regression tests** | The whole suite remains green; the existing review and print tests remain valid. |
| **Acceptance criteria** | 1. No mutator can change a released result. 2. The sanctioned refresh path still works. |
| **Completion evidence** | Test output and the mutator-by-guard matrix. |
| **Risks** | A guard added too early blocks a legitimate workflow. Identify every caller of each mutator before adding the guard. |
| **Boundaries** | The audit attribution of the mutators is P4-06. |

#### P1-17 — Establish the protected developer administrator account and normalise the remaining accounts  (Critical)

| Field | Detail |
|---|---|
| **Current state** | The baseline provisions no account at all: sign-in requires an existing operator row, and the only operator-creation path sits behind the sign-in screen. `Operator.IsAdministrator` exists but confers nothing (F-39), and `UpdateOperatorCommand` cannot set it. The project owner holds an account named `developer` that must be preserved exactly as it is. |
| **Expected target behaviour** | One administrator account, named `developer`, that **no operator action can modify**: it cannot be renamed, deactivated, demoted, or have its permissions replaced. Every other account that exists is reduced to a normal user. |
| **Problem** | F-39, F-40 and the project owner's explicit instruction of 2026-12-10. |
| **Required implementation** | Under the approved model (DEC-21.11 = OPT-A) the `developer` account is an administrator: it receives all fifteen permissions at sign-in through the `IsAdministrator` flag rather than through explicit grants, and the flag can be granted or revoked by an operator holding `ManageOperators`. Introduce the concept of a **protected account**: no operator action may rename it, deactivate it, clear its permissions, remove its administrator flag, or alter its grants, and the operator-administration screen must refuse such an action with a clear message naming the account. Reduce **every other existing account** to a normal user: `IsAdministrator = false`, and only the explicit grants that account actually needs — recording the before and after for each. The password is stored through the existing `Pbkdf2PasswordHasher` and `PasswordPolicy` and **the credential itself is never committed to the repository, written into a document, or logged**; the provisioning path takes it from the operator at execution time. |
| **Probable files** | `src/RefLab.Domain/Identity/Operator.cs`; `src/RefLab.Application/Features/Identity/CreateOperator.cs`, `UpdateOperator.cs`, `AssignOperatorPermissions.cs`; `src/RefLab.Presentation/ViewModels/OperatorAdministrationViewModel.cs` and `Views/OperatorAdministrationView.xaml`; the provisioning path that P9-03 turns into the owner-run script |
| **Dependencies** | P1-13 — the account's authority comes from the administrator flag that P1-13 materialises. |
| **Database impact** | **No schema change** — the `IsAdministrator` column already exists and the account rows are data, not schema. The account rows themselves are created and changed only through the owner-run provisioning path; a development agent never applies them to the owner's database. |
| **Unit tests** | A protected account refuses every attempt to rename, deactivate, demote or re-grant it; a non-protected account accepts them; the administrator receives all fifteen permissions at sign-in through the flag alone; a normal user does not; the reduced grant set of every other account is recorded. |
| **Integration tests** | The protected account is granted, refused and signed in through the real pipeline; the reduction of the remaining accounts is applied and read back. |
| **UI verification** | The operator-administration screen shows the `developer` account as an administrator, refuses every mutation of it with a clear message, and shows each other account reduced to a normal user with its resulting permissions. |
| **Regression tests** | The whole suite remains green; the permission-assignment tests remain valid with the new protection. |
| **Acceptance criteria** | 1. The `developer` account is the administrator and receives all fifteen permissions at sign-in. 2. No operator action can modify it in any respect, and each refusal is explicit and tested. 3. Every other existing account is a normal user, and the before/after of each is reported. 4. The credential appears in no source file, no document, no log and no migration. 5. The provisioning path takes the credential from the operator at execution time. |
| **Completion evidence** | Test output; the list of accounts with their before-and-after permissions; confirmation that the credential is absent from the delivered archive. |
| **Risks** | Enabling the bypass widens the authority of every account carrying the flag, so the existing rows are inspected first. Reducing the other accounts could remove access somebody is relying on, so the before-and-after is reported and the owner decides before it is applied. |
| **Boundaries** | The four binding exclusions are unaffected. The agent never modifies the owner's database; the account rows change only through the owner-run provisioning path. |

---
### Phase 2 — Make the completed application operations reachable

**Status: COMPLETE — delivered as `RefLab_v01.zip` on 2026-12-10.** All nine tasks of this phase are complete and accepted, the phase made no schema change, and no migration was applied. The phase completion record is `RefLab_Phase_02_Completion_Record_EN.md`, which travels in the same archive. The next phase ready to execute is Phase 3 — Persistence foundations: concurrency, atomic sequences and schema convergence.

**Objective.** Give the operator access to the twenty implemented operations and to the eight document producers, so that the baseline's existing capability becomes usable. **No database change.**

**Depends on:** Phase 1. The new controls land on screens that Phase 1 has repaired.

**Phase-level acceptance criteria.** (a) All 20 operations in F-06 are invoked from a screen. (b) All 8 document producers in F-07 are reachable. (c) The operation-reachability test passes with an empty allow-list. (d) The per-patient consolidated report is a **new** operation; the existing period-wide listing keeps its own name. (e) The identifier-query parameter order is corrected before the query is exposed. (f) Build 0/0 and the suite green.

---

#### P2-01 — Correct the order-identifier query's parameter order, then expose it

| Field | Detail |
|---|---|
| **Status** | **Complete.** The query's parameter order is corrected and proven by a round-trip test; the screen allocates through the query. |
| **Current state** | `AllocateOrderIdentifierQuery(PersonKey, LeadingSegment, …)` declares the first two segments in the opposite order to `AttachOrderIdentifierCommand(OrderId, LeadingSegment, PersonKey, …)` and to `IdentifierAllocator.Allocate(leadingSegment, personKey, …)`. The handler compensates explicitly. The operation is unreachable. |
| **Expected target behaviour** | One positional order for the identifier's segments across the domain, the command and the query. |
| **Problem** | F-13, a latent transposition trap. |
| **Required implementation** | Reorder `AllocateOrderIdentifierQuery`'s parameters to `(LeadingSegment, PersonKey, MiddleSegment, DisplayCode, TrailingCharacter)` and update its handler and every call site. Then bind `PatientWorkViewModel.AllocateIdentifierCommand` (which Phase 1 has given a control) so that the screen allocates through the query and attaches through the command, instead of splitting the identifier itself. Add a round-trip test. |
| **Probable files** | `src/RefLab.Application/Features/Patients/AllocateOrderIdentifier.cs`; `src/RefLab.Presentation/ViewModels/PatientWorkViewModel.cs` (`AllocateIdentifierAsync`, around line 247) |
| **Dependencies** | P1-03 for the control. |
| **Database impact** | None. |
| **Unit tests** | The identifier allocated from a known 13-character value is character-for-character identical to the value typed; positions 1–2 and 3–4 are read back correctly; a 12- or 14-character entry is refused. |
| **Integration tests** | The existing `OrderIdentityTests` remain green and unmodified. |
| **UI verification** | Allocating an identifier on the patient-work screen produces the identifier the operator typed. |
| **Regression tests** | The whole suite remains green. |
| **Acceptance criteria** | 1. One positional order across the domain, the command and the query. 2. The round trip is proven by a test. 3. The operation is reachable. |
| **Completion evidence** | Test output and the written round-trip result. |
| **Risks** | **RK-2 — the highest-consequence task in the programme.** If the reorder is skipped, the screen silently transposes positions 1–2 and 3–4. The round-trip test is the guard. |
| **Boundaries** | The domain's `OrderIdentifier` and `IdentifierAllocator` are correct and are not changed. |

---

#### P2-02 — Expose the combined enter-and-issue workflow

| Field | Detail |
|---|---|
| **Status** | **Complete.** The combined enter-and-issue workflow has a control on the patient-work screen. |
| **Current state** | `EnterResultAndIssueReportCommand` is a complete operation with a handler that writes a print audit and exports a PDF. It is the newest operation in the baseline and has no control anywhere. |
| **Expected target behaviour** | The operator enters the result, confirms the review and issues the report in one action, as the reference's working screen does. |
| **Problem** | F-06, F-07. The newest code in the repository is invisible. |
| **Required implementation** | Bind the command to a control on the patient-work screen, with the destination directory and the reporting date as the existing command already accepts them. Reuse the existing `RequestExecutor` error presentation. |
| **Probable files** | `src/RefLab.Presentation/ViewModels/PatientWorkViewModel.cs`; `src/RefLab.Presentation/Views/PatientWorkView.xaml`; `src/RefLab.Application/Features/Results/EnterResultAndIssueReport.cs` (read only) |
| **Dependencies** | Phase 1's repaired patient-work screen. |
| **Database impact** | None. |
| **Unit tests** | A view-model test asserting the command is dispatched with the selected test and the destination. |
| **Integration tests** | The existing handler tests remain green; they are the coverage of the operation itself. |
| **UI verification** | Enter a result, issue the report, and confirm the PDF is produced and the print audit records it. |
| **Regression tests** | The separate print path continues to work. |
| **Acceptance criteria** | 1. The operation is reachable and produces a document and a print-audit row. 2. The existing single-result print path is unaffected. |
| **Completion evidence** | Test output and the written UI walk-through. |
| **Risks** | Two overlapping issue paths can confuse operators. Keep both, and label them distinctly. |
| **Boundaries** | The operation's behaviour is not changed. |

---

#### P2-03 — Expose the patient invoice, the identity card and the empty report

| Field | Detail |
|---|---|
| **Status** | **Complete.** The patient invoice, the identity card and the empty report are produced from a screen; the empty report writes the column headings it was asked for. |
| **Current state** | `PrintPatientInvoiceCommand`, `PrintPatientIdCardCommand` and `ProduceEmptyReportCommand` are complete, tested and unreachable. |
| **Expected target behaviour** | The reference prints a receipt at the cash desk, an identity card, and an empty report carrying the patient's data alone. |
| **Problem** | F-06, F-07. The laboratory can issue one document. |
| **Required implementation** | Add the three controls to the accounting screen (the invoice and the empty report belong to the patient's account) and the patient-work screen (the identity card). Follow the existing document-production pattern — destination directory, then file export, then audit where the operation already writes one. |
| **Probable files** | `src/RefLab.Presentation/ViewModels/AccountingViewModel.cs`; `src/RefLab.Presentation/Views/AccountingView.xaml`; `src/RefLab.Presentation/ViewModels/PatientWorkViewModel.cs`; `src/RefLab.Presentation/Views/PatientWorkView.xaml` |
| **Dependencies** | Phase 1. |
| **Database impact** | None. |
| **Unit tests** | Each command is dispatched with its arguments and the produced file path is surfaced. |
| **Integration tests** | The existing handler tests remain green. |
| **UI verification** | Each of the three documents is produced from its control. |
| **Regression tests** | The whole suite remains green. |
| **Acceptance criteria** | 1. All three documents are producible from a screen. 2. The invoice shows the order's priced tests, the total and the discounted total. |
| **Completion evidence** | Test output and the written UI walk-through. |
| **Risks** | The invoice prints the order's money, which Phase 4 changes. The invoice handler must be revisited in Phase 4 — the phase dependency table records this. |
| **Boundaries** | The receipt's compact and itemised variants are Phase 7 (P7-04); the configured receipt header and footer are Phase 5. |

---

#### P2-04 — Expose the work sheets

| Field | Detail |
|---|---|
| **Status** | **Complete.** The patient work sheet, the test work sheet and the period census are producible, with the documented count headers and the work-sheet printing setting honoured. |
| **Current state** | `BuildPatientGroupWorkSheetCommand` and `BuildTestGroupWorkSheetCommand` are complete handlers producing real PDFs with a destination-directory contract and a permission requirement. No screen invokes them. |
| **Expected target behaviour** | The reference produces a patient work sheet for a period, a test work sheet for a period, and a period census of tests performed. |
| **Problem** | F-06, F-07. The bench's batch-printing function is unavailable. |
| **Required implementation** | Add a work-sheet surface — a tab in an existing workspace rather than a new top-level screen — with a period and the optional patient or test selection the commands accept. Add the documented count headers: the patient count at the head of the patient sheet, and the per-test patient count at the foot of the test sheet. Add the period census as a third operation. |
| **Probable files** | A new view model and view under `src/RefLab.Presentation/ViewModels/` and `Views/`; `src/RefLab.Application/Features/Worksheets/` (add the census operation) |
| **Dependencies** | Phase 1. |
| **Database impact** | None. |
| **Unit tests** | The census operation counts each test's executions in the period; the sheet builders include the count headers; an empty selection is refused. |
| **Integration tests** | A seeded dataset produces a sheet whose rows and headers match the assertions. |
| **UI verification** | Each of the three work-sheet products is produced from its control. |
| **Regression tests** | The existing work-sheet handler tests remain green. |
| **Acceptance criteria** | 1. All three work-sheet products are producible. 2. The documented count headers are present. 3. The work sheet honours the laboratory's work-sheet printing setting, which Phase 5 consumes. |
| **Completion evidence** | Test output and the produced documents. |
| **Risks** | Large sheets must not load whole result sets into memory; the existing handlers already select per order, and the census must be aggregated in the database. |
| **Boundaries** | The work-sheet layout is not redesigned in this task beyond the documented headers. |

---

#### P2-05 — Add the per-patient consolidated report as a new operation

| Field | Detail |
|---|---|
| **Status** | **Complete.** A new per-patient operation builds one document from the selected tests in the selected order; the period-wide listing keeps its own name. |
| **Current state** | `ProduceConsolidatedReportCommand` produces a **period-wide listing of every patient's results**. The reference's consolidated report is a different function: one document carrying a selected, reordered set of **one patient's** tests. |
| **Expected target behaviour** | The operator transfers tests from the patient's list to the report with a double-click or a green arrow, reorders them with up and down arrows, and issues one document carrying exactly those tests in that order. |
| **Problem** | F-06. The documented function does not exist. |
| **Required implementation** | Add a **new** operation taking an order and an ordered list of test codes and building one document from them, reusing `LaboratoryReportBuilder`. **Keep the existing period-wide listing under its own name** — renaming it to claim the documented function would be false. Add the selection and reorder interaction to the patient-work screen. |
| **Probable files** | A new file under `src/RefLab.Application/Features/Reporting/`; `src/RefLab.Application/Features/Results/LaboratoryReportBuilder.cs`; `src/RefLab.Presentation/ViewModels/PatientWorkViewModel.cs` and `Views/PatientWorkView.xaml` |
| **Dependencies** | Phase 1; the report builder must be reachable before Phase 5 changes it. |
| **Database impact** | None. |
| **Unit tests** | The document contains exactly the selected tests, in the selected order, and nothing else; the patient identity block is correct. |
| **Integration tests** | A seeded order with several tests produces a document with the selected subset. |
| **UI verification** | The transfer and reorder gestures work and the issued document matches. |
| **Regression tests** | The period-wide listing continues to work under its own name. |
| **Acceptance criteria** | 1. The new operation exists and is distinct from the period listing. 2. The document carries exactly the selected tests in the selected order. |
| **Completion evidence** | Test output and the produced document. |
| **Risks** | Naming confusion between the two consolidated products. Give them distinct names in the interface and in the code. |
| **Boundaries** | The period-wide listing's behaviour is not changed. |

---

#### P2-06 — Expose the clinical-knowledge administration

| Field | Detail |
|---|---|
| **Status** | **Complete.** Every clinical-knowledge catalogue is maintainable from a screen, and a newly configured abnormal outcome classifies a matching textual result. The owner's DEC-21.10 mapping is installed for the 63 validated tests; the 20 validation-flagged mappings and the 9 excluded tests are withheld and recorded as outstanding prerequisites. |
| **Current state** | `ManageTestOutcomesCommand`, `ManageCoagulationProfilesCommand`, `ManageHaematocritProfilesCommand`, `GetClinicalRuleDefinitionsQuery`, `CreatePhysiologicalConditionCommand`, `UpdatePhysiologicalConditionCommand` and `GetPhysiologicalConditionsQuery` are complete and unreachable. They maintain the baseline's own stronger clinical model: the qualitative outcome vocabulary that `ResultClassificationPolicy.ClassifyQualitative` consumes, the approved coagulation configurations with their reagent lots and validity windows, the haematocrit profiles, the clinical-rule catalogue and the physiological-condition catalogue. |
| **Expected target behaviour** | The reference's catalogue screens expose the tests, the groups, the reference values, the fixed comments, the correction factors and the price lists. |
| **Problem** | F-06. A stronger clinical model with no maintenance surface is unusable: the laboratory cannot define the outcome vocabulary that its qualitative classification depends on. |
| **Required implementation** | Add administration panels to the existing catalogue-administration workspace: the test outcomes, the coagulation profiles, the haematocrit profiles, the clinical rule definitions and the physiological conditions. Follow the tab pattern already used by `CatalogueAdministrationView`. Add the captions to both dictionaries. |
| **Probable files** | `src/RefLab.Presentation/Views/CatalogueAdministrationView.xaml`; `src/RefLab.Presentation/ViewModels/CatalogueAdministrationViewModel.cs`; `src/RefLab.Presentation/Resources/` |
| **Dependencies** | Phase 1. |
| **Database impact** | None — every table exists. |
| **Unit tests** | Each operation is dispatched and its effect asserted; an outcome marked abnormal produces an abnormal classification. |
| **Integration tests** | The existing handler tests remain green. |
| **UI verification** | Each catalogue can be listed, created and amended from its panel. |
| **Regression tests** | The whole suite remains green; the dictionary parity script passes. |
| **Acceptance criteria** | 1. Every clinical-knowledge catalogue is maintainable from a screen. 2. A newly configured abnormal outcome classifies a matching textual result as abnormal — the end-to-end proof that the administration surface and the rule are connected. |
| **Completion evidence** | Test output and the written walk-through. |
| **Risks** | The reference's own outcome vocabulary is clinical content the laboratory must supply. The mechanism is delivered; the content is the laboratory's. |
| **Boundaries** | No clinical content is invented. The mechanism is delivered; the content is the laboratory's. |

---

#### P2-07 — Build the patient-history capture and the history report

| Field | Detail |
|---|---|
| **Status** | **Complete.** The history sheet is populated when a result is entered, the repeated test's report carries the previous result, the setting suppresses it, and the separate history document lists the recorded visits. |
| **Current state** | The `PatientHistories` table and the `PatientHistory` entity exist; `PatientHistory.Create` has **no production call site**, so the table is always empty. `GetPatientHistoryQuery` is unreachable and the report builder never includes a previous result. |
| **Expected target behaviour** | A repeated test's previous result is inserted into the current report automatically; the behaviour can be switched off; previous results can be selected by hand from the patient's previous visits; the history can be issued as a document of its own; a history may cover several patients. |
| **Problem** | F-23. The reference's longitudinal clinical function is entirely absent — and the capture does not exist, so there is nothing to display. |
| **Required implementation** | **Build the capture and the presentation together.** Record a history sheet when a result is entered for a test the patient has performed before. Add a history-inclusion rule to the report builder that pulls the previous result of the same test, governed by `LaboratorySettings.HistoryDisplayMode`. Add a separate history-report operation rendering the recorded visits as a table. Add the manual-selection surface on the patient-work screen. |
| **Probable files** | `src/RefLab.Application/Features/Results/EnterResult.cs` (capture); `src/RefLab.Application/Features/Results/LaboratoryReportBuilder.cs` (inclusion); a new history-report file under `src/RefLab.Application/Features/Reporting/`; `src/RefLab.Presentation/ViewModels/PatientWorkViewModel.cs` |
| **Dependencies** | Phase 1. The `HistoryDisplayMode` setting is consumed here, which is part of the F-22 settings convergence. |
| **Database impact** | None — the table exists. The history's shape must be confirmed against `PatientHistory` and the DTO's slot model before the capture is written. |
| **Unit tests** | A first occurrence writes no previous result; a repeat carries the previous value; the setting suppresses it; the history report lists the visits with their dates and results. |
| **Integration tests** | A seeded patient with two visits produces a report carrying the previous result, and a history document listing both. |
| **UI verification** | A repeated test's report shows the previous result; the history document is producible. |
| **Regression tests** | The whole suite remains green. |
| **Acceptance criteria** | 1. The history sheet is populated by the operation that records a result. 2. A repeated test's report carries the previous result. 3. The setting suppresses it when required. 4. The separate history document lists the recorded visits. |
| **Completion evidence** | Test output and the produced documents. |
| **Risks** | **If the capture and the presentation are separated, the history is empty.** They are one task for that reason. The multi-patient history document is the largest sub-item and may be deferred within the phase with the owner's approval. |
| **Boundaries** | The blood-count history report with its bar charts and line charts is a Phase 6 template item and is not part of this task. |

---

#### P2-08 — Expose the reference-value refresh, the derived-value write-back and the INR query

| Field | Detail |
|---|---|
| **Status** | **Complete.** A refresh changes the snapshot and is audited, and the derived value reaches the result sheet and the printed report. |
| **Current state** | `GetReferenceRangeForPatientQuery`, `EnterDerivedRatioCommand` and `CalculateInternationalNormalisedRatioQuery` are complete and unreachable. The derivation panel computes and displays haematocrit, the haemoglobin percentage, the international sensitivity index and the prothrombin control point but cannot write any of them into a result. |
| **Expected target behaviour** | A patient whose normal value changed can be moved onto the new value from the report, by pressing the reference-value cell and confirming; a computed ratio can be filed as the patient's result, classified, printed and audited like a manual entry. |
| **Problem** | F-06. A calculation that cannot be filed is a scratchpad; a frozen range with no sanctioned refresh is a clinical dead end. |
| **Required implementation** | Implement the refresh use case so it re-resolves the range for the patient's sex, age, unit and condition, re-attaches a fresh snapshot and records who refreshed it and when; refuse it on a reviewed result without an explicit override. Bind the derived-value write-back to the selected result and expose the INR query where the coagulation profile is entered. |
| **Probable files** | `src/RefLab.Application/Features/Catalogue/GetReferenceRangeForPatient.cs`; `src/RefLab.Application/Features/Results/EnterDerivedRatio.cs`; `src/RefLab.Presentation/ViewModels/Panels/DerivationPanelViewModel.cs`; `src/RefLab.Presentation/ViewModels/PatientWorkViewModel.cs` |
| **Dependencies** | Phase 1. |
| **Database impact** | None — the snapshot and the derivation fields exist. |
| **Unit tests** | A refresh changes the snapshot and the printed range and records the operator; a reviewed result refuses a refresh without the override; a derived value written into a result is classified and audited as a derived entry. |
| **Integration tests** | A repeated test with a changed catalogue range shows the old range until refreshed and the new range after. |
| **UI verification** | Both interactions work on the patient-work screen. |
| **Regression tests** | The frozen-snapshot behaviour for an unreviewed result is unchanged. |
| **Acceptance criteria** | 1. A refresh changes the snapshot and is audited. 2. A derived value reaches the result sheet and the printed report. |
| **Completion evidence** | Test output and the written UI walk-through. |
| **Risks** | A refresh changes what a re-issued report shows; the audit trail must make it visible. |
| **Boundaries** | The derivation rules stay in `src/RefLab.Domain/Rules/` and are not re-implemented in the presentation layer. |

#### P2-09 — Repair the clinical-profile creation and validate the clinical catalogues  (High)

| Field | Detail |
|---|---|
| **Status** | **Complete.** The clinical-profile creation succeeds through the real EF context, the three commands validate, and the defect is covered by an EF-backed integration test. |
| **Current state** | `ManageLaboratoryProfiles` calls `Add` and then `Update`, which flips the EF entity state to `Modified` and issues an UPDATE against a row that was never inserted; creating a profile therefore throws `DbUpdateConcurrencyException`. Executed and confirmed. Three state-mutating commands have no validator: `ManageHaematocritProfilesCommand`, `ManageCoagulationProfilesCommand`, `ManageTestOutcomesCommand`. |
| **Expected target behaviour** | The clinical-knowledge administration surfaces that Phase 2 exposes actually create and update their records, and clinical content cannot be persisted unvalidated. |
| **Problem** | F-49 and F-51. The screens this phase delivers would be dead on arrival. |
| **Required implementation** | Fix the entity-state handling in both profile handlers so that a new entity is added and an existing entity is updated, and never both. Add FluentValidation validators for the three commands. |
| **Probable files** | `src/RefLab.Application/Features/Catalogue/ManageLaboratoryProfiles.cs:160-162,271-273`; `src/RefLab.Application/Features/Catalogue/ManageTestOutcomes.cs`; `src/RefLab.Application/Validation/` |
| **Dependencies** | None. |
| **Database impact** | None. |
| **Unit tests** | Creating a profile succeeds; updating one succeeds; an invalid profile is refused. |
| **Integration tests** | **These must run against the real EF context, not the application fake** — the defect is invisible to the fake (§14.4). The companion test file delivered with the security audit provides the pattern. |
| **UI verification** | The catalogue panels create and amend a profile without an error. |
| **Regression tests** | The whole suite remains green. |
| **Acceptance criteria** | 1. Creating a haematocrit or coagulation profile no longer throws. 2. The three commands validate. 3. The defect is covered by an integration test that writes through EF. |
| **Completion evidence** | Test output showing the creation succeeding through real EF. |
| **Risks** | Fixing the handler without an EF-backed test will leave the defect unproven — the green suite is exactly what hid it. |
| **Boundaries** | No schema change. |

---

### Phase 2 — completion record

The full record of this phase — the mandatory pre-execution completeness gate, the task-by-task evidence, the test execution summary by category, the build result, the migration status, the DEC-21.10 resolution and the outstanding prerequisites, the known limitations and the outstanding owner decisions — is delivered as `RefLab_Phase_02_Completion_Record_EN.md` in the archive `RefLab_v01.zip`.

| Item | Value |
|---|---|
| Baseline | `RefLab_v0.zip` (Phase 1), built from the repository commit `e9b996add357019ba50ab3f407d8159c2a22b041` |
| Delivered archive | `RefLab_v01.zip` |
| Completion date | 2026-12-10 |
| Tasks complete | 9 of 9 |
| Pre-execution gate | **GO** — the gate and its six conditions are recorded in the completion record |
| Schema change | none |
| Migration applied | none |
| Owner decisions applied | DEC-21.10 = OPT-B; DEC-21.11 = OPT-A; DEC-21.12 = OPT-C |
| Other decisions taken | none |
| Next phase | Phase 3 — Persistence foundations: concurrency, atomic sequences and schema convergence |
| Next archive | `RefLab_v02.zip` |
---

### Phase 3 — Persistence foundations: concurrency, atomic sequences and schema convergence

**Status: COMPLETE — delivered as `RefLab_v02.zip` on 2026-12-10, and closed out on 2026-12-11.** All six tasks of this phase — P3-01 to P3-06 — are complete and accepted. The phase changed the schema: five additive migrations were generated, and **the owner has applied all eleven migrations of the repository, in chronological order and without failure**, to a development database that was dropped and recreated from scratch. The owner decision DEC-21.5 was approved as OPT-A and is now **physically in the schema**, through the unique index over `PatientOrders.LegacyIdentifier` created by `20261210125644_AddUniqueIndexOnPatientOrdersLegacyIdentifier`. P3-06 repaired the two migrations that carried a copy-paste defect, and the finding F-56 is **closed**. Two deviations and four verification limitations are recorded in the phase completion record `RefLab_Phase_03_Completion_Record_EN.md`, which travels in the same archive. The next phase ready to execute is Phase 4 — Build the commercial chain.

**Objective.** Make RefLab correct when two workstations use one laboratory database, and consolidate every schema change the programme requires into one reviewable migration set. **This is the only phase that changes the schema.**

**Depends on:** Phase 1.

**Phase-level acceptance criteria.** (a) A concurrent update to the same record is refused with the existing concurrency message. (b) Two processes allocate distinct report numbers from one series that starts at the configured origin. (c) The payment number is unique. (d) All migrations are generated, complete and never applied. (e) Every migration artefact is present and the model snapshot is updated. **(f) Every migration of the set applies to an empty database and to a populated one, in order. (g) Every migration of the set creates the index its name claims, and no index is created twice.**


---

#### P3-01 — Add a concurrency token to the concurrently edited aggregates

| Field | Detail |
|---|---|
| **Current state** | `ConcurrencyException` is defined and mapped to an operator message, but no handler throws it and no entity carries a token. |
| **Expected target behaviour** | Two workstations on one database behave correctly: a second operator's save of a changed record is refused rather than silently winning. |
| **Problem** | F-34. |
| **Required implementation** | Add a SQL Server row-version token to `OrderTest`, `PatientOrder` and `Patient`, configure it in the EF Core configurations, and translate the EF concurrency failure into `ConcurrencyException` inside `DomainExceptionBehavior` so that the existing presentation mapping starts working. |
| **Probable files** | `src/RefLab.Domain/Patients/OrderTest.cs`, `PatientOrder.cs`, `Patient.cs`; `src/RefLab.Infrastructure/Persistence/Configurations/PatientConfigurations.cs`; `src/RefLab.Application/Behaviors/DomainExceptionBehavior.cs`; a new migration |
| **Dependencies** | None within the phase. |
| **Database impact** | One new row-version column on each of the three tables. Additive; backfilling is the database's job. |
| **Unit tests** | None — the behaviour is persistence-level. |
| **Integration tests** | Load an entity in two contexts, modify it in both, and assert that the second save fails with `ConcurrencyException` and that a non-conflicting update is unaffected. |
| **UI verification** | Two sessions, one record: the second save is refused and the operator sees the existing "modified by another user" message. |
| **Regression tests** | The whole suite remains green. |
| **Acceptance criteria** | 1. A concurrent update raises `ConcurrencyException` and the operator sees the concurrency message. 2. A non-conflicting update is unaffected. 3. The migration is generated, complete and not applied. |
| **Completion evidence** | Integration test output, the generated migration artefacts, and the migration file list. |
| **Risks** | **RK-3 — the test suite runs on SQLite, where row-version semantics differ from SQL Server.** The behaviour must be verified against a real SQL Server instance. If none is available in the environment, the limitation must be reported and the verification left explicitly outstanding. |
| **Boundaries** | Applied migrations are never edited. |

---

#### P3-02 — Make the report sequence a single database-backed series

| Field | Detail |
|---|---|
| **Current state** | `PrintSequenceGenerator` holds `private long _next = 1984;` in memory and is registered as a singleton. `LaboratorySettings.ReportSequenceStart` is never applied. The generator's own comment states the counter "is held in memory until Phase 4 persists it alongside the laboratory settings". |
| **Expected target behaviour** | Two operators on two workstations issuing reports against the same database receive distinct, consecutive numbers. |
| **Problem** | F-19. This is the single blocker to running the product on more than one workstation. |
| **Required implementation** | Persist the last-issued number **alongside the laboratory settings**, as the generator's own comment directs, and allocate the next value atomically inside the same transaction that writes the print-audit row. Initialise the series from `ReportSequenceStart`. Keep `IPrintSequenceGenerator` as the abstraction so the application layer is untouched; change only the implementation and its registration. |
| **Probable files** | `src/RefLab.Infrastructure/Reports/PrintSequenceGenerator.cs`; `src/RefLab.Domain/Configuration/LaboratorySettings.cs`; `src/RefLab.Infrastructure/Persistence/Configurations/IdentityConfigurations.cs` (where the settings row is mapped — confirm the exact file); a new migration |
| **Dependencies** | The schema must be applied by the owner before this works in an installation — Phase 9. |
| **Database impact** | One new column on the settings row. Additive. |
| **Unit tests** | The series starts from the configured origin. |
| **Integration tests** | Two concurrent allocations from separate service providers against one database yield distinct values; the allocation and the print-audit insert commit together. |
| **UI verification** | Two issued reports on one workstation carry consecutive numbers. |
| **Regression tests** | The existing print-audit and report tests remain green. |
| **Acceptance criteria** | 1. Distinct values under concurrency. 2. The series starts at `ReportSequenceStart`. 3. The allocation and the audit write commit together. 4. The migration is generated and not applied. |
| **Completion evidence** | Integration test output and the generated migration artefacts. |
| **Risks** | **RK-6-style contention:** the allocation is a single-row update and becomes a contention point on a busy laboratory. Measure it under concurrent issuance. The allocation must be in the same transaction as the audit write; a separate transaction reintroduces the gap the series is meant to expose. |
| **Boundaries** | The application layer is untouched. No new table is introduced if the settings row can carry the value; if the implementer judges a dedicated table necessary, that judgement must be recorded in the phase report. |

---

#### P3-03 — Make the payment number unique and the identifiers safe

| Field | Detail |
|---|---|
| **Current state** | The payment number is `MAX() + 1` computed in memory; the operator name and the price-list logical key have no uniqueness protection. |
| **Expected target behaviour** | A sequential payment number is unique; an operator name and a price-list entry are unique. |
| **Problem** | F-08 and §10.3`. |
| **Required implementation** | Replace the in-memory allocation with an atomic one. Generate a reconciliation report of any existing duplicates **before** the unique indexes are created. Add unique indexes on the payment number, the operator name and the price-list logical key, in separate migrations so each can be applied only after its own reconciliation. |
| **Probable files** | `src/RefLab.Application/Features/Results/HandOverResults.cs` and `Features/Billing/RecordPayment.cs`; `src/RefLab.Infrastructure/Persistence/Configurations/`; new migrations |
| **Dependencies** | The reconciliation must run before the indexes are generated. |
| **Database impact** | Three unique indexes. Additive. |
| **Unit tests** | None beyond the atomic-allocation behaviour. |
| **Integration tests** | Two concurrent hand-overs take different payment numbers; the duplicate operator name and duplicate price-list key are refused. |
| **UI verification** | The duplication is refused with a clear message. |
| **Regression tests** | The whole suite remains green. |
| **Acceptance criteria** | 1. Concurrent hand-overs take distinct payment numbers. 2. A reconciliation report exists for each index. 3. Each index is in its own migration. |
| **Completion evidence** | Integration test output, the reconciliation reports, and the migration list. |
| **Risks** | **RK-4** — an index fails to apply if duplicates already exist. The reconciliation report is the gate. |
| **Boundaries** | No data is deleted or rewritten by the agent. The reconciliation is a report for the owner. |

---

#### P3-04 — Consolidate the remaining schema changes into one migration set

| Field | Detail |
|---|---|
| **Current state** | The settings table carries the laboratory's identity and appearance settings but no columns for the laboratory's own name, strapline, Arabic counterpart, contact line, header or footer colour, flag-rendering mode or logo dimensions. There is no test-comment table. |
| **Expected target behaviour** | The laboratory's identity and the comment catalogue can be stored. |
| **Problem** | F-15, F-22 and F-29. |
| **Required implementation** | Add the new `LaboratorySettings` columns and create the `TestComments` table, as one additive migration set, so that the owner reviews and applies the programme's schema change once. The migration must preserve every existing settings value. |
| **Probable files** | `src/RefLab.Domain/Configuration/LaboratorySettings.cs`; `src/RefLab.Domain/ClinicalKnowledge/TestComment.cs` (new — confirm the domain folder convention); `src/RefLab.Infrastructure/Persistence/Configurations/`; new migrations |
| **Dependencies** | P3-01 to P3-03 — all schema changes ship together. |
| **Database impact** | Several additive columns and one new table. |
| **Unit tests** | The settings entity round-trips every new value; the comment entity validates its test code and text. |
| **Integration tests** | The existing settings and catalogue mapping tests remain green and are extended. |
| **UI verification** | Not applicable in this task; the screens arrive in Phases 4 to 6. |
| **Regression tests** | The whole suite remains green. |
| **Acceptance criteria** | 1. Every new column and table is present in a generated migration. 2. Existing values are preserved. 3. The model snapshot is updated. 4. No migration was applied. |
| **Completion evidence** | The migration files, the snapshot diff and the test summary. |
| **Risks** | Adding columns that later phases consume means the settings screen cannot yet set them. That is acceptable; the screens arrive later. |
| **Boundaries** | No migration is applied. No data is modified. |

#### P3-05 — Protect the accession number and the barcode, and establish the rounding evidence  (High)

| Field | Detail |
|---|---|
| **Current state** | Six unique indexes exist: `Operators.Name`, `ReferringParties.Code`, `TreatingPhysicians.Code`, `Antibiotics.Symbol`, `Farms.Name`, `PhysiologicalConditions.Code`. There is **none** on `Payments.Number`, `PatientOrders.Barcode`, `PatientOrders.LegacyIdentifier`, `PriceLists(TestSimpleName, PriceListName)`, `Patients.Name` or `OrderTests(OrderId, TestCode)` — although the code's own documentation states the identifier is issued once and never changes. Money is `decimal(18,4)`, but the whole suite runs on SQLite, which ignores the declared scale. |
| **Expected target behaviour** | An accession number identifies one visit; a barcode identifies one specimen; the database is the final arbiter of a duplicate. |
| **Problem** | F-52 and F-55. Two patients can be filed under one accession number, and a rounding rule written from SQLite evidence could be wrong against SQL Server. |
| **Required implementation** | Add the unique indexes for the identifier and the barcode, after a reconciliation report of any existing duplicates. Produce a reconciliation report for each index before it is created. Separately, establish the rounding and scale behaviour **against a real SQL Server instance** and record the result as the evidence the Phase 6 rules are written from. |
| **Probable files** | `src/RefLab.Infrastructure/Persistence/Configurations/PatientConfigurations.cs`; new migrations; the reconciliation tooling |
| **Dependencies** | The owner decision §21.5 (may an accession number be re-used?). P3-03 owns the payment-number index. |
| **Database impact** | Two unique indexes. Additive, each in its own migration. |
| **Unit tests** | The reconciliation report lists any duplicate it finds. |
| **Integration tests** | A duplicate identifier or barcode is refused by the database. |
| **UI verification** | The duplicate is refused with a clear message. |
| **Regression tests** | The whole suite remains green. |
| **Acceptance criteria** | 1. Each index has a reconciliation report and its own migration. 2. The rounding evidence is recorded against SQL Server, or the limitation is stated if no instance is available. |
| **Completion evidence** | The reconciliation reports, the migration list, and the rounding evidence note. |
| **Risks** | **RK-4** — an index fails to apply if duplicates already exist. The reconciliation report is the gate. |
| **Boundaries** | The agent never applies a migration and never modifies the owner's data. |

---

#### P3-06 — Repair the accession-number migration of the Phase 3 set

**Status: COMPLETE — 2026-12-11.** The fourth migration was repaired by hand at commit `a825468`, and the owner then applied all eleven migrations in order to a development database dropped and recreated from scratch, with no failure; the accession-number unique index is now in the schema.

| Field | Detail |
|---|---|
| **Current state** | The migration `20261210125644_AddUniqueIndexOnPatientOrdersLegacyIdentifier` creates `IX_PriceLists_TestSimpleName_PriceListName` on `PriceLists`, which is the index the preceding migration `20261210125639_AddUniqueIndexOnPriceListsLogicalKey` already creates. The accession-number unique index is never created, and applying the two migrations in sequence fails on the second one. |
| **Expected target behaviour** | The migration creates the unique index over `PatientOrders.LegacyIdentifier`, filtered over the rows that carry an accession number, and the whole set applies to an empty database and to a populated one. |
| **Problem** | F-56. The migration set of the phase cannot be applied, so no laboratory can receive the schema, so no deployment can happen, and the owner's decision DEC-21.5 = OPT-A is not carried into the schema. |
| **Required implementation** | Correct the content of the migration in place, so that it creates `IX_PatientOrders_LegacyIdentifier` on `PatientOrders` over the `LegacyIdentifier` column with the filter that takes the index over the rows that carry a value, and its `Down` drops that index. The migration has **never been applied to any database**, so it is corrected in place rather than superseded by a sixth migration; the correction is stated in the phase record so that the owner sees that the file changed and why. |
| **Probable files** | `src/RefLab.Infrastructure/Persistence/Migrations/20261210125644_AddUniqueIndexOnPatientOrdersLegacyIdentifier.cs`; the migration tests in `tests/RefLab.Infrastructure.Tests/Persistence/MigrationTests.cs` |
| **Dependencies** | None. It is the first task of the phase and it blocks every deployment. |
| **Database impact** | None beyond the corrected content. The model and the model snapshot are already correct: the migration is the only place that is wrong. |
| **Unit tests** | The migration test that asserts the chain by name is extended to assert, for every migration of the set, that the index it creates is the index its name claims and that no index is created twice. |
| **Integration tests** | The migration script is generated from the chain and asserted to contain `IX_PatientOrders_LegacyIdentifier` over `PatientOrders` exactly once, and to contain `IX_PriceLists_TestSimpleName_PriceListName` exactly once. |
| **UI verification** | None. |
| **Regression tests** | The whole suite remains green. |
| **Acceptance criteria** | 1. Each migration of the set creates the index its name claims. 2. No index is created twice. 3. The generated script of the whole set contains `IX_PatientOrders_LegacyIdentifier` once and `IX_PriceLists_TestSimpleName_PriceListName` once. 4. The correction is recorded in the phase record and in §7.9 of this roadmap. |
| **Completion evidence** | The generated migration script, the migration tests, and the phase record entry. |
| **Risks** | **The owner must not have applied the set already.** If any laboratory has applied the migration as it stands, the correction is a new migration instead, and that laboratory's state must be reported before anything is applied. |
| **Boundaries** | No migration is applied by the agent, ever. |

---

### Phase 4 — Build the commercial chain

**Status: COMPLETE.** Delivered on 2026-12-11 with Phases 5 and 6 in the archive `RefLab_v03.zip`. The completion record is `RefLab_Phase_04_Completion_Record_EN.md`. The schema change is one additive migration, `AddCommercialChain`, which was **generated and not applied**.

**Objective.** Make the laboratory's commercial configuration govern what it actually charges, and complete the account behaviour the reference documents. **Depends on Phase 3** for the schema.

**Phase-level acceptance criteria.** (a) A contracted patient is charged the contracted price and the order records the price method. (b) The order, the invoice and the stock take agree for both a contracted and an uncontracted patient. (c) The configured currency governs the order, the stock take and the document. (d) The commission is computed and recorded. (e) The account behaviours are present and configurable.

---

#### P4-01 — Create, amend and deactivate referring parties

| Field | Detail |
|---|---|
| **Current state** | `ReferringParty` has a factory and mutators for commission rate, contact details, contact person, price method, special treatment, treating physician and activation. The application layer offers only `GetReferringPartiesQuery`. The parties tab renders a list nothing can populate. |
| **Expected target behaviour** | One screen holds the external parties; a party is created with its data, its price list and its discount or commission; parties are amended and deleted. |
| **Problem** | F-10 area. The commercial chain that depends on a party is unusable. |
| **Required implementation** | Add create, amend and deactivate use cases following the shape of `ManageTreatingPhysiciansCommand`, and bind them in the `Referring Parties` tab. Add the code generation and uniqueness rule to `src/RefLab.Domain/Rules/`. |
| **Probable files** | A new file under `src/RefLab.Application/Features/Parties/`; a new rule under `src/RefLab.Domain/Rules/`; `src/RefLab.Presentation/ViewModels/PartiesPricingViewModel.cs`; `src/RefLab.Presentation/Views/PartiesPricingView.xaml` |
| **Dependencies** | P3-03 for the operator-name uniqueness rule, if the party code uses the same mechanism. |
| **Database impact** | None — the table exists. A kind discriminator column is an owner decision (§21). |
| **Unit tests** | Create, amend and deactivate each succeed; a duplicate code is refused by the domain rule; an inactive party is excluded from registration. |
| **Integration tests** | The handlers persist and read back correctly. |
| **UI verification** | The parties tab can be populated, amended and deactivated. |
| **Regression tests** | The price-list and physician management on the same screen remain green. |
| **Acceptance criteria** | 1. A party can be created, amended and deactivated. 2. An inactive party is excluded from patient registration. 3. A duplicate code is refused. |
| **Completion evidence** | Test output and the written walk-through. |
| **Risks** | Low. The domain model is already rich. |
| **Boundaries** | The three-kind party taxonomy is an owner decision and is not invented here. |

---

#### P4-02 — Resolve the price from the party's list when an order is priced

| Field | Detail |
|---|---|
| **Current state** | `OrderTestsHandler` sets every test's price from `definition.PatientPrice`. `PriceList` is read only by `PrintPriceListHandler`. `PatientOrder.PriceMethod` and `ReferringParty.PriceMethod` are stored and never assigned. |
| **Expected target behaviour** | A patient referred by a contracting party is charged from that party's price list; a patient referred by a physician with no list is charged the standard patient price; the account shows the price actually charged. |
| **Problem** | F-10. The most consequential commercial defect. |
| **Required implementation** | Add a domain rule in `src/RefLab.Domain/Rules/` that resolves a test's price for an order from the party's list with a documented fallback to the catalogue patient price. Apply it in the ordering handler, record the price method on the order, and reuse it in the invoice and the stock take. |
| **Probable files** | `src/RefLab.Application/Features/Results/OrderTests.cs`; a new rule under `src/RefLab.Domain/Rules/`; `src/RefLab.Domain/Patients/PatientOrder.cs`; the invoice and stock-take handlers |
| **Dependencies** | P4-01 — a party must exist and must carry a price method. P3-04 for the price-list uniqueness index. |
| **Database impact** | None — the price-list and price-method columns exist. |
| **Unit tests** | A contracted patient is charged the contracted price; a test absent from the list falls back to the catalogue price; the fallback is visible to the operator; the order records the price method; the totals recompute consistently. |
| **Integration tests** | **The reconciliation test:** for a seeded installation, the order total, the invoice total and the stock-take total agree for a contracted and an uncontracted patient. |
| **UI verification** | The order, the invoice and the stock take show the same prices. |
| **Regression tests** | Existing ordering and billing tests remain green; existing orders keep their prices. |
| **Acceptance criteria** | 1. The contracted price governs the charge. 2. The fallback is documented and visible. 3. The three documents agree. |
| **Completion evidence** | Test output and the reconciliation result. |
| **Risks** | **RK-6** — the change alters what customers are charged. It applies only to newly created orders; existing orders keep the prices they were issued with. |
| **Boundaries** | The price-list model and the print behaviour are unchanged. |

---

#### P4-03 — Make the configured currency govern the whole chain

| Field | Detail |
|---|---|
| **Current state** | `LaboratorySettings.DefaultCurrencyCode` is consumed by nothing. New orders use the compile-time `LabCurrency.Code`; both stock takes use it; the report prints a hard-coded code. |
| **Expected target behaviour** | The receipt's currency is configurable and the account, the stock take and the document agree. |
| **Problem** | F-16. |
| **Required implementation** | Remove the compile-time constant from the runtime paths. The order takes the laboratory's configured currency at registration; the stock-take queries are given the configured code; the report renders the configured code. Keep `LabCurrency.Code` as the documented default and the fallback for an unconfigured installation, and keep a single place that resolves the effective currency. |
| **Probable files** | `src/RefLab.Presentation/Common/LabCurrency.cs`; `src/RefLab.Presentation/ViewModels/PatientPanelViewModel.cs`; `src/RefLab.Presentation/ViewModels/AccountingViewModel.cs`; `src/RefLab.Infrastructure/Reports/ReportBranding.cs` (read — Phase 5 restructures it) |
| **Dependencies** | P4-01 for the party work is not required; P3-04 is not required. Phase 5 owns the renderer. |
| **Database impact** | None. |
| **Unit tests** | The effective currency resolves from the settings; the fallback applies when unconfigured; the stock take and the order use the same value. |
| **Integration tests** | The existing laboratory-currency tests remain green and are extended. |
| **UI verification** | Changing the currency changes the order, the stock take and the document. |
| **Regression tests** | The whole suite remains green. |
| **Acceptance criteria** | 1. One place resolves the effective currency. 2. No runtime path uses the compile-time constant directly. 3. The document prints the configured currency. |
| **Completion evidence** | Test output and the written behaviour. |
| **Risks** | The currency is carried on existing orders; changing it must not rewrite them. |
| **Boundaries** | `ReportBranding`'s restructuring is Phase 5; this task supplies the value. |

---

#### P4-04 — Complete the account behaviour

| Field | Detail |
|---|---|
| **Current state** | There is no additive charge, no amend or delete for a payment, no per-operator maximum discount, no settlement gate on printing and no accounting-visibility flag on the patient. The money model itself — `TotalPrice`, `TotalPriceAfterDiscount`, `Discount`, `Discount100` and `CommissionBaseAmount` — is sound. |
| **Expected target behaviour** | An extra charge is added to the account by entering the amount prefixed with `+`; a payment can be selected, edited or deleted from the account window; a maximum discount percentage can be set per operator; printing can be blocked until settlement; a patient can be hidden from the accounting. |
| **Problem** | Five absent behaviours, of which the additive charge and the payment amendment are everyday cash-desk operations. |
| **Required implementation** | Add the additive-charge concept on the order, participating in the total; add amend and delete use cases for a payment, both permission-gated and audited; add the accounting-visibility flag to the patient; add the maximum-discount field to the operator and enforce it where a discount is set. The settlement gate is implemented as a laboratory setting that defaults to off. The internal window password is a separate owner decision (§21). |
| **Probable files** | `src/RefLab.Application/Features/Billing/`; `src/RefLab.Domain/Billing/`; `src/RefLab.Domain/Patients/Patient.cs`; `src/RefLab.Domain/Identity/Operator.cs`; `src/RefLab.Domain/Configuration/LaboratorySettings.cs`; the persistence configurations; new migrations |
| **Dependencies** | P3-04 for the schema set. P4-02 for the additive charge to compose with the contracted price. |
| **Database impact** | Columns on `Patients`, `Operators` and `LaboratorySettings`. Additive. |
| **Unit tests** | One test per behaviour: the additive charge raises the total; a payment is amended; a payment is deleted; the discount ceiling is enforced; the hidden patient is excluded from accounting; the settlement gate blocks printing only when enabled. |
| **Integration tests** | The reconciliation test covers the additive charge; the payment lifecycle is covered end to end. |
| **UI verification** | Each behaviour is exercised from the accounting screen. |
| **Regression tests** | The whole suite remains green. |
| **Acceptance criteria** | 1. Each of the five behaviours is present. 2. The settlement gate defaults to off. 3. Each commercial control is configurable rather than hard-wired. |
| **Completion evidence** | Test output and the written walk-through. |
| **Risks** | **RK-8** — a settlement gate enabled by mistake stops the laboratory printing. The default is off and the change is deliberate. |
| **Boundaries** | The four commercial controls are implemented as settings; no policy is hard-wired. The internal window password is not part of this task. |

---

#### P4-05 — Record the commission and complete the stock-take presentation

| Field | Detail |
|---|---|
| **Current state** | `CommissionCalculator` is a shared domain rule used by the account, the commission screen and the stock take, and `ComputeCommissionQuery` is complete — but the commission is computed and displayed and never recorded. The stock take returns an order count, gross, discounted and commission; the reference's collected / not collected / till / net-profit presentation and its four report shapes are absent. |
| **Expected target behaviour** | The commission is part of the laboratory's records and appears in the stock take. The stock take reports the total of the patients' samples, the value of the discounts, what has been collected, what has not been collected, what is available in the till and the net profit after collection and settlement; it may be run by operator, party, physician or sent-out samples and reported in four shapes. |
| **Problem** | F-05 (reachability) plus the ledger and presentation gaps. |
| **Required implementation** | Record the computed commission against the order or the payment so that the stock take can report it; extend the stock-take DTO with collected, not collected and net; add the four report shapes. Expose the commission control, which Phase 1 has bound. |
| **Probable files** | `src/RefLab.Application/Features/Billing/ComputeCommission.cs`; `Features/Billing/RunPeriodStockTake.cs` and `RunStockTakeByPhysicianOrParty.cs`; `src/RefLab.Domain/Billing/`; `src/RefLab.Presentation/ViewModels/AccountingViewModel.cs` |
| **Dependencies** | P4-02 for the correct money. P4-04 for the settlement state the stock take reports. |
| **Database impact** | A commission record or a column — confirm the chosen shape; a new migration is required if the ledger is a new table. |
| **Unit tests** | The commission is computed from the party's rate over the commission base and persisted; the stock take reports collected, uncollected and net; each of the four report shapes returns its documented content. |
| **Integration tests** | The reconciliation test covers the commission's presence in the stock take. |
| **UI verification** | The commission is computed, shown and reflected in the stock take. |
| **Regression tests** | The whole suite remains green. |
| **Acceptance criteria** | 1. The commission is recorded, not merely displayed. 2. The stock take reports the documented figures. 3. The four report shapes exist. |
| **Completion evidence** | Test output and the written figures. |
| **Risks** | The till figure and the net profit depend on the settlement model; their definitions must be stated, not assumed. |
| **Boundaries** | The commission rate and the calculator are unchanged. |

#### P4-06 — Make the order discount reachable and attribute the money-bearing mutators  (High)

| Field | Detail |
|---|---|
| **Current state** | `SetAmounts` is called once and passes `order.Discount` into itself; nothing ever writes `Discount`, so `TotalPriceAfterDiscount == TotalPrice == CommissionBaseAmount` always — and the project's own `OrderAmountsTests.cs` asserts it. Seven `OrderTest` mutators write without audit attribution, including `SetPrice`. |
| **Expected target behaviour** | The account carries the discount the laboratory granted, the totals reflect it, and every money-bearing change is attributed. |
| **Problem** | F-45 and F-48. The laboratory cannot discount an account at all, the stock take's discount figure is structurally always zero, and a price change leaves no trace. |
| **Required implementation** | Add a discount operation that sets the order's discount, with the operator's maximum discount enforced (Phase 4's commercial controls), and make the totals recompute from it. Make the money-bearing mutators record an amendment with the operator and the moment, using the existing `RecordAmendment` mechanism. |
| **Probable files** | `src/RefLab.Application/Features/Results/OrderTests.cs:156-166`; `src/RefLab.Domain/Patients/PatientOrder.cs`; `src/RefLab.Domain/Patients/OrderTest.cs:414-472,490`; a new discount feature file |
| **Dependencies** | P4-02 (the contracted price must compose with the discount); P4-04 (the discount ceiling); P1-16 (the release guards must not block the amendment path). |
| **Database impact** | None expected — the discount and the amendment columns exist. |
| **Unit tests** | A discount reduces the total and the commission base; the totals recompute; the discount cannot exceed the ceiling; a price change records an amendment with the operator. |
| **Integration tests** | The reconciliation test asserts the order total, the invoice total and the stock-take total agree **with a discount applied** — the existing test never exercises a non-zero discount. |
| **UI verification** | The discount is set from the account window and appears on the invoice. |
| **Regression tests** | The whole suite remains green; the existing `OrderAmountsTests` expectation is updated deliberately and the change recorded. |
| **Acceptance criteria** | 1. A non-zero discount is possible and is reflected in every total. 2. The commission base follows the discounted total. 3. Every money-bearing mutation is attributed. |
| **Completion evidence** | Test output and the reconciliation result with a discount applied. |
| **Risks** | The existing test asserts the discount is zero. Changing that assertion is a deliberate, recorded change, not a silent one. |
| **Boundaries** | The maximum-discount ceiling and the settlement gate are Phase 4's commercial controls and the owner decision §21.2. |
---

### Phase 5 — Make the report a customer document

**Status: COMPLETE.** Delivered on 2026-12-11 with Phases 4 and 6 in the archive `RefLab_v03.zip`. The completion record is `RefLab_Phase_05_Completion_Record_EN.md`. The schema change is one additive migration, `AddPrintAuditDocumentKind`, which was **generated and not applied**.

**Objective.** One live document composition, driven by the laboratory's own settings, printing the correct identity, the correct money and the correct referrer. **Depends on Phases 2 and 4.**

**Phase-level acceptance criteria.** (a) One PDF composition path. (b) The paper size, the margins, the header, the footer, the logo, the doctor and the currency come from the settings. (c) The report names the referring physician. (d) Every document generator writes a print audit row. (e) The printer role resolves to an installed printer, with the file export retained.

---

#### P5-01 — Consolidate the two report compositions into one authority

| Field | Detail |
|---|---|
| **Current state** | `QuestPdfReportRenderer.RenderLaboratoryReport` builds a QuestPDF `Document` at line 36 and returns a plain DTO at line 134 — the composed document is discarded. `QuestPdfExporter` composes the PDF independently. The two layouts already differ: the exporter places the logo and signature in the content column, the renderer places the signature in the page footer. |
| **Expected target behaviour** | One document composition; the exporter writes what the renderer produced. |
| **Problem** | F-18. |
| **Required implementation** | Make the renderer the single authority and remove the exporter's independent composition, or the reverse — **one** of them, not both. Preserve the exported document's content exactly. Do not change the exported PDF's visible content in this task; the configuration arrives in P5-02 and P5-03. |
| **Probable files** | `src/RefLab.Infrastructure/Reports/QuestPdfReportRenderer.cs`; `src/RefLab.Infrastructure/Reports/QuestPdfExporter.cs`; `src/RefLab.Application/Common/ReportModels.cs` |
| **Dependencies** | Phase 2 — every document producer must be reachable before the pipeline is restructured. |
| **Database impact** | None. |
| **Unit tests** | The render request carries every field the composition needs. |
| **Integration tests** | A rendering test asserts the exported document's content before and after the consolidation is identical. |
| **UI verification** | Each reachable document still produces the same visible result. |
| **Regression tests** | The existing report and rendering tests remain green. |
| **Acceptance criteria** | 1. Exactly one composition path remains. 2. The exported content is unchanged. 3. The discarded composition is removed. |
| **Completion evidence** | The before-and-after rendering comparison and the test output. |
| **Risks** | **RK-5** — a change here can alter an issued document. Compare before and after. |
| **Boundaries** | No configuration is consumed yet in this task. |

---

#### P5-02 — Make the laboratory's identity and currency reach the document

| Field | Detail |
|---|---|
| **Current state** | `ReportBranding` holds the product identity as constants, including `CurrencyCode = "EGP"`. `LaboratorySettings` carries `GlobalHeaderText`, `GlobalHeaderSecondaryText`, `ReportFooterText`, `LabLogoPath`, `ReportLogoPath`, `LogoWidthPx`, `LogoHeightPx`, `DoctorName`, `DoctorSignature`, `ThanksText` and `DefaultCurrencyCode` — all persisted, none consumed. |
| **Expected target behaviour** | Every document carries the laboratory's own identity, its header and footer, its logo and its doctor's signature, in the configured currency. |
| **Problem** | F-15, F-16. Two laboratories cannot be served by the same build. |
| **Required implementation** | Turn `ReportBranding` into a formatter that reads the settings rather than a holder of fixed strings. Add the settings columns the laboratory's identity needs — name, strapline, Arabic counterpart, contact line — using the columns added in P3-04. Render the configured currency. Apply the configured header, footer, logo, logo dimensions, doctor name, signature and thanks text. Expose the new fields on the laboratory-settings screen. |
| **Probable files** | `src/RefLab.Infrastructure/Reports/ReportBranding.cs`; `src/RefLab.Domain/Configuration/LaboratorySettings.cs`; `src/RefLab.Application/Features/Configuration/ConfigureLaboratorySettings.cs`; `src/RefLab.Presentation/ViewModels/LaboratorySettingsViewModel.cs` and `Views/LaboratorySettingsView.xaml` |
| **Dependencies** | P3-04 for the columns; P4-03 for the currency value; P5-01 for the composition path. |
| **Database impact** | None — the columns exist after P3-04. |
| **Unit tests** | The branding formatter renders each settings field and no constant. |
| **Integration tests** | A rendering test asserts that the produced document contains the configured laboratory name and not the built-in one, and that the printed currency equals the configured code. |
| **UI verification** | Changing the laboratory name and re-issuing a report shows the new identity. |
| **Regression tests** | The whole suite remains green. |
| **Acceptance criteria** | 1. No product identity string remains a constant in the report layer. 2. The document carries the configured identity, logo, doctor, thanks text and currency. 3. Two configurations produce visibly different documents. |
| **Completion evidence** | Rendering test output and the two documents. |
| **Risks** | The Arabic identity must come from the verified label source; the Arabic counterpart of the laboratory's own name is the laboratory's content. |
| **Boundaries** | The `ReportFooterText` overwrite is fixed in P5-03. |

---

#### P5-03 — Honour the paper size, the margins, the footer and the colours

| Field | Detail |
|---|---|
| **Current state** | Both page setups hard-code `PageSizes.A4` and `page.Margin(2, Unit.Centimetre)`. The configured footer is overwritten by the literal `$"Issued on: {reportingDate}    Sent to: {patient.Name}"`. The background colour, the secondary header and the logo dimensions are ignored. |
| **Expected target behaviour** | The paper size is A4 or A5; the margins are adjustable and the top margin may be raised to 8 cm; the header and footer carry the laboratory's own text and colours. |
| **Problem** | F-14, F-17, F-22. |
| **Required implementation** | Carry the paper size, the four margins, the background colour, the secondary header, the logo dimensions and the footer text into the render request and apply them in the single composition path from P5-01. Stop the literal from overwriting the configured footer. |
| **Probable files** | `src/RefLab.Infrastructure/Reports/QuestPdfExporter.cs` and `QuestPdfReportRenderer.cs`; `src/RefLab.Application/Common/ReportModels.cs`; `src/RefLab.Application/Features/Results/LaboratoryReportBuilder.cs`; `src/RefLab.Application/Features/Results/PrintPatientResultReport.cs` |
| **Dependencies** | P5-01; P3-04 for the colour columns. |
| **Database impact** | None. |
| **Unit tests** | The render request carries the paper size, the margins and the footer. |
| **Integration tests** | A rendering test asserts the exported page size for A4 and for A5, and asserts the margins and the footer text are present. |
| **UI verification** | Selecting A5 and raising the top margin changes the printed page. |
| **Regression tests** | The whole suite remains green. |
| **Acceptance criteria** | 1. The exported page size equals the configured value. 2. The margins are applied. 3. The configured footer appears and is not overwritten. |
| **Completion evidence** | Rendering test output and the produced PDFs. |
| **Risks** | A margin of 8 cm on A5 leaves no usable content area; the setting must be validated against the paper size. |
| **Boundaries** | The flag rendering mode and the layout structure are P5-04. |

---

#### P5-04 — Render the abnormal flag in the configured form

| Field | Detail |
|---|---|
| **Current state** | The classification is rendered as a plain word. `LaboratorySettings.LayoutText` is written by `CustomiseReportLayout` and read by nothing. |
| **Expected target behaviour** | The flag may be rendered as a letter, as a word or as a symbol set; whether abnormal results are highlighted at all is configurable; the layout text describes the report's arrangement. |
| **Problem** | F-22; the reference's flag vocabulary is absent. |
| **Required implementation** | Add a flag-rendering-mode setting and honour it in the composition. Make the layout setting a structured value that the builder consumes, with the current single-analyte layout as the default for an unconfigured installation. |
| **Probable files** | `src/RefLab.Domain/Configuration/LaboratorySettings.cs`; `src/RefLab.Infrastructure/Persistence/Converters/PersistenceConverters.cs`; `src/RefLab.Application/Features/Results/LaboratoryReportBuilder.cs`; the composition path; `src/RefLab.Presentation/ViewModels/ReportSetupViewModel.cs`; a new migration |
| **Dependencies** | P5-01 and P5-03; P3-04 if the mode needs a new column — confirm before adding one. |
| **Database impact** | A structured column replacing or supplementing `LayoutText`; a flag-mode column. Additive. |
| **Unit tests** | Each flag mode renders its own marker; the default mode is today's behaviour. |
| **Integration tests** | Rendering tests over two configurations with different flag modes and layouts. |
| **UI verification** | Changing the flag mode changes the printed flag. |
| **Regression tests** | The whole suite remains green. |
| **Acceptance criteria** | 1. The flag mode is honoured in the printed document. 2. An unconfigured installation is unaffected. 3. The layout setting is read. |
| **Completion evidence** | Rendering test output and the documents. |
| **Risks** | The existing `LayoutText` may hold a value in an existing installation; the migration must preserve or deliberately discard it, and the decision must be recorded. |
| **Boundaries** | **The ten report designs, the per-discipline templates, the histograms, the scattergram and the graphical range bar are not in this phase** — they are an owner decision (§21) and §20. |

---

#### P5-05 — Print to the printer designated for the document role

| Field | Detail |
|---|---|
| **Current state** | `LaboratorySettings.Printers` maps six roles to printer names and is editable and displayed, but nothing prints: there is no `PrintDialog`, no `PrintQueue` and no `System.Printing` usage in the solution. Every "print" writes a PDF to a directory the operator nominates. |
| **Expected target behaviour** | A separate printer is designated for the report, the barcode, the receipt, the envelope and the card; documents print to their designated printer. |
| **Problem** | F-22, and the operator nominates a folder at each print. |
| **Required implementation** | Add a printing service in the infrastructure layer that resolves the configured printer for the document role, sends the exported PDF to it and reports the outcome; make the print operations use it, retaining the file export as the fallback and as the audit artefact. Enumerate the installed printers so the settings screen offers a choice rather than free text. |
| **Probable files** | A new `IPrintService` under `src/RefLab.Application/Abstractions/` and its implementation under `src/RefLab.Infrastructure/Reports/`; the print operations; `src/RefLab.Presentation/ViewModels/ReportSetupViewModel.cs` and `Views/ReportSetupView.xaml` |
| **Dependencies** | P5-01 — the document must be final before it is printed. P3-04 for the printer-map storage, if the existing converter needs extending. |
| **Database impact** | None expected — the printer map already has a value converter. |
| **Unit tests** | The service resolves the role's printer; an absent printer is reported and the file is still written. |
| **Integration tests** | A virtual printer, where the environment provides one. |
| **UI verification** | A report reaches the configured printer; the settings screen lists the installed printers. |
| **Regression tests** | The whole suite remains green. |
| **Acceptance criteria** | 1. A report reaches the configured printer. 2. The settings screen lists the installed printers. 3. An absent printer produces an actionable message and the PDF is still written. |
| **Completion evidence** | Test output and the written behaviour. |
| **Risks** | **Silent printing is dangerous in a laboratory.** The default must be to produce the file first and print second, and the operator must see the outcome. **No new NuGet dependency is required** — the printing APIs ship in the Windows Desktop shared framework; confirm at implementation time. |
| **Boundaries** | No external delivery, sharing or messaging capability is introduced — **EX-1** and **EX-4** remain in force. |

---

#### P5-06 — Complete the print audit and print the referring physician

| Field | Detail |
|---|---|
| **Current state** | Three of the ten document generators write a `PrintAudit` row. `AuditView.xaml` does not render `OrderTestId`. `PatientOrder.TreatingPhysicianCode` is set at registration and read by the billing queries but by no renderer. |
| **Expected target behaviour** | Every issued document writes an audit record; the administrator can establish who entered, amended, printed and how many times; the report names the clinician who requested the work. |
| **Problem** | F-20, F-21. |
| **Required implementation** | Make every document generator write a print audit row carrying the operator, the moment, the sequence number, the commercial category and the order-test identifier. Render `OrderTestId` on the audit screen so a sequence number can be tied to a visit. Add the referring physician to the report's patient band. |
| **Probable files** | `src/RefLab.Application/Features/Reporting/` and `Features/Results/` (the seven generators without an audit row); `src/RefLab.Application/Features/Results/LaboratoryReportBuilder.cs`; `src/RefLab.Presentation/Views/AuditView.xaml`; `src/RefLab.Presentation/Resources/` |
| **Dependencies** | P5-01 — the generators are consolidated, so the audit row is written in one place. P3-02 for the shared sequence. |
| **Database impact** | None — `PrintAudits` has the columns. |
| **Unit tests** | Each generator writes an audit row with the correct operator, category, sequence number and order-test identifier. |
| **Integration tests** | Issuing a document from each family produces an audit row; the audit screen lists it and ties it to the order. |
| **UI verification** | The audit trail lists every issued document and names the physician on the report. |
| **Regression tests** | The whole suite remains green. |
| **Acceptance criteria** | 1. Every document generator writes an audit row. 2. The audit screen can tie a sequence number to a visit. 3. The report names the referring physician. |
| **Completion evidence** | Test output and the written audit trail. |
| **Risks** | Changing the generator set risks losing an audit row in a refactor; the per-generator test is the guard. |
| **Boundaries** | No e-mail, SMS or external sharing is introduced — **EX-1** and **EX-4**. |

---
### Phase 6 — Complete the clinical knowledge and the patient record

**Status: COMPLETE.** Delivered on 2026-12-11 with Phases 4 and 5 in the archive `RefLab_v03.zip`. The completion record is `RefLab_Phase_06_Completion_Record_EN.md`. The schema change is one additive migration, `AddClinicalKnowledgeAndPatientBackground`, which was **generated and not applied**.

**Objective.** Deliver the clinical functions the reference documents and the baseline's own stronger clinical model both require: the longitudinal patient record, the reusable comments, the interpretive text, the one-action group ordering, the turnaround time and the correction factors. **Depends on Phase 2.**

---

#### P6-01 — Deliver the reusable per-test comment catalogue and the automatic interpretive comment

| Field | Detail |
|---|---|
| **Current state** | No test-level comment entity or table exists; `ReferenceRange.LowComment`/`HighComment` cover only the range case and the per-result comment is free text. The outcome vocabulary that `ResultClassificationPolicy.ClassifyQualitative` consumes is maintained by an operation Phase 2 has exposed. |
| **Expected target behaviour** | A comment registered against a test appears in a drop-down under the report and is inserted on selection; several comments may coexist for one test; the automatic interpretive text is drawn from the laboratory's configured outcomes. |
| **Problem** | F-29. |
| **Required implementation** | Add a `TestComment` domain entity and table (created in P3-04), create/edit/delete use cases, a catalogue-administration panel and the drop-down on the result screen. Build the automatic interpretive comment **on top of** the existing outcome vocabulary — not as a second, parallel mechanism. |
| **Probable files** | A new domain entity under `src/RefLab.Domain/ClinicalKnowledge/`; a new feature file under `src/RefLab.Application/Features/Catalogue/`; `src/RefLab.Presentation/Views/CatalogueAdministrationView.xaml`; `src/RefLab.Presentation/Views/PatientWorkView.xaml` |
| **Dependencies** | P3-04 for the table; P2-06 for the outcome vocabulary's administration surface. |
| **Database impact** | The table is created in P3-04. |
| **Unit tests** | A comment registered against a test appears in the drop-down and is inserted on selection; several comments coexist; the automatic comment follows the configured outcome. |
| **Integration tests** | The end-to-end path from registration to the printed report carries the comment. |
| **UI verification** | Register a comment, then insert it from the result screen. |
| **Regression tests** | The whole suite remains green. |
| **Acceptance criteria** | 1. The catalogue is maintainable. 2. The drop-down works. 3. The automatic comment is drawn from the configured vocabulary, not a parallel mechanism. |
| **Completion evidence** | Test output and the written walk-through. |
| **Risks** | The comment content is the laboratory's; the mechanism is the deliverable. |
| **Boundaries** | No clinical content is invented. |

---

#### P6-02 — Deliver the patient's medical background

| Field | Detail |
|---|---|
| **Current state** | `PhysiologicalCondition` and its three operations exist and Phase 2 has exposed them. `Patient.ConditionCode` is set at registration and consumed by `ReferenceRangeSelector`. The reference's three classes of medical background — treatments, conditions and imaging in the preceding two days — have no model at all. |
| **Expected target behaviour** | The patient's file carries the treatments being received, the conditions suffered and the imaging performed, and these are shown on the result and delivery screens. The patient's notes appear on both. |
| **Problem** | The condition catalogue is maintainable but the patient-side record and display do not exist. |
| **Required implementation** | Add the patient-side record and display for the condition, and model and record the treatments and the recent imaging. Extend the result-entry and delivery surfaces to show the patient's notes and background. |
| **Probable files** | `src/RefLab.Domain/Patients/Patient.cs`; `src/RefLab.Application/Features/Patients/`; `src/RefLab.Infrastructure/Persistence/Configurations/PatientConfigurations.cs`; a new migration; `src/RefLab.Presentation/Views/PatientWorkView.xaml` |
| **Dependencies** | P2-06. P3-04 for the schema if new tables are required. |
| **Database impact** | New tables for the treatments and the imaging, or a structured column. Additive. |
| **Unit tests** | The background is recorded on the patient and is read back; the notes appear on the result and delivery projections. |
| **Integration tests** | A patient with a recorded background produces the documented display. |
| **UI verification** | The background and the notes are visible on the result and delivery screens. |
| **Regression tests** | The whole suite remains green. |
| **Acceptance criteria** | 1. The background is recorded and displayed. 2. The notes appear on both surfaces. |
| **Completion evidence** | Test output and the written walk-through. |
| **Risks** | The imaging window is "the preceding two days" — a business rule to be implemented exactly, not approximated. |
| **Boundaries** | The reference's scope of medical background is a patient record, not an imaging integration — **EX-3** remains in force. |

---

#### P6-03 — Offer one-action group ordering and member removal

| Field | Detail |
|---|---|
| **Current state** | `OrderTestsCommand.GroupMembers` carries a test-code-to-main-test mapping that no screen populates. `CreateTestGroupCommand` moves tests into a group without recording a main test. There is no operation to remove a single member of an added group. |
| **Expected target behaviour** | A whole group is added to a patient in one action; an individual test inside an added group is removed by double-clicking it. |
| **Problem** | F-28. The model can express group membership; the bench efficiency is absent. |
| **Required implementation** | Add the group-selection interaction to the patient-work screen, populate `GroupMembers` from the chosen group, and add a member-removal operation that also removes the member's result and its document, as the reference states. |
| **Probable files** | `src/RefLab.Application/Features/Results/OrderTests.cs`; a new feature file for the member removal; `src/RefLab.Presentation/ViewModels/PatientWorkViewModel.cs` and `Views/PatientWorkView.xaml` |
| **Dependencies** | Phase 1's repaired screen; P2-07's history work, because a removed test must not leave a history sheet behind. |
| **Database impact** | None — the main-test column exists. |
| **Unit tests** | Ordering a group records the membership; removing a member removes its result. |
| **Integration tests** | A group ordering and a member removal produce the expected order state. |
| **UI verification** | A group is added in one action and a member removed. |
| **Regression tests** | Single-test ordering is unaffected. |
| **Acceptance criteria** | 1. A group is ordered in one action and the membership is recorded. 2. A member can be removed. |
| **Completion evidence** | Test output and the written walk-through. |
| **Risks** | Removal that leaves orphaned results, documents or history sheets is a data-integrity risk. |
| **Boundaries** | A per-group price override is an owner decision (§21). |

---

#### P6-04 — Compute the expected collection time from the turnaround period

| Field | Detail |
|---|---|
| **Current state** | `TestDefinition.TestTime` and `OrderTest.Timeout`/`TakeTime` are stored; no rule derives an expected completion time and nothing displays one. |
| **Expected target behaviour** | Each test carries a turnaround period and the program computes the time at which the patient's result is expected. |
| **Problem** | F-27. |
| **Required implementation** | Add a domain rule that derives the expected completion time from the request time and the test's turnaround, and display it on the result sheet and on the reception screen. The reference states the relationship but not the arithmetic, so the rule must take its definition as configuration and default to a documented behaviour. |
| **Probable files** | A new rule under `src/RefLab.Domain/Rules/`; `src/RefLab.Presentation/Views/Controls/ResultsGridControl.xaml`; `src/RefLab.Presentation/Views/ReceptionView.xaml` |
| **Dependencies** | None beyond Phase 1. |
| **Database impact** | None. |
| **Unit tests** | The rule computes the expected time for a test with a turnaround and returns none for a test without. |
| **Integration tests** | The expected time is shown for an ordered test. |
| **UI verification** | The expected time appears on the result sheet. |
| **Regression tests** | The whole suite remains green. |
| **Acceptance criteria** | 1. The expected time is computed and shown. 2. A test without a turnaround shows no time rather than a wrong one. |
| **Completion evidence** | Test output. |
| **Risks** | The arithmetic is not specified by the reference; the default must be documented, and the value configurable. |
| **Boundaries** | The reference does not state the formula; nothing is invented beyond a documented, configurable default. |

---

#### P6-05 — Deliver the correction factors and the remaining discipline templates

| Field | Detail |
|---|---|
| **Current state** | No correction-factor mechanism exists. RefLab produces one general analyte table. The reference documents per-discipline templates for urinalysis, stool, blood picture, biochemistry, coagulation, endocrinology, liver/thyroid, serology, semen analysis and urine culture, plus the gestation table. |
| **Expected target behaviour** | A correction factor may be applied automatically to a result, as a literal or as an expression over other parameters; each discipline has its own report template with its own sub-tables. |
| **Problem** | Absent. |
| **Required implementation** | **This task is gated on the owner decision in §21.** Build the correction-factor mechanism as a configurable expression evaluated in the domain, and build the per-discipline templates as an extension of the template model introduced in P5-04 — one template concept, not a rewrite. The gestation table is a document element rather than a new discipline. |
| **Probable files** | `src/RefLab.Domain/Rules/`; `src/RefLab.Application/Features/Results/LaboratoryReportBuilder.cs`; the composition path; the settings model |
| **Dependencies** | P5-04 for the template model; the owner decision in §21. |
| **Database impact** | A structured template setting and a correction-factor table. Additive. |
| **Unit tests** | A literal correction and an expression correction are evaluated correctly; an invalid expression is refused. A template selection changes the document's sections. |
| **Integration tests** | A corrected result prints the corrected value; a discipline template produces its documented sections. |
| **UI verification** | Each template produces its documented layout. |
| **Regression tests** | The general template is unchanged. |
| **Acceptance criteria** | 1. At least one discipline template beyond the general layout is producible and configurable per installation. 2. A correction factor is applied and printed. 3. The general layout is unaffected. |
| **Completion evidence** | Test output and the produced documents. |
| **Risks** | An expression evaluator is a security-sensitive surface; it must be a closed, validated expression grammar, never an interpreter over arbitrary input. |
| **Boundaries** | **EX-3** — no analyzer may supply a correction factor automatically. |

---

#### P6-06 — Select the antibiotic attribute printed on the culture report

| Field | Detail |
|---|---|
| **Current state** | `Antibiotic` carries the scientific name, the common names and the susceptibility, and the catalogue is editable, but nothing lets the operator choose which the report prints. |
| **Expected target behaviour** | The culture report may show the susceptibility, the reference name or the commercial name for each element, selected in the report. |
| **Problem** | F-30. |
| **Required implementation** | Add a display-mode setting and honour it in the culture report's rendering. |
| **Probable files** | `src/RefLab.Domain/Microbiology/Antibiotic.cs`; `src/RefLab.Application/Features/Microbiology/`; the culture report builder; `src/RefLab.Presentation/Views/MicrobiologyView.xaml` |
| **Dependencies** | P5-01 for the composition path. |
| **Database impact** | A display-mode column. Additive. |
| **Unit tests** | Each mode prints the corresponding attribute. |
| **Integration tests** | A culture report produced in each mode carries the expected attribute. |
| **UI verification** | Switching the mode changes the printed culture report. |
| **Regression tests** | The whole suite remains green. |
| **Acceptance criteria** | 1. Switching the mode changes what the culture report prints for each antibiotic. |
| **Completion evidence** | Test output and the produced reports. |
| **Risks** | Low. The data is already present. |
| **Boundaries** | The antibiotic catalogue's pregnancy and children restrictions are unchanged and remain enforced. |

---

### Phase 7 — Complete search, statistics and attendance

**Status: PENDING.** Not yet assigned. It requires Phase 1.

**Objective.** Deliver the reference's work-control filters, its statistical breakdowns and its attendance derivations. **Depends on Phase 1.**

---

#### P7-01 — Extend the patient search to the documented criteria

| Field | Detail |
|---|---|
| **Current state** | `SearchPatientsQuery(string? Name, string? Phone, PageRequest Page)` filters by a name substring and by a phone-or-mobile substring, then pages. |
| **Expected target behaviour** | Search by name, by treating physician, by sex, by age, by telephone or card number, by test, within a date period, and by the state of the work — not entered, not reviewed, not printed, not handed over. |
| **Problem** | F-24. The reference's result-state filters are the laboratory's work-control mechanism. |
| **Required implementation** | Extend the query with the additional criteria as optional parameters, keeping the existing paging contract and the existing signature backward compatible. Implement the filters against indexed columns and add the required indexes in a migration. |
| **Probable files** | `src/RefLab.Application/Features/Patients/SearchPatients.cs`; `src/RefLab.Presentation/ViewModels/PatientWorkViewModel.cs`; `src/RefLab.Presentation/Views/PatientWorkView.xaml`; `src/RefLab.Infrastructure/Persistence/Configurations/PatientConfigurations.cs`; a new migration |
| **Dependencies** | Phase 1. |
| **Database impact** | New indexes on the filter columns. Additive. |
| **Unit tests** | Each criterion returns the expected set; the existing name and phone search still works. |
| **Integration tests** | Each criterion over a seeded dataset; the result-state filters agree with the reception screen's counts. |
| **UI verification** | Each filter is available and narrows the list. |
| **Regression tests** | The whole suite remains green. |
| **Acceptance criteria** | 1. Each documented filter returns the expected set. 2. The existing search is unaffected. 3. The result-state filters agree with the reception counts. |
| **Completion evidence** | Test output and the written walk-through. |
| **Risks** | Filtering by result state joins orders and order tests and affects the query plan; the indexes must be measured rather than assumed. |
| **Boundaries** | No new dependencies. |

---

#### P7-02 — Complete the statistics and their presentation

| Field | Detail |
|---|---|
| **Current state** | `LaboratoryStatisticsDto` carries `ByMonth`, `BySex`, `BySubGroup`, `ByYear`, `ByMonthAndSex`, `RequestRates` and `SamplesByYear`. `PerformanceStatisticsDto` carries laboratory-wide counts and an average turnaround. There is no referring-party breakdown, no account-type breakdown and no per-operator measure; the screen renders tables only. |
| **Expected target behaviour** | Patient count by sex, referring party and account type; by year, month and month-and-sex; request rate; samples by year; operator production capacity; each filterable by period, case status, patient type and account; presented as charts with counts and percentages. |
| **Problem** | F-25. |
| **Required implementation** | Add the two missing breakdowns and the per-operator measure to the statistics use case. Present them as charts **only if** the owner approves a charting approach (§21); otherwise the tables are the deliverable. The handler already materialises whole result sets — the extended query must not make that worse, and must be aggregated in the database. |
| **Probable files** | `src/RefLab.Application/Features/Statistics/`; `src/RefLab.Presentation/Views/StatisticsView.xaml`; `src/RefLab.Presentation/ViewModels/StatisticsViewModel.cs` |
| **Dependencies** | P4-01 for the referring-party dimension; the owner decision in §21 for the chart. |
| **Database impact** | None. |
| **Unit tests** | The new breakdowns sum to the existing headline figure for the same period. |
| **Integration tests** | Each breakdown over a seeded dataset reconciles with the total. |
| **UI verification** | Each new series is presented. |
| **Regression tests** | The whole suite remains green. |
| **Acceptance criteria** | 1. The referring-party, account-type and per-operator series exist and reconcile with the totals. 2. No charting dependency is introduced without approval. |
| **Completion evidence** | Test output and the written figures. |
| **Risks** | **RK-12** — a charting library is a new dependency and is an owner decision. |
| **Boundaries** | No new package without owner approval. |

---

#### P7-03 — Make the attendance register readable and derive overtime and lateness

| Field | Detail |
|---|---|
| **Current state** | All four attendance events are implemented in the handler, but the screen always sends `StartedWork`, and `AuditViewModel` populates its `Attendance` collection only with the entry just recorded. There is no query that lists the register. |
| **Expected target behaviour** | The operator records attendance, breaks and sign-out; the administrator sees the entry and exit times and can establish overtime and lateness. |
| **Problem** | F-26. The figure the reference's register exists to produce cannot be derived. |
| **Required implementation** | Add a query that reads the register back, paged; expose it on the audit screen with the four event types; add the overtime and lateness derivation as a domain rule; restrict the view to the administrator. |
| **Probable files** | A new query under `src/RefLab.Application/Features/Auditing/`; a new rule under `src/RefLab.Domain/Rules/`; `src/RefLab.Presentation/ViewModels/AuditViewModel.cs`; `src/RefLab.Presentation/Views/AuditView.xaml` |
| **Dependencies** | P1-08 for the permission gate on the register. |
| **Database impact** | None — `AttendanceEntries` exists. |
| **Unit tests** | The register is read back paged; overtime and lateness are computed for an operator with a recorded day; a day without a record yields nothing. |
| **Integration tests** | A recorded day appears in the register and the derived figures match. |
| **UI verification** | The four events can be recorded; the register lists them; the derived figures are shown. |
| **Regression tests** | The whole suite remains green. |
| **Acceptance criteria** | 1. The register is readable and paginated. 2. All four events can be recorded from the screen. 3. Overtime and lateness are computed and visible only to an administrator. |
| **Completion evidence** | Test output and the written walk-through. |
| **Risks** | The overtime and lateness arithmetic is not specified by the reference; it must be a documented, configurable rule, not an invention. |
| **Boundaries** | The administrator-only restriction is Phase 1's authorisation work. |

---

#### P7-04 — Complete the patient account window and the receipt variants

| Field | Detail |
|---|---|
| **Current state** | `PrintPatientInvoiceCommand` is exposed in Phase 2. The reference's receipt has a compact form with the per-test lines suppressed and an itemised form; the account window shows the total, discount, net, paid and residue; the configured receipt header and footer are not applied. |
| **Expected target behaviour** | The receipt may be printed compact or itemised, on a cash-desk printer, with the laboratory's header and footer. |
| **Problem** | The variants and the configuration application are missing. |
| **Required implementation** | Add the compact and itemised variants and apply the configured receipt header and footer. |
| **Probable files** | `src/RefLab.Application/Features/Reporting/PrintPatientInvoice.cs`; `src/RefLab.Presentation/ViewModels/AccountingViewModel.cs`; `src/RefLab.Presentation/Views/AccountingView.xaml` |
| **Dependencies** | P2-03; P5-02 for the identity and the receipt configuration. |
| **Database impact** | None. |
| **Unit tests** | Each variant produces its documented content; the configured header and footer appear. |
| **Integration tests** | Both variants are produced from a settled order. |
| **UI verification** | Each variant is produced from the accounting screen. |
| **Regression tests** | The whole suite remains green. |
| **Acceptance criteria** | 1. Both variants exist. 2. The configured receipt header and footer are applied. |
| **Completion evidence** | Test output and the produced receipts. |
| **Risks** | The cash-desk printer is part of the printer-role work in Phase 5. |
| **Boundaries** | **EX-1** and **EX-4** — the receipt is a printed document only; no SMS, e-mail or external sharing is introduced. |

---

### Phase 8 — Complete the bilingual operation and the right-to-left layout

**Status: COMPLETE — delivered as `RefLab_Phases_8_9_Implementation.zip` on 2026-12-17.** All three tasks of this phase are complete: the runtime messages are carried by the dictionaries in both languages, the layout direction follows the language at run time, and the dates, the numbers and the amounts follow the culture of the workstation while the printed report carries the Arabic letterhead and the Arabic clinical data. The phase completion record is `RefLab_Phase_08_09_Completion_Record_EN.md`, which travels in the archive. The schema change of this phase is one additive migration, `AddPatientAgeRecordingDateAndTestUnit`, which was **generated and not applied**.

**Objective.** Make the language switch reach the messages and the layout direction, so that the reference's bilingual operation is actually delivered. **Depends on Phase 5.**

---

#### P8-01 — Move the runtime messages into the resource dictionaries

| Field | Detail |
|---|---|
| **Current state** | 140 assignment sites set `ErrorMessage` or `StatusMessage` to an English literal (85 at the assessment baseline; the count grew with the Phase 2 surfaces), and all of `RequestExecutor.Describe` returns English sentences. The dictionary mechanism itself is correct and in parity. |
| **Expected target behaviour** | The operator sees the validation and status messages in the language they chose. |
| **Problem** | F-31. The bilingual promise holds for static captions only. |
| **Required implementation** | Move the runtime messages into the resource dictionaries and resolve them through the language service, so the Arabic overlay carries them. Add a static test that fails the build when a user-facing literal is introduced. |
| **Probable files** | `src/RefLab.Presentation/Common/RequestExecutor.cs`; the view models; `src/RefLab.Presentation/Resources/Strings.xaml` and `Strings.ar.xaml` |
| **Dependencies** | AGENTS.md rule 7 — the Arabic strings come only from `Docs/ui-labels-verified.md`, so this needs the label owner. |
| **Database impact** | None. |
| **Unit tests** | A message is resolved from the dictionary in each language. |
| **Integration tests** | The literal test fails the build on a deliberately introduced literal. |
| **UI verification** | Switch the language and read a validation error. |
| **Regression tests** | The dictionary parity script passes after every addition. |
| **Acceptance criteria** | 1. No user-facing string in the presentation layer is an English literal. 2. The dictionary key sets remain in parity. |
| **Completion evidence** | Test output and the parity script output. |
| **Risks** | 140 sites is mechanical but wide; a missing key produces an empty caption rather than a failure, so the parity script is the guard. |
| **Boundaries** | The clinical catalogue's independence from the interface language is preserved. |

---

#### P8-02 — Bind the layout direction to the active language

| Field | Detail |
|---|---|
| **Current state** | `FlowDirection="LeftToRight"` appears 28 times across 22 XAML files, including the shell and every screen view; only `PatientPanelControl.xaml` is right-to-left and it is deliberate and documented. No code path sets direction. |
| **Expected target behaviour** | Choosing Arabic lays the interface out right to left; choosing English lays it out left to right, at runtime, without a restart. |
| **Problem** | F-31. |
| **Required implementation** | Add a language-driven direction service that sets the root `FlowDirection` on the shell when Arabic is chosen and left-to-right when English is chosen, and remove the hard-coded direction from the views. The deliberate right-to-left on the patient panel is preserved. |
| **Probable files** | `src/RefLab.Presentation/Common/UiLanguageService.cs`; `src/RefLab.Presentation/MainWindow.xaml`; the 21 XAML files carrying `FlowDirection` |
| **Dependencies** | P5-01 to P5-04 — reversing a screen whose composition is still changing is wasted work. |
| **Database impact** | None. |
| **Unit tests** | The service sets the direction on the root for each language. |
| **Integration tests** | The presentation contract test asserts that no view hard-codes a direction. |
| **UI verification** | Every screen is walked in both languages. |
| **Regression tests** | The whole suite remains green. |
| **Acceptance criteria** | 1. Switching the language reverses the direction without a restart. 2. No view hard-codes a direction. 3. The Arabic dictionary remains a subset of the English one. |
| **Completion evidence** | Test output and the written two-language walk-through. |
| **Risks** | **RK-7** — a full reversal of a large desktop layout is a visible change and must be verified screen by screen with the English layout as the reference. |
| **Boundaries** | The layout is not redesigned; only its direction changes. |

---

#### P8-03 — Make dates, numbers and currency culture-aware

| Field | Detail |
|---|---|
| **Current state** | The shell's date is formatted with `CultureInfo.CurrentCulture`; the report's dates and numbers are not culture-aware; the Arabic report body is not produced. |
| **Expected target behaviour** | Dates, numbers and currency are presented in the form the laboratory operates them in, and the printed report carries an Arabic letterhead and Arabic clinical data. |
| **Problem** | The reference's printed output is bilingual. |
| **Required implementation** | Make the date and number formatting culture-aware in the presentation layer and in the report composition, and render the Arabic identity and the Arabic clinical data on the document using the already-registered Arabic-capable font. |
| **Probable files** | `src/RefLab.Presentation/ViewModels/ShellViewModel.cs`; the composition path under `src/RefLab.Infrastructure/Reports/`; `src/RefLab.Infrastructure/Reports/ReportBranding.cs` |
| **Dependencies** | P5-02 for the identity fields; P8-02 for the direction. |
| **Database impact** | None. |
| **Unit tests** | A date and an amount format correctly for each culture. |
| **Integration tests** | The Arabic document renders the Arabic runs and the registered font is used. |
| **UI verification** | The shell and the document show the expected form in each language. |
| **Regression tests** | The whole suite remains green. |
| **Acceptance criteria** | 1. Dates, numbers and currency follow the active culture. 2. The Arabic report body renders correctly. |
| **Completion evidence** | Test output and the produced documents. |
| **Risks** | Arabic rendering requires the Arabic-capable font the renderer already registers; when no such font is found the Arabic lines are omitted rather than rendered as replacement characters — this behaviour is preserved. |
| **Boundaries** | Arabic clinical content remains the laboratory's data. |

---

### Phase 9 — Deployment, production readiness and release

**Status: COMPLETE — delivered as `RefLab_Phases_8_9_Implementation.zip` on 2026-12-17.** Four of the six tasks of this phase are complete and accepted: the per-workstation configuration file, the first-administrator provisioning, the durable diagnostic log and the identifiable build. The two tasks that need the owner's own SQL Server — **P9-02** (the migration rehearsal) and **P9-05** (the backup and restore rehearsal) — have their procedure, their tool and their runbook delivered, and their rehearsals are recorded as `LOCAL_OWNER_VALIDATION_REQUIRED`. The phase completion record is `RefLab_Phase_08_09_Completion_Record_EN.md`. The deployment runbook is `RefLab_Deployment_Runbook_EN.md` and the release notes are `RefLab_Release_Notes_EN.md`.

**Objective.** Make the product installable, configurable, supportable and safe on more than one workstation. **Depends on Phase 3.**

---

#### P9-01 — Add a per-workstation configuration file

| Field | Detail |
|---|---|
| **Current state** | The connection string is read only from `REFLAB_CONNECTION_STRING` with a LocalDB fallback. There is no configuration file, no installer and no first-run setup. |
| **Expected target behaviour** | A customer installs the application, supplies a connection string in one documented place, and reaches a usable state without a source change. The database name appears on the status strip. |
| **Problem** | F-32. |
| **Required implementation** | Add a configuration file read at start-up — connection string, output folder, log path, laboratory identity defaults — with the environment variable retained as an override. Validate it at start-up so that a wrong connection string fails with an operator-readable message, not a stack trace. Show the database identity in the shell's status strip, which currently renders a database label with no value. |
| **Probable files** | `src/RefLab.Presentation/Bootstrap/CompositionRoot.cs`; a new configuration class under `src/RefLab.Presentation/Bootstrap/`; `src/RefLab.Presentation/ViewModels/ShellViewModel.cs`; `src/RefLab.Presentation/MainWindow.xaml` |
| **Dependencies** | P3-04 for the identity defaults; P9-04 for the log path. |
| **Database impact** | None. |
| **Unit tests** | The configuration is read, validated and overridden by the environment variable. |
| **Integration tests** | A packaged build with no configuration fails loudly. |
| **UI verification** | The status strip shows the database the client is attached to. |
| **Regression tests** | The whole suite remains green. |
| **Acceptance criteria** | 1. The application starts against a configured server with no environment variable set. 2. An invalid configuration produces a clear, operator-readable failure. 3. The status strip names the database. |
| **Completion evidence** | Test output and the written configuration contract. |
| **Risks** | A configuration file in the delivery path may carry a connection string; it must be a template with no credentials. |
| **Boundaries** | **No credential is committed.** |

---

#### P9-02 — Deliver the schema deployment and catalogue seeding procedure

| Field | Detail |
|---|---|
| **Current state** | `DatabaseInitializer.MigrateAsync` exists and is never invoked, and an architecture test enforces that. `ClinicalCatalogueSeeder` is invoked only from the test suite. |
| **Expected target behaviour** | A fresh installation reaches a working state through one documented command, and an existing installation is upgraded without a manual step; the installer sees exactly what was written and what was rejected. |
| **Problem** | F-33. A fresh database has nothing to order. |
| **Required implementation** | Deliver the **procedure**, not in-application automation, because applying a schema is an owner decision: a deployment script that applies the pending EF Core migrations and then runs the seeder's dry run before applying it, writing the conflict report to a file the installer can inspect. The seeder already supports a dry run. The script must not be invoked from the composition root — the architecture test enforces that, and it must continue to pass. |
| **Probable files** | A new script under `scripts/`; a deployment runbook at the repository root; `src/RefLab.Infrastructure/Persistence/Seeding/ClinicalCatalogueSeeder.cs` (read only) |
| **Dependencies** | P9-01 for the connection string; every migration from Phase 3. |
| **Database impact** | None — the script applies the existing migrations and the existing seed. **The agent never runs the script against a database.** |
| **Unit tests** | None. |
| **Integration tests** | The seed's own tests remain green; the reconciliation tests already assert the catalogue's counts. |
| **UI verification** | Not applicable. |
| **Regression tests** | The architecture test forbidding the composition root from resolving `DatabaseInitializer` remains green. |
| **Acceptance criteria** | 1. The script completes on an empty database and on a database at the previous migration. 2. The dry run reports no unexpected conflicts. 3. The seeder's report is produced. 4. The script is documented and owner-run. |
| **Completion evidence** | The script, the runbook and a rehearsal performed by the owner. |
| **Risks** | The script is the owner's action, not the agent's; the agent must rehearse only against a disposable database if one is available, and report the limitation otherwise. |
| **Boundaries** | **The agent must never apply a migration or run the script against the owner's database.** The `dotnet-ef` tool is not present in the repository as a local tool; the implementer must install it explicitly. |

---

#### P9-03 — Provision the first administrator

| Field | Detail |
|---|---|
| **Current state** | Sign-in requires an existing operator row; no code provisions one, and the only operator-creation path is behind the sign-in screen. |
| **Expected target behaviour** | After installation the customer can sign in with an administrator account and immediately change its password, then create the rest of the staff accounts. |
| **Problem** | F-33. A fresh installation has no way in. |
| **Required implementation** | Provision the initial administrator through the deployment procedure rather than the application: the installation script creates one administrator operator with a password supplied by the installer, **reusing `Operator.Create`, `PasswordPolicy` and `Pbkdf2PasswordHasher`** so that no weaker path is introduced. Consider forcing a password change on first sign-in; the `ChangeOwnPasswordCommand` already exists and is correctly designed. |
| **Probable files** | The deployment script from P9-02; the operator administration screen's help text; `src/RefLab.Presentation/ViewModels/OperatorAdministrationViewModel.cs` (if a first-run prompt is added) |
| **Dependencies** | P9-02. |
| **Database impact** | None beyond the existing `Operators` table. |
| **Unit tests** | The provisioning path reuses the existing factory, policy and hasher — assert that a provisioned operator satisfies the policy and that its stored value is a hash. |
| **Integration tests** | A provisioned administrator can sign in and change its password. |
| **UI verification** | The first sign-in works and the password change succeeds. |
| **Regression tests** | The whole suite remains green. |
| **Acceptance criteria** | 1. A fresh installation can be signed into. 2. The account carries administrator rights. 3. The password is stored only as a PBKDF2 hash. 4. The password is changed after first sign-in. |
| **Completion evidence** | The script, the test output and the written rehearsal. |
| **Risks** | A printed or logged installation password defeats the purpose; the procedure must instruct that it is entered securely and changed afterwards. |
| **Boundaries** | The agent does not create an operator in the owner's database. |

---

#### P9-04 — Add a durable diagnostic log

| Field | Detail |
|---|---|
| **Current state** | `LoggingBehavior` logs every request name, its duration and its failure through `ILogger`; no durable sink is configured. The default host builder's console and debug providers are not observable in a WPF application launched from a shortcut. |
| **Expected target behaviour** | A support engineer at a customer site can obtain diagnostic evidence from the workstation. |
| **Problem** | F-35. |
| **Required implementation** | Register a file-scope logging provider during composition, writing under the application data directory with a simple size-based retention, and make the log path discoverable from the application. **The existing behaviour's contract does not change.** |
| **Probable files** | `src/RefLab.Presentation/Bootstrap/CompositionRoot.cs`; a small registration in `src/RefLab.Infrastructure/`; `src/RefLab.Presentation/ViewModels/ShellViewModel.cs` |
| **Dependencies** | P9-01 for the log path. |
| **Database impact** | None. |
| **Unit tests** | A failing command produces an error record in the sink. |
| **Integration tests** | The log survives a restart and does not grow without bound. |
| **UI verification** | The log path is visible in the application. |
| **Regression tests** | The whole suite remains green. |
| **Acceptance criteria** | 1. Every request, its duration and every failure are recorded in a durable file. 2. The file location is discoverable. 3. **No patient identifier is written to the log** — the behaviour logs the request name, not its payload, and that property must be preserved and asserted. |
| **Completion evidence** | Test output and the written log contract. |
| **Risks | The log path may hold sensitive material if the behaviour's payload ever changes; the retention policy and the file's permissions must be considered. |
| **Boundaries** | No telemetry, no remote shipping, no external transmission — **EX-4**. |

---

#### P9-05 — Deliver the backup and restore procedure

| Field | Detail |
|---|---|
| **Current state** | No backup, restore, import or export capability exists anywhere in `src/`. |
| **Expected target behaviour** | A database backup is part of the settings; the laboratory can protect and recover its data. |
| **Problem** | F-36. |
| **Required implementation** | Deliver a **documented** backup and restore procedure in the deployment runbook, with the schedule, the commands, the verification and the recovery steps. A restore rehearsal is a release gate. No in-application backup feature is required by the reference. |
| **Probable files** | The deployment runbook from P9-02; the laboratory-settings screen's help text, if the reference's "database backup" setting is to be surfaced |
| **Dependencies** | P9-02. |
| **Database impact** | None. |
| **Unit tests** | None. |
| **Integration tests** | The rehearsal is executed by the owner or by the agent against a disposable database, and its result recorded. |
| **UI verification** | Not applicable. |
| **Regression tests** | Not applicable. |
| **Acceptance criteria** | 1. The procedure is written and executable. 2. A restore rehearsal has been performed and reconciled. 3. The recovery steps are documented. |
| **Completion evidence** | The runbook and the rehearsal record. |
| **Risks** | **RK-10** — an unrehearsed restore fails when it is needed. The rehearsal is a gate, not a best effort. |
| **Boundaries** | The agent does not back up or restore the owner's database. |

---

#### P9-06 — Make the build identifiable and supportable

| Field | Detail |
|---|---|
| **Current state** | `Version` is `0.1.0`; there is no about screen among the fourteen screens and no version in the shell. |
| **Expected target behaviour** | A customer can be told which build is installed and what it is attached to; a support engineer can establish the build, the database and the log location in one action. |
| **Problem** | The build is not identifiable in the field. |
| **Required implementation** | Show the product version, the build and the database identity in the shell's status strip and in an about screen; produce a support-information file the operator can generate on request, containing the version, the log location and the configuration path. Add a release-notes file and the final runbook. |
| **Probable files** | `src/RefLab.Presentation/ViewModels/ShellViewModel.cs`; a new about view and view model; `src/RefLab.Presentation/MainWindow.xaml`; `src/RefLab.Presentation/Resources/`; `Directory.Build.props` for the version |
| **Dependencies** | P9-01 for the database identity; P9-04 for the log path. |
| **Database impact** | None. |
| **Unit tests** | The support file contains the version, the log path and the configuration path. |
| **Integration tests** | A presentation contract test asserts the version appears in the status strip. |
| **UI verification** | The about screen and the status strip show the build and the database. |
| **Regression tests** | The whole suite remains green. |
| **Acceptance criteria** | 1. The version appears in the status strip and in an about screen. 2. The support file contains the version, the log path and the configuration path. 3. The version is incremented and the release notes are written. |
| **Completion evidence** | Test output and the release artefacts. |
| **Risks** | The version increment is a release action; it must accompany the release notes. |
| **Boundaries** | No telemetry and no remote reporting — **EX-4**. |

---

### Phase 10 — Unified deployment: one installer, a server role and a client role

**Status: IN PROGRESS — the final phase of the programme.** Batches 1 and 2 are delivered: the shell of the installer with the choice of role and the installation record, the connection profile the installer writes, and the readiness check with its report and its `--verify` command. The present delivery adds **F-44** (the permission gate of the presentation layer), **P10-02** (the server role) and **P10-03** (the client role and the discovery of the laboratory server). A second patch of the same delivery adds **P10-05** (the upgrade of an installation that already exists), **P10-06** (the uninstaller) and **P10-07** (the offline package). **P10-08** (the deployment rehearsal) remains, and it is the owner's: it is rehearsed on clean Windows machines and its record is written by the owner. The phase requires Phase 9, whose release build it packages. The migration set it applies is correct and applied (F-56 closed), so the installer packages a schema that works.

**Objective.** Replace the developer procedure with **one installer** that the owner runs on each machine, and that asks once which role the machine plays: the **server**, which hosts the laboratory database, or a **client**, which connects to it. A client is configured with **no manual entry**: it finds the server itself.

**Depends on:** Phase 9 (the build that is packaged must be final). The migration set is applicable — F-56 is closed and the chain has been applied — so the server role can apply it.

**Phase-level acceptance criteria.** (a) One installer, one download, two roles. (b) The server role installs SQL Server Express silently, creates the database, applies the migrations, seeds the clinical catalogue and provisions the first administrator. (c) The client role finds the server without the operator typing an address. (d) The installation can be repeated without loss of data. (e) The installer is verified by a rehearsal on clean machines, and the rehearsal is reported.

---

#### P10-01 — The installer shell and the choice of role

| Field | Detail |
|---|---|
| **Current state** | **Delivered.** The installer is `tools/RefLab.Installer`. It asks once whether the machine is the laboratory server or a client, writes the installation record (`reflab-install.json`) beside the application, writes the connection profile (`reflab.workstation.json`), and writes the log of the installation. The server role carries out the fourteen steps of P10-02; the client role finds the laboratory server on the network and writes what it found into the profile. |
| **Expected target behaviour** | One installer file, run on any machine of the laboratory, that asks once whether this machine is the **server** or a **client**, and then does exactly that. |
| **Problem** | A laboratory cannot be installed today without a developer. The owner's Phase 9 work begins from a developer procedure. |
| **Required implementation** | Build the installer as a single executable that presents the role choice, then hands the role to the task that carries it out. The choice is written to a small installation record beside the application, so that the role can be changed later without reinstalling. The installer must run on the operating systems the laboratory uses and must not require a development environment. |
| **Probable files** | A new installer project under `tools/`; the existing owner-run provisioning tool `tools/RefLab.Provisioning` is the code the server role calls |
| **Dependencies** | None. |
| **Database impact** | None. |
| **Unit tests** | The role choice is persisted and read back; an invalid role is refused. |
| **Integration tests** | The installer runs against a scratch directory and produces the installation record and the application files. |
| **UI verification** | The role choice is presented in plain language, and the operator can go back and change it. |
| **Regression tests** | The whole suite remains green. |
| **Acceptance criteria** | 1. One installer runs on a clean machine with no development environment. 2. The role is chosen once and is remembered. 3. The role can be changed without reinstalling the application. |
| **Completion evidence** | The installer binary, the installation record, and the test output. |
| **Risks** | The installer is the most user-visible artefact of the product; a failure at this point is seen by every member of staff. |
| **Boundaries** | The installer must not change the product's behaviour; it prepares the ground for it. |

#### P10-02 — The server role: SQL Server Express, the database, the schema and the catalogue

| Field | Detail |
|---|---|
| **Current state** | The repository holds a design-time factory, six baseline migrations, five Phase 3 migrations, the clinical catalogue seeder and the owner-run provisioning tool `tools/RefLab.Provisioning`. **No migration has ever been applied to a laboratory database.** |
| **Expected target behaviour** | The server role installs SQL Server Express silently, creates the laboratory database and its service account, applies the pending migrations in order, seeds the clinical catalogue and provisions the first administrator, and leaves the laboratory ready to sign in. |
| **Problem** | Every one of these steps is currently a manual developer action. The migration set itself is no longer a blocker — F-56 is closed and the chain applies — so the remaining work is the automation of the steps, not the correction of the schema. |
| **Required implementation** | The server role performs, unattended and in this order: the silent installation of SQL Server Express with the instance name the product expects; the creation of the database; the application of the pending migrations through the same tooling the owner uses today; the seeding of the clinical catalogue; and the provisioning of the first administrator with a password the owner supplies at that moment. Each step must be idempotent, so that the installer can be repeated. **The role never applies a migration that P3-06 has not repaired, and it never seeds a second time.** |
| **Probable files** | The installer project; `tools/RefLab.Provisioning`; `src/RefLab.Infrastructure/Persistence/Seeding/ClinicalCatalogueSeeder.cs` |
| **Dependencies** | P10-01. |
| **Database impact** | The role applies the existing migrations to the laboratory database it creates. The installer is the **owner-run** path; a development agent still never applies a migration. |
| **Unit tests** | Each step reports its outcome and can be run twice without changing the result. |
| **Integration tests** | The role is run against a scratch instance: the schema is created, the catalogue is seeded once, and the administrator can sign in. |
| **UI verification** | The operator sees the progress of each step and the reason for any failure, in plain language. |
| **Regression tests** | The whole suite remains green. |
| **Acceptance criteria** | 1. A clean machine becomes a laboratory server with no manual database step. 2. The schema is exactly the migration set of the repository. 3. The catalogue is seeded once. 4. The first administrator can sign in and change its password. 5. Running the role again changes nothing and loses nothing. |
| **Completion evidence** | The rehearsal record of the role against a scratch instance, and the test output. |
| **Risks** | The silent installation of SQL Server Express is the least controlled step of the whole programme: it needs the prerequisites, the licensing terms and the failure modes written down before it is shipped. |
| **Boundaries** | No message, no branch, no analyzer and no external sharing is installed or configured. |

#### P10-03 — The client role: the server is found without being typed

| Field | Detail |
|---|---|
| **Current state** | The client has no way of finding anything: it reads one environment variable, and if it is absent it falls back to a LocalDB string that points nowhere. |
| **Expected target behaviour** | A client finds the laboratory server by itself and connects to it, with no address, no instance name and no credential typed by the operator. |
| **Problem** | The zero-configuration requirement of the deployment model is unmet, and the manual fallback is the developer procedure the programme is meant to remove. |
| **Required implementation** | The discovery has **two** mechanisms, in this order. The primary one is the **SQL Server Browser** service of the laboratory instance: the server role enables it, and the client role connects with the named instance, which is what the browser is for and which needs no new dependency. The secondary one is a small announcement the server role makes on the local network, used when the instance has been renamed away from the expected name. The client role tries the mechanisms in order and offers a manual entry **only** when both fail, with the address it found in the message so that the operator can correct it. |
| **Probable files** | The installer project; `src/RefLab.Presentation/Bootstrap/CompositionRoot.cs`; a new configuration reader under `src/RefLab.Presentation/Bootstrap/` |
| **Dependencies** | P10-01, P10-02. |
| **Database impact** | None. |
| **Unit tests** | The discovery order is followed; the manual fallback is offered only when both mechanisms fail; a discovered endpoint is written to the configuration and read back. |
| **Integration tests** | Against a scratch instance on the local machine, the client role finds the server and signs in. |
| **UI verification** | The client shows the server it found, and a clear message when it finds none. |
| **Regression tests** | The whole suite remains green; the environment variable still overrides the discovery. |
| **Acceptance criteria** | 1. A client on the laboratory network connects to the laboratory server with nothing typed. 2. The environment variable still overrides everything. 3. When the server cannot be found, the message says so and offers the manual entry. |
| **Completion evidence** | The rehearsal on two machines, and the test output. |
| **Risks** | Discovery across a network that blocks the browser protocol leaves the operator at the manual entry; the fallback must therefore be excellent rather than an afterthought. |
| **Boundaries** | Discovery is local to the laboratory network. **No telemetry, no remote reporting and no external service are involved** — the client talks to the laboratory server and to nothing else (EX-4). |

#### P10-04 — The connection profile of a workstation

| Field | Detail |
|---|---|
| **Current state** | **Delivered.** The profile of the workstation is `reflab.workstation.json` beside the application. The installer writes it and the application reads it at start-up; the environment variable `REFLAB_CONNECTION_STRING` still overrides it, and a missing or unreadable profile produces an actionable message rather than a stack trace. The profile carries the name of the instance — `REFLAB` — and the connection string of every workstation therefore names it. |
| **Expected target behaviour** | Every machine carries a small connection profile that the installer writes, which the application reads at start-up; the environment variable remains an override for the occasions when it is needed. |
| **Problem** | A configuration that lives only in the environment of one process is not a configuration a laboratory can administer. |
| **Required implementation** | Write the connection profile beside the application, readable by the operator who owns the machine and containing no secret. The application reads it when the environment variable is absent, and the environment variable still wins. A missing or unreadable profile produces an actionable message rather than a stack trace. |
| **Probable files** | `src/RefLab.Presentation/Bootstrap/CompositionRoot.cs`; a new configuration reader; the installer project |
| **Dependencies** | P10-01, P10-03. |
| **Database impact** | None. |
| **Unit tests** | The precedence of profile and environment variable is proved in both directions; a missing profile is reported clearly. |
| **Integration tests** | The application starts against a profile written by the installer. |
| **UI verification** | The status strip shows the database the client is attached to. |
| **Regression tests** | The whole suite remains green. |
| **Acceptance criteria** | 1. The profile is written by the installer and read by the application. 2. The environment variable still overrides it. 3. A missing profile is an actionable message. |
| **Completion evidence** | The test output and the sample profile. |
| **Risks** | The profile holds no secret, so it must not be treated as a secret either; the file permissions are the operator's concern and the documentation must say so. |
| **Boundaries** | No credential is written to the file, and none is logged. |

#### P10-05 — Upgrading an installation that already exists

| Field | Detail |
|---|---|
| **Current state** | The owner applies migrations by hand and keeps a mental record of what has been applied. |
| **Expected target behaviour** | The installer detects an existing installation, applies only the pending migrations, and leaves everything else exactly as it is. |
| **Problem** | A laboratory that upgrades from one release to the next must not re-seed its catalogue, must not lose its operators, and must not have to know which migration comes next. |
| **Required implementation** | The installer recognises an existing installation, asks the pending migrations of the database itself, applies them in order, and reports what it applied. The catalogue is seeded only when it is empty. The reconciliation reports of the Phase 3 set are run and shown **before** the migrations that create the unique indexes are applied, so that a laboratory with duplicates is stopped before it is broken rather than after. |
| **Probable files** | The installer project; `tools/RefLab.Provisioning`; `scripts/reconciliation/` |
| **Dependencies** | P10-02, P10-04. |
| **Database impact** | The installer applies the pending migrations to the laboratory database. It is the owner-run path. |
| **Unit tests** | The pending set is computed from the database and not from a file; an installation with no pending migrations is a no-op. |
| **Integration tests** | An installation is upgraded over an existing scratch database: the rows are still there, the catalogue is not seeded twice, and the pending migrations are applied once. |
| **UI verification** | The operator sees which migrations were applied and which were already present. |
| **Regression tests** | The whole suite remains green. |
| **Acceptance criteria** | 1. An installation is upgraded without loss. 2. The catalogue is never seeded twice. 3. The reconciliation report of every unique index is shown before the migration that creates it. |
| **Completion evidence** | The upgrade rehearsal over a populated scratch database. |
| **Risks** | The reconciliation reports are the gate: if a laboratory has duplicates, the installer must stop and say which rows, not fail obscurely. |
| **Boundaries** | No data is deleted or rewritten by the upgrade. |

#### P10-06 — Removing the installation without losing the laboratory

| Field | Detail |
|---|---|
| **Current state** | There is nothing to remove, because there is nothing to install. |
| **Expected target behaviour** | The laboratory can be uninstalled, and the decision about its data is explicit. |
| **Problem** | An installer without an uninstaller leaves orphaned services and, worse, an ambiguous state about the data. |
| **Required implementation** | The uninstaller removes the application files, the registry entries and the firewall rule it created, and asks the operator what to do with the database. The default is to **keep** the database: a laboratory's data is never destroyed by removing the application. |
| **Probable files** | The installer project |
| **Dependencies** | P10-01, P10-02. |
| **Database impact** | None by default. The database is kept unless the operator expressly asks for its removal, and the removal is confirmed by name. |
| **Unit tests** | The default keeps the database; the removal path asks. |
| **Integration tests** | An installation is removed and the database is still there. |
| **UI verification** | The question is asked in plain language and names what it will keep. |
| **Regression tests** | The whole suite remains green. |
| **Acceptance criteria** | 1. The application is removed. 2. The database is kept by default. 3. The removal of the database is confirmed by name. |
| **Completion evidence** | The uninstall rehearsal. |
| **Risks** | The data of a laboratory is the one thing that must never be lost to a convenience. |
| **Boundaries** | No remote deletion of anything. |

#### P10-07 — Packaging: the offline bundle and what it carries

| Field | Detail |
|---|---|
| **Current state** | The product is delivered as a built folder and an archive; the deployment is a set of instructions. |
| **Expected target behaviour** | The laboratory receives one package that carries everything it needs on a machine with no internet connection. |
| **Problem** | A laboratory machine is not assumed to have internet access, and an installer that downloads its prerequisites at run time fails exactly when it is needed most. |
| **Required implementation** | The package carries the installer, the application, the SQL Server Express installer, the prerequisites, the migrations, the clinical catalogue and the documentation. Everything the installer needs is in the package; nothing is fetched at run time. |
| **Probable files** | The installer project; a packaging script; the documentation of the runbook |
| **Dependencies** | P10-01 to P10-06. |
| **Database impact** | None. |
| **Unit tests** | The manifest of the package is verified against the files it must contain. |
| **Integration tests** | The package is installed on a clean machine with the network disabled, and the laboratory becomes usable. |
| **UI verification** | The operator sees the contents of the package and what it will install. |
| **Regression tests** | The whole suite remains green. |
| **Acceptance criteria** | 1. The package installs a laboratory with no internet connection. 2. The package carries the prerequisites and the migrations. 3. The manifest names every file. |
| **Completion evidence** | The offline rehearsal and the manifest. |
| **Risks** | The package is large, and the licence terms of everything in it must be checked before it is distributed. |
| **Boundaries** | Nothing in the package contacts an external service. |

#### P10-08 — The deployment rehearsal and the deployment record

| Field | Detail |
|---|---|
| **Current state** | No installation has been rehearsed, because there is nothing to install. |
| **Expected target behaviour** | The whole deployment is proved on clean machines before a laboratory sees it, and the proof is written down. |
| **Problem** | The first installation of a real laboratory is the worst possible moment to discover that the installer does not work. |
| **Required implementation** | Rehearse, in order and on clean machines: the server role on the first machine; the creation of the database, the schema, the catalogue and the administrator; the client role on a second machine with nothing typed; a registered patient, an ordered test, an entered and reviewed result, an issued report, a recorded payment, a hand-over and a stock take; the upgrade of the server to a later build; and the removal of a client. Every step is recorded with its result. |
| **Probable files** | The deployment record; the runbook |
| **Dependencies** | P10-01 to P10-07. |
| **Database impact** | The rehearsal uses scratch machines and scratch databases only. |
| **Unit tests** | None. |
| **Integration tests** | The end-to-end workflow of the rehearsal is the acceptance instrument. |
| **UI verification** | Every screen reached by the rehearsal is looked at. |
| **Regression tests** | The whole suite remains green. |
| **Acceptance criteria** | 1. Two clean machines become a laboratory. 2. The end-to-end clinical and financial workflow completes on the client. 3. The upgrade preserves the data. 4. The record states what was done and what could not be done. |
| **Completion evidence** | The deployment record, with the result of every step and an explicit statement of anything not rehearsed. |
| **Risks** | A rehearsal on the machine of the owner is not the same as a rehearsal on the machine of the laboratory; the record must say which machine was used. |
| **Boundaries** | The rehearsal touches no real patient data. |

---

---
## 18. Acceptance Criteria

### 18.1 Programme-level acceptance

The programme is accepted when every phase below has been completed and accepted, and the following hold across the whole solution:

| # | Criterion |
|---|---|
| A1 | Every screen view receives its view model, and the screen-wiring test proves it. |
| A2 | Every `[RelayCommand]` in a screen view model is bound in its hosting view, or is on a reviewed internal-helper list. |
| A3 | Every application command and query is referenced by the presentation layer, or is on a reviewed internal-helper list. |
| A4 | Every document producer is reachable from a screen. |
| A5 | No order can be completed by hand-over while its balance is unsettled. |
| A6 | A sign-in failure is indistinguishable by type, message and observable timing, and repeated failures are throttled. |
| A7 | A contracted patient is charged the contracted price; the order, the invoice and the stock take agree. |
| A8 | The configured currency governs the order, the stock take and the document. |
| A9 | One document composition path exists; the paper size, the margins, the identity, the footer and the currency come from the settings. |
| A10 | The report sequence is one database-backed series, correct across workstations. |
| A11 | A concurrent update to the same record is refused. |
| A12 | Every issued document writes a print audit row that can be tied to a visit. |
| A13 | The patient history is captured, is carried into a repeated test's report and can be issued as its own document. |
| A14 | The interface can be switched at runtime between English and Arabic, in text and in direction. |
| A15 | The product can be installed, configured, seeded, entered and operated from a clean machine without a source change. |
| A16 | The four binding exclusions remain excluded. |
| A17 | The administrator model is the approved OPT-A: one model, materialised, with the dead bypass removed and the existing rows inspected before it is enabled. |
| A18 | The audit identity is the approved OPT-C: operator id plus operator name. |
| A19 | The `developer` administrator account is protected against every operator mutation, and every other account is a normal user. |
| A20 | Every phase is delivered in full — no task skipped, deferred or partially performed. |
| A21 | No migration has been applied by any development agent. |
| A22 | The build is clean and every runnable test suite passes; every unrunnable suite is preserved and reported. |
| A23 | Every migration of the delivered set creates the index its name claims, no index is created twice, and the whole set applies in order to an empty and to a populated database. **Met at the current baseline** — the owner applied all eleven migrations on 2026-12-11 without failure; the gate is re-proved against each laboratory’s own database. |
| A24 | One installer installs the laboratory in either role; the server role produces a database that can be signed into, and the client role finds that database with nothing typed. |
| A25 | An existing installation is upgraded without loss, and an installation can be removed without destroying the laboratory's data. |
| A26 | The whole deployment is rehearsed on clean machines, and the rehearsal is recorded — including anything that could not be rehearsed. |

### 18.2 Per-phase acceptance

Each phase's acceptance criteria are stated in its phase specification and in the phase-level criteria above it. A phase is accepted only when its phase-level criteria **and** the acceptance criteria of every one of its tasks are satisfied.

### 18.3 Per-task acceptance

Each task's acceptance criteria are stated in its specification. A task is accepted only when its criteria are met **and** its completion evidence is recorded in the phase completion report.

---

## 19. Verification and Release Gates

### 19.1 Gates applied to every phase

| Gate | What must be proven | When |
|---|---|---|
| **VG-1** | The solution builds with 0 warnings and 0 errors | Every change |
| **VG-2** | Every test suite that can run in the environment passes | Every change |
| **VG-3** | Every suite that cannot run is preserved, and its technical reason is recorded | Every change |
| **VG-4** | The new and modified behaviour is covered by tests | Every change |
| **VG-5** | The regression tests for the affected functionality pass | Every change |
| **VG-6** | The dictionary parity script passes | Every change |
| **VG-7** | The reachability and screen-wiring tests pass | Every change after Phase 1 |
| **VG-8** | No excluded function has been introduced | Every change |
| **VG-9** | The migration artefacts are complete and no migration has been applied | Every change that touches the schema |
| **VG-10** | The archive is complete, correctly versioned, and verified by extraction | Every delivery |
| **VG-11** | Every handler that writes through EF Core is covered by an integration test that writes it, not only by an application test against the fake context (F-50) | Every change |
| **VG-12** | No authorisation refusal is silently discarded: the refusal path is logged (F-42) | Every change |
| **VG-13** | The last-administrator invariant holds: no sequence of operator operations can leave the laboratory without administrative access (F-40) | Every change to the operator administration surface |
| **VG-14** | The protected administrator account cannot be renamed, deactivated, demoted or re-granted by any operator action, and the credential appears in no delivered file (P1-17) | Every change to the operator administration surface |
| **VG-15** | The assigned phase is complete in full — every task delivered, accepted and evidenced | Every delivery |
| **VG-16** | Every migration creates the index its name claims, no index is created twice in the whole chain, and the **generated script** of the chain has been read — not the class names. This is the permanent guard against the class of defect of F-56, which has been fixed and closed; **the guard is never retired with the finding** | Every change that touches the schema |
| **VG-17** | The installer's role choice, the server role's steps and the client role's discovery are proved by a rehearsal, not by inspection | Every change to the installer |

### 19.2 Release gates for the first commercial release

| Gate | What must be proven |
|---|---|
| **RG-1** | VG-1 through VG-10 hold for every delivered phase |
| **RG-2** | The whole suite passes on a Windows agent, including the presentation project |
| **RG-3** | The multi-client behaviour is exercised against one real SQL Server instance: distinct report numbers from two workstations, and a refused conflicting edit |
| **RG-4** | The clean-machine installation rehearsal succeeds: configure, apply the schema, dry-run and apply the catalogue seed, provision the administrator, sign in, issue a report, confirm the report number appears in the log |
| **RG-5** | The backup and restore rehearsal succeeds and the restored data reconciles |
| **RG-6** | The rendering tests pass over two configurations with different identities, paper sizes and currencies |
| **RG-7** | The reconciliation test passes for a contracted and an uncontracted patient, including the additive charge and the commission |
| **RG-8** | Every screen is walked in English and in Arabic, and the documented end-to-end workflow is executed end to end |
| **RG-9** | The exclusion guards pass — no SMS, no external sharing, no e-mail delivery, no analyzer integration, no branch management |
| **RG-10** | The version, the release notes, the runbook, the operator handbook and the support-information file are in place |
| **RG-11** | The owner decisions in §21 are answered and the answers are recorded |
| **RG-12** | The presentation test suite passes on a Windows agent — including the seven test methods corrected by hand at the baseline commit — and no later phase has undone those corrections (F-57, F-58, F-59) |
| **RG-13** | The whole migration chain applies cleanly to a **laboratory** database, and the reconciliation reports R01–R05 were run against that database before the migrations that create the unique indexes were applied. *Proved once against a development database on 2026-12-11; it must be proved again against each laboratory’s own database.* |

---

## 20. Deferred or Rejected Recommendations

### 20.1 Rejected — refused outright

| # | Proposal | Why it is refused |
|---|---|---|
| **R-1** | Any SMS messaging or SMS result notification | **EX-1.** An absolute owner constraint. No implementation, no dependency, no indirect path. |
| **R-2** | Multi-branch laboratory management, branch-scoped configuration or reporting, a branch column, or a branch-switching workflow | **EX-2.** An absolute owner constraint. Multiple workstations on one network remain permitted and required. |
| **R-3** | Analyzer integration, automatic analyzer result ingestion, or transmission of results to an analyzer | **EX-3.** An absolute owner constraint. |
| **R-4** | Result.com-style integration, an external result-sharing portal, e-mail or HTTP-based result delivery | **EX-4.** An absolute owner constraint. |
| **R-5** | Applying a migration, running `dotnet ef database update`, or executing migration SQL against a database | The delivery protocol §11.2. The agent generates and delivers migration artefacts; the owner applies them. |
| **R-6** | Deleting, weakening or rewriting a test that cannot execute on Debian | The delivery protocol §12.1. The limitation is reported, never engineered away. |
| **R-7** | Replacing EF Core, changing the UI framework, introducing an alternative production database provider, or upgrading .NET | The delivery protocol §14.1. Framework and technology changes require explicit owner approval before implementation, not as part of a phase. |
| **R-8** | A broad architectural rewrite of the four-project structure | The layering is enforced by architecture tests and works. The gap is reachability and configuration, not structure. |
| **R-9** | Renaming the existing period-wide consolidated report to claim the reference's per-patient consolidated report | It is a different function with different semantics. The new operation is added alongside it (`P2-05). |
| **R-10** | Naming a period-wide listing, a work sheet or a "consolidated report" in a way that implies a documented function it does not perform | The reference's §13 uncertainties and the baseline's own comments require that an ambiguous reference behaviour be implemented as a *configurable* behaviour with a safe default, not as an invented specific. |

### 20.2 Deferred — gated on an owner decision

These are documented reference behaviours. They are not rejected; they are **owner decisions** because each carries a real cost, a policy question, or a specification the reference does not settle.

| # | Deferred item | The decision | Owner decision |
|---|---|---|---|
| **D-1** | The internal window password on the operator-administration and stock-take windows | The reference specifies a shared password with the default `123`. The baseline already carries a **per-operator** `SecurityWordHash`, PBKDF2 hashing, a twelve-character policy, fifteen permissions and an administrator bypass. Implementing the reference literally would weaken the security the baseline already has. | §21.1 |
| **D-2** | The settlement gate on printing, the per-operator maximum discount, the accounting-visibility flag, and the party kind discriminator | Each is a policy with operational consequences — a gate enabled by mistake stops the laboratory printing. Each is implemented as a configurable setting rather than hard-wired, and each still needs the laboratory's preference. | §21.2 |
| **D-3** | The charted presentation of the statistics | A chart is a new dependency and a presentation choice. The documented data — the breakdowns and the per-operator measure — is delivered in Phase 7 regardless. | §21.3 |
| **D-4** | The ten report designs and the full per-discipline template family | The reference's selection mechanism is documented nowhere. Phase 6 builds the template mechanism and at least one discipline beyond the general layout; the full family is scoped only once the mechanism is proven. | §21.4 |
| **D-5** | A new `ReportSequence` table rather than persisting the counter alongside the laboratory settings | The generator's own comment directs the counter to be persisted alongside the settings. An implementer who judges a dedicated table necessary may choose it, and must record that judgement. | Recorded in the phase report, not a decision for the owner |
| **D-6** | The multi-patient history document | A large sub-item of P2-07 that may be deferred within Phase 2 with the owner's approval, provided the capture and the single-patient history are delivered. | Approval within the phase |
| **D-7** | The accession-number uniqueness constraint | The constraint cannot be built until the laboratory states whether an accession number may be re-used. | §21.5 |

### 20.3 Explicitly not defects

The following were examined and found **correct or intentional**. They must not be re-raised as defects without new evidence:

| Item | Why it is not a defect |
|---|---|
| `ChangeOwnPasswordCommand` has no permission requirement | It is self-service by design: the target operator is taken from the session, never from the caller, and the current password is verified. |
| `AssignOperatorPermissionsCommand` replaces the whole permission set | It refuses an empty submission unless the caller explicitly confirms the removal. |
| `CataloguePanelViewModel` sends no application request | It is the selection buffer the bench gesture writes into; `PatientWorkViewModel` reads `Catalogue.SelectedTests` when ordering. |
| `DerivationPanelViewModel.ClearCommand` is unbound | The reference documents no clear action. The correct disposition is to bind or delete it, and to record which — not to treat it as a parity gap. |
| `GetReferenceRangeForPatientQuery` and `GetClinicalRuleDefinitionsQuery` have no permission | They are catalogue reads that any operator legitimately needs. |
| The `CompositionRoot.ShowMainWindow` method | Not a defect in the product; noted only so that a future agent does not mistake it for the live boot path. |
| The reference-range ambiguity guard and the age-unit refusal | They are **stronger** than the reference and must be preserved. |
| The frozen reference snapshot | It is **stronger** than the reference and must be preserved. |

---

## 21. Owner Decisions Required

These cannot be resolved by engineering. Each blocks specific work. They are listed in the order in which the programme needs them.

### 21.1 Decisions already approved by the project owner, and the decisions taken autonomously

**The decisions taken autonomously in the delivery of Phases 4, 5 and 6 (2026-12-11).** They are binding until the owner overrides them.

| Decision | Option taken | Rule | Tasks affected |
|---|---|---|---|
| **21.1** — the internal window password | the **per-operator internal password**, verified against the `SecurityWordHash` the baseline already carries; the gate applies only to an operator who carries one, and the reference's shared password with its `123` default was refused | **AD-2** | P4-04, P4-01 |
| **21.2** — the four commercial and access controls | **all four are wanted**, each implemented as a configurable setting: the settlement gate (off by default), the per-operator maximum discount, the accounting-visibility flag and the three-kind party taxonomy | **AD-2** | P4-01, P4-04 |
| **21.4** — the scope of the report-template family | the **general layout plus a smaller set of templates**; the mechanism is delivered, the full family of ten designs is not | **AD-2** | P6-05 |
| **21.6** — the unit printed when the operator's unit and the catalogue's unit differ | the **catalogue unit governs what is printed**; the entered unit is recorded on the result and the divergence is reported | **AD-2** | P6-04, P6-06 |

### 21.1a Decisions already approved by the project owner

| Decision | Approved option | Approved on | Effect on the plan |
|---|---|---|---|
| **21.5** | **OPT-A** — an accession number is **unique, always** | 2026-12-10 | The unique index over `PatientOrders.LegacyIdentifier` is created by the Phase 3 migration over the rows that carry an accession number, and the reconciliation report R04 is the check the owner runs before that migration is applied. A laboratory that re-issues a number must do so through the supersession path rather than by writing the number twice. |
| **21.11** | **OPT-A** — materialise the administrator bypass into the session: an `IsAdministrator` account receives all fifteen permissions and the flag can be granted or revoked after creation; delete the dead `Operator.Has()` so the codebase holds one model | 2026-12-10 | P1-13 implements the bypass; P1-11 defines the last-administrator guard against the *effective* authority; P9-03 documents the recovery procedure. The existing operator rows must be inspected before the bypass is enabled, because enabling it widens the authority of every account that carries the flag. |
| **21.12** | **OPT-C** — store **both** the operator id (the stable reference) and the operator name (the readable snapshot) | 2026-12-10 | P1-15 attributes the payment to the operator id and name; P3-04 adds the id columns alongside the existing name columns. A rename can no longer break the historical audit chain, and the `unknown` fallback can no longer be ambiguous between operators. |
| **21.10** | **OPT-B** — use the owner's own test-specific qualitative outcome mappings, rather than generic clinical classifications or assumptions applied across different tests | 2026-12-10 | P2-06 installs the owner's mapping for the 63 tests that carry a production test code and no validation flag — 189 outcome rows carried verbatim, with the owner's approval recorded. The 20 mappings the owner marked as requiring laboratory or medical validation, and the 9 tests the owner excluded as ambiguous, are withheld and recorded as outstanding prerequisites. No clinical classification is invented, inferred or generalised. |

**No other decision of the earlier list is approved.** The decisions that the later phases applied — DEC-21.6, DEC-21.7, DEC-21.8 and DEC-21.9 — are recorded in §21.2, and the decisions of the deployment are recorded in §21.1b. Every remaining decision in §21.2 is open, and no option is preselected for any of them.

### 21.1b Decisions approved by the owner for the deployment (2026-12-24)

| Decision | Approved option | Approved on | Effect on the plan |
|---|---|---|---|
| **21.13** | **D-5 — OPTION 1.** SQL Server **Express 2022**, and the media of the product is redistributed inside the installer package. The owner has verified that the redistribution terms of Microsoft permit the commercial redistribution of SQL Server Express as part of a setup program, on the standard conditions: the code of Microsoft is not modified, the media are part of the setup, and the rights of Microsoft are protected. | 2026-12-24 | P10-02 installs the engine from the media of the package and never from the internet. The package carries the licence and the attribution text of the product, and the setup of the engine is unattended. |
| **21.14** | **The credential of the SQL administration login.** A random password is generated, shown **exactly once** on the console, and the engine requires it to be changed at the first use of the login. | 2026-12-24 | P10-02 creates the login with the engine's own "the password must be changed at the first use" flag. The password is never written to a log, to a file, to the connection profile, to the installation record or to the report of the installation, and it never crosses the command line of a process. The generator is the cryptographically secure generator of the platform. |
| **21.15** | **The name of the instance and the scope of the firewall.** The instance is named **REFLAB**, and the two rules of the laboratory server are opened to the **network of the laboratory alone**. | 2026-12-24 | P10-02 installs and configures the instance named REFLAB, and a run that does not name the network of the laboratory opens no port at all. The name is in the default paths of the product, in the template of the connection string of every workstation, and in the discovery of the client role. |
| **21.16** | **D-6 — OPTION 1.** The **SQL Server Browser** (UDP 1434) is the primary mechanism of the discovery; the manual profile `reflab.workstation.json` is the fallback; the announcement of the laboratory on the local network is **refused**; DNS is **deferred** to a later phase. | 2026-12-24 | P10-03 asks the local segment for the instances it holds, writes what it found into the profile of the workstation and reads it back. The refused announcement is not implemented anywhere in the codebase, and the deferred DNS fallback is not implemented either. The environment variable `REFLAB_CONNECTION_STRING` still overrides everything. |
| **21.17** | **D-2 — OPTION 2.** The validation and the exception message families stay in English, as they are documented. | 2026-12-24 | R8-07 is **not** attempted. The bilingual work of the deployment is the refusal of the screen-level gate of F-44 and the messages of the discovery, and both are carried by the two dictionaries of the interface. |
| **21.18** | **D-7 — APPROVED.** The rule of the access of the backup files — the laboratory manager and the service of SQL Server, and nobody else — stands as it is written in the deployment runbook §7.2, with its `icacls` commands. | 2026-12-24 | No further work. The rule is documented, the commands are documented, and the installer does not touch the backup folder. |

### 21.2 Decisions still open

| # | Decision | Why it cannot be inferred | Blocks | Effort |
|---|---|---|---|---|
| **21.1** | **The internal window password.** Implement the reference's shared password with its `123` default, implement a per-operator internal password using the `SecurityWordHash` the baseline already carries, or omit the second gate and rely on the existing fifteen permissions? | The reference states the shared default; the baseline's security model argues against it. Both are defensible, and the choice changes what a laboratory's staff can do. | P4-04 | 10 minutes |
| **21.2** | **Are the reference's four commercial and access controls wanted?** — the settlement gate on printing, the per-operator maximum discount, the accounting-visibility flag, and the three-kind party taxonomy. | Each is policy with real operational consequences, and none appears in the baseline's own requirements. | P4-01, P4-04 | 15 minutes |
| **21.3** | **The statistics chart presentation**, and therefore whether a charting dependency may be introduced into a WPF client. | A charting library is a new dependency; the reference shows charts but does not specify them; the owner's requirement set does not mention them. | P7-02 | 15 minutes |
| **21.4** | **The scope of the report template family.** The ten designs and the per-discipline templates, or the general layout plus a smaller set of templates? | The reference's selection mechanism is documented nowhere, so the full family would be built against no specification. | P6-05 | 15 minutes |
| **21.5** | **RESOLVED — OPT-A, approved 2026-12-10.** An accession number is **unique, always**. See §21.1. The unique index over the rows that carry a value is created by the Phase 3 migration and was applied by the owner on 2026-12-11, so the decision is now **in the schema**, not only approved. Reconciliation report `R04` remains the owner's gate before the index migration is applied to any laboratory database. | The answer was given. | P3-05, and P3-06 for the content of the migration | **Approved** |
| **21.6** | **RESOLVED — 2026-12-17.** The unit configured for the test is the authoritative unit of the report; the entered unit is recorded on the result and the divergence is reported. Applied by Phase 6 and recorded in the Phase 8/9 completion record §1. | The answer was given. | Phase 6 — **applied** | **Approved** |
| **21.7** | **RESOLVED — 2026-12-17, OPT-C.** The derived haematocrit and the derived international sensitivity index are **unavailable**: no value is produced, and the reason — clinical approval pending — is reported. Applied by Phase 8 and recorded in the Phase 8/9 completion record §1. | The answer was given. | Release (RG-11) — **applied** | **Approved** |
| **21.8** | **RESOLVED — 2026-12-17.** The age is advanced from the recorded age, its unit and the date it was recorded, to the encounter date, with calendar arithmetic; the recorded age and its date are preserved. Applied by Phase 8 and recorded in the Phase 8/9 completion record §1. | The answer was given. | The catalogue seed (P9-02) — **applied** | **Approved** |
| **21.9** | **RESOLVED — 2026-12-17.** The product stays on **.NET 8**. No package was added, no target framework was changed, and no architecture was changed to make a later migration easier. Applied by Phase 8/9 and recorded in the Phase 8/9 completion record §1. | The answer was given. | The support commitment — **applied** | **Approved** |
| **21.11** | **The administrator model.** | **RESOLVED — OPT-A, approved 2026-12-10.** See §21.1. The bypass is materialised into the session, the flag becomes grantable and revocable after creation, and the dead `Operator.Has()` is deleted so the codebase holds one administrator model. | P1-13, P1-11 and the recovery procedure in P9-03 | **Approved** |
| **21.12** | **The audit identity: operator name or operator id?** | **RESOLVED — OPT-C, approved 2026-12-10.** See §21.1. Both are stored: the operator id as the stable reference and the operator name as the readable snapshot. | P1-15 and P3-04 | **Approved** |
| **21.10** | **RESOLVED — OPT-B, approved 2026-12-10.** The owner supplied the test-specific mapping; it was installed by Phase 2 for the 63 tests that carry a production test code and no validation flag. | The mapping is clinical content and it cannot be invented. The mechanism exists and is exposed in Phase 2; the content is the laboratory's. | P2-06 installs the approved mappings; the remainder the owner has not validated is outstanding for the release gate | **Approved** |

---

## 22. Final Implementation Sequence

### 22.1 The order, and why it is this order

**Phases 1, 2 and 3 are delivered** and are listed below for the record; the order of the remaining work follows from the same dependencies.

| Order | Phase | Why it sits here |
|---|---|---|
| 1 | **Phase 1** — Repair the inert screens, the unsafe financial operations and the authorisation gaps | No dependency and no schema change. It carries the only finding that falsifies a published claim about the product, it is the cheapest phase with the largest operator-visible effect, and it is **executed in full**: all seventeen tasks are mandatory and none may be skipped, deferred or partially performed. Two owner decisions are already approved and binding here (DEC-21.11 = OPT-A, DEC-21.12 = OPT-C), and the protected administrator account is established in P1-17. |
| 2 | **Phase 2** — Make the completed application operations reachable | The handlers are written and tested; only the surfaces are missing. It follows Phase 1 because the new controls land on the screens Phase 1 has repaired. |
| 3 | **Phase 3** — Persistence foundations | It needs Phase 1's screens to be sound before a shared-database behaviour can be verified, and it is the only phase that changes the schema, so it benefits from everything before it being stable. |
| 4 | **Phase 4** — Build the commercial chain | The money must be right before it is printed and before the report is finalised. It follows Phase 3 for the schema. |
| 5 | **Phase 5** — Make the report a customer document | It follows Phase 2 so the report's content is settled, and Phase 4 so the money it prints is right. |
| 6 | **Phase 6** — Clinical knowledge and the patient record | Independent of the report; may run in parallel with Phase 5. It follows Phase 2 for the reachable surfaces. |
| 7 | **Phase 7** — Search, statistics and attendance | Independent of the report and of the money; may run in parallel with Phases 5 and 6. |
| 8 | **Phase 8** — Bilingual operation | Last among the functional phases: reversing a screen's direction while its composition is still changing is wasteful, and it depends on the label owner. |
| 9 | **Phase 9** — Deployment, production readiness and release | So that the installation and restore rehearsals exercise the finished product rather than a moving target. It follows Phase 3 for the migrations it applies, and it is followed by Phase 10, which packages what Phase 9 has made operable. |
| 10 | **Phase 10** — Unified deployment: one installer, a server role and a client role | The final phase, because it packages the finished product: the build it installs must be the release build, and the migrations it applies must be the repaired set. It is separated from Phase 9 because Phase 9 makes the product *operable* — configuration, diagnostics, backup and support — while Phase 10 makes it *installable* by a laboratory that has never seen a developer. The server role applies the migration set, which is now correct and applied (F-56 closed), so the installer packages a schema that works. |

### 22.2 Parallel work

- **Phase 4** and **Phase 6** may run concurrently once Phase 3 is accepted.
- **Phase 7** may run concurrently with Phases 4, 5 and 6.
- The Phase 9 deployment script and runbook may be drafted while Phase 5 is in progress, provided the script is not executed until Phase 9 is assigned.

### 22.3 The first deliverable

**Phase 1** was the first assigned phase, and its delivery was the first archive: `RefLab_v0.zip`. The chain to date is `RefLab_v0.zip` (Phase 1) → `RefLab_v01.zip` (Phase 2) → `RefLab_v02.zip` (Phase 3) → `RefLab_v03.zip` (Phases 4, 5 and 6). **The next archive is `RefLab_v04.zip`**, which carries Phase 7. P3-06 was completed on 2026-12-11 at commit `a825468`, outside the archive chain, so the schema it repairs is already correct in the source of record. The rule holds throughout: the archive number is sequential, never reused and never skipped, and the archive filename is the delivery identity.

---

## Appendix A — Verified Baseline Summary

**A.1 The assessment baseline (`e9b996a`)** — the commit on which the findings of §7 to §12 were verified.

| Item | Verified at `e9b996a` |
|---|---|
| Commit | `git rev-parse HEAD` and `git rev-parse origin/HEAD` returned `e9b996add357019ba50ab3f407d8159c2a22b041`; `git log -1` = "After version 1", 2026-12-09 |
| Build | 0 Warning(s), 0 Error(s) — scratch copy, `global.json` relaxed from the unavailable 8.0.428 to the installed 9.0.316 |
| Tests | 902 passed, 0 failed — Domain 400, Application 335, Infrastructure 94, Integration 73 |
| Presentation tests | Not executed — `net8.0-windows10.0.17763.0` requires `Microsoft.WindowsDesktop.App`, unavailable on Debian; 30 test attributes preserved and reported as not executed |
| Application operations | 85; 20 unreachable from the presentation layer |
| View-model commands | 84; 8 bound in no XAML, of which 6 are in screen views and 2 in panels |
| XAML command bindings | 66 targets; 0 dangling |
| Screen views with an injected view model | 13 of 14 — `ReceptionView.xaml` is the exception |
| Document producers | 10; 2 reachable |
| Schema | 31 tables; 6 migrations |
| Localisation | 276 English keys; 290 Arabic; parity script passes |
| Runtime message literals | 85 |
| `FlowDirection` | 27 × LeftToRight, 1 × RightToLeft, across 21 XAML files |
| Embedded clinical catalogue | 503 tests; 1,152 reference ranges; 48 sub-groups; 70 units; 167 conversions; 650 abbreviations; 2 constants |
| Design-time migration support | `RefLabDbContextFactory` implements `IDesignTimeDbContextFactory`; `Microsoft.EntityFrameworkCore.Design` 8.0.33 is referenced; no `dotnet-tools.json` is present, so `dotnet-ef` must be installed explicitly |
| Test databases | SQLite in the infrastructure and integration suites; the integration fixture also supports SQL Server when one is configured |
| Repository state | Unmodified; `git status --short` empty at the end of the assessment |

**A.2 The current baseline (`a825468`)** — the commit that carries Phases 1, 2 and 3, and the commit against which this roadmap's current-state statements are made.

| Item | Verified at `a825468` |
|---|---|
| Commit | `git rev-parse HEAD`, `git rev-parse origin/HEAD` and `git rev-parse origin/main` returned `a825468d6b0886daff06994674389ef0186f83a0`; `git log -1` = "Apply Phase 2 and Phase 3 implementations (RefLab_v02)", 2026-12-10. The predecessor `993e8d0` was **amended and force-pushed** to carry the hand-repair of the two Phase 3 migrations and is no longer reachable from `origin/main` |
| Build | 0 Warning(s), 0 Error(s) — scratch copy, `global.json` relaxed from the unavailable 8.0.428 to the installed 9.0.316 |
| Tests | **1,138 passed, 0 failed, 3 skipped** — Domain 446, Application 445, Infrastructure 122, Integration 125 (3 skipped). The delivery of Phases 4, 5 and 6 raises the tally to **1,227 passed, 0 failed, 3 skipped** — Domain 490, Application 481, Infrastructure 128, Integration 128 (3 skipped) |
| Presentation tests | Not executed — `net8.0-windows10.0.17763.0` requires `Microsoft.WindowsDesktop.App`, unavailable on Debian; 82 test attributes preserved and reported as not executed |
| Application operations | 88; **0** unreachable from the presentation layer (was 20) |
| View-model commands | 114; **0** bound in no XAML (was 8) |
| XAML command bindings | 103 distinct targets; 0 dangling |
| Screen views with an injected view model | **14 of 14** — `ReceptionView.xaml` was the exception at the assessment baseline and is repaired |
| Document producers | 13; **13** reachable (was 2 of 10) |
| Schema | **33 tables; 11 migrations** — 6 baseline and 5 from Phase 3; **all 11 applied by the owner on 2026-12-11**, in order and without failure. The delivery of Phases 4, 5 and 6 adds **three further additive migrations** (`AddCommercialChain`, `AddPrintAuditDocumentKind`, `AddClinicalKnowledgeAndPatientBackground`) and **three further tables** (`CorrectionFactors`, `PatientTreatments`, `PatientImaging`), for **36 tables and 14 migrations**. The three new migrations were **generated and not applied** |
| State of the Phase 3 migration set | 5 migrations — **all 5 correct** after the hand-repair of migrations 4 and 5 on 2026-12-11 (F-56 closed) |
| Reconciliation scripts | 5 — `scripts/reconciliation/R01`…`R05`, with a README |
| Concurrency | A managed `Guid` token on `Patients`, `PatientOrders` and `OrderTests`, translated to `ConcurrencyException` |
| Sequences | A database-backed `LaboratorySequences` table, allocated inside the allocation transaction |
| Rounding evidence | `Docs/Rounding_And_Scale_Evidence_EN.md` |
| Localisation | 300 English keys; 314 Arabic; parity script passes |
| Runtime message literals | 140 (85 at the assessment baseline) |
| `FlowDirection` | 28 × LeftToRight, across 22 XAML files |
| Embedded clinical catalogue | 503 tests; 1,152 reference ranges; 48 sub-groups; 70 units; 167 conversions; 650 abbreviations; 2 constants |
| Repository state | Unmodified by this roadmap; `git status --short` empty at the end. The predecessor commit `993e8d0` was amended and force-pushed and is no longer reachable from `origin/main` |

## Appendix B — Delivered Phase Records and the Archive Chain

| Phase | Archive | Built from | Tasks | Schema change | Migration applied | Completion record |
|---|---|---|---|---|---|---|
| **1** — Repair the inert screens, the unsafe financial operations and the authorisation gaps | `RefLab_v0.zip` | commit `e9b996a` | 17 of 17 | none | none | `RefLab_Phase_01_Completion_Record_EN.md` (in the archive) |
| **2** — Make the completed application operations reachable | `RefLab_v01.zip` | `RefLab_v0.zip` | 9 of 9 | none | none | `RefLab_Phase_02_Completion_Record_EN.md` (in the archive) |
| **3** — Persistence foundations | `RefLab_v02.zip` | `RefLab_v01.zip` | **6 of 6 delivered** (P3-06 closed on 2026-12-11) | 5 additive migrations | **11 applied by the owner on 2026-12-11** | `RefLab_Phase_03_Completion_Record_EN.md` |
| **4, 5 and 6** — the commercial chain, the customer document and the clinical knowledge | `RefLab_v03.zip` | the repository commit `a825468` (the delivery of Phases 1–3) | **18 of 18 delivered** (P4-01…P4-06, P5-01…P5-06, P6-01…P6-06) | three additive migrations: `AddCommercialChain`, `AddPrintAuditDocumentKind`, `AddClinicalKnowledgeAndPatientBackground` | **none applied** | `RefLab_Phase_04_Completion_Record_EN.md`, `RefLab_Phase_05_Completion_Record_EN.md`, `RefLab_Phase_06_Completion_Record_EN.md` |
| **7 … 10** | `RefLab_v04.zip` onwards | the previous archive | — | — | — | — | — |

**The rule.** The archive number is sequential, never reused and never skipped; a partial phase produces no archive; the archive filename is the delivery identity. Every archive carries the complete solution, this roadmap, the permanent delivery protocol, the phase completion record and the next phase's execution prompt.

**The archive is the delivery record, not the source of record for the schema.** `RefLab_v02.zip` predates the owner's hand-repair of the fourth Phase 3 migration, so the migration files it carries are **superseded**. **The source of record is the current HEAD, commit `a825468`**, which carries both corrected migrations. An agent that takes `RefLab_v02.zip` as its starting point must take its schema from `a825468`, not from the archive.

**The gate for a laboratory database.** The migration set is now correct and has been applied once, by the owner, to a development database on 2026-12-11. That proves the migrations apply in order; it does not prove that a **populated** laboratory database applies them without an existing duplicate blocking an index. Before the set is applied to a laboratory database, the owner must run the reconciliation reports `scripts/reconciliation/R01`…`R05` and confirm that the database carries no duplicates. The migrations of this repository are applied by the owner, never by a development agent.

---

## Appendix C — Delivered Supporting Audits

| File | Contents |
|---|---|
| `reflab-security-access-control-audit.md` | The security and access-control audit: the permission vocabulary with ordinals and enforcement counts, the session and authentication flow, the operator-administration surface, sensitive-data handling, a findings register of ten confirmed gaps and ten hardening opportunities, and a suggested order of work. Verified by reflection over the compiled assembly and nine passing scratch tests against the real MediatR pipeline. |
| `reflab-business-rule-audit.md` | The business-rule and data-integrity audit: the mutator-by-guard matrix for `OrderTest` and `PatientOrder`, the money model, validation coverage, unique indexes, foreign keys and cascade behaviour, transaction boundaries, the converter inventory, an implicit-rounding table, and a prioritised defect list. Verified by probe tests executed against the real EF Core stack. |
| `SecurityVerificationTests.cs` | A companion regression suite of nine passing xUnit tests that reproduce the security audit's runtime findings. Intended as the starting point for the Phase 1 security work (P1-07, P1-11, P1-13) when dropped into `tests/RefLab.Application.Tests/`. |

## Appendix D — Source Files Referenced by the Findings

| Area | Paths |
|---|---|
| Presentation | `src/RefLab.Presentation/Views/ReceptionView.xaml.cs`, `Views/ReceptionView.xaml`, `Views/AccountingView.xaml`, `Views/PatientWorkView.xaml`, `Views/SendOutQueueView.xaml`, `Views/CatalogueAdministrationView.xaml`, `Views/StatisticsView.xaml`, `Views/AuditView.xaml`, `Views/Controls/ResultsGridControl.xaml`, `Views/Panels/MethodSheetPanelView.xaml`, `Views/Panels/DerivationPanelView.xaml` |
| View models | `src/RefLab.Presentation/ViewModels/ReceptionViewModel.cs`, `AccountingViewModel.cs`, `PatientWorkViewModel.cs`, `SendOutQueueViewModel.cs`, `AuditViewModel.cs`, `ShellViewModel.cs`, `Panels/MethodSheetPanelViewModel.cs`, `Panels/DerivationPanelViewModel.cs` |
| Navigation and composition | `src/RefLab.Presentation/Navigation/ScreenKeys.cs`, `ScreenRegistry.cs`, `NavigationService.cs`, `ViewLocator.cs`, `Bootstrap/CompositionRoot.cs`, `Bootstrap/PresentationServiceCollectionExtensions.cs`, `Common/RequestExecutor.cs`, `Common/UiLanguageService.cs`, `Common/LabCurrency.cs` |
| Application | `src/RefLab.Application/Features/Patients/SearchPatients.cs`, `AllocateOrderIdentifier.cs`, `AttachOrderIdentifier.cs`, `GetPatientHistory.cs`; `Features/Results/OrderTests.cs`, `EnterResult.cs`, `HandOverResults.cs`, `EnterDerivedRatio.cs`, `PrintResultReport.cs`, `PrintPatientResultReport.cs`, `LaboratoryReportBuilder.cs`, `GetMethodSheet.cs`, `GetCriticalValues.cs`; `Features/Billing/RecordPayment.cs`, `ComputeCommission.cs`, `SetDefaultAccountType.cs`, `GetPayments.cs`, `RunPeriodStockTake.cs`; `Features/Parties/ManagePriceLists.cs`, `PrintPriceList.cs`; `Features/Catalogue/ManageAbbreviations.cs`, `ManageTestOutcomes.cs`, `CreateTestGroup.cs`, `GetReferenceRangeForPatient.cs`; `Features/Identity/SignIn.cs`, `ChangeOwnPassword.cs`, `AssignOperatorPermissions.cs`; `Features/Auditing/GetPrintAuditTrail.cs`, `RecordAttendance.cs`; `Features/Configuration/ConfigureLaboratorySettings.cs`, `CustomiseReportLayout.cs`; `Features/Reporting/ConfigurePrinters.cs`, `PrintPatientInvoice.cs`, `PrintPatientIdCard.cs`, `ProduceConsolidatedReport.cs`, `ProduceEmptyReport.cs`; `Features/Worksheets/`; `Features/Statistics/`; `Behaviors/AuthorizationBehavior.cs`, `LoggingBehavior.cs`, `DomainExceptionBehavior.cs`; `Common/ConcurrencyException.cs` |
| Domain | `src/RefLab.Domain/Patients/Patient.cs`, `PatientOrder.cs`, `OrderTest.cs`, `PatientHistory.cs`, `ReferenceSnapshot.cs`; `ValueObjects/OrderIdentifier.cs`; `Rules/IdentifierAllocator.cs`, `ReferenceRangeSelector.cs`, `ResultClassificationPolicy.cs`, `CommissionCalculator.cs`; `Identity/Permission.cs`, `Operator.cs`, `PasswordPolicy.cs`; `Billing/Payment.cs`, `PriceList.cs`, `ReferringParty.cs`; `Configuration/LaboratorySettings.cs`; `ClinicalKnowledge/ReferenceRange.cs`, `TestDefinition.cs`; `Microbiology/Antibiotic.cs` |
| Infrastructure | `src/RefLab.Infrastructure/Reports/QuestPdfExporter.cs`, `QuestPdfReportRenderer.cs`, `ReportBranding.cs`, `PrintSequenceGenerator.cs`; `Persistence/RefLabDbContext.cs`, `Persistence/RefLabDbContextFactory.cs`, `Persistence/Configurations/`, `Persistence/Seeding/ClinicalCatalogueSeeder.cs`, `Persistence/Seeding/SeedData/clinical-catalogue.json`, `Persistence/Migrations/`; `Security/Pbkdf2PasswordHasher.cs`; `Session/` |
| Tests and scripts | `tests/RefLab.Application.Tests/Architecture/`, `tests/RefLab.Infrastructure.Tests/Persistence/`, `tests/RefLab.Integration.Tests/Integration/`, `tests/RefLab.Presentation.Tests/`; `scripts/check_dict_parity.py` |
