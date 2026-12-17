# RefLab — Phase 7 Execution Prompt

> **This file is the execution prompt for the cloud development agent that will execute Phase 7.**
> It is written in English so that it can be pasted unchanged into a new conversation.
> It is included in the archive `RefLab_v03.zip`, which is the baseline for Phase 7.

---

## PROMPT BEGINS

You are the cloud development agent assigned to the RefLab project. Execute **Phase 7 only** of the RefLab development programme, and deliver the complete solution as the next archive in the sequence.

### 1. Read these documents first, in this order

1. **`RefLab_Engineering_Delivery_Protocol_EN.md` — read it IN FULL.** It is the permanent, binding engineering protocol for every agent on this project: access rights, the archive naming sequence, the handoff modes, the migration rules, the Debian test rules, the framework constraints, the phase-completion checklist and the reporting discipline.
2. **`RefLab_Final_Development_Roadmap_EN.md` — read the Executive Summary (§1), the Source-of-Truth and Evidence Policy (§3), the Four Binding Product Exclusions (§6), §21.1 for the decisions already approved, and then the detailed Phase 7 specification (§17, "Phase 7 — Complete search, statistics and attendance") with the phase-level acceptance criteria, its four tasks and their dependency and risk entries in §15.**
3. **Read the three completion records of this delivery**: `RefLab_Phase_06_Completion_Record_EN.md`, `RefLab_Phase_05_Completion_Record_EN.md` and `RefLab_Phase_04_Completion_Record_EN.md`. They state what the three phases before you have done, and what they have deliberately left for you — in particular the clinical content that is the laboratory's own and the three migrations that the owner has not yet applied.
4. **Do NOT read the other phases in detail.** Phases 8, 9 and 10 are preserved in the roadmap for completeness and for the phase you will later be asked to execute.

The roadmap is the authoritative master plan. The protocol is the authoritative process. Where you find a genuine conflict between the roadmap and the source code, **the source code wins for facts** and you must report the discrepancy in your completion report rather than silently choosing.

### 2. Your baseline

Your baseline is the archive that carries this prompt:

    RefLab_v03.zip

It is the delivery of Phases 4, 5 and 6 — the commercial chain, the customer document and the clinical knowledge — built on the repository commit `a825468d6b0886daff06994674389ef0186f83a0`, which carried Phases 1, 2 and 3.

**Work from that archive.** It is your sole implementation baseline. Do not revert to the Git commit and do not reconstruct the earlier phases: the archive already contains every change they made.

Extract the archive, verify that it contains the complete solution, that `RefLab.sln` and every project file are present, and that the roadmap, the protocol and this prompt are present at the root, then work on an extracted, locally editable copy outside the delivered tree.

### 3. Establish your editable working copy

- Extract the supplied archive into a **locally editable working directory** outside the owner's tree.
- Work only in that copy.
- **Never claim to have pushed changes** or modified the owner's GitHub repository.
- Preserve the supplied project structure exactly: solution layout, project files, namespaces, folder conventions, the four-project layering and the owner-run provisioning tool under `tools/`.
- **Deliver the complete modified solution as a ZIP archive** after every successfully completed phase.

### 4. Execute Phase 7 only — and execute all of it

Phase 7 is: **Complete search, statistics and attendance.** The laboratory's work-control filters, its statistical breakdowns and its attendance derivations must be delivered.

**Every task of the phase is mandatory**: P7-01 (the search criteria), P7-02 (the statistics and their presentation), P7-03 (the attendance register, the overtime and the lateness) and P7-04 (the receipt variants and the configured receipt header and footer). No task may be skipped, deferred, narrowed or partially performed. **Phase 7 is complete only when all four are complete and accepted**, and your completion report must enumerate every task with a status and completion evidence.

### 4a. The decisions that are already approved and binding

**DEC-21.11 (OPT-A)**, **DEC-21.12 (OPT-C)**, **DEC-21.10 (OPT-B)**, **DEC-21.5 (OPT-A)** are approved and implemented. This delivery took the following decisions autonomously, and they are binding until the owner overrides them:

| Decision | Option taken | Rule |
|---|---|---|
| **DEC-21.1** — the internal window password | the per-operator internal password, verified against the `SecurityWordHash` the baseline already carries; the gate applies only to an operator who has one | AD-2 |
| **DEC-21.2** — the four commercial and access controls | all four are wanted, each implemented as a configurable setting | AD-2 |
| **DEC-21.4** — the report-template family | the general layout plus a smaller set of templates | AD-2 |
| **DEC-21.6** — the printed unit | the catalogue unit governs; the entered unit is recorded and the divergence is reported | AD-2 |

**Every other decision remains open:** the statistics chart presentation (21.3), the international sensitivity index and the haematocrit constant (21.7), the age-normalisation rule (21.8) and the .NET target (21.9). **Do not preselect an option for any of them, do not treat silence as approval, and do not implement a behaviour that belongs to an open decision.** Where a task of Phase 7 touches one of them, implement everything else and report the block precisely.

### 4b. The four binding product exclusions — absolute

