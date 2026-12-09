# R1 — 02: Correction Register

**Purpose:** every conclusion in the first-round assessment that was incorrect, misleading, incomplete, or
based on an assumption, with the evidence that corrects it and the resulting change.
**Repository assessed at:** c61ed014ea07bf4394361dd1d0e34f0142aa3a4b
**Register status:** this is a revision record. The first-round documents remain on disk unchanged in
substance; this register identifies exactly which parts are superseded by the revision-01 documents.

---

## Severity scale

| Severity | Meaning |
|---|---|
| **Material** | Would have led to incorrect engineering work — a task aimed at the wrong mechanism, or a design decision made on a false premise |
| **Classification** | The underlying fact was true, but it was placed in the wrong category — as a defect rather than as a development configuration or a production requirement |
| **Omission** | A real finding was missing |
| **Presentation** | True, but misleading as written |

---

## Part 1 — Material corrections

### C-01 — The application was described as not supporting a centralised database

| | |
|---|---|
| **Previous conclusion** | 05-CAPABILITY-TRACEABILITY-MATRIX.md row 9.5 and 10.1; 04-REFLAB-CURRENT-STATE.md section 8; 10-DEPLOYMENT-AND-PRODUCTION-READINESS.md section 1. The previous report treated the absence of a server, a configuration file and a LAN model as gaps in the current implementation, and stated that "the application does not yet support switching to a centralized SQL Server database for production". |
| **What was wrong** | The application already **is** a centralised-database client. The provider is unconditionally SQL Server and the connection string is a runtime parameter. Pointing RefLab at a central production server is a **configuration** action, not a development task. Framing it as a build gap implied work that does not need doing, and understated how close the product is to the target model. |
| **Evidence** | src/RefLab.Infrastructure/InfrastructureServiceCollectionExtensions.cs — services.AddPersistenceLayer(options => options.UseSqlServer(connectionString, ...)), used by the only production registration path. src/RefLab.Presentation/Bootstrap/CompositionRoot.cs — BuildHost(string? connectionString) with ResolveConnectionString. LocalDB is SQL Server Express in developer mode; it is not a different engine. |
| **Corrected statement** | **Verified — Implemented.** The persistence architecture is a central SQL Server architecture. The production requirement is the deployment and configuration material, not a data-layer change. The revised roadmap removes the implied data-layer work and keeps only the configuration, deployment and multi-writer tasks. |
| **Severity** | **Material** |

### C-02 — The order-identifier task was aimed at a mechanism that does not exist

| | |
|---|---|
| **Previous conclusion** | 08-END-TO-END-DEVELOPMENT-ROADMAP.md, task T-DB-03 "Make identity allocation conflict-safe", with the finding that "the identifier allocator exists, but no concurrency token and no central allocation proof", and the acceptance criterion "parallel allocation never produces a duplicate". |
| **What was wrong** | The task was written on the assumption that the **system generates** the identifier sequence. It does not. The operator supplies a 13-character value; the application splits it into segments and the domain assembles and validates the layout. There is no allocator generating a sequence, so there is nothing to make "conflict-safe". An implementer would have gone looking for a sequence generator that does not exist. |
| **Evidence** | src/RefLab.Presentation/ViewModels/PatientWorkViewModel.cs, AllocateIdentifierAsync — reads IdentifierInput, validates the length against OrderIdentifierLength, and calls AttachOrderIdentifierCommand with the five segments. src/RefLab.Domain/Rules/IdentifierAllocator.cs — IdentifierAllocator.Allocate is a pure composition function over the supplied segments. |
| **Corrected statement** | **Verified — Implemented.** The identifier is operator-supplied and the domain enforces the layout. The real gap is different and was not previously identified: **the order identifier carries no uniqueness constraint** — ConfigureOrderIdentifier maps the value with HasMaxLength(13) and IsRequired() and no unique index, and the model snapshot contains no index on it. The task is replaced by DB-01, which adds the constraint behind an owner gate, because a laboratory may legitimately re-issue an accession number. |
| **Severity** | **Material** |

### C-03 — The legacy operating model was described incorrectly

