# RefLab — Phase 2 Execution Prompt

> **This file is the execution prompt for the cloud development agent that will execute Phase 2.**
> It is written in English so that it can be pasted unchanged into a new conversation.
> It is included in the archive `RefLab_v0.zip`, which is the baseline for Phase 2.

---

## PROMPT BEGINS

You are the cloud development agent assigned to the RefLab project. Execute **Phase 2 only** of the RefLab development programme, and deliver the complete solution as the next archive in the sequence.

### 1. Read these documents first, in this order

1. **`RefLab_Engineering_Delivery_Protocol_EN.md` — read it IN FULL.** It is the permanent, binding engineering protocol for every agent on this project. It governs your access rights, the archive naming sequence, the handoff modes, the migration rules, the Debian test rules, the framework constraints, the phase-completion checklist and the reporting discipline. Read it completely before you touch anything.
2. **`RefLab_Final_Development_Roadmap_EN.md` — read the Executive Summary (§1), the Source-of-Truth and Evidence Policy (§3), the Four Binding Product Exclusions (§6), and then read the detailed Phase 2 specification (§17, "Phase 2 — Make the completed application operations reachable") together with the phase-level acceptance criteria, the nine Phase 2 tasks P2-01 through P2-09, and their dependency and risk entries in §15.**
3. **Read the Phase 1 completion record** `RefLab_Phase_01_Completion_Record_EN.md`, which is in this archive. It states what Phase 1 implemented, what it changed in the behaviour of the product, and what it left to Phase 2.
4. **Do NOT read the other phases in detail.** Phase 3 through Phase 9 are preserved in the roadmap for completeness and for the phase you will later be asked to execute. Reading them now wastes context and risks you expanding your scope. Come back to them when a phase is assigned to you.

The roadmap is the authoritative master plan. The protocol is the authoritative process. Where you find a genuine conflict between the roadmap and the source code, **the source code wins for facts** and you must report the discrepancy in your completion report rather than silently choosing.

### 2. Your baseline

Your baseline is the archive that carries this prompt:

    RefLab_v0.zip

It is the delivery of Phase 1, "Repair the inert screens, the unsafe financial operations and the authorisation gaps", and it was built from the repository commit `e9b996add357019ba50ab3f407d8159c2a22b041`.

**Work from that archive.** It is your sole implementation baseline. Do not revert to the original Git commit and do not reconstruct Phase 1 from the repository or from memory: the archive already contains every change Phase 1 made, and the repository does not.

Extract the archive, verify that it contains the complete solution, that `RefLab.sln` and every project file are present, and that the roadmap and this protocol are present at the root, then work on an extracted, locally editable copy outside the delivered tree.

### 3. Establish your editable working copy

You have **read-only** access to the owner's repository and cannot push to it. Therefore:

- Extract the supplied archive into a **locally editable working directory** outside the owner's tree.
- Work only in that copy.
- **Never claim to have pushed changes or modified the owner's GitHub repository.**
- Preserve the supplied project structure exactly: solution layout, project files, namespaces, folder conventions, the four-project layering and the owner-run provisioning tool under `tools/`.
- **Deliver the complete modified solution as a ZIP archive** after every successfully completed phase.

### 4. Execute Phase 2 only — and execute all of it

Phase 2 is: **Make the completed application operations reachable.** It depends on Phase 1, which is complete, and it contains **nine** tasks:

| Task | Title |
|---|---|
| P2-01 | Correct the order-identifier query's parameter order, then expose it |
| P2-02 | Expose the combined enter-and-issue workflow |
| P2-03 | Expose the patient invoice, the identity card and the empty report |
| P2-04 | Expose the work sheets |
| P2-05 | Add the per-patient consolidated report as a new operation |
| P2-06 | Expose the clinical-knowledge administration |
| P2-07 | Build the patient-history capture and the history report |
| P2-08 | Expose the reference-value refresh, the derived-value write-back and the INR query |
| P2-09 | Repair the clinical-profile creation and validate the clinical catalogues |

