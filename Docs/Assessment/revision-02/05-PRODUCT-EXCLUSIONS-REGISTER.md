# 01 — Product Exclusions Register

**Purpose:** the binding product exclusions, with a verification finding for each — what the repository
actually contains today, what guard exists, and what the guard does and does not cover.
**Repository assessed at:** c61ed014ea07bf4394361dd1d0e34f0142aa3a4b (branch main)
**Method:** read-only inspection by search and by reading the guard source. Nothing was executed.

**Authority:** these exclusions are binding. They are not recommendations, and no roadmap task may schedule
their implementation. This register exists so that the boundary is verifiable rather than assumed.

---

## 1. The four binding exclusions

| ID | Excluded capability | Status in RefLab today | Existing guard | Guard coverage gap |
|---|---|---|---|---|
| **EX-1** | **SMS messages and SMS result notifications** | **Absent from source** | Yes — guard B5 | Scans the **presentation layer only** |
| **EX-2** | **Multiple branches and multi-branch laboratory management** | **Absent from source** | Yes — guards B6, plus a DTO property assertion and a migration-script assertion | B6 scans the **presentation layer only** |
| **EX-3** | **Direct integration with laboratory analyzers, and automatic analyzer result transmission** | **Absent from source** | **None** | **No guard exists** |
| **EX-4** | **Result.com integration, external result-sharing portals, and equivalent external result-delivery platforms** | **Absent from source** | **Partial** — B5 covers the SMS and the NATIGH.COM tokens in the presentation layer | No guard covers e-mail, HTTP, or a sharing portal, and the layer scope is presentation-only |

---

## 2. EX-1 — SMS messages and SMS result notifications

**The exclusion.** The application must not send SMS messages, and must not deliver results to patients by
SMS. This was removed from the product together with the legacy digital-delivery permission bit.

**Verification performed.**

| Check | Method | Result |
|---|---|---|
| SMS code in the application | Search of src/ for SMS-gateway patterns (Sms-gateway identifiers, SMS hostnames, SMS send commands, the legacy SMS template and sender tables) | **Zero hits.** The only occurrences of the token in the whole source tree are a documentation comment in src/RefLab.Domain/Identity/Permission.cs explaining that the legacy seventeenth permission bit governed digital delivery and was removed with SMS, and the guard test that asserts the capability stays absent |
| SMS dependency | Full enumeration of all 20 package references across the nine project files | **No SMS, messaging, push or telephony package.** The list is CommunityToolkit.Mvvm, FluentValidation (+ DI extensions), MediatR, EF Core (+ Design/Relational/SqlServer/Sqlite), Microsoft.Extensions (DI/Hosting/Logging/Options), QuestPDF, and the test packages |
| SMS configuration | Search of the whole repository for SMS configuration keys | None |
| SMS in the data model | The legacy schema contained four SMS tables (sender, list, groups, template), all mutated at run time | **None of the four exists in RefLab.** The 28-table schema contains no messaging table |

**The existing guard.** `PresentationLayerBoundaryTests.B5_no_presentation_source_brings_back_the_removed_delivery_capabilities`
at tests/RefLab.Application.Tests/Architecture/PresentationLayerBoundaryTests.cs:162. It scans every source
file of the presentation layer for a token set that includes the concatenated SMS command name, and asserts
none is present.

**The gap in the guard.** B5 reads the presentation layer only. A delivery adapter placed in
**RefLab.Infrastructure** — which is where the other six application abstractions live, including
`IPdfExporter` and `IReportRenderer` — would not be seen by B5. The guard therefore protects the
screen layer but not the layer where such a capability would actually be built.

**Effect.** No SMS capability exists today, and the application cannot currently notify a patient by SMS.
The exposure is prospective: a future contributor could add a delivery adapter to the infrastructure layer
without failing the suite.

**Required action.** **TASK-EXC-01** — extend the delivery-exclusion guard to all four layers and broaden
its token set to cover e-mail, HTTP clients, and the sharing-portal terms in EX-4. Acceptance criterion: a
deliberately added adapter in any layer fails the suite.

---

## 3. EX-2 — Multiple branches and multi-branch laboratory management

**The exclusion.** The product serves one laboratory location. Branches, branch switching, branch-scoped
reporting, branch-level configuration and branch-level administration are all excluded. Multiple computers
on one local area network are **not** branches and are explicitly permitted.

**Verification performed.**