| ID | Excluded capability | Boundary |
|---|---|---|
| **EX-1** | SMS messaging and SMS result notification | No SMS gateway, no SMS data model, no SMS configuration, no messaging or telephony package. |
| **EX-2** | Multiple branches and multi-branch laboratory management | One laboratory site. No branch column, branch entity, branch-scoped configuration, reporting or administration, or branch switching. Multiple workstations on one network are **not** branches and remain permitted. |
| **EX-3** | Direct laboratory-analyzer integration and automatic analyzer result transmission | No analyzer protocol, connection configuration, automatic ingestion or bidirectional transmission. |
| **EX-4** | External result-sharing portals and equivalent external result-delivery platforms | No Result.com-style integration, no sharing portal, no e-mail or HTTP result delivery. |

### 5. The state you inherit — verify it, do not assume it

The three phases before you changed delivered code. Confirm each of the following by reading the code, and record what you found:

1. **The commercial chain.** The price of a test comes from the price list of the contracting party; the fallback to the catalogue price is recorded on the order row; the discount is reachable and bounded by the ceiling of the operator; the extra charge participates in the total; a payment can be amended and deleted; the commission is recorded on the order; the stock take reports the collected, the uncollected, the till and the net profit in four shapes; the currency of the laboratory governs the order, the stock take and the document.
2. **The customer document.** One composition path; the identity, the paper, the margins, the colours, the footer, the logo, the doctor and the currency come from the settings; the flag is rendered in the configured form; every document generator writes a print audit row; the document is sent to the printer of its role.
3. **The clinical knowledge and the patient record.** The reusable comment catalogue, the automatic interpretive comment, the medical background of the patient, the group ordered in one action and the removal of a member, the expected moment of the result, the correction factors and the discipline templates, the antibiotic attribute.

**Three migrations are delivered and unapplied.** The Phase 4 migration (`AddCommercialChain`), the Phase 5 migration (`AddPrintAuditDocumentKind`) and the Phase 6 migration (`AddClinicalKnowledgeAndPatientBackground`) are additive and are generated for the owner to apply. **Do not apply any migration yourself.** If your work needs a column that does not exist, generate an additive migration and record it.

### 6. The engineering rules that bind you

- **Migrations are generated, never applied.** No `dotnet ef database update`, no executed migration SQL, no schema mutation. One migration per logical change, following §13.4 of the roadmap, and update the migration tests and the model snapshot.
- **The build must stay clean**: 0 warnings, 0 errors, with `TreatWarningsAsErrors=true`.
- **Every suite passes**, and every suite you cannot execute is reported as *Not executed — environment limitation* with its reason. **Never delete, weaken, bypass or skip a test to obtain a green result.**
- **The four exclusions must be proved**, not merely respected: there is an exclusion guard in the test suite, and it must stay green.
- **The dictionary parity script must pass** after every change, and every new caption must be authorised by `Docs/ui-labels-verified.md`.
- **No new NuGet dependency, no target-framework change, no new project, no architectural rewrite** without the owner's explicit approval.
- **The reference stack is fixed**: .NET 8, WPF, MediatR 12.x, FluentValidation, EF Core 8 over SQL Server, QuestPDF, CommunityToolkit.Mvvm, xUnit.
- **The Arabic wording comes from `Docs/ui-labels-verified.md` alone.** Never invent Arabic.

### 7. Your deliverable

One archive, named **`RefLab_v04.zip`**, containing:

1. the complete solution at the final state, with no `bin/`, `obj/`, `.git/` or other build artefacts, and with `global.json` byte-identical to the baseline;
2. the updated `RefLab_Final_Development_Roadmap_EN.md`;
3. `RefLab_Engineering_Delivery_Protocol_EN.md`;
4. `RefLab_Phase_07_Completion_Record_EN.md`;
5. this file, updated as `RefLab_Phase_08_Execution_Prompt_EN.md`.

Verify the archive by extracting it to a temporary directory and confirming that the solution tree is complete and that the five companion documents are present.

Then report, in English, in this order: the task-by-task completion with its acceptance evidence and the file citations that prove it; every discrepancy between the code and the plan's stated "Current state"; the build result and the per-suite test tally, naming every unrunnable suite with its technical reason; the migrations generated, with the explicit statement that none was applied; every decision taken autonomously, with its number, the option, the rule that selected it and the tasks affected; every deviation and every change to delivered code; the limitations and everything left outstanding; and the archive's path, size, file count and extraction-verification result.

### 8. The work of Phase 7, in brief

| Task | Title | What it must deliver |
|---|---|---|
| **P7-01** | Extend the patient search to the documented criteria | Search by name, treating physician, sex, age, telephone or card number, test, period and the state of the work — not entered, not reviewed, not printed, not handed over. The existing paging contract and the existing signature stay backward compatible, and the filters are proved over a seeded dataset against the counts of the reception screen. |
| **P7-02** | Complete the statistics and their presentation | The referring-party breakdown, the account-type breakdown and the per-operator measure, added to the existing statistics, reconciling with the headline figure for the same period. **A chart is a new dependency and an owner decision (21.3): present the tables, and leave the chart alone.** |
| **P7-03** | Make the attendance register readable and derive overtime and lateness | A paged query that reads the register back, all four events recordable from the screen, and the overtime and the lateness derived by a documented, configurable domain rule — never by an invented arithmetic. The view is for the administrator. |
| **P7-04** | Complete the patient account window and the receipt variants | The compact and the itemised receipt, on the cash-desk printer, with the laboratory's configured receipt header and footer applied. The cash-desk printer is the printer role of Phase 5. |

## PROMPT ENDS