| | |
|---|---|
| **Previous conclusion** | 04-REFLAB-CURRENT-STATE.md section 7 and 03-KNOWLEDGE-GAPS-AND-RESOLUTIONS.md section D7: "The legacy product was a single-workstation desktop application with a local Access file", and consequently that RefLab "cannot be operated as a multi-workstation LAN system". |
| **What was wrong** | The legacy **1.605** product already had a central-database model: SQL Server installed once in the laboratory, the database on the master computer, with remote clients connecting to it. The first statement is wrong, and it distorted the second — the multi-workstation model is not something to be invented for RefLab, it is something the legacy product already had and RefLab already inherits architecturally. What is actually removed is only the **branch** dimension. |
| **Evidence** | Docs/KB/legacy/architecture/DEPLOYMENT.md section 9 — "Master laboratory + reception branches. SQL Server installed once in the laboratory; database on the master computer only. Branches may connect through the internet." The same file's section 11 records that the branch model and the multi-engine deployment are 1.605-only, while the earlier 1.00 program's deployment is inferred from the manual. |
| **Corrected statement** | The legacy 1.605 product was a **central-database client-server application** with a branch dimension layered on top. RefLab inherits the central-database model and has already removed the branch dimension by owner decision. The multi-workstation production requirements therefore reduce to the two genuine multi-writer mechanisms — conflict detection and central sequence allocation — plus deployment and operational material. |
| **Severity** | **Material** |

### C-04 — Concurrency was reported as wholly absent

| | |
|---|---|
| **Previous conclusion** | 05-CAPABILITY-TRACEABILITY-MATRIX.md row 10.7: "The Application layer already defines a ConcurrencyException, but the Domain has no concurrency token and no mapping for one" → **E — Not implemented**. 03 section D8: "the domain layer has no optimistic-concurrency token — no row-version, no concurrency stamp — anywhere." |
| **What was wrong** | The facts were right, but the label was wrong in a way that matters for planning: **the error path is already implemented and already wired end to end.** The application exception exists, and RequestExecutor already maps it to the operator-facing message "The record was modified by another user. Reload and try again." Calling the capability "not implemented" understated what is done and mis-suggested that a whole error-reporting feature had to be built. It also omitted the mechanism that determines severity — the Update() whole-entity write pattern. |
| **Evidence** | src/RefLab.Application/Common/ConcurrencyException.cs; src/RefLab.Presentation/Common/RequestExecutor.cs, Describe — ConcurrencyException => "The record was modified by another user. Reload and try again."; src/RefLab.Infrastructure/Persistence/RefLabDbContext.cs — IUnitOfWork.Update maps to base.Set<T>().Update(entity), which marks every property modified; src/RefLab.Application/Features/Results/EnterResult.cs line 71 calls _unitOfWork.Update(orderTest). |
| **Corrected statement** | **Partially Implemented.** Detection is absent — a search for IsConcurrencyToken, ConcurrencyToken, rowversion, [Timestamp], ConcurrencyStamp, DbUpdateConcurrencyException and IsRowVersion across src/ and tests/ returns zero hits. The exception and its operator-facing presentation are implemented and wired. The severity driver is that Update() writes every column, so a concurrent change to any column is overwritten. The revised roadmap splits this into four tasks: token, enforcement, migration, and narrowing the write pattern. |
| **Severity** | **Classification** (with a substantive addition) |

### C-05 — The silent LocalDB fallback was described as a defect to be removed outright

| | |
|---|---|
| **Previous conclusion** | 10-DEPLOYMENT-AND-PRODUCTION-READINESS.md, T-DEP-04: "**Remove the production-dangerous LocalDB fallback** … The highest-consequence task in this workstream"; and 04 section 8 presented the fallback as a configuration deficiency. |
| **What was wrong** | The fallback is **correct and necessary for development** — it is what lets the developer run the application without configuring anything, and the same pattern is duplicated in the design-time factory deliberately so that dotnet ef never needs a live database. Removing it would break the development workflow. The real requirement is narrower and more precise: in a **packaged production build**, a missing or mistyped configuration must fail loudly rather than silently start against a local database. |
| **Evidence** | src/RefLab.Presentation/Bootstrap/CompositionRoot.cs — ResolveConnectionString falls back to FallbackConnectionString. src/RefLab.Infrastructure/Persistence/RefLabDbContextFactory.cs — "The fallback is a local Express edition string and is only ever used to shape the model." |
| **Corrected statement** | **Intentional Development Configuration** for the developer build; **Production Requirement — Pending** for packaged builds. T-DEP-04 is rewritten to introduce a per-workstation configuration file and a loud failure in packaged builds, **retaining** the development fallback. |
| **Severity** | **Material** (the task as written would have broken development) |

### C-06 — The bilingual requirement was framed as a discovery

| | |
|---|---|
| **Previous conclusion** | 03 section D1 was titled "The bilingual requirement is not implemented — HIGHEST PRIORITY", and 04 section 5.1 and the executive summary presented it as the single most important newly found deficiency, with OD-11 in the decision register asking the owner to confirm the reversal of the dual-surface design. |
| **What was wrong** | The bilingual requirement is an **established, explicitly stated product constraint**. Presenting it as a newly discovered deficiency misrepresents the project's own maturity and, worse, put an already-decided matter into the owner's decision register as though it were open. |
| **Evidence** | The standing project constraint, as recorded in the mission brief and the handoff, states that the system must support Arabic and English with a user-visible switch and complete right-to-left support, and that an English-only application is not acceptable. |
| **Corrected statement** | The requirement is known and established. Each element is separately classified as **Verified — Not Implemented** and scheduled in the development phase as roadmap workstream I18N. OD-11 is **removed** from the owner decision register. The implementation approach is specified as engineering, not as a decision. |
| **Severity** | **Classification** |

