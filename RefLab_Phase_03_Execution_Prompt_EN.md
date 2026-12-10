# RefLab — Phase 3 Execution Prompt

> **This file is the execution prompt for the cloud development agent that will execute Phase 3.**
> It is written in English so that it can be pasted unchanged into a new conversation.
> It is included in the archive `RefLab_v01.zip`, which is the baseline for Phase 3.

---

## PROMPT BEGINS

You are the cloud development agent assigned to the RefLab project. Execute **Phase 3 only** of the RefLab development programme, and deliver the complete solution as the next archive in the sequence.

### 1. Read these documents first, in this order

1. **`RefLab_Engineering_Delivery_Protocol_EN.md` — read it IN FULL.** It is the permanent, binding engineering protocol for every agent on this project. It governs your access rights, the archive naming sequence, the handoff modes, the migration rules, the Debian test rules, the framework constraints, the phase-completion checklist and the reporting discipline. Read it completely before you touch anything.
2. **`RefLab_Final_Development_Roadmap_EN.md` — read the Executive Summary (§1), the Source-of-Truth and Evidence Policy (§3), the Four Binding Product Exclusions (§6), and then read the detailed Phase 3 specification (§17, "Phase 3 — Persistence foundations: concurrency, atomic sequences and schema convergence") together with the phase-level acceptance criteria, the five Phase 3 tasks P3-01 through P3-05, and their dependency and risk entries in §15.**
3. **Read the Phase 2 completion record** `RefLab_Phase_02_Completion_Record_EN.md` and the Phase 1 completion record `RefLab_Phase_01_Completion_Record_EN.md`, which are in this archive. Between them they state the schema work that Phase 1 and Phase 2 deliberately left for Phase 3.
4. **Do NOT read the other phases in detail.** Phase 4 through Phase 9 are preserved in the roadmap for completeness and for the phase you will later be asked to execute. Come back to them when a phase is assigned to you.

The roadmap is the authoritative master plan. The protocol is the authoritative process. Where you find a genuine conflict between the roadmap and the source code, **the source code wins for facts** and you must report the discrepancy in your completion report rather than silently choosing.

### 2. Your baseline

Your baseline is the archive that carries this prompt:

    RefLab_v01.zip

It is the delivery of Phase 2, "Make the completed application operations reachable", which was built on Phase 1, `RefLab_v0.zip`, which was built from the repository commit `e9b996add357019ba50ab3f407d8159c2a22b041`.

**Work from that archive.** It is your sole implementation baseline. Do not revert to the original Git commit and do not reconstruct Phase 1 or Phase 2 from the repository or from memory: the archive already contains every change those phases made.

Extract the archive, verify that it contains the complete solution, that `RefLab.sln` and every project file are present, and that the roadmap and this protocol are present at the root, then work on an extracted, locally editable copy outside the delivered tree.

### 3. Establish your editable working copy

You have **read-only** access to the owner's repository and cannot push to it. Therefore:

- Extract the supplied archive into a **locally editable working directory** outside the owner's tree.
- Work only in that copy.
- **Never claim to have pushed changes or modified the owner's GitHub repository.**
- Preserve the supplied project structure exactly: solution layout, project files, namespaces, folder conventions, the four-project layering and the owner-run provisioning tool under `tools/`.
- **Deliver the complete modified solution as a ZIP archive** after every successfully completed phase.

### 4. Execute Phase 3 only — and execute all of it

Phase 3 is: **Persistence foundations: concurrency, atomic sequences and schema convergence.** It contains **five** tasks:

| Task | Title |
|---|---|
| P3-01 | Add a concurrency token to the concurrently edited aggregates |
| P3-02 | Make the report sequence a single database-backed series |
| P3-03 | Make the payment number unique and the identifiers safe |
| P3-04 | Consolidate the remaining schema changes into one migration set |
| P3-05 | Protect the accession number and the barcode, and establish the rounding evidence |

Each task's specification in the roadmap states its current state, its expected target behaviour, the exact problem, the required implementation, the probable file locations, its dependencies, its database impact, its unit / integration / UI / regression test requirements, its acceptance criteria, its completion evidence, its risks, and its boundaries. **Execute all five.** If a task's file locations are labelled as unverified, confirm them by inspection before editing — do not invent paths.

**This is the only phase of the programme that changes the schema.** Do not proceed to Phase 4. Do not expand the scope of Phase 3 without the owner's approval. If you believe something outside Phase 3 must be done, report it as a recommendation.

**The phase is executed in full — every one of the five tasks is mandatory.** No task may be skipped, deferred, narrowed, partially performed, or reported as done on the grounds that it does not depend on another. **Phase 3 is complete only when all five tasks are complete and accepted.** Your completion report must enumerate **all five tasks** with a status and completion evidence for each.

### 4a. The schema work that Phases 1 and 2 left for you

The two phases before you deliberately made **no** schema change, and recorded the schema work they imply. Read the two completion records and carry it out:

- **The audit identity (P1-15, owner decision DEC-21.12 = OPT-C).** The payment and the audit attributes that already carried an operator name now carry the operator **id** alongside it, and those properties are **excluded from the EF model** so that the schema did not change. Phase 3 maps them:
  - `Payments`: nullable `OperatorId int NULL` (the stable reference) and `OperatorName nvarchar(128) NULL` (the readable snapshot).
  - `OrderTests`: nullable `int` columns `CreatedByOperatorId`, `EditedByOperatorId`, `PreviousUserOperatorId`, `PrintedByOperatorId`, `HandedOverByOperatorId`.
  - `PatientOrders`: the nullable `int` column `CreatedByOperatorId`.
  - **Existing rows are backfilled as unknown** — a null operator id and the name `unknown` — and the migration must record that it did so, so that a backfilled row is never mistaken for a real attribution.
- **The payment number (P1-04).** The allocation now lives in one service, `IPaymentNumberAllocator`, whose implementation Phase 3 replaces with a database-backed sequence and a unique index. The application layer takes no part in that change.
- **The three identifier allocations that could not be translated (reported by Phase 1).** `ManageUnitsAndConversions`, `CreateReferenceRange` and `CreatePhysiologicalCondition` still compute their next identifier as `Select(id).DefaultIfEmpty(0).Max() + 1`, a form Entity Framework Core cannot translate. The payment-number and operator-identifier forms of the same defect were corrected in Phase 1; these three belong to Phase 3, whose P3-03 owns the identifiers.
- **The round-version columns (P3-01)** and the **report series alongside the laboratory settings (P3-02)**, exactly as the roadmap specifies.

Consolidate all of it into the **one reviewable migration set** of P3-04, follow the conventions of the six existing migrations in `src/RefLab.Infrastructure/Persistence/Migrations/` exactly, and **never apply a migration**.

### 4b. Owner decisions

**The approved decisions are DEC-21.11 (OPT-A) and DEC-21.12 (OPT-C), plus DEC-21.10 (OPT-B).** All three are implemented. Every other decision in roadmap §21.2 — the internal window password, the four commercial controls, the statistics chart presentation, the report-template family scope, the accession-number re-use rule, the printed unit, the INR formula and the haematocrit constant, the age-normalisation rule, the qualitative outcome vocabulary remainder and the .NET target — **remains open** unless the roadmap says otherwise for a Phase 3 item.

Do not preselect an option for any of them, do not treat silence as approval, and do not implement a behaviour that belongs to an open decision. In particular:

- **The accession-number re-use rule (21.5) blocks P3-03.** If the owner has not answered it, the unique-constraint part of P3-03 cannot be built as specified. Implement everything else in P3-03 and report the block precisely.
- **The qualitative outcome vocabulary (21.10)** was resolved by the owner on 2026-12-10 with the owner's own test-specific mapping. A remainder of that mapping — twenty mappings the owner marked as requiring laboratory or medical validation, and nine tests the owner excluded as ambiguous — is recorded in the Phase 2 completion record as an outstanding prerequisite. It is clinical content, it is not a Phase 3 item, and it must not be invented or approximated.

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
- **A handler that writes must be proven by an integration test that writes it**, not only by an application test. The application test suite's fake `DbContext` cannot model EF Core's entity-state machine, which is how a broken clinical-profile handler passed a green suite. See section 14.4 of the roadmap.
- **Concurrency and row-version behaviour must be verified against a real SQL Server instance** where one is available; the suite otherwise runs on SQLite, whose row-version semantics differ. If no SQL Server is available in your environment, report the limitation and leave the verification explicitly outstanding — do not claim it.
- Follow the conventions already in the repository: the existing test project layout, the shared fakes under `tests/*/Fakes/`, the assertion and naming style, and the architecture-test patterns in `tests/RefLab.Application.Tests/Architecture/`.

**Debian rules (mandatory).**

- The environment is Linux/Debian. Inspect the available .NET SDK and test capabilities before you start.
- The presentation test project targets `net8.0-windows10.0.17763.0` and needs `Microsoft.WindowsDesktop.App`, which is normally unavailable on Debian. **Never delete, remove, weaken, bypass or rewrite a test to make it run, and never remove a test project from the solution. Never change production code solely to make a Windows-specific test executable on Linux.**
- Run every suite that can be run reliably. Report each suite in exactly one of four categories: **Passed**, **Failed**, **Not executed — environment limitation** (with the technical reason), or **Blocked — other reason**.
- **Never report an unexecuted test as passed.**

### 6. Database and migration rules

Phase 3 is the phase that changes the schema, and it is the only one.

- **Generate every required EF Core migration artefact**: the migration implementation file, the migration `Designer` file, the updated `DbContextModelSnapshot`, the entity and configuration changes, the tests, and clear documentation of the schema changes and their intended effect.
- **Never apply, execute or run a migration against any database.** Do not run `dotnet ef database update`, do not call `Database.Migrate()`/`MigrateAsync()` to change a database, do not execute migration SQL, do not modify the owner's database, and never claim that the database has been updated.
- **Never remove an existing migration** to resolve a development problem, and never edit an applied migration.
- Follow the conventions of the six existing migrations exactly: the `<timestamp>_<PascalCaseDescription>` filename pattern, the namespace, the `Up`/`Down` shape, and the style of the generated `Designer` file. A migration that breaks these conventions is a defect even if it compiles.
- If the agent needs a database for tests, it may use an **isolated test database or disposable test environment**; the owner's database is never touched.
- Note: `dotnet-ef` is **not** present in the repository as a local tool; install it explicitly if you need it. The design-time factory `src/RefLab.Infrastructure/Persistence/RefLabDbContextFactory.cs` already exists, so scaffolding does not require a reachable database.