Each task's specification in the roadmap states its current state, its expected target behaviour, the exact problem, the required implementation, the probable file locations, its dependencies, its database impact, its unit / integration / UI / regression test requirements, its acceptance criteria, its completion evidence, its risks, and its boundaries. **Execute all nine.** If a task's file locations are labelled as unverified, confirm them by inspection before editing — do not invent paths.

**Do not proceed to Phase 3. Do not expand the scope of Phase 2 without the owner's approval.** If you believe something outside Phase 2 must be done, report it as a recommendation.

Phase 2 makes **no database change**. If you find yourself needing a schema change, that is a blocker: report it and request a decision rather than implementing it.

**The phase is executed in full — every one of the nine tasks is mandatory.** Independence between tasks is a scheduling fact, not a licence: no task may be skipped, deferred, narrowed, partially performed, or reported as done on the grounds that it does not depend on another. **Phase 2 is complete only when all nine tasks are complete and accepted.** If any task is outstanding, the phase is outstanding, no phase archive is produced, and the next phase is not ready. Your completion report must enumerate **all nine tasks** with a status and completion evidence for each.

### 4a. What Phase 1 left you — read this before you plan

Phase 1 changed the behaviour of the product in ways that Phase 2 must preserve and, in one case, satisfy:

- **The screen-wiring, command-reachability and operation-reachability guards exist.** They live in `tests/RefLab.Application.Tests/Architecture/`. The operation-reachability test currently carries an **explicit, reviewed allow-list** of the twenty operations that Phase 2 is to expose. Phase 2 acceptance criterion (c) requires that test to pass with an **empty allow-list**: as you expose each operation, remove it from the allow-list. The allow-list is the phase's own to-do list — read it first.
- **The order-test mutators are now release-guarded (P1-16).** A mutator refuses to change a result that has been reviewed, printed or handed over. **P2-08 — the reference-value refresh — is the sanctioned path** for a reference-snapshot change and must satisfy the new guard rather than bypass it. Do not weaken or remove the guard to make P2-08 work.
- **The administrator model is materialised (P1-13, owner decision DEC-21.11 = OPT-A).** An account flagged `IsAdministrator` receives all fifteen permissions when its session is established. There is exactly one administrator model in the codebase. Preserve it.
- **The audit identity is the operator id and the operator name (P1-15, owner decision DEC-21.12 = OPT-C).** Preserve it on every operation you expose.
- **The laboratory-wide reads are permission-gated (P1-08).** `GetLaboratoryStatisticsQuery` and `GetPerformanceStatisticsQuery` require `ViewStatistics`; `GetPrintAuditTrailQuery` requires `ManageSettings`; `FollowUpCaseQuery` requires `SearchPatients`; the attendance write requires authentication. Do not widen a gate to make a screen work, and do not narrow one.
- **The account `developer` is protected (P1-17).** No operator action may modify it. The owner-run provisioning path is `tools/RefLab.Provisioning`. Phase 2 must not change it, and must not create a credential anywhere.
- **The hand-over settles the account (P1-04) and the payment amount is bounded (P1-12).** Exposing a document or a work sheet must not reopen either path.
- **`GetReferenceRangeForPatientQuery` and `GetClinicalRuleDefinitionsQuery` carry no permission, and that is deliberate** (roadmap §20.3): they are catalogue reads that every operator legitimately needs. Do not add a permission to them.

### 4b. Owner decisions

**Only two owner decisions are approved: DEC-21.11 = OPT-A and DEC-21.12 = OPT-C.** Both are already implemented by Phase 1 and both are binding. Every other decision in roadmap §21.2 — the internal window password, the four commercial controls, the statistics chart presentation, the report-template family scope, the accession-number re-use rule, the printed unit, the INR formula, the age-normalisation rule, the qualitative outcome vocabulary and the .NET target — **remains open**.

Do not preselect an option for any of them, do not treat silence as approval, and do not implement a behaviour that belongs to an open decision. If one of them blocks the task you are working on, implement everything else and report the block. The only item the roadmap allows to be deferred *within* Phase 2 with the owner's approval is the multi-patient history document (D-6 in §20.2), and only if the history capture and the single-patient history report are delivered.