### C-07 — The provenance of the "~96 profile tables" figure was stated imprecisely

| | |
|---|---|
| **Previous conclusion** | 03 section A5: the figure is "a legacy evidence-corpus figure, produced by enumerating profile-shaped tables across three captured Access stores (the live patient store, the branch template and the previous revision) plus the SQL-Server-side tables", and "a superset across stores and revisions". |
| **What was wrong** | The enumeration was three stores plus the SQL-Server-side tables; the actual captured corpus spans **four** sources — the v1.605 patient store (103 tables), the v1.00 patient store (93 tables), the branch template (49) and the backup store (90) — and the figure is the union of profile-shaped tables across them. The omission of the v1.00 store is exactly the version-conflation the correction was meant to eliminate. |
| **Evidence** | Docs/KB/legacy/reverse-engineering-output/10_UNIFIED_KNOWLEDGE_BASE/MASTER_SYSTEM_KNOWLEDGE.md line 63: "Patients.mdb v1.605: 103 tables / 1,682 columns. v1.00: 93 / 1,527. Branch template: 49 tables / 969 columns / 0 rows. Backup: 90 / 1,381." |
| **Corrected statement** | The figure is the union of profile-shaped tables across **four** captured sources spanning **two program versions and two auxiliary stores**. The operational conclusion is unchanged — it is a storage-bloat metric and not a scope number — but the provenance is now stated correctly and version-separated. |
| **Severity** | **Material** (it is the version-conflation the owner specifically asked to be corrected) |

---

## Part 2 — Classification corrections

### C-08 — The five-store topology was described with a misleading arithmetic claim

| | |
|---|---|
| **Previous conclusion** | 02-TARGET-SYSTEM-UNDERSTANDING.md section 3: "The stores DB2/DB4 hold branch configuration and account for 98 of the 104 tables in the captured schema." |
| **What was wrong** | The 49 tables of DB2 and the 49 of DB4 are largely the **same** table set — 48 of the 104 tables appear in all four operational stores and one more appears in all five. The claim implies that 98 of the 104 tables are branch-specific, which is false; the branch stores are schema-only templates with zero rows. |
| **Evidence** | Measured from the documentation package data dictionary: 48 tables appear in exactly four databases, 38 in exactly two, 15 in one, 2 in three, 1 in five; the branch stores carry zero rows. |
| **Corrected statement** | The five stores are: the live 1.605 patient store (103 tables), the branch-configuration store (49 tables, zero rows — a schema-only template), the previous-revision backup store (90), the system copy of the branch database (49), and a small operational store (3 tables, all empty in the captured copy). **All five belong to the 1.605 deployment; the v1.00 patient store is not among them.** 48 tables are common to all four operational stores — that is where the discipline result tables live. |
| **Severity** | **Presentation** (factually misleading) |

### C-09 — Production-readiness material was listed as build gaps

| | |
|---|---|
| **Previous conclusion** | 04 section 8 and 10 section 1 listed, as gaps in the current implementation: no installer, no configuration file, no central server, no backup or restore, no recovery procedure, no multi-workstation model, no CI, no code style configuration. |
| **What was wrong** | Most of these are **production-readiness requirements** for a system that is still in construction. Listing them beside the clinical-domain findings implied the build is missing capabilities rather than that the deployment phase has not been started. The two entries that genuinely belong to the construction phase are the CI pipeline and the code-style configuration; the rest belong to deployment. |
| **Evidence** | The project is in the development and construction phase; the production environment does not yet exist. |
| **Corrected statement** | Each item is reclassified. The installer, configuration file, server procedure, backup, restore, recovery and LAN operating model move to the **deployment phase**. The CI pipeline and the code-style configuration stay in the **construction phase**. The revised roadmap assigns each to a phase and states which phase must complete first. |
| **Severity** | **Classification** |

### C-10 — Concurrency was called "the highest-risk area of the target operating model" without the development-environment qualifier

| | |
|---|---|
| **Previous conclusion** | 03 section D8: "Combined with the absence of any multi-workstation documentation, this is the highest-risk area of the target operating model." |
| **What was wrong** | The statement is true about the **target**, and the qualification was implicit rather than explicit. In the current single-operator development environment there is no concurrent writer, so the absence causes no loss today. Stating it without the qualifier reads as a present-tense defect. |
| **Evidence** | The project has no connected workstations today; the concurrency path is only exercised by a single operator. |
| **Corrected statement** | **Production Requirement — Pending**, activated by the multi-workstation deployment. It is developed in the construction phase and must be complete before the deployment phase, because it is a code change rather than an operational one. |
| **Severity** | **Classification** |

