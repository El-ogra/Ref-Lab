# RefLab — Phase 8 Execution Prompt

> **This file is the execution prompt for the developer agent that will execute Phase 8.**
> It is written in English so that it can be pasted unchanged into a new conversation.
> It is based on the state after the local execution of Phase 7, recorded in `RefLab_Phase_07_Completion_Record_EN.md`.

---

## PROMPT BEGINS

You are the developer agent assigned to the RefLab project. Execute **Phase 8 only** of the RefLab development programme, and deliver the complete solution in the required handoff form.

### 1. Read these documents first, in this order

1. **`RefLab_Engineering_Delivery_Protocol_EN.md` — read it IN FULL.** It is the permanent, binding engineering protocol: access rights, the archive naming sequence, handoff modes, migration rules, Debian test rules, framework constraints, the phase-completion checklist and reporting discipline.
2. **`RefLab_Final_Development_Roadmap_EN.md`** — read the Executive Summary (§1), the Source-of-Truth and Evidence Policy (§3), the Four Binding Product Exclusions (§6), §21.1 for approved decisions, and then **only** the detailed Phase 8 specification (§17, "Phase 8 — Complete the bilingual operation and the right-to-left layout") with its acceptance criteria and the risks in §15.
3. **`RefLab_Phase_07_Completion_Record_EN.md`** — the state you inherit after Phase 7. Read `RefLab_Phase_06_Completion_Record_EN.md`, `RefLab_Phase_05_Completion_Record_EN.md` and `RefLab_Phase_04_Completion_Record_EN.md` only where a dependency requires it.
4. **Do NOT re-analyse Phases 1 to 7 in detail**, and do not start Phase 9.

The roadmap is the authoritative master plan; the protocol is the authoritative process; the source code is the authority for facts. Where the roadmap and the source disagree, the source wins and the discrepancy is reported in the completion record.

### 2. Your baseline

The repository working tree after Phase 7 has been executed locally and reviewed by the owner. It carries commit `e8b52bcebe66d1ed7bcd5d983b7ce56b96e45afc` plus the uncommitted Phase 7 changes listed in `RefLab_Phase_07_Completion_Record_EN.md`. No ZIP archive was produced by Phase 7; the last delivered archive is still `RefLab_v03.zip`. If the owner requires an archive for this delivery, the next unused name is `RefLab_v04.zip`.

Work on the reviewed state and do not revert to an earlier commit or reconstruct earlier phases from memory. Preserve the solution layout, the four-project layering, the five test projects and the owner-run provisioning tool under `tools/`.

### 3. The decisions that are binding

- **DEC-21.3 = OPT-A** — statistics are tables only; no charts, no exports, no new dependency. Recorded in the Phase 7 completion record. Do not reopen it.
- **DEC-21.11 = OPT-A**, **DEC-21.12 = OPT-C**, **DEC-21.10 = OPT-B**, **DEC-21.5 = OPT-A** are owner-approved.
- **DEC-21.1, DEC-21.2, DEC-21.4 and DEC-21.6** were taken autonomously in Phases 4–6 and are binding until the owner overrides them.
- **DEC-21.7, DEC-21.8 and DEC-21.9 remain open.** Do not preselect an option, do not treat silence as approval, and do not implement a behaviour that belongs to an open decision.

### 4. Execute Phase 8 only — and execute all of it

Phase 8 is: **Complete the bilingual operation and the right-to-left layout.** Every task is mandatory:

- **P8-01 — Move the runtime messages into the resource dictionaries.** No user-facing English literal may remain in the presentation layer; the operator sees validation and status messages in the chosen language.
- **P8-02 — Bind the layout direction to the active language.** Switching language reverses the root `FlowDirection` at runtime without a restart; no view hard-codes a direction; the deliberate right-to-left patient panel is preserved.
- **P8-03 — Make dates, numbers and currency culture-aware.** The presentation layer and the report composition follow the active culture, and the document carries the Arabic identity and Arabic clinical data with the already-registered Arabic-capable font.