### 7. Framework and technology constraints

Preserve the existing stack and conventions: .NET 8, WPF, CommunityToolkit.Mvvm, MediatR 12.x, FluentValidation, EF Core with the SQL Server provider, QuestPDF, xunit, and the four-project layering enforced by the architecture tests.

Without **explicit owner approval** you must not: upgrade .NET or major dependencies, change the UI framework, replace EF Core, introduce an alternative production database provider, perform a broad architectural rewrite, replace a working subsystem, or add a new dependency. If you believe a change is necessary, document it as a decision requiring owner approval **in your completion report** and do not implement it.

### 8. Deliver the archive

If **all five tasks** of Phase 3 are successfully completed, deliver the complete solution as:

    RefLab_v02.zip

`RefLab_v01.zip` is the archive you were given and the archive before yours. **Never reuse or skip a version number.** The next archive will be `RefLab_v03.zip`, then `RefLab_v04.zip`, and so on.

**There is no archive for a partial phase.** If any of the five tasks is outstanding, the phase is outstanding: do not produce `RefLab_v02.zip`, do not report the phase as complete, and do not represent Phase 4 as ready. If you deliver an incomplete attempt anyway, label it clearly as an **incomplete delivery** in the delivery record and state exactly which tasks are outstanding.

The archive must contain the **complete solution**, not merely the modified files:

- the complete solution structure, all production projects, all test projects, all source code, all project and solution files, all required configuration and supporting files, and the owner-run provisioning tool under `tools/`;
- **the newly created migration files, their `Designer` files and the updated `DbContextModelSnapshot`** — this phase's deliverable;
- **the updated full master roadmap** `RefLab_Final_Development_Roadmap_EN.md` — the complete programme, not a summary;
- **the permanent engineering delivery protocol** `RefLab_Engineering_Delivery_Protocol_EN.md`;
- the Phase 3 completion record;
- the Phase 4 execution prompt, since Phase 4 remains.

Do not include build output, temporary files, caches, secrets, local database files or environment-specific credentials. Do not omit anything needed to open, build, test or continue developing the solution. **Verify the archive's integrity and completeness by extracting it to a clean directory before you deliver it.**

### 9. Update the master roadmap inside the archive

After your changes, update the embedded `RefLab_Final_Development_Roadmap_EN.md`:

- mark each Phase 3 task's status accurately;
- record what was implemented, what was tested and the acceptance evidence;
- record the schema change as a whole: every table, every column, every backfill, and how a backfilled row is to be read;
- record any approved deviation;
- record any remaining work;
- **preserve all of Phases 1, 2 and 4 to 9 in full** — do not replace the roadmap with a summary or a list of completed tasks;
- keep the plan internally consistent;
- identify Phase 4 as the next phase ready to execute.

### 10. Report your work

Your completion report to the owner must state:

- the **phase** completed and the **archive version** delivered;
- the **baseline** you worked from;
- a **task-by-task table** covering **all five tasks** (P3-01 … P3-05) with a status and completion evidence for each;
- the **migration set** in full: every file, every table, every column, every backfill, and the explicit statement that **no migration was applied**;
- the **test execution summary**, with every suite in one of the four reporting categories, and the SQL Server verification status where the roadmap demands it;
- the **build result**;
- the **known limitations** and anything you could not verify in this environment;
- the **outstanding owner decisions** that affect the next phases;
- the **next phase** and the next archive version.

Do not claim that implementation has begun beyond what you actually completed. Do not claim that any code, database or migration was modified when it was not. Do not claim that tests passed unless you executed them.

---

## PROMPT ENDS

---

### Notes for the project owner *(not part of the prompt sent to the agent)*

- **Archive sequence.** Phase 1 delivered `RefLab_v0.zip`, Phase 2 delivered `RefLab_v01.zip`. The next agent delivers `RefLab_v02.zip`, and so on. The filename is the authoritative delivery identifier.
- **Handoff modes.** If you tell the next agent *"You are the same agent that delivered the previous version"*, it continues from the latest archive it personally delivered and does not need the file again. If you do not say that — or you say *"You are a new agent assigned to continue this project"* — it assumes it holds none of the previous agent's files and starts from the archive you supply, never from the original commit.
- **Decisions already approved.** DEC-21.11 (administrator model) is approved as **OPT-A**, DEC-21.12 (audit identity) as **OPT-C**, and DEC-21.10 (qualitative outcome vocabulary) as **OPT-B** — the last with the owner's own test-specific mapping, of which a remainder is still outstanding and is listed in the Phase 2 completion record.
- **Readiness.** Phase 3 depends on Phase 1 and follows Phase 2. It is the only phase that changes the schema.
