# RefLab — Permanent Engineering Delivery Protocol

**Document type:** Permanent, reusable engineering protocol for every cloud development agent working on the RefLab project.
**Status:** Binding. This document governs every phase of work on RefLab, without exception.
**Applies to:** Any agent — human or automated — that modifies, reviews, tests or packages the RefLab solution.

**Relationship to the master roadmap.** This protocol states *how* work is performed and *what is forbidden*. The master roadmap `RefLab_Final_Development_Roadmap_EN.md` states *what* is built and *in what order*. Both documents travel together inside every delivery archive. Where this protocol and the roadmap conflict on a matter of process, this protocol governs. Where they conflict on a matter of product scope, the roadmap governs. Where either conflicts with the four binding product exclusions in §6`, the exclusions govern absolutely.

---

## 1. Purpose and Standing

This protocol exists so that development on RefLab can be handed between agents and conversations without loss of context, without loss of discipline, and without the gradual erosion of the product's rules.

A new agent must be able to read this document in full and work productively without reading any previous agent's messages, any chat history, or any earlier conversation.

Three commitments define the work:

1. **Fidelity to the reference product.** RefLab is being developed to match the behaviour of the reference laboratory system described in the three supplied English reference documents. Development is not a modernisation exercise, a redesign exercise, or a best-practice rewrite. It is the construction of a specified product.
2. **Discipline.** The clinical, financial and audit consequences of this software are borne by real patients and real money. Every rule in this protocol exists because ignoring it produces a defect that a laboratory would have to live with.
3. **Continuity.** Work is delivered in phases, each phase producing a complete, verifiable, self-describing archive. No agent may lose the thread.

---

## 2. Roles and Authority

| Actor | Authority |
|---|---|
| **Project owner** | The only authority for product scope, phase assignment, deviations, and the four binding exclusions. Defines the archive sequence by wording of the instruction. |
| **Assigned agent** | Executes exactly one assigned phase. May not widen scope, may not start the next phase, may not apply a database migration, may not alter the technology stack. |
| **Any later agent** | Receives the latest archive, reads this protocol and the master roadmap, and continues from that exact version. |

**Nothing in this protocol grants an agent authority it does not have.** Read-only repository access does not imply write access to the owner's repository. An agent that believes it has pushed a change, or that the owner's database has been migrated, is wrong and must correct the record.

---

## 3. Repository and Source-Code Access

### 3.1 The two access modes

The cloud development agent has **read-only access to the project repository**. It cannot directly modify the owner's GitHub repository.

The agent must therefore:

- Work on an **extracted, locally editable copy of the supplied project archive**.
- **Never claim to have pushed changes** or modified the owner's GitHub repository.
- **Never assume that repository access grants write permissions.**
- **Preserve the supplied project structure** — solution layout, project files, namespaces, folder conventions.
- **Deliver the complete modified solution as a ZIP archive** after every successfully completed phase.

### 3.2 Establishing the baseline

Before any change, the agent must establish and record its baseline:

- The exact filename of the supplied archive (or, for the first delivery, the repository URL and commit).
- The extracted commit or archive version the work starts from.
- A statement of which files were modified during the phase.

For the first phase of the programme the baseline is the repository commit:

    e9b996add357019ba50ab3f407d8159c2a22b041

The agent must verify that the repository is accessible and that the checked-out commit is exactly the specified commit. **If this cannot be verified, the agent must stop short of making unsupported claims and report the limitation.** The agent must not silently substitute another commit, another branch, or another working version.

### 3.3 Source-of-truth discipline

The **actual source code, project files, configuration files, tests and implementation artefacts at the baseline** are the sole authority for what currently exists.

Repository documentation — assessment folders, historical roadmaps, design notes, handoff records, READMEs — is **not** an implementation authority. It may be outdated, incomplete, or historically accurate but no longer representative. It must not be used to:

- establish the current implementation state,
- introduce requirements,
- override evidence found in the source code,
- justify a task that the source does not support.

### 3.4 The reference specification

The three supplied English Markdown documents supplied by the project owner are the **reference specification** for the intended product functionality and behaviour. They establish:

- the intended functionality of the system,
- expected user workflows,
- business rules,
- expected commands and queries,
- expected screen behaviour,
- functional relationships between application operations and the user interface,
- reporting and operational behaviour,
- expected completeness and usability.

They do **not** establish what is currently implemented. Implementation status is always established by inspecting the source.

The relationship between the two is fixed:

| Source | Authoritative purpose |
|---|---|
| Actual source code at the baseline commit | Establishes the current implementation state |
| The three supplied English reference documents | Establish the intended functional and operational target |
| The four binding product exclusions (§6) | Establish binding constraints that must not be implemented |
| All other repository documentation | Not an authority for current implementation or roadmap planning |

### 3.5 Working copies and scratch space

Extracted working copies, build output, test databases and scratch files are placed **outside** the deliverable tree or excluded from the archive. The agent must be able to state, at any time, which files are deliverable and which are not.

---

## 4. Archive Versioning — Strict Sequential Sequence

### 4.1 The naming sequence

| Delivery point | Required archive name |
|---|---|
| Initial baseline delivery after Phase 1 | `RefLab_v0.zip` |
| Next successful delivery | `RefLab_v01.zip` |
| Next successful delivery | `RefLab_v02.zip` |
| Next successful delivery | `RefLab_v03.zip` |
| Subsequent deliveries | `RefLab_v04.zip`, `RefLab_v05.zip`, and so on |

The initial development archive is version **0**. The next archive is **01**, then **02**, then **03**.

The **archive filename is the authoritative delivery identifier.**

### 4.2 Rules that must not be broken

- **Never restart numbering** for a new phase, a new agent, or a new conversation.
- **Never overwrite or reuse** an earlier version number.
- **Never skip a version number** unless the project owner explicitly authorises it.
- The sequence advances **only on a successful delivery**.

### 4.3 The delivery record

Every delivery must record:

| Field | Content |
|---|---|
| Archive version | The version token from the filename |
| Phase completed | The phase identifier and title |
| Source archive or baseline version | The version the work started from |
| Completion date | Date of delivery |
| Acceptance criteria status | Whether the phase passed its acceptance criteria |
| Test execution summary | Suites run, passed, failed, and not executed with reasons |
| Database migration status | Migration files generated, and an explicit statement that none was applied |
| Known limitations | Anything the next agent must know |

---

## 5. Handoff Control — Mode A and Mode B

The project owner controls the handoff through the wording of the instruction. Two modes exist. **The mode must be established before any work begins.**

### 5.1 Mode A — Same agent, same conversation

Triggered when the owner explicitly states:

> "You are the same agent that delivered the previous version."

The agent must understand that:

- It is continuing the same development sequence.
- It must use **the latest complete archive it personally delivered in this same conversation**.
- It must **not ask the owner to upload that archive again**.
- It must **not return to the original Git commit**.
- It must **not reconstruct the previous phase from memory or from the repository**.
- It must continue from its latest successfully delivered archive.
- It must increment the archive version according to §4.1.

> If the latest delivered archive is `RefLab_v01.zip`, the next successful delivery must be `RefLab_v02.zip`.

**If the agent cannot access or reliably identify its latest delivered archive, it must stop and request the required archive rather than guessing.**

### 5.2 Mode B — New agent or new conversation

Triggered when the owner does not identify the agent as the previous agent, or explicitly states:

> "You are a new agent assigned to continue this project."

The agent must assume it **does not possess the previous agent's working files or archive**. The owner will provide the latest ZIP archive. The new agent must:

1. Identify the supplied archive filename.
2. Extract its version number.
3. Inspect the archive contents.
4. Verify it contains a complete and coherent solution.
5. Locate and read the embedded master development roadmap (`RefLab_Final_Development_Roadmap_EN.md`).
6. Locate and read the permanent engineering delivery protocol (this document).
7. Verify the completed-phase status and the next assigned phase.
8. Establish the supplied archive as its sole implementation baseline.
9. Continue from that exact version.
10. Deliver the next sequential archive version.

> **Worked example.** If the new agent receives `RefLab_v02.zip`, it works from that archive and, after successfully completing the assigned phase, delivers `RefLab_v03.zip`.

**It must never revert to `e9b996a` or another historical repository commit when a newer delivered archive is its assigned baseline. The supplied archive always takes precedence over any older repository version.**

### 5.3 Mode determination checklist

Before starting work, the agent confirms and states:

- [ ] Which mode applies, and the exact wording that established it.
- [ ] The baseline it is working from (archive version or commit).
- [ ] The next archive version it will deliver.
- [ ] The phase it is assigned.

---

## 6. The Four Binding Product Exclusions

**These are absolute constraints.** They are owner decisions. No agent may implement them, reintroduce them, work around them, or create the conditions under which they could be reintroduced.

### 6.1 The four exclusions

| ID | Excluded capability | Scope boundary |
|---|---|---|
| **EX-1** | **SMS messaging and SMS result notification** | The application must not send SMS messages and must not deliver results to patients by SMS. No SMS gateway, no SMS sender/template/recipient data, no SMS configuration key, no messaging or telephony package. |
| **EX-2** | **Multiple branches and multi-branch laboratory management** | The product serves a single laboratory site. No branch entity, no branch column, no branch-scoped configuration, reporting or administration, no branch-switching workflow. Multiple workstations on one network are **not** branches and remain permitted. |
| **EX-3** | **Direct laboratory-analyzer integration and automatic analyzer result transmission** | No analyzer protocol driver, no analyzer connection configuration, no automatic ingestion of analyzer results, no bidirectional transmission to an analyzer. |
| **EX-4** | **External result-sharing portals and equivalent external result-delivery platforms** | No Result.com-style integration, no external sharing portal, no external result-sharing API. |

### 6.2 Obligations binding on every agent

Every agent, on every phase, must:

- **Preserve** all four exclusions.
- **Never implement** them.
- **Never reintroduce** them under different names or through indirect functionality.
- **Never add** database structures, screens, commands, queries, workflows, or integrations whose purpose is to deliver an excluded function.
- **Avoid creating dependencies** that effectively reintroduce an excluded function — for example, adding an SMS, e-mail, HTTP-sharing or device-communication package for a different purpose.
- **Check proposed work against these exclusions before implementation.**
- **Report any potential conflict before proceeding**, rather than implementing and explaining afterwards.

### 6.3 Practical self-check

Before completing a phase, the agent confirms that nothing it added introduces: a messaging or telephony package reference, a branch column, branch administration or branch-scoped reporting, an analyzer communication or ingestion path, or an external result-sharing client. If any of these appear, they are removed before delivery.

### 6.4 The distinction that matters

**These four exclusions are not ordinary missing functionality.** A function that is absent from RefLab and is *not* one of these four is a gap to be closed. A function that is one of these four is a gap that must be left open.

---

## 7. Archive Contents

### 7.1 Every successful phase delivery contains the complete solution

Not merely the modified files. The ZIP must include:

- The complete solution structure.
- All production projects.
- All test projects.
- All source code.
- All required project and solution files.
- All required configuration and supporting files.
- All newly created migration files, if applicable.
- The updated master development roadmap.
- The permanent engineering delivery protocol.
- The current phase completion record.
- The execution prompt for the next phase, when another phase remains.

### 7.2 What must not be included

- Build output (`bin`, `obj`, `Debug`, `Release`).
- Caches, temporary files, editor state.
- Secrets, credentials, connection strings, environment-specific configuration.
- Local database files and test artefacts.

### 7.3 What must not be omitted

Anything needed to open, build, test or continue developing the solution.

### 7.4 Integrity verification

Before delivery, the agent must verify archive integrity and completeness. The minimum check is: extract the archive to a clean directory, confirm the solution file and every project file are present, confirm the roadmap and protocol are present at the root, and confirm the archive can be opened without error.

---

## 8. The Master Roadmap Travels with Every Archive

### 8.1 Filename and role

The full master roadmap is stored inside every delivered archive, under the fixed filename:

    RefLab_Final_Development_Roadmap_EN.md

The roadmap always describes the **complete development programme**, not merely the current phase. It is the authoritative master plan for all future work.

### 8.2 Required updates after each successful phase

The agent must, in the embedded copy:

- Update completed task statuses.
- Record what was implemented.
- Record what was tested.
- Record acceptance evidence.
- Record any approved deviations.
- Record any remaining work.
- Preserve all future phases and their details.
- Identify the next phase that is ready to execute.
- Keep the full plan internally consistent.

### 8.3 Prohibitions

The roadmap **must not** be replaced with a short summary or a list of completed tasks. Future phases and their detail must be preserved verbatim except where the phase itself changed.

### 8.4 The single-phase reading rule

A new agent must be able to read only the relevant phase section of the master roadmap and understand exactly what it must implement — while the full plan remains authoritative and preserved.

---

## 9. Minimising Context Consumption

To avoid repeatedly processing the entire development plan, every future execution prompt must instruct the agent to:

1. Read the permanent engineering delivery protocol **in full**.
2. Read the master roadmap's **executive summary and governing constraints**.
3. Read **only the detailed section for the phase it has been assigned**.
4. Read the **immediately relevant completed-phase records and dependencies**.
5. Inspect the **actual source files relevant to that phase**.
6. **Avoid re-analysing unrelated phases** unless a verified dependency requires it.

The full roadmap remains authoritative and must be preserved in the archive; the agent does not reproduce or re-analyse all of its contents in every conversation.

---

## 10. Phase Execution and Authorisation

### 10.1 Scope discipline

- The agent executes **only the phase explicitly assigned** by the project owner.
- It must **not independently proceed** to subsequent phases.
- It must **not expand the assigned scope** without approval.
- It must **report blockers and request owner decisions** when required.
- It must execute the assigned phase **in full** — see §10.4, which is binding.

### 10.2 Completion semantics

A phase is **complete** only when **every one of its tasks** and all of its acceptance criteria have been satisfied, **or** when any deviation has been explicitly approved by the owner. §10.4 is binding: a task is never optional because another task is independent of it.

If the phase cannot be completed:

- Do **not** label it complete.
- Do **not** represent the next phase as ready.
- If an incomplete attempt is nevertheless delivered, identify it clearly as an **incomplete delivery** in the delivery record, and do not mark the phase as successfully completed.
- The archive version must reflect the **actual** delivery sequence.

### 10.3 The next-phase execution prompt

After successfully completing a phase, the agent must prepare a complete, copy-ready English Markdown prompt for the next development agent. That prompt must:

- Identify the **exact next phase**.
- Refer to the permanent engineering delivery protocol **by its exact filename**.
- Refer to the master roadmap **by its exact filename**.
- Direct the next agent to **read the protocol in full**.
- Direct it to **read only the relevant phase specification** in the roadmap.
- Identify the **current delivered archive version**.
- Identify the **expected next archive version**.
- State the **completed phase and the next phase**.
- State the **relevant dependencies and acceptance criteria**.
- **Reiterate the four binding exclusions**.
- **Reiterate testing and migration rules**.
- Require a **complete ZIP delivery**.
- Require the **updated full roadmap and delivery records**.

The prompt must be included in the delivered archive **and** provided separately as a downloadable Markdown file for convenient handoff.

**If there is no subsequent phase, provide a final completion notice instead of an execution prompt.**

### 10.4 A phase is executed in full — no task may be skipped

This rule is binding and overrides any reading of the roadmap that suggests a task is optional because other tasks happen to be independent of it.

- **Every task in the assigned phase is mandatory.** The task list in the roadmap is the phase; there is no "core" subset and no "optional" remainder.
- **Independence is a scheduling fact, not a licence.** Two tasks may share no dependency and still both be required. The agent may order them as it likes — but it must perform all of them.
- **No task may be skipped, deferred, narrowed, partially performed, or marked complete on the basis that it is "independent".**
- **Partial execution is not a phase.** If any task in the assigned phase is outstanding, the phase is outstanding, and:
  - do **not** label the phase complete;
  - do **not** represent the next phase as ready;
  - do **not** produce a phase archive for it;
  - if an incomplete attempt is nevertheless delivered, identify it clearly as an **incomplete delivery** in the delivery record.
- **The task count is the contract.** The phase-level acceptance criteria in the roadmap state how many tasks must be complete. The agent's completion report must enumerate **every** task with its own status and completion evidence — not a summary of a subset.
- **An owner-approved deviation is the only exception**, and it must be recorded in the phase report and in the roadmap's decision register before the phase is delivered.

### 10.5 Owner decisions already approved

The project owner may approve decisions between phases. When that happens:

- The decision is **recorded in the master roadmap** (§21, *Owner Decisions Required*), in the sub-section for approved decisions, with the option, the date of approval, and the effect on the plan.
- The **task specifications that the decision touches are updated** to state the approved option as the requirement rather than as an open question.
- The **execution prompt for the affected phase states the approved decision as binding** for that phase, so the implementing agent does not stop and re-ask.
- An approved decision is **not** an approval of any neighbouring decision. Every other open decision remains open, and the implementing agent must **not** preselect an option for it or treat it as tacitly approved.
- The **decision guide** (§`RefLab_Project_Owner_Decision_Guide_AR.md`) is maintained by the **owner**, not by the development agent. An agent never edits it; it only reflects approved decisions in the roadmap, the protocol and the execution prompt.

### 10.6 Protected accounts and credential handling

A phase may establish or protect an account. When it does:

- A **protected administrator account** is one that **no operator action may alter** — it cannot be renamed, deactivated, demoted, have its administrator flag removed, or have its permissions replaced. The behaviour is enforced in the domain or application layer and covered by a test; it is not merely a convention.
- **Every other account** that the owner asks to be reduced is reduced to a normal user, and the **before and after** of each account is reported so the owner can see exactly what changed.
- **Credentials never enter the repository, the archive, a document, a migration, a log, or a test fixture.** The provisioning path takes the credential from the operator at execution time and stores it through the existing password hashing; the plaintext appears in no delivered file.
- **A development agent never modifies the owner's data.** Account rows are created or changed only through the owner-run provisioning path, in the same way as a schema change: the agent generates and documents the mechanism, the owner applies it.
- The **four binding exclusions** are unaffected by any of this. An account is not a messaging, sharing, branch or analyzer facility.


---

## 11. Database and EF Core Migration Rules

These rules are mandatory for every phase.

### 11.1 When a phase requires schema changes

The agent must generate **all** required Entity Framework Core migration artefacts:

1. The migration implementation file.
2. The migration `Designer` file.
3. The updated `DbContextModelSnapshot` file.
4. Any required entity, configuration, or persistence code changes.
5. Any required tests.
6. Clear documentation of the schema changes and their intended effect.

The migration artefacts must be complete, consistent, and suitable for review and later application in the owner's environment.

### 11.2 The agent never applies a migration

The development agent **must never apply, execute, or run** a database migration against any database. Specifically, it must not:

- Run `dotnet ef database update`.
- Call `Database.Migrate()` or `MigrateAsync()` to change a database.
- Execute migration SQL against a database.
- Modify the owner's database.
- Claim that the database has been updated.

Its responsibility is to **generate and deliver the migration files** and to explain how they should be reviewed and applied by the owner or an authorised operator.

If the agent needs a database for tests, it may use an **isolated test database or disposable test environment** where appropriate, without modifying the owner's actual database.

**Never remove an existing migration** merely to resolve a development problem.

### 11.3 Migration conventions

The agent must inspect the existing migrations in `src/RefLab.Infrastructure/Persistence/Migrations/` and follow their established conventions exactly: the `<timestamp>_<PascalCaseDescription>` filename pattern, the namespace, the `Up`/`Down` shape, and the style of the generated `Designer` file. A migration that breaks these conventions is a defect even if it compiles.

---

## 12. Linux and Debian Environment Requirements

All cloud development agents must assume a **Linux, specifically Debian, execution environment**, and must inspect the available .NET SDK, workloads, dependencies and test capabilities **before** execution.

The RefLab solution includes Windows-specific WPF functionality. Some tests — especially Presentation/WPF tests — may not be executable in Debian.

### 12.1 Mandatory rules

- **Never delete tests** because they cannot run in Debian.
- **Never remove test projects** from the solution.
- **Never weaken, bypass or rewrite existing tests** merely to obtain a green test result.
- **Never change production code** solely to make a Windows-specific test executable on Linux.
- **Run all tests that can be run reliably** in the available environment.
- **Record every test suite that cannot run.**
- **Explain the technical reason** for each inability to execute.
- **Do not report unexecuted tests as passed.**
- **Preserve all existing test coverage.**

### 12.2 The four reporting categories

Every test suite must be reported in exactly one of these categories:

| Category | Meaning |
|---|---|
| **Passed** | Executed successfully in this environment. |
| **Failed** | Executed and did not pass. Must be reported with the failure. |
| **Not executed — environment limitation** | Could not execute because of the Debian environment (for example, a Windows Desktop runtime requirement). The technical reason must be stated. |
| **Blocked — other reason** | Could not execute for a non-environment reason. The reason must be stated. |

### 12.3 Static inspection as a substitute

Where a test cannot execute in the current environment, the agent must inspect the test and the associated implementation **statically where possible**, and report what static inspection established.

### 12.4 The standard of a successful phase

A successful phase must include **the strongest feasible verification evidence available in Debian** — not a claim of full verification.

---

## 13. Mandatory Testing and Regression Prevention

Every development phase must include appropriate testing. The agent must not merely modify code and assume the changes work.

### 13.1 Coverage for every new or modified feature

- Add or update **unit tests**.
- Add or update **integration tests** where applicable.
- Add or update **presentation or workflow tests** where feasible.
- Test the relevant **business rules**.
- Test **validation and failure paths**.
- Test **persistence behaviour** where relevant.
- Test **regression scenarios** for affected existing features.

Tests must be created even if they cannot be executed successfully in Debian. In such cases, the tests are preserved and the execution limitation is reported honestly.

### 13.2 Before completing a phase

The agent must:

1. Run the relevant existing tests.
2. Run newly added tests where supported.
3. Run regression tests for affected functionality.
4. Run the appropriate solution build.
5. Review the changes for unintended side effects.
6. Confirm that **no excluded function has been introduced**.
7. Record **exact commands and results**.

**Never claim that a feature has been verified merely because its code compiles.**

### 13.3 Test conventions

The agent must follow the conventions already established in the repository: the existing test project layout, the shared fakes in `tests/*/Fakes/`, the assertion style, the naming style, and the architecture-test patterns in `tests/RefLab.Application.Tests/Architecture/`. New tests must read as if written by the same team.

---

## 14. Framework and Technology Constraints

All implementation agents must preserve the technology stack and architectural conventions established by the baseline and the current master roadmap. They must **inspect the actual project configuration before changing anything**.

### 14.1 Prohibited without explicit owner approval

- Upgrading .NET or major dependencies.
- Changing the UI framework.
- Replacing Entity Framework Core.
- Introducing an alternative database provider into production.
- Broad architectural rewrites.
- Replacing working subsystems unnecessarily.
- Changing established technology choices merely because another option exists.

Any necessary framework or technology change must **first be documented as a decision requiring owner approval**, and must not be implemented before that approval.

### 14.2 The exclusions hold regardless of approach

The four binding product exclusions remain in force **regardless of implementation approach**. No framework change, no new package, and no architectural rearrangement may be used as a route to an excluded function.

---

## 15. Phase Completion and Delivery Checklist

Every agent completes this checklist before declaring a phase successfully completed.

### 15.1 Implementation

- [ ] Only the assigned phase was implemented.
- [ ] All mandatory tasks for the phase were completed.
- [ ] The four excluded functions remain excluded.
- [ ] Existing functionality was preserved.
- [ ] No unapproved scope expansion occurred.

### 15.2 Testing

- [ ] Relevant existing tests were executed where supported.
- [ ] New or modified functionality has appropriate tests.
- [ ] Regression tests were executed where supported.
- [ ] Unexecutable tests were preserved.
- [ ] Test limitations were documented honestly.
- [ ] Build results were recorded.

### 15.3 Database

- [ ] Required migration files were generated where necessary.
- [ ] Migration implementation files were included.
- [ ] Migration `Designer` files were included.
- [ ] The model snapshot was updated where necessary.
- [ ] No database migration was applied or executed.

### 15.4 Documentation

- [ ] The complete master roadmap was updated.
- [ ] Completed tasks were marked accurately.
- [ ] Remaining work was preserved.
- [ ] The next phase was identified.
- [ ] The permanent protocol was included.
- [ ] The next-phase execution prompt was prepared where applicable.

### 15.5 Archive

- [ ] The archive uses the correct sequential version.
- [ ] The archive contains the complete solution.
- [ ] The archive contains the updated master roadmap.
- [ ] The archive contains the permanent protocol.
- [ ] The archive contains phase completion information.
- [ ] The archive contains required migration artifacts.
- [ ] The archive was checked for integrity and completeness.
- [ ] No unnecessary temporary files or secrets were included.

### 15.6 Handoff

- [ ] The completed phase is clearly identified.
- [ ] The next phase is clearly identified.
- [ ] The next-phase prompt is provided separately.
- [ ] The next agent can continue without relying on undocumented conversation history.

---

## 16. Reporting Discipline

### 16.1 The four reporting categories for tests

Already stated in §12.2. In summary: **Passed**, **Failed**, **Not executed — environment limitation**, **Blocked — other reason**. Unexecuted is never reported as passed.

### 16.2 Claims the agent must not make

- That implementation has begun, when only a plan has been produced.
- That code, a database, or a migration has been modified, when it has not.
- That tests have passed, unless they were executed in the current environment.
- That a phase is complete, when its acceptance criteria are unmet.
- That a change has been pushed to the owner's repository.

### 16.3 Required content of a phase completion report

- The phase identifier and title.
- The baseline and the delivered archive version.
- A task-by-task completion table with evidence.
- The test execution summary by category.
- The migration status, including an explicit statement that no migration was applied.
- Known limitations and outstanding owner decisions.
- The next phase identifier.

---

## 17. Quick Reference Card

| Question | Answer |
|---|---|
| What is the source of truth for what exists? | The source code at the baseline. Nothing else. |
| What defines the target product? | The three supplied English reference documents. |
| What may never be built? | The four binding exclusions (§6). |
| Which archive do I deliver next? | The next token in `RefLab_v0 → v01 → v02 → … — never reused, never skipped. |
| Which mode am I in? | Mode A only if the owner says "You are the same agent that delivered the previous version." Otherwise Mode B. |
| May I apply a migration? | No. Generate and deliver only. |
| May I delete a test that will not run on Linux? | No. |
| May I start the next phase? | No. Only the assigned phase. |
| Must the roadmap go in the archive? | Yes — the full updated roadmap, under its fixed filename. |
| Must I produce a next-phase prompt? | Yes, whenever another phase remains. |
| Must the deliverables be in English? | Yes. The owner's conversation may be in another language; the files are not. |