### C-11 — The backup and restore gap was presented without the development qualifier

| | |
|---|---|
| **Previous conclusion** | 04 section 8 and 03 section D7: "Backup and restore: Not specified", listed among the build's gaps. |
| **What was wrong** | The fact is correct — there is no backup tooling for the new system and the current operations document is silent on it. But no development environment needs a production backup regime, and the legacy backup script belongs to the legacy product. The correct category is a production requirement that is entirely pending. |
| **Evidence** | No backup tooling in scripts/ or tools/; Docs/KB/OPERATIONS.md contains no backup, restore or recovery content. The legacy backup script and its /i invocation are legacy-product artefacts. |
| **Corrected statement** | **Verified — Not Implemented** for the new system; **Production Requirement — Pending**. It remains the largest operational item, but it is scheduled in the deployment phase, and the rehearsal task is explicitly gated on before the first production day. |
| **Severity** | **Classification** |

---

## Part 3 — Omissions (findings that were missing)

| ID | Omitted finding | Evidence | Where it now appears |
|---|---|---|---|
| **C-12** | **The print sequence number is allocated from a process-local counter.** PrintSequenceGenerator holds a private long _next = 1984 and is registered as a Singleton. Its own documentation states the counter is "held in memory until Phase 4 persists it alongside the laboratory settings". The persisted origin already exists — LaboratorySettings.ReportSequenceStart, default 1984, settable through ConfigureLaboratorySettingsCommand with validation, and mapped — but the generator never reads it. The value is consumed by three use cases and lands in PrintAudit.SequenceNumber. | PrintSequenceGenerator.cs; LaboratorySettings.cs line 89; ConfigureLaboratorySettings.cs line 56 | R1-01 section 4 N1; revised roadmap DEP-10 |
| **C-13** | **The order identifier carries no uniqueness constraint.** | ValueObjectConfigurations.cs line 113; RefLabDbContextModelSnapshot.cs | R1-01 section 4 N3 and S9; revised roadmap DB-01 |
| **C-14** | **No SQL Server execution strategy is configured.** There is no EnableRetryOnFailure, so no transient-fault retry; a LAN network blip surfaces as an unretried failure. | Search across src/: zero hits | R1-01 section 4 N4; revised roadmap ARC-05 |
| **C-15** | **Every read is tracked.** There is no AsNoTracking anywhere, and the context is process-long by design (pinned by ExecutionModelTests), so the change tracker accumulates every entity ever loaded, retaining stale snapshots. | Search across src/: zero hits; tests/RefLab.Integration.Tests/Integration/ExecutionModelTests.cs | R1-01 section 4 N6; revised roadmap DEP-11 |
| **C-16** | **Each use case is already atomic.** 46 SaveChangesAsync calls across 46 feature files, no file containing more than one; EF Core wraps a single SaveChanges in an implicit transaction. There is no partial-write-then-second-commit pattern anywhere. | Count across src/RefLab.Application/Features | R1-01 section 3 S9 — recorded as a positive finding, strengthening the case that the persistence layer needs no structural change |

---

## Part 4 — Corrections that leave the earlier deliverables intact

The following were checked and are **correct as written**. They are recorded so that the revision does not
disturb them unnecessarily.

| Item | Status |
|---|---|
| The 79-versus-78 use-case resolution, and the conclusion that EXPECTED_TOTAL = 78 is wrong by one | **Stands.** Independently reproduced |
| 48 clinical sub-groups; 38 test-catalogue columns; 609 tests; 1,152 reference ranges; 22 reporting disciplines | **Stands** — all measured against the exported live rows |
| The 48 versus 38 conflict being two different measures rather than a contradiction | **Stands** |
| The 852 versus 1,152 resolution, and the supplied package's own annotation of its earlier figure | **Stands** |
| The clinical domain, result lifecycle, catalogue, billing, microbiology, audit trail and permissions assessments | **Stands** — no classification changes |
| The decision Q1 normalisation of the 48 legacy discipline tables into one unified order-test table | **Stands** |
| The prohibited-capability position: no SMS, no e-mail sender, no external result sharing anywhere in src/ | **Stands** — verified by search |
| The single-site position: no branch column, no branch table, no branch-switching command | **Stands** — verified by search |
| The Westgard rule being registered only, with no evaluation, at four independent levels | **Stands** |
| The documentation drift: six provable contradictions and a knowledge-base checker whose scope excludes the documents that are wrong | **Stands** |
| The presentation-layer test gap: 17 of 20 view models untested, no UI-driving tests | **Stands** |
| The count of 724 test methods and 781 executable cases | **Stands** |