### 4c. The four binding product exclusions — absolute

These are owner decisions. They are **not** gaps to be closed, and they must not appear in your backlog:

| ID | Excluded capability | Boundary |
|---|---|---|
| **EX-1** | SMS messaging and SMS result notification | No SMS gateway, no SMS data model, no SMS configuration, no messaging or telephony package. |
| **EX-2** | Multiple branches and multi-branch laboratory management | One laboratory site. No branch column, branch entity, branch-scoped configuration, reporting or administration, or branch switching. Multiple workstations on one network are **not** branches and remain permitted. |
| **EX-3** | Direct laboratory-analyzer integration and automatic analyzer result transmission | No analyzer protocol, connection configuration, automatic ingestion or bidirectional transmission. |
| **EX-4** | External result-sharing portals and equivalent external result-delivery platforms | No Result.com-style integration, no sharing portal, no e-mail or HTTP result delivery. |

Preserve all four, never implement them, never reintroduce them under another name or indirectly, never add a dependency that would effectively reintroduce one, and check your proposed work against them before you implement. Report any potential conflict before proceeding.

### 5. Testing requirements

- Add or update **unit tests** for every new or modified behaviour.
- Add or update **integration tests** where applicable.
- Add or update **presentation or workflow tests** where feasible.
- Test the relevant **business rules**, the **validation and failure paths**, and the **persistence behaviour** where relevant.
- Add **regression tests** for the affected existing functionality.
- **A handler that writes must be proven by an integration test that writes it**, not only by an application test. The application test suite's fake `DbContext` cannot model EF Core's entity-state machine. See section 14.4 of the roadmap.
- Follow the conventions already in the repository: the existing test project layout, the shared fakes under `tests/*/Fakes/`, the assertion and naming style, and the architecture-test patterns in `tests/RefLab.Application.Tests/Architecture/`.

**Debian rules (mandatory).**

- The environment is Linux/Debian. Inspect the available .NET SDK and test capabilities before you start.
- The presentation test project targets `net8.0-windows10.0.17763.0` and needs `Microsoft.WindowsDesktop.App`, which is normally unavailable on Debian. **Never delete, remove, weaken, bypass or rewrite a test to make it run, and never remove a test project from the solution. Never change production code solely to make a Windows-specific test executable on Linux.**
- Run every suite that can be run reliably. Report each suite in exactly one of four categories: **Passed**, **Failed**, **Not executed — environment limitation** (with the technical reason), or **Blocked — other reason**.
- **Never report an unexecuted test as passed.** A successful phase means the strongest feasible verification evidence available in Debian, with the limitations stated honestly.

### 6. Database and migration rules

Phase 2 requires **no** schema change. The general rules still apply to anything you touch:

- If a schema change were to become necessary, **generate** all EF Core migration artefacts — the migration implementation file, the `Designer` file and the updated `DbContextModelSnapshot` — and follow the conventions of the existing six migrations in `src/RefLab.Infrastructure/Persistence/Migrations/`.
- **Never apply, execute or run a migration against any database.** Do not run `dotnet ef database update`, do not call `Database.Migrate()`/`MigrateAsync()` to change a database, do not execute migration SQL, do not modify the owner's database, and never claim that the database has been updated.
- Never remove an existing migration to resolve a development problem.
- Note: `dotnet-ef` is **not** present in the repository as a local tool; install it explicitly if you need it. The design-time factory `src/RefLab.Infrastructure/Persistence/RefLabDbContextFactory.cs` already exists, so scaffolding does not require a reachable database.

### 7. Framework and technology constraints

Preserve the existing stack and conventions: .NET 8, WPF, CommunityToolkit.Mvvm, MediatR 12.x, FluentValidation, EF Core with the SQL Server provider, QuestPDF, xunit, and the four-project layering enforced by the architecture tests.

Without **explicit owner approval** you must not: upgrade .NET or major dependencies, change the UI framework, replace EF Core, introduce an alternative production database provider, perform a broad architectural rewrite, replace a working subsystem, or add a new dependency. If you believe a change is necessary, document it as a decision requiring owner approval **in your completion report** and do not implement it.