| Check | Method | Result |
|---|---|---|
| Branch data in the schema | Search of src/ and tests/ for branch identifiers, and of the generated migration script | **No branch column, no branch table, no per-branch schema.** The 28 mapped tables contain no branch entity. The migration test at tests/RefLab.Infrastructure.Tests/Persistence/MigrationTests.cs:160 asserts the generated script does not contain the string "Branches" |
| Branch on the operator record | src/RefLab.Infrastructure/Persistence/Configurations/IdentityConfigurations.cs:14 | The legacy operator table carried a branch column; the modern operator table does not |
| Branch on the patient | tests/RefLab.Application.Tests/Features/Patients/PatientRecordsTests.cs:35 | The test asserts the patient record exposes **no** BranchCode property |
| Branch in the order identifier | src/RefLab.Domain/ValueObjects/OrderIdentifier.cs:11-19 | The legacy identifier carried the branch code at position 9. The modern identifier keeps the 13-character layout and position 9 is absorbed by the adjacent segment; the domain states the laboratory is single-site with no branches |
| Branch commands or screens | Search of src/ for branch-management commands and of the presentation layer for branch screens | **None.** Every occurrence of the token in src/ is a documentation comment stating the branch concept was removed by owner decision |
| Branch in the deployment model | src/RefLab.Infrastructure/InfrastructureServiceCollectionExtensions.cs:66 | "the schema carries no branch table and no per-branch schema" |

**The existing guards.** Three, which is the strongest exclusion coverage in the project:
1. `PresentationLayerBoundaryTests.B6_no_presentation_source_brings_back_the_removed_branch_capability`
   (line 181) — scans the presentation layer for the concatenated "ManageBranches" and "BranchId" tokens.
2. `PatientRecordsTests` (line 35) — asserts the patient record has no BranchCode property.
3. `MigrationTests` (line 160) — asserts the generated migration script contains no "Branches".

**The gap in the guard.** As with EX-1, guard B6 reads the presentation layer only. Guards 2 and 3 are
positive assertions on the data model, which is strong, but there is no whole-tree scan for a branch
capability placed in the application or infrastructure layer.

**Effect.** No branch capability exists today. The single-site constraint is fully implemented: the legacy
branch store, the branch column, the branch digit and the branch-switching workflow are all absent.

**Required action.** **TASK-EXC-02** — extend the branch guard to all four layers. Acceptance criterion: a
deliberately added branch capability in any layer fails the suite, and the three existing positive
assertions are retained.

---

## 4. EX-3 — Direct analyzer integration and automatic analyzer result transmission

**The exclusion.** The application must not connect directly to laboratory analyzers and must not receive
results by automatic transmission from an instrument. Results are entered by laboratory staff.

**Why this exclusion needs its own entry.** It is the only one of the four that the legacy product partially
had, so it is the one most likely to be reintroduced by someone reading the legacy documentation.

**Verification performed.**

| Check | Method | Result |
|---|---|---|
| Analyzer or instrument code | Search of src/ and tests/ for analyzer, analyser, instrument, HL7, ASTM, serial-port, bidirectional link, laboratory-interface and automatic-transmission patterns | **Zero hits.** The apparent matches were false positives: the search token for the laboratory-interface standard also matched the substring inside ordinary identifiers such as FarmId, MiddleSegment and MidpointRounding. There is no analyzer, instrument or interface type in the codebase |
| Analyzer dependency | Enumeration of all 20 package references | **No HL7, serial-port, instrument-interface, TCP-device or message-queue package** |
| Analyzer table in the schema | The 28 mapped tables | **No instrument table.** The legacy schema carried one — 20 columns, 5 owning functions, 8 SQL statements — but it does not exist in RefLab |
| Analyzer configuration screen | Search of the presentation layer | **None.** The legacy product had an instrument configuration form with 29 methods; RefLab has no equivalent |
| Analyzer linkage to results | The legacy evidence itself | **The legacy instrument table had no test-linkage column** — the repository's own legacy corpus records that the instrument table is not linked to the result row. The legacy capability was an instrument **catalogue** for configuration, not an automatic result-transmission channel |

**Guard.** **None exists.** A developer reading the legacy corpus, which documents an instrument table and an
instrument form, could add an instrument configuration screen without failing any test.

**Effect.** No analyzer capability exists today, and results are entered exclusively by staff through the
result-entry workflow. There is no automatic result path.

**Required action.** **TASK-EXC-03** — add a permanent analyzer-exclusion guard covering all four layers
and the dependency list, with token sets for analyzer, instrument, interface and transmission terms, and an
assertion that no package reference introduces an instrument-interface library. Acceptance criterion: a
deliberately added analyzer type in any layer, or an analyzer-interface package reference, fails the suite.