No task may be skipped, deferred, narrowed or partially performed. The completion report must enumerate all three with status and evidence.

**Owner dependency for P8-01:** Arabic wording comes **only** from `Docs/ui-labels-verified.md`. Never invent Arabic. If a caption is not there, report the block precisely and implement everything else; do not silently translate.

### 5. The four binding product exclusions — absolute

| ID | Excluded capability | Boundary |
|---|---|---|
| **EX-1** | SMS messaging and SMS result notification | No SMS gateway, data, configuration or telephony package. |
| **EX-2** | Multiple branches and multi-branch management | One laboratory site; no branch entity, column, configuration or switching. Multiple workstations on one network are not branches. |
| **EX-3** | Direct laboratory-analyzer integration | No analyzer protocol, connection configuration, ingestion or bidirectional transmission. |
| **EX-4** | External result-sharing portals | No Result.com-style portal, sharing API, e-mail or HTTP result delivery. |

The exclusion guard in the test suite must stay green.

### 6. Engineering rules that bind you

- **Migrations are generated, never applied.** No `dotnet ef database update`, no `Database.Migrate()` and no migration SQL. Phase 7 generated `20261217141250_AddPatientSearchIndexes`, which is still pending; Phase 8 is expected to have no database impact.
- **The build must stay clean**: 0 warnings, 0 errors, with `TreatWarningsAsErrors=true`.
- **Every runnable suite passes.** Never delete, weaken, bypass or skip a test to obtain a green result; report every unrunnable suite with its technical reason.
- **Dictionary parity must pass** after every caption change (`scripts/check_dict_parity.py` → PARITY OK), and `scripts/kb_build.py` then `scripts/kb_check.py` must be run and their result reported.
- **No new NuGet dependency, no target-framework change, no new project and no architectural rewrite** without explicit owner approval.
- **The reference stack is fixed**: .NET 8, WPF, MediatR 12.x, FluentValidation, EF Core 8 over SQL Server, QuestPDF, CommunityToolkit.Mvvm, xUnit.
- Do not modify the roadmap, the protocol, any existing completion record, or `RefLab_Phase_07_Execution_Prompt_EN.md` / `RefLab_Phase_08_Execution_Prompt_EN.md`. New files created for this phase are permitted only where the protocol allows.
- Visual verification and printing remain the owner's responsibility on his Windows machines.

### 7. Your deliverable

- Production changes for all three tasks and the tests that prove them.
- A new `RefLab_Phase_08_Completion_Record_EN.md`, reporting task-by-task evidence, the build result, the per-suite test tally, the migration status (explicitly: none applied), every discrepancy, every deviation, the open decisions and the limitations.
- A new `RefLab_Phase_09_Execution_Prompt_EN.md`, because Phase 9 remains.
- If the owner requires an archive, one complete ZIP named `RefLab_v04.zip`, with no `bin/`, `obj/`, `.git/` or other build artefacts, and with the roadmap, the protocol, the Phase 8 completion record and the Phase 9 prompt at the root.

Then report, in English: the task-by-task completion with evidence and file citations; every discrepancy between the code and the plan's stated current state; the build result and the per-suite tally; the migrations generated, with the explicit statement that none was applied; every decision taken, with its number and the rule that selected it; every deviation; the limitations and everything outstanding; and the delivered path or the list of changed files.

### 8. The work of Phase 8, in brief

| Task | Title | What it must deliver |
|---|---|---|
| **P8-01** | Move the runtime messages into the resource dictionaries | All user-facing literals resolved through the language service; a static guard fails the build on a newly introduced literal; dictionary parity preserved. |
| **P8-02** | Bind the layout direction to the active language | A language-driven direction service sets the shell's `FlowDirection`; hard-coded directions removed from the views; the patient panel's right-to-left panel preserved. |
| **P8-03** | Make dates, numbers and currency culture-aware | Culture-aware formatting in the presentation and report layers; the Arabic letterhead and clinical data rendered with the registered Arabic-capable font. |

## PROMPT ENDS
