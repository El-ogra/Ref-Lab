# R1 — 03: Revised Development Roadmap

**Supersedes** 08-END-TO-END-DEVELOPMENT-ROADMAP.md. Every task from the first-round roadmap is carried
forward, reclassified, and re-sequenced. Tasks are added where the deeper investigation produced findings
the first round missed. No task is dropped without a stated reason.

**Repository assessed at:** c61ed014ea07bf4394361dd1d0e34f0142aa3a4b
**Total: 65 tasks in 3 phases and 5 workstreams.**

---

## 1. The phase model

The first-round roadmap used a single sequence of seven phases that mixed code work with production
material. The corrected model separates them, because the work is genuinely different in kind.

| Phase | Name | Contains | Exit condition |
|---|---|---|---|
| **A** | **Construction** | Everything that changes the application: code, schema, content, tests, documentation, tooling | The application is feature-complete against the target requirements and the full test suite passes |
| **B** | **Deployment readiness** | Everything that prepares the laboratory environment: server, configuration, packaging, printers, backup and recovery, and the two multi-writer mechanisms | The production environment exists and is proven — including a rehearsed restore |
| **C** | **Release and handover** | Data reconciliation, acceptance, documentation, the release gate, and support | The laboratory operates the system in both languages, with a rehearsed restore and a support agreement |

**Two tasks sit in Phase B but are code changes**, because they cannot be exercised until the multi-workstation
environment exists: DEP-10 (database-backed print sequence) and DEP-11 (change-tracker policy). They are
scheduled in Phase B deliberately, and each has a defined verification method that does not require the full
environment.