---

## 5. EX-4 — Result.com, external result-sharing portals, and equivalent external delivery

**The exclusion.** The application must not integrate with Result.com, must not publish to an external
result-sharing portal, and must not deliver results to patients through any external service.

**Verification performed.**

| Check | Method | Result |
|---|---|---|
| Sharing or delivery code | Search of src/ and tests/ for the sharing-platform names, the legacy NATIGH.COM reference, generic result-share endpoints, outbound HTTP clients, and SMTP senders | **Zero hits in src/.** No HTTP client is instantiated anywhere in the application source, and no SMTP client is referenced |
| Outbound network dependency | Enumeration of all 20 package references | **No HTTP, messaging, e-mail or notification package** |
| Report output is local, not shared | src/RefLab.Infrastructure/Reports/QuestPdfExporter.cs — the exporter writes the PDF to a **destination directory on the local filesystem** and returns the file name and full path | **Ordinary report printing is not external sharing.** The exporter produces a local file; no data leaves the machine through it |
| Legacy capability removed | src/RefLab.Domain/Identity/Permission.cs:22 | The legacy seventeenth permission bit governed digital delivery of results and was permanently removed from scope with SMS and the NATIGH.COM capability |
| Shared database is not sharing | The connection string resolves to one laboratory SQL Server instance on the local area network | **A shared LAN database is not an external result-sharing portal.** The two must not be conflated, and the constraint explicitly permits the shared database |

**Guard.** Partial. Guard B5 covers the SMS and NATIGH.COM tokens in the presentation layer. Nothing covers
e-mail, an outbound HTTP client, or a generic sharing endpoint.

**Effect.** No external result delivery exists today, and the application has no outbound network capability
of any kind. Ordinary report printing produces a local file and is entirely within scope.

**Required action.** **TASK-EXC-01** (the same task as EX-1) — broaden the delivery guard to cover e-mail,
outbound HTTP, and the sharing-platform terms, across all four layers. Acceptance criterion: a deliberately
added outbound client in any layer fails the suite.

---

## 6. Scope boundary — what is NOT excluded

Recorded explicitly so that no one removes a legitimate capability by mistake. The owner's instruction is
clear that ordinary report printing must not be confused with external result sharing, and that a shared LAN
environment must not be confused with multiple branches.

| Capability | Status | Why it is in scope |
|---|---|---|
| Printing a laboratory report to a local PDF file and to a printer | **In scope, implemented** | The exporter writes to a local destination directory; the printer roles are configured per laboratory |
| One shared SQL Server database reached by several workstations over one LAN | **In scope, required** | The target operating model: one site, one central database, several workstations |
| Internal result hand-over to the requester within the laboratory | **In scope, implemented** | The hand-over workflow and its audit are internal laboratory operations |
| Send-out to another laboratory for a test the laboratory does not perform | **In scope, implemented** | Internal laboratory logistics, not delivery of a result to a patient |
| Barcode generation and label printing | **In scope, implemented** | Internal specimen identification |
| Email or SMS to an operator inside the laboratory for an internal alert | **Not present today; not excluded by the stated constraint** | The exclusions name result delivery to patients. An internal operator alert is neither listed nor excluded — but **it must not be scheduled without confirmation**, because the stated exclusions cover result delivery and an operator alert is adjacent to it |
| A patient portal where the patient reads their own results | **Not present today; excluded in substance** | It is an external result-delivery platform of exactly the kind the constraint names |

---

## 7. Summary

| Exclusion | Present in source | Guard today | Guard scope | Task |
|---|---|---|---|---|
| EX-1 SMS | **No** | Yes — B5 | Presentation layer only | TASK-EXC-01 |
| EX-2 Branches | **No** | Yes — B6 + 2 positive assertions | Presentation layer plus data model | TASK-EXC-02 |
| EX-3 Analyzer integration | **No** | **None** | — | TASK-EXC-03 |
| EX-4 External result sharing | **No** | Partial — B5 | Presentation layer only | TASK-EXC-01 |

**No excluded capability is present in the repository, and none is scheduled anywhere in the roadmap.**
The remaining work is entirely about making the boundary **durably verifiable**: three existing guards are
correctly written but scan only one of the four layers, one exclusion has no guard at all, and one guard's
token set does not cover the full breadth of its exclusion.

**None of these tasks requires the removal of any existing functionality.** Every capability currently in
the repository is within the approved scope.