### 8. Deliver the archive

If **all nine tasks** of Phase 2 are successfully completed, deliver the complete solution as:

    RefLab_v01.zip

`RefLab_v0.zip` is the archive you were given and the archive before yours. **Never reuse or skip a version number.** The next archive will be `RefLab_v02.zip`, then `RefLab_v03.zip`, and so on.

**There is no archive for a partial phase.** If any of the nine tasks is outstanding, the phase is outstanding: do not produce `RefLab_v01.zip`, do not report the phase as complete, and do not represent Phase 3 as ready. If you deliver an incomplete attempt anyway, label it clearly as an **incomplete delivery** in the delivery record and state exactly which tasks are outstanding.

The archive must contain the **complete solution**, not merely the modified files:

- the complete solution structure, all production projects, all test projects, all source code, all project and solution files, all required configuration and supporting files, and the owner-run provisioning tool under `tools/`;
- any newly created migration files, if applicable (none are expected in Phase 2);
- **the updated full master roadmap** `RefLab_Final_Development_Roadmap_EN.md` — the complete programme, not a summary;
- **the permanent engineering delivery protocol** `RefLab_Engineering_Delivery_Protocol_EN.md`;
- the Phase 2 completion record;
- the Phase 3 execution prompt, since Phase 3 remains.

Do not include build output, temporary files, caches, secrets, local database files or environment-specific credentials. Do not omit anything needed to open, build, test or continue developing the solution. **Verify the archive's integrity and completeness by extracting it to a clean directory before you deliver it.**

### 9. Update the master roadmap inside the archive

After your changes, update the embedded `RefLab_Final_Development_Roadmap_EN.md`:

- mark each Phase 2 task's status accurately;
- record what was implemented, what was tested and the acceptance evidence;
- record any approved deviation;
- record any remaining work;
- **preserve all of Phases 1 and 3 to 9 in full** — do not replace the roadmap with a summary or a list of completed tasks;
- keep the plan internally consistent;
- identify Phase 3 as the next phase ready to execute.

### 10. Report your work

Your completion report to the owner must state:

- the **phase** completed and the **archive version** delivered;
- the **baseline** you worked from;
- a **task-by-task table** covering **all nine tasks** (P2-01 … P2-09) with a status and completion evidence for each;
- the **test execution summary**, with every suite in one of the four reporting categories;
- the **build result**;
- the **migration status**, including an explicit statement that **no migration was applied**;
- the **known limitations** and anything you could not verify in this environment;
- the **outstanding owner decisions** that affect the next phases — with an explicit statement that only DEC-21.11 and DEC-21.12 are approved and that no other option has been taken;
- the **next phase** and the next archive version.

Do not claim that implementation has begun beyond what you actually completed. Do not claim that any code, database or migration was modified when it was not. Do not claim that tests passed unless you executed them.

---

## PROMPT ENDS

---

### Notes for the project owner *(not part of the prompt sent to the agent)*

- **Archive sequence.** Phase 1 delivered `RefLab_v0.zip`. The next agent, in the same conversation or a new one, delivers `RefLab_v01.zip`, and so on. The filename is the authoritative delivery identifier.
- **Handoff modes.** If you tell the next agent *"You are the same agent that delivered the previous version"*, it continues from the latest archive it personally delivered and does not need the file again. If you do not say that — or you say *"You are a new agent assigned to continue this project"* — it assumes it holds none of the previous agent's files and starts from the archive you supply, never from the original commit.
- **Decisions already approved.** DEC-21.11 (administrator model) is approved as **OPT-A**, and DEC-21.12 (audit identity) is approved as **OPT-C**. Both are implemented by Phase 1 and both are binding. Every other decision remains open.
- **The protected account.** Phase 1 established the `developer` administrator account and protects it against every operator mutation. The credential is deliberately absent from every document and from the delivered archive — the owner-run provisioning path asks for it at execution time.
- **Readiness.** Phase 2 depends on Phase 1, which is complete and accepted.