**One task from Phase A was moved to Phase B**: the CI pipeline (TST-06) improves the build and belongs in
construction; the release pipeline (DEP-06's packaging step) belongs in deployment.

---

## 2. Workstream A — Documentation and tooling integrity

*Small, fast, and it unblocks everything else. Phase A.*

### DOC-01 — Repair the use-case drift guard and regenerate the inventory
- **Classification:** Verified — Implemented but requires correction
- **Current state (evidence):** The source yields 79 use cases (52 commands, 27 queries, 14 areas), reproduced by replicating the generator's own discovery logic against the Application layer. scripts/generate_use_case_inventory.py line 27 sets EXPECTED_TOTAL = 78, so the generator exits 1. Docs/USE_CASE_INVENTORY.md was last regenerated two commits ago and reports 74; .kb-backup/USE_CASE_INVENTORY.md reports 70; Docs/KB/generated/usecase-index.csv reports 79.
- **Required change:** Set the constant to 79. Regenerate the inventory document and the knowledge-base indexes. Add the two unmapped use cases — GetClinicalRuleDefinitionsQuery and GetPhysiologicalConditionsQuery — to the legacy mapping table, or record explicitly why they carry none.
- **Acceptance criteria:** The generator exits 0; the regenerated document reports 79 / 52 / 27 / 14; the generated index still reports 79 rows; the knowledge-base check succeeds.
- **Tests:** The guard itself. The two unmapped use cases must appear in the unmapped-requirement check so they cannot silently regress.
- **Prerequisites:** None. **Phase:** A.

### DOC-02 — Close the knowledge-base checker's blind spot
- **Classification:** Verified — Implemented but requires correction
- **Current state (evidence):** The checker validates only the curated documents under Docs/KB. The repository README, the agent instruction file and the generated use-case inventory are never scanned — which is precisely why the stale numbers survive a green check.
- **Required change:** Extend the checker's scope to those documents. Add a numeric-claim category that compares every use-case count, table count and test count stated in prose against the generated indexes.
- **Acceptance criteria:** A deliberately wrong number in any governed document makes the checker fail with a non-zero exit, naming the document and the number.
- **Tests:** A negative fixture proving each new check fails as intended.
- **Prerequisites:** DOC-01. **Phase:** A.

### DOC-03 — Establish and encode the documentation precedence
- **Classification:** Verified — Not Implemented (a precedence statement is not encoded anywhere)
- **Current state (evidence):** Four views of the project exist — the code, the generated indexes, the curated knowledge base, and the legacy evidence corpus. "The code is the reference" appears in two places in prose and is encoded nowhere, so nothing detects a contradiction between them.
- **Required change:** State the precedence in one place and link it from the entry point: the code is authoritative; the generated indexes describe the code and are never hand-edited; the curated knowledge base explains intent and decisions; the legacy corpus is provenance only and is never a specification of the current product.
- **Acceptance criteria:** A new contributor can answer "which document wins?" from the entry point alone; every generated artefact carries a header pointing to the statement.
- **Prerequisites:** DOC-01. **Phase:** A.

### DOC-04 — Correct the six provable contradictions
- **Classification:** Verified — Implemented but requires correction
- **Current state (evidence):** (a) README: 74 use cases, 27 mapped tables, 741 tests, citing a commit two behind HEAD. (b) README: "the eighteen architecture guards" where the total is 25. (c) README section 3: two overlapping, inconsistent rule tables. (d) README repository tree: three scripts, tools omitted. (e) Operations guide test table: 722 runnable where HEAD has 765 — the 722 figure reproduces the earlier baseline exactly, so it is stale rather than wrong. (f) History document: the inventory "fixed at 70 ← 73" where the file says 74 and the source says 79.
- **Required change:** Correct every number and structural claim, or replace volatile figures with generated references so they cannot go stale again. The 741 figure matches no state and must be removed rather than adjusted.
- **Acceptance criteria:** Every count matches the generated indexes; no document cites a commit other than the one it was written at without saying so.
- **Prerequisites:** DOC-01, DOC-03. **Phase:** A.

### DOC-05 — Resolve the tooling hygiene items and complete the screen index
- **Classification:** Verified — Not Implemented
- **Current state (evidence):** One tracked script hard-codes the literal legacy credential value; another hard-codes an absolute Windows path; two empty text files are tracked in scripts/; a tracked backup snapshot of an older README, inventory and generator will pollute document searches. Separately, the generated screen index reports 16 entries (14 screens + 2 panels) while the presentation layer contains 14 screens + 5 reusable panels.
- **Required change:** Remove the hard-coded credential from the script and the tracked documents it targets; parameterise the hard-coded path; delete the two empty tracked files; decide whether the backup snapshot stays tracked; correct the screen index to enumerate all five panels.
- **Acceptance criteria:** No credential literal and no absolute machine path appears in any tracked file; the screen index reports 19 user-control surfaces.
- **Tests:** A repository scan test asserting no tracked file contains the credential literal.
- **Phase:** A.

---

## 3. Workstream B — Multi-writer readiness (concurrency and data integrity)

*Developed in construction, because these are code changes. Verified in Phase B once the multi-workstation
environment exists. This is the mechanism the target operating model requires and the development
environment does not.*

### ARC-01 — Add a concurrency token to the concurrently edited aggregates
- **Classification:** Production Requirement — Pending
- **Current state (evidence):** No concurrency token exists. A search of src/ and tests/ for IsConcurrencyToken, ConcurrencyToken, rowversion, [Timestamp], ConcurrencyStamp, DbUpdateConcurrencyException and IsRowVersion returns zero hits. The presentation path is already in place: ConcurrencyException exists in src/RefLab.Application/Common/ConcurrencyException.cs and RequestExecutor.Describe already maps it to "The record was modified by another user. Reload and try again."
- **Required change:** Introduce a concurrency version value object and add it to the aggregates edited through IUnitOfWork.Update — principally OrderTest. The task must first enumerate the complete affected set by search; it must not be assumed.
- **Acceptance criteria:** The token is set on creation, changes on every accepted mutation, and does not change when a mutation is rejected. It is exposed so a caller can present it back.
- **Tests:** Domain unit tests for the three cases above.
- **Prerequisites:** None. **Phase:** A.

### ARC-02 — Enforce the token in the application layer and translate the conflict
- **Classification:** Production Requirement — Pending
- **Current state (evidence):** No handler compares a token; the ConcurrencyException is never thrown. src/RefLab.Application/Features/Results/EnterResult.cs line 71 calls _unitOfWork.Update(orderTest).
- **Required change:** Each mutating handler for an affected aggregate loads the aggregate with its token, compares the caller's token with the stored one, and raises ConcurrencyException on a mismatch. Add the token to the relevant request contracts.
- **Acceptance criteria:** A stale token produces ConcurrencyException and no write occurs; a current token succeeds; the domain exception never escapes the application layer; the existing operator-facing message is reached.
- **Tests:** Application tests through the real MediatR pipeline, covering both outcomes and the error surface.
- **Prerequisites:** ARC-01. **Phase:** A.

### ARC-03 — Generate and review the concurrency migration
- **Classification:** Production Requirement — Pending
- **Current state (evidence):** Five migrations exist. Applying a migration is an owner decision and an applied migration is never modified — a rule enforced by the project convention and by the DatabaseInitializer guard.
- **Required change:** Generate the migration and review the generated script by hand: it must add the column, backfill every existing row, and apply the row-version constraint at the database level. Prepare the deployment script. **Do not apply it.**
- **Acceptance criteria:** The migration applies cleanly to an empty database and to a database populated from the previous migration; the generated script is reviewed and signed off.
- **Tests:** Extend the migration test to run the full chain on a real SQL Server.
- **Prerequisites:** ARC-01, and the owner's approval to apply. **Phase:** A.

### ARC-04 — Narrow the write pattern to the columns actually changed
- **Classification:** Partially Implemented — correct in the current single-operator environment, a hazard on the target
- **Current state (evidence):** IUnitOfWork.Update is implemented as base.Set<T>().Update(entity) in RefLabDbContext. EF Core's Update marks every property of the entity as modified, so the emitted UPDATE writes all columns. The context is also process-long by design — ExecutionModelTests states that the whole application shares one long-lived RefLabDbContext for the life of the process and pins that in three tests.
- **Required change:** Narrow the write so a handler does not write back untouched columns. This reduces the blast radius of a conflict and limits the effect of the process-long change tracker retaining stale values. It does not replace ARC-01, because two writers may modify the same column.
- **Acceptance criteria:** A handler that changes one property of a tracked aggregate issues an UPDATE touching only the changed columns.
- **Tests:** A persistence test asserting the emitted column set.
- **Prerequisites:** ARC-01. **Phase:** A.

### ARC-05 — Configure the SQL Server execution strategy with transient-fault retry
- **Classification:** Production Requirement — Pending
- **Current state (evidence):** There is no EnableRetryOnFailure anywhere in src/, so no SQL Server execution strategy is configured. A transient fault on the LAN surfaces as an unretried failure.
- **Required change:** Configure the execution strategy with transient-fault retry appropriate to a LAN, on the SQL Server registration in InfrastructureServiceCollectionExtensions.
- **Acceptance criteria:** A simulated transient failure is retried and the operation completes; a persistent failure surfaces as a clear error and not a hang.
- **Tests:** A test that injects a transient failure and asserts the retry.
- **Prerequisites:** None. **Phase:** A.

### DB-01 — Add a uniqueness constraint on the order identifier
- **Classification:** Production Requirement — Pending — **owner-gated**
- **Current state (evidence):** ConfigureOrderIdentifier in ValueObjectConfigurations.cs maps the value with HasMaxLength(13) and IsRequired() and **no unique index**; the model snapshot contains no index on the order identifier. The identifier is operator-supplied — PatientWorkViewModel.AllocateIdentifierAsync reads a 13-character value, splits it into the five positional segments and calls AttachOrderIdentifierCommand; IdentifierAllocator.Allocate is a pure composition function — so nothing prevents two orders carrying the same accession number.
- **Required change:** Add a uniqueness constraint on the order identifier, after the owner has confirmed whether accession numbers may ever be re-used.
- **Acceptance criteria:** The database rejects a duplicate accession number; the constraint is applied at the database level; the existing data is reconciled first.
- **Tests:** A persistence test asserting the constraint rejects a duplicate, and an application test asserting the operator receives a clear conflict message.
- **Prerequisites:** The owner decision in the register, and ARC-03's migration pattern. **Phase:** A.

### DB-02 — Produce the order-identifier reconciliation report
- **Classification:** Production Requirement — Pending
- **Current state (evidence):** The 13-character layout encodes date, operator and sequence in fixed positions, and the legacy system's identifier was the predicate of every patient-deletion statement. The project states that reformatting the identifier breaks patient identity, the display code and turnover reporting simultaneously.
- **Required change:** Produce a report that reconciles every existing order identifier against the published positional layout, and reports any identifier that does not conform. The report is diagnostic and precedes DB-01.
- **Acceptance criteria:** Every order identifier in the database is classified as conforming or non-conforming; no non-conforming identifier is left unclassified.
- **Tests:** The reconciliation is repeatable and its output is stable across two runs against the same data.
- **Prerequisites:** None. **Phase:** A.

---

## 4. Workstream C — Bilingual operation and right-to-left

*A known and explicitly required product requirement. Each element is Verified — Not Implemented and is
scheduled here in construction. The implementation approach is engineering, not an owner decision.*

### I18N-01 — One key namespace with parallel language values, and a parity test
- **Classification:** Verified — Not Implemented
- **Current state (evidence):** The English dictionary holds 253 keys and the Arabic dictionary 46, in **disjoint namespaces with zero overlap**, and a presentation boundary guard test asserts that disjointness. The two dictionaries therefore cannot translate each other, and 207 English strings have no Arabic counterpart.
- **Required change:** Consolidate into one dictionary with one key per translatable string, each carrying an English value and an Arabic value. **Replace** the disjointness guard test with a parity test that asserts both languages are complete for every key. The removal of the disjointness assertion must be recorded in the change log so it cannot be silently restored.
- **Acceptance criteria:** Every key has both values; the parity test passes; no Arabic value is missing or empty.
- **Tests:** A parity test over the dictionary; a non-empty-value test.
- **Prerequisites:** I18N-05 for the Arabic content source. **Phase:** A.

### I18N-02 — Implement the runtime language switch and dynamic resource resolution
- **Classification:** Verified — Not Implemented
- **Current state (evidence):** No culture-switching call appears anywhere in src/. All 296 resource lookups are StaticResource, resolved once at load, so a live switch is impossible even if a toggle existed.
- **Required change:** Introduce a localisation service owning the active language; change every translatable lookup to DynamicResource; add a language-switch command and a visible control in the shell.
- **Acceptance criteria:** The user switches language and every visible string changes immediately, with no restart and no window reload.
- **Tests:** A presentation test that switches and asserts the visible strings change; a test that the preference survives a restart.
- **Prerequisites:** I18N-01. **Phase:** A.

### I18N-03 — Bind the layout direction to the active language
- **Classification:** Verified — Not Implemented
- **Current state (evidence):** Twenty-six hard-coded FlowDirection declarations — 25 surfaces unconditionally left-to-right, and only the Arabic patient panel right-to-right, with its inner numeric fields explicitly reset.
- **Required change:** Remove the hard-coded declarations and bind the root window's flow direction to the active language. Audit every panel, grid, group box, tab control and scroll viewer for correct inheritance. Numeric and code columns must remain readable in both directions.
- **Acceptance criteria:** Switching to Arabic mirrors the layout and switching back restores it; no grid, form or dialog renders incorrectly in either direction.
- **Tests:** A direction test per screen family; a grid-readability test in both directions.
- **Prerequisites:** I18N-02. **Phase:** A.

### I18N-04 — Make dates, numbers and currency culture-aware
- **Classification:** Verified — Not Implemented
- **Current state (evidence):** CultureInfo.CurrentCulture is read **twice** in the entire codebase, both in the shell status strip. Everything else, including every monetary amount and every reference-range limit, uses InvariantCulture.
- **Required change:** Bind the formatting culture to the active language throughout — dates, times, decimal amounts, percentages and units. Numeric columns must remain unambiguous in both directions.
- **Acceptance criteria:** A decimal amount renders correctly in both languages; a date renders in the active culture; no value is ever ambiguous.
- **Tests:** A formatting test per value type in both cultures; a grid test asserting a decimal column is unambiguous in Arabic.
- **Prerequisites:** I18N-02. **Phase:** A.

### I18N-05 — Extend the verified Arabic label register and store the preference locally
- **Classification:** Verified — Partially Implemented
- **Current state (evidence):** The register governs the 46 Arabic strings in use, and that discipline is correct — Arabic strings are never invented. There is no language property on the laboratory settings.
- **Required change:** Extend the register to cover every new string, with an explicit approval per entry. Store the chosen language **locally per workstation**, not centrally: a shared setting would let one operator's choice change every other operator's screen.
- **Acceptance criteria:** Every Arabic string traces to an approved register entry; the preference persists across restarts; the preference is per workstation.
- **Tests:** A register-traceability test; a preference-persistence test.
- **Prerequisites:** None. **Phase:** A.

### I18N-06 — Normalise the report's reference-range heading
- **Classification:** Verified — Partially Implemented
- **Current state (evidence):** The legacy report corpus carried 12 different spellings of the reference-range heading, including a vendor typo. The modern renderer takes the heading from a string, so it must be normalised rather than inherited.
- **Required change:** Define one canonical heading with both language values, and use it in every report template.
- **Acceptance criteria:** Every report renders exactly one reference-range heading, in the active language, with no spelling variants.
- **Tests:** A report-content test asserting the heading appears once, in the expected language.
- **Prerequisites:** I18N-01. **Phase:** A.

### I18N-07 — Make the report renderer culture-aware
- **Classification:** Verified — Not Implemented
- **Current state (evidence):** The renderer has no cultural formatting contract. Arabic report text would need correct shaping, alignment, right-to-left ordering and correct numeric formatting on paper; none of this is established.
- **Required change:** Extend the report render request with the active language and direction. Apply correct shaping, alignment, margins and numeric formatting. Render right-to-left in Arabic and left-to-right in English, on both paper sizes.
- **Acceptance criteria:** An Arabic report renders with correct shaping, alignment, numeric formatting and margins; the text is extracted correctly from the generated PDF by the PDF text reader already used in the tests.
- **Tests:** A report test that generates an Arabic report and asserts the extracted text and the layout; a paper-size test for A4 and A5.
- **Prerequisites:** I18N-01, I18N-04. **Phase:** A.

### I18N-08 — Localise validation messages, errors and notifications
- **Classification:** Verified — Not Implemented
- **Current state (evidence):** Domain and application exception messages are English literals. The domain exception hierarchy is clean and the error presenter is centralised, which makes this contained — but the domain must stay culture-neutral, so the messages need identifiers alongside their text.
- **Required change:** Give each domain and application message a stable identifier and a localised rendering. The domain keeps its neutral text; the presenter resolves the identifier against the active language and falls back to the domain text when a translation is missing, with the fallback visible in development.
- **Acceptance criteria:** Every error a user can encounter has both language renderings; a missing translation falls back rather than showing an empty message.
- **Tests:** A test per message family in both languages; a fallback test.
- **Prerequisites:** I18N-01. **Phase:** A.

### I18N-09 — Screen-by-screen bilingual completion
- **Classification:** Verified — Partially Implemented
- **Current state (evidence):** 207 of 253 English strings have no Arabic counterpart. Twelve screens are effectively English-only: reception, result entry, the catalogue, settings, reporting, microbiology, accounting, parties, operators, statistics and audit.
- **Required change:** Work screen by screen through all 14 screens and 5 panels. For each: complete the strings, review the layout in Arabic, and add the Arabic values to the verified label register.
- **Acceptance criteria:** Every screen renders completely in Arabic and completely in English; the parity test passes for every key; no screen is left in a mixed state.
- **Tests:** The parity test; a per-screen review checklist signed off by a qualified Arabic reader.
- **Prerequisites:** I18N-01, I18N-03, I18N-04, I18N-08. **Phase:** A.

### I18N-10 — Add the permanent bilingual guards
- **Classification:** Verified — Not Implemented
- **Current state (evidence):** The project has 25 architecture guard tests, all enforced and all present by name. The localisation surface currently has one guard, and it enforces the opposite of the requirement.
- **Required change:** Add permanent guards: key parity; no empty values; every Arabic value traceable to the register; no hard-coded user-visible text in XAML or code.
- **Acceptance criteria:** Each guard fails when its property is violated, and all pass on the current code.
- **Tests:** The guards, each with a negative case.
- **Prerequisites:** I18N-01. **Phase:** A.

---

## 5. Workstream D — Catalogue, results and clinical content

### CAT-01 — Seed the clinical sub-group catalogue
- **Classification:** Production Requirement — Pending
- **Current state (evidence):** The sub-group catalogue holds 48 rows with codes 1–35, 37–45 and 47–50 — codes 36 and 46 do not exist. Forty rows carry the delete-protected flag. **All 48 Arabic names are empty.** The ClinicalSubGroup entity supports Code, Name and ArabicName.
- **Required change:** A repeatable, idempotent seeding operation that loads the 48 sub-groups with their exact codes and names, preserves the delete-protected flags, and leaves the Arabic name empty until the laboratory supplies it.
- **Acceptance criteria:** The 48 sub-groups exist with the exact codes and names measured from the legacy store; running the seed twice changes nothing; Arabic names remain empty until supplied.
- **Tests:** A test asserting the exact code set and count; an idempotency test.
- **Prerequisites:** The owner decision on the seeding method. **Phase:** A.

### CAT-02 — Seed the test catalogue, reference ranges and supporting catalogues
- **Classification:** Production Requirement — Pending
- **Current state (evidence):** The legacy store holds 609 tests across 38 columns, 1,152 reference ranges across 18 columns covering 319 distinct tests with 469 distinct range descriptions and 50 units, plus 70 units, 167 conversion factors, 650 abbreviations and the clinical constants. Many tests carry an owner-authored Arabic name, which is migratable content.
- **Required change:** An import that loads this content, preserving the Arabic test names that exist. Validate every imported reference range against an imported test and report any orphan.
- **Acceptance criteria:** Every imported test has a matching sub-group; every reference range matches an imported test; a reconciliation report shows row counts per table against the measured legacy figures.
- **Tests:** An import test that loads a sample and asserts the reconciliation.
- **Prerequisites:** The owner decision on data migration. **Phase:** A.

### CAT-03 — Obtain the Arabic sub-group names from the laboratory
- **Classification:** Verified — Not Implemented (owner content)
- **Current state (evidence):** The Arabic name column exists but is empty for all 48 rows. There is nothing to migrate and nothing that can be safely machine-translated.
- **Required change:** Present the 48 English names for the laboratory to complete, add the approved values to the verified label register, then apply them through the existing administrative operation.
- **Acceptance criteria:** All 48 sub-groups have an approved Arabic name, each traceable to the register.
- **Tests:** A test asserting every active sub-group has a non-empty Arabic name, enabled once the content is complete.
- **Prerequisites:** Owner content. **Phase:** A.

### RES-01 — Map the discipline profiles into the normalised model
- **Classification:** Production Requirement — Pending
- **Current state (evidence):** The legacy store holds 48 discipline result tables, 39 of which carry the 8-to-40-column analyte shape, plus 38 tables in the two patient and master stores. The modern model replaced them with the unified OrderTests table under decision Q1.
- **Required change:** For each discipline, confirm every legacy analyte has a corresponding modern test with its reference ranges present. Produce a per-discipline coverage report. Where an analyte has no modern equivalent, record how it is represented.
- **Acceptance criteria:** A coverage report exists for all 48 disciplines, showing complete coverage or an explicit approved exception for every gap.
- **Prerequisites:** CAT-02. **Phase:** A.

### RES-02 — Record the cross-matching boundary
- **Classification:** Verified — Partially Implemented
- **Current state (evidence):** Cross-matching is one of the 48 discipline tables with 84 columns — the widest in the schema — and appears in the report-discipline list as CROSS MATCHING. The evidence establishes no donor model, no matching rules and no dedicated blood-bank workflow; it is an ordinary per-test result profile whose parameters attach to test codes.
- **Required change:** Map the documented parameters as ordinary analyte results against ordinary test codes. Record explicitly in the knowledge base that no blood-bank capability exists and why.
- **Acceptance criteria:** Cross-matching behaves as an ordinary test; the boundary and its reason are recorded.
- **Prerequisites:** CAT-02. **Phase:** A.

### RES-03 — Confirm the semen-analysis parameter model
- **Classification:** Verified — Partially Implemented
- **Current state (evidence):** The semen table is one of the 48 discipline tables with 60 columns; its documented parameters are associated with test codes and reference-range records, and the project's own legacy corpus describes it as a per-test profile.
- **Required change:** Model each documented parameter as an ordinary analyte result against its test code. Do not create a separate entity and do not alter the schema.
- **Acceptance criteria:** Every documented parameter is an ordinary result on an ordinary test; no bespoke entity exists.
- **Prerequisites:** CAT-02. **Phase:** A.

### RES-04 — Resolve the pregnancy and smoking factor
- **Classification:** Verified — Partially Implemented
- **Current state (evidence):** ReferenceRange carries a pregnancy-smoking factor that is deliberately unused in selection — a recorded legacy-fidelity gap.
- **Required change:** Determine with the laboratory whether the factor must participate in range selection. If yes, define the precedence and implement it in the selection policy. If no, remove the unused field or record the decision to keep it inert.
- **Acceptance criteria:** The behaviour is either implemented and tested, or the field is documented as intentionally inert.
- **Prerequisites:** A laboratory decision. **Phase:** A.

### RES-05 — Define the failure-result representation
- **Classification:** Verified — Not Implemented — **owner-gated**
- **Current state (evidence):** The legacy system stores failure information as text in the result field, with no dedicated failure column, and the result text fields cap at 200 characters. ResultValue makes text the source of truth with a derived numeric value — a good fit for a text token — but no failure representation is defined.
- **Required change:** Implement the approved representation. The recommended option is a defined text token, which fits the existing value object and needs no schema change, but it must be confirmed clinically.
- **Acceptance criteria:** The behaviour matches the approved decision; the classification logic distinguishes a failure from a numeric result; the printed report shows the failure unambiguously.
- **Prerequisites:** The owner decision in the register. **Phase:** A.

### RES-06 — Implement the approved cancellation behaviour
- **Classification:** Verified — Not Implemented — **owner-gated**
- **Current state (evidence):** There is no cancellation concept. RemoveTest has no guard, so a printed or handed-over test can be removed from an order.
- **Required change:** Implement the approved behaviour with the guard on removal, plus the cancellation audit record. Results are never deleted.
- **Acceptance criteria:** The approved behaviour works; results are never deleted; a printed result cannot be removed; every cancellation is audited.
- **Prerequisites:** The owner decision in the register. **Phase:** A.

### RES-07 — Confirm the combined enter-result-and-issue-report workflow
- **Classification:** Verified — Implemented — **owner confirmation required**
- **Current state (evidence):** A combined use case and a shared LaboratoryReportBuilder are used by both the combined action and the standalone print actions, so the two paths cannot produce different report content. The previous handoff noted this was implemented but not recorded as an owner decision.
- **Required change:** Present the workflow to the laboratory and record the decision either way. No code change unless the decision rejects the combined action.
- **Acceptance criteria:** The decision is recorded and the knowledge base reflects it.
- **Phase:** A.

### DER-01 — Confirm the international-sensitivity-index formula
- **Classification:** Verified — Partially Implemented — **owner input required**
- **Current state (evidence):** The derivation code states that the legacy formula was not recoverable and flags the behaviour for owner confirmation. The derivation is implemented and tested against an assumed formula.
- **Required change:** Confirm the formula with the laboratory, or obtain a documented alternative. Record the provenance in the knowledge base.
- **Acceptance criteria:** The formula is confirmed in writing and its provenance is recorded.
- **Tests:** The existing derivation tests, updated if the confirmed formula differs.
- **Phase:** A.

### DER-02 — Reconcile the haematocrit constant with the evidence
- **Classification:** Verified — Implemented but requires correction
- **Current state (evidence):** The domain places the haematocrit factor 3.3 in a constant slot. The project's own evidence register records the shipped row as a different set of values and states explicitly that the 3.3 factor is not stored in the legacy table.
- **Required change:** Determine which record is correct, with the laboratory, and correct the wrong one. Record the resolution and its basis.
- **Acceptance criteria:** The constant and the evidence agree; the discrepancy is recorded as a correction with its basis.
- **Tests:** The derivation test plus a test pinning the constant's provenance.
- **Phase:** A.

---

## 6. Workstream E — Test and quality capability

### TST-01 — Stand up a Windows-capable test agent
- **Classification:** Production Requirement — Pending (and a development capability)
- **Current state (evidence):** The presentation test project targets Windows and executes only on Windows. The integration suite's real-SQL-Server path is selected by REFLAB_TEST_CONNECTION_STRING. No CI exists, so both depend on a developer remembering to run them.
- **Required change:** Establish a Windows agent that runs the full suite, and wire it into TST-06.
- **Acceptance criteria:** One command runs all five test projects on Windows, including the real-SQL-Server path, and reports pass or fail.
- **Phase:** A.

### TST-02 — Cover every view model and add a coverage guard
- **Classification:** Verified — Not Implemented
- **Current state (evidence):** 17 of 20 view models have no test file, including reception, result entry, accounting, settings, microbiology, statistics and the shell.
- **Required change:** Write behavioural tests for every untested view model, and add a guard test that fails when any view model lacks a test file — the technique already used successfully for the 25 architecture guards.
- **Acceptance criteria:** Every view model has a test file; the guard passes; the guard fails when a test file is removed.
- **Prerequisites:** TST-01. **Phase:** A.

### TST-03 — Concurrency test suite on real SQL Server
- **Classification:** Production Requirement — Pending
- **Current state (evidence):** The application defines a ConcurrencyException that nothing throws, and the domain has no token.
- **Required change:** Implement three tests: the lost update (two writers, the second rejected); the distinct row (two writers on different results of the same order, both succeed — proving the control does not become over-locking); and parallel identifier attachment (no duplicate accession number). All three against real SQL Server, not SQLite only.
- **Acceptance criteria:** All three pass on a real server; the distinct-row test proves concurrency control does not block legitimate parallel work.
- **Prerequisites:** ARC-02, DB-01, TST-01. **Phase:** A.

### TST-04 — Behavioural presentation tests
- **Classification:** Verified — Not Implemented
- **Current state (evidence):** There are no UI-driving tests. The WPF layer is verified only by 18 static source-text contract tests that read the XAML as text, deliberately chosen because the build agent had no WPF runtime.
- **Required change:** Keep the structural contract tests as a fast supplementary guard. Add behavioural tests for what they cannot cover: that a string renders, that a converter produces the right output, that a layout mirrors correctly. Drive the views through the existing presentation test host first, so no new dependency is introduced.
- **Acceptance criteria:** The critical localisation properties — rendering, direction, formatting — are verified behaviourally rather than by reading source text.
- **Prerequisites:** TST-01. **Phase:** A.

### TST-05 — Permanent constraint guards
- **Classification:** Verified — Not Implemented
- **Current state (evidence):** Nothing prevents a future contributor from adding an SMS sender, an e-mail sender, an external result-sharing integration or a branch concept, because the legacy documentation actively describes all three.
- **Required change:** Add permanent guards proving: no SMS code, no e-mail sender, no external result-sharing integration, no branch column, no branch table, no branch-switching command, no branch filter, no branch field on any report. Pair with the localisation guards from I18N-10.
- **Acceptance criteria:** Each guard fails when its property is violated.
- **Phase:** A.

### TST-06 — Continuous integration pipeline
- **Classification:** Production Requirement — Pending — **scheduled in construction because it improves the build**
- **Current state (evidence):** No pipeline definition, no Docker, no build-agent definition exists in the repository.
- **Required change:** A pipeline that restores, builds, tests and runs the two knowledge-base scripts, and reports pass or fail on every push. The real-SQL-Server integration path and the Windows presentation project both run here.
- **Acceptance criteria:** A push runs the full gate and reports a result; a deliberately failing test fails the pipeline.
- **Prerequisites:** TST-01. **Phase:** A.

---

## 7. Phase B — Deployment readiness

*No code is written in Phase B except DEP-10 and DEP-11, which are code changes that cannot be exercised
until the environment exists.*

| ID | Task | Classification | Current state (evidence) | Required change | Acceptance criteria | Tests | Prerequisites |
|---|---|---|---|---|---|---|---|
| **DEP-01** | Server specification | Production Requirement — Pending | No server specification exists | Define CPU, RAM, disk sizing for the expected order volume and retention, the SQL Server edition, and the backup storage location and retention | The owner can hand the document to whoever provisions the machine | Document review | — |
| **DEP-02** | Server installation and hardening | Production Requirement — Pending | No procedure exists | Install SQL Server with a dedicated service account, Windows authentication only, the database created with the correct recovery model, and data, log and backup files on separate volumes | Checklist executed and signed off; no mixed-mode authentication; a documented recovery model | Execution record | DEP-01 |
| **DEP-03** | Database creation and owner-gated migration application | Production Requirement — Pending | DatabaseInitializer is registered but never resolved, so the schema is applied by the owner from the command line — correct | Create the production database and apply the migration chain from a reviewed script, with the owner present | The migrations apply cleanly; the resulting schema matches the model snapshot | Migration test on a real server | DEP-02, ARC-03, DB-01 |
| **DEP-04** | Per-workstation configuration file and loud failure in packaged builds | Production Requirement — Pending | The connection string resolves from an argument, then an environment variable, then a **silent** LocalDB fallback. The fallback is correct for development and is documented as such in the design-time factory | Introduce a per-workstation configuration file as the first resolution step for packaged builds; a packaged build with no configuration must fail with a clear diagnostic naming the missing setting. **Retain the development fallback for the developer build** | A packaged build with no configuration fails loudly and names the setting; a packaged build with a valid configuration connects to the server; the developer build still runs with no configuration | Automated test of the packaged-build failure path; a manual check of the developer build | — |
| **DEP-05** | Workstation prerequisites | Production Requirement — Pending | No document exists | Windows version, .NET desktop runtime, fonts including the Arabic font, printer drivers, screen resolution | A one-page sheet the owner can hand to IT | Document review | — |
| **DEP-06** | Versioned installation package | Production Requirement — Pending | No installer, publish profile or packaging pipeline exists | A publish output, the configuration template, an installation script and an uninstall script, carrying a build number | A clean machine installs from the package and reaches the sign-in screen against the server database | Installation rehearsal on a clean machine | DEP-04, DEP-05 |
| **DEP-07** | Installation and configuration guide | Production Requirement — Pending | No document exists | The written procedure the owner or a competent IT colleague follows | The owner or IT installs a workstation unaided | Walk-through with a reader who has not seen the system | DEP-06 |
| **DEP-08** | Printer-role deployment across the LAN | Production Requirement — Pending | The six printer roles are configurable in the product; nothing specifies the physical mapping | Map each of the six roles to a physical device and a shared queue, and define how a workstation discovers it | The same report prints identically from every workstation | Print test from two workstations | DEP-05 |
| **DEP-09** | Barcode and label device behaviour | Production Requirement — Pending | The three symbologies and the auto-create option exist in the product; device behaviour is unspecified | Define the identifier symbology and the failure behaviour when a device is unavailable | A barcode that cannot be produced produces a clear, actionable error, never a silent blank | Device-failure test | DEP-05 |
| **DEP-10** | Database-backed print sequence allocation | Production Requirement — Pending | PrintSequenceGenerator holds a **process-local** counter (private long _next = 1984) registered as a Singleton, and its own documentation states the counter is "held in memory until Phase 4 persists it alongside the laboratory settings". The persisted origin **already exists** — LaboratorySettings.ReportSequenceStart, default 1984, settable through ConfigureLaboratorySettingsCommand with validation — but the generator never reads it. The number is consumed by three use cases and lands in PrintAudit.SequenceNumber | Make the allocation database-backed and atomic, using the existing persisted setting as the origin. **No schema change is required** | Two workstations never allocate the same sequence number; the persisted origin is honoured; the sequence remains continuous across restarts | A two-connection concurrency test on real SQL Server | DEP-03 |
| **DEP-11** | Change-tracker and query-tracking policy for long-running sessions | Production Requirement — Pending | The context is process-long by design and pinned by ExecutionModelTests; there is no AsNoTracking anywhere, so every read is tracked and the tracker accumulates every entity ever loaded | Define and implement the tracking policy — which queries track and which do not — and a tracker-reset point, so a full working day does not degrade | Memory does not grow without bound across a simulated working day; no behaviour depends on a stale tracked snapshot | A long-session test measuring tracker growth | ARC-04 |
| **DEP-12** | Backup procedure and schedule | Production Requirement — Pending | No backup tooling in scripts/ or tools/; Docs/KB/OPERATIONS.md has no backup content | What is backed up, the schedule, the retention, where copies live, and how a restore is verified | A scheduled backup runs and a copy is verified readable | Execution record | DEP-03 |
| **DEP-13** | Restore procedure | Production Requirement — Pending | The legacy backup script and its /i invocation belong to the legacy product; the new system has no restore path | The step-by-step restore: pre-restore checks, the exact restore commands, the post-restore reconciliation, and who is authorised to run it | The procedure is executable by a reader who did not write it | Rehearsed by DEP-16 | DEP-12 |
| **DEP-14** | Recovery objective and disaster-recovery procedure | Production Requirement — Pending | Nothing specified | What happens if the server fails, what happens if a workstation fails, and what is lost in each case | A written procedure; a failed server is recoverable from backup | Document review | DEP-13 |
| **DEP-15** | Server-rebuild procedure | Production Requirement — Pending | Nothing specified | Rebuild a replaced server and restore the data without improvisation | A server can be rebuilt from the documents alone | Rehearsal on a spare machine or a virtualised copy | DEP-14 |
| **DEP-16** | **Restore rehearsal with row-count reconciliation — GATE** | Production Requirement — Pending | Never performed, because the procedure does not exist | Execute the restore end to end into a fresh database and reconcile row counts | A restore is performed from the procedure and the row counts match. **A backup that has never been restored is not a backup** | The reconciliation itself | DEP-13 |
| **DEP-17** | Operator account policy | Production Requirement — Pending | The operator entity, sign-in and permission model exist; the policy does not | How accounts are created, who authorises them, the password policy, how access is revoked, and the attendance record's role | An operator can be created and deactivated by an authorised person, and both actions are recorded | Policy walk-through | — |
| **DEP-18** | Workstation security baseline | Production Requirement — Pending | Nothing specified | Screen lock, which accounts may hold the database credentials, and the prohibition on sharing an operator login | Every action in the audit trail is attributable to one person | Document review | DEP-17 |
| **DEP-19** | Permission review against real job functions | Production Requirement — Pending | 15 permissions exist and are enforced by the pipeline, reconciled with the legacy 17 | Map each real laboratory job function to a permission set | Every job function has a permission set and no operator holds an unnecessary permission | Walk-through with the laboratory | DEP-17 |

---

## 8. Phase C — Release and handover

| ID | Task | Classification | Current state (evidence) | Required change | Acceptance criteria | Prerequisites |
|---|---|---|---|---|---|---|
| **REL-01** | Catalogue and data migration reconciliation | Production Requirement — Pending | The migratable structure is known exactly: 609 tests over 38 columns, 48 sub-groups with empty Arabic names, 1,152 reference ranges over 18 columns, 70 units, 167 conversion factors, 650 abbreviations, the clinical constants, the price list | Execute the catalogue import with a dry run, a reconciliation report and a rollback plan. Patient and historical result migration is a separate owner decision | The reconciliation matches the measured legacy counts with zero orphaned reference ranges and zero unmatched sub-group codes | CAT-02, CAT-01, DEP-03, the migration decision |
| **REL-02** | Acceptance scenario in both languages | Production Requirement — Pending | No acceptance scenario exists | A scenario covering registration, ordering, result entry, review, printing, hand-over, billing, the audit trail, the send-out queue, the catalogue and the settings — run in Arabic and in English, with a qualified laboratory professional | The scenario completes in both languages with no defect above minor severity | Phase A complete, Phase B complete |
| **REL-03** | Operator handbook | Production Requirement — Pending | No user documentation exists | Each screen, each workflow, the result-entry conventions, the reference-range behaviour, what a failure result means, the print roles, the common errors — in both languages | A new technologist completes a patient cycle using only the handbook | REL-02 |
| **REL-04** | Administrator and support handbook | Production Requirement — Pending | No administrative documentation exists | Server and workstation setup, the backup schedule, the restore procedure, the disaster procedure, account and permission management, printer mapping, troubleshooting, escalation | An administrator can restore the system and add an operator from this handbook alone | DEP-07, DEP-12, DEP-13, DEP-14, DEP-17, DEP-16 |
| **REL-05** | Release gate execution | Production Requirement — Pending | The gates are defined but have never been run as a set | Execute all thirteen gates and record the result | Every gate passes, or the owner accepts a recorded exception | All prior tasks |
| **REL-06** | Support model handover | Production Requirement — Pending | Undefined | First-line and second-line support, the defect-intake route, the change-control rule for schema changes, the routine maintenance calendar | A written support agreement exists | REL-04 |

---

## 9. What changed relative to the first-round roadmap

| Change | Detail |
|---|---|
| **Phases restructured** | Seven overlapping phases became three: Construction, Deployment readiness, Release and handover. The separation matters because it stops production-readiness material from being read as missing build capability |
| **Task count** | 52 → **65**. Thirteen tasks added, none removed without a stated reason |
| **T-DB-03 replaced** | "Make identity allocation conflict-safe" was aimed at a mechanism that does not exist. Replaced by DB-01 (uniqueness constraint, owner-gated) and DB-02 (reconciliation report) |
| **T-DEP-04 rewritten** | "Remove the LocalDB fallback" → "per-workstation configuration file and loud failure in packaged builds, retaining the development fallback". The task as written would have broken development |
| **T-ARC work split** | One token task became four: token, enforcement, migration, and narrowing the write pattern — because the Update() whole-entity pattern is a distinct hazard from the absent token |
| **Concurrency reclassified** | From "highest-risk defect" to **Production Requirement — Pending**, developed in construction and verified in deployment |
| **New: ARC-05** | SQL Server execution strategy with transient-fault retry |
| **New: DB-01, DB-02** | Order-identifier uniqueness constraint and reconciliation report |
| **New: DEP-10** | Database-backed print sequence allocation — the highest-value multi-workstation finding, and it needs no schema change because the persisted origin already exists |
| **New: DEP-11** | Change-tracker policy for long-running sessions |
| **New: TST-06** | CI pipeline, moved into construction because it improves the build |
| **Bilingual reclassified** | From "newly discovered deficiency" to a **known and explicitly required product requirement**; the implementation approach is now specified as engineering rather than put to the owner as a decision |
| **OD-11 removed** | The bilingual reversal is no longer presented as an owner decision |
| **Owner content separated** | CAT-03 (Arabic sub-group names), DER-01 (ISI formula), DER-02 (haematocrit constant) are shown as **owner content or clinical confirmation**, not as engineering decisions |
| **Deployment phase made explicit** | 19 tasks with a defined order, of which DEP-16 is an explicit gate before the first production day |
