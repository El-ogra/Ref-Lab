> **⚠ PARTLY SUPERSEDED — see revision-01/**
> This roadmap is superseded in full by R1-03-REVISED-ROADMAP.md and R1-04-TASK-DEPENDENCIES-AND-GATES.md. Fifty-two tasks become sixty-five, re-sequenced into Construction, Deployment readiness and Release and handover. Task T-DB-03 is replaced (C-02), T-DEP-04 is rewritten (C-05), the concurrency work is split into four tasks (C-04), and the bilingual workstream is restated as a known requirement (C-06).
>
> The unmodified original text of this document follows below.

# 08 — End-to-End Development Roadmap

**Purpose:** the complete, sequenced plan that takes RefLab from its verified current state to a complete,
tested, deployable, production-ready bilingual single-site laboratory management system.

**Basis:** commit c61ed014ea07bf4394361dd1d0e34f0142aa3a4b. Every "current state" statement in this
document was verified in that source.

**How to read a task**

| Field | Meaning |
|---|---|
| **ID** | Stable identifier. The T-prefix families are: DOC documentation and tooling · ARC architecture · DB database · I18N localisation · CAT catalogue · RES results and reporting · DER clinical derivations · TST testing · DEP deployment and operations |
| **Purpose** | Why the task exists, in one sentence |
| **Current-state finding** | The verified evidence that makes the task necessary |
| **Required change** | What must actually change |
| **Layers** | Which projects are touched |
| **Prerequisites** | What must be true first |
| **Acceptance criteria** | How completion is observed |
| **Tests** | The tests that must be written and pass |
| **Risks** | What could go wrong |
| **Completion definition** | The single sentence that closes the task |

---

## 1. Roadmap shape and sequencing

| Phase | Workstream | Tasks | Depends on | Can run in parallel with |
|---|---|---:|---|---|
| **P1** | Foundations and documentation integrity | T-DOC-01 … T-DOC-05 | Nothing | Everything — this phase unblocks all others |
| **P2** | Architecture and data safety | T-ARC-01, T-ARC-02, T-DB-01, T-DB-02 | P1 | P3, P4 |
| **P3** | Bilingual operation and RTL | T-I18N-01 … T-I18N-10 | P1 (T-DOC-05 for label governance) | P2, P4 |
| **P4** | Catalogue, results, reporting and clinical content | T-CAT-01 … T-CAT-04, T-RES-01 … T-RES-10, T-DER-01, T-DER-02 | P1; parts need owner decisions | P2, P3 |
| **P5** | Testing and quality | T-TST-01 … T-TST-05 | P2, P3 (must test what they change) | P6 |
| **P6** | Deployment, operations and infrastructure | T-DEP-01 … T-DEP-18 | P2 (concurrency), P1 | P7 |
| **P7** | Release, handover and production readiness | T-REL-01 … T-REL-06 | P3, P4, P5, P6 | — |

**Critical path:** T-DOC-01 → T-ARC-02 → T-DB-03 → T-I18N-02 → T-I18N-04 → T-I18N-07 → T-TST-02 →
T-DEP-11 → T-REL-04.

**Everything else can proceed in parallel.** The two genuinely long poles are the localisation workstream
(P3, dominated by the screen-by-screen pass) and the deployment workstream (P6, dominated by the server
provisioning and the rehearsed restore, which depend on physical hardware the owner must arrange).

---

## 2. P1 — Foundations and documentation integrity

*Rationale: the project's own self-checks currently fail and its documentation contradicts its code in six
places. A future implementer — human or agent — will be misled. This phase is small, fast, and unblocks
everything else.*

### T-DOC-01 — Repair the use-case drift guard and regenerate the inventory

| Field | Detail |
|---|---|
| **Purpose** | Make the project's own inventory self-check pass again |
| **Current-state finding** | The source yields **79** use cases (52 commands, 27 queries, 14 areas). The guard constant in scripts/generate_use_case_inventory.py line 27 is **78**, so the generator exits 1. The generated inventory document was last regenerated two commits ago and reports **74**. The tracked backup snapshot reports **70**. |
| **Required change** | Set the constant to 79. Regenerate the inventory document and the knowledge-base indexes. Add the two unmapped use cases — GetClinicalRuleDefinitions and GetPhysiologicalConditions — to the legacy mapping table with the correct requirement identifiers, or record explicitly why they carry none |
| **Layers** | Tooling and documentation only |
| **Prerequisites** | None |
| **Acceptance criteria** | The generator exits **0**; the regenerated document reports 79 use cases, 52 commands, 27 queries, 14 areas; the generated use-case index still reports 79 rows; the knowledge-base check succeeds |
| **Tests** | The guard itself is the test. Add the two missing use cases to the unmapped-requirement check so they cannot silently regress |
| **Deliverables** | One-line guard change; two regenerated artefacts |
| **Risks** | Low. The change is a single integer, and the generator refuses to proceed if the count is wrong — which is exactly what makes it safe |
| **Completion definition** | The guard exits 0 and every generated artefact reports 79 |

### T-DOC-02 — Close the documentation gate's blind spot

| Field | Detail |
|---|---|
| **Purpose** | Make the drift checks cover the documents that are actually drifting |
| **Current-state finding** | The knowledge-base checker validates only the curated documents under the knowledge base folder. The repository README, the agent instruction file and the generated use-case inventory are **never scanned** — which is precisely why the stale numbers survive a green check |
| **Required change** | Extend the checker's scope to include the README, the agent instructions and the generated inventory. Add a numeric-claim check that compares every use-case count, table count and test count stated in prose against the generated indexes |
| **Layers** | Tooling only |
| **Prerequisites** | T-DOC-01 (so the inventory is current before it is checked) |
| **Acceptance criteria** | Introducing a deliberately wrong number into any scanned document makes the checker fail with a non-zero exit and names the document and the number |
| **Tests** | The checker is self-tested: a negative fixture proves each new check fails as intended |
| **Deliverables** | Extended checker scope; a new numeric-claim validation category |
| **Risks** | Low–medium. Existing curated documents may trip the new checks. That is the point — but it will produce a first pass of failures to triage, and the triage must be genuine corrections, not suppression |
| **Completion definition** | A deliberately corrupted number in any governed document fails the check |

### T-DOC-03 — Establish and encode the documentation precedence

| Field | Detail |
|---|---|
| **Purpose** | Stop the four views of the project from disagreeing |
| **Current-state finding** | There are four views: the code, the generated indexes, the curated knowledge base, and the legacy evidence corpus. The rule "the code is the reference" is stated in two places in prose, but it is not encoded anywhere, so nothing detects a contradiction |
| **Required change** | Write a precedence statement into the knowledge base entry point: the code is authoritative; the generated indexes describe the code and are never hand-edited; the curated knowledge base explains intent and decisions; the legacy corpus is provenance only and never a specification of the current product. Encode it as a checkable rule where practical |
| **Layers** | Documentation only |
| **Prerequisites** | T-DOC-01 |
| **Acceptance criteria** | The precedence is stated in one place, linked from the entry point, and every generated artefact carries a header pointing to it |
| **Tests** | The existing generated-block check already prevents hand-editing; extend it if a generated header can be changed |
| **Deliverables** | A precedence section; cross-references |
| **Risks** | Very low |
| **Completion definition** | A new contributor can answer "which document wins?" from the entry point alone |

### T-DOC-04 — Correct the six provable contradictions

| Field | Detail |
|---|---|
| **Purpose** | Remove the statements that are provably wrong |
| **Current-state finding** | (a) README: 74 use cases, 27 mapped tables, 741 tests, at a commit two behind HEAD. (b) README: "the eighteen architecture guards" where the total is 25. (c) README section 3: two overlapping, inconsistent rule tables. (d) README repository tree: three scripts, tools omitted, several top-level items omitted. (e) Operations guide test table: 722 runnable where HEAD has 765 — the 722 figure was exactly the earlier baseline, so it is stale rather than wrong. (f) History document: the inventory "fixed at 70 ← 73" where the file says 74 and the source says 79 |
| **Required change** | Correct every number and every structural claim in the affected documents, or replace volatile figures with generated references so they cannot go stale again. The 741 figure matches no state at all and must be removed rather than adjusted |
| **Layers** | Documentation only |
| **Prerequisites** | T-DOC-01, T-DOC-03 |
| **Acceptance criteria** | Every count in the README and the operations guide matches the generated indexes; no document cites a commit other than the one it was written at without saying so |
| **Tests** | Covered by the new numeric-claim check in T-DOC-02 |
| **Deliverables** | Corrected documents |
| **Risks** | Very low |
| **Completion definition** | The numeric-claim check passes on the whole governed document set |

### T-DOC-05 — Resolve the tooling hygiene items and the screen-index gap

| Field | Detail |
|---|---|
| **Purpose** | Remove the operational hazards in the project's own tooling |
| **Current-state finding** | One tracked script **hard-codes the literal legacy credential value**; another hard-codes an absolute Windows path; two empty text files are tracked in the scripts folder; a tracked backup snapshot of an older README, inventory and generator will pollute document searches. Separately, the generated screen index reports 16 entries (14 screens + 2 panels) while the presentation layer actually contains **14 screens + 5 reusable panels** — three panels are missing from the index |
| **Required change** | Remove the hard-coded credential from the script and from the tracked documents it targets; parameterise the hard-coded path; delete the two empty tracked files; decide whether the backup snapshot stays tracked; correct the screen index so it enumerates all five panels |
| **Layers** | Tooling and documentation only |
| **Prerequisites** | None |
| **Acceptance criteria** | No credential literal appears anywhere in the tracked tree; no absolute machine path appears in a tracked script; the screen index reports 19 user-control surfaces |
| **Tests** | A repository scan test asserting no tracked file contains the credential literal |
| **Deliverables** | Cleaned scripts; corrected index |
| **Risks** | Low. The credential is a **legacy** value in a **redaction** script, not a live secret, but it should still not be tracked |
| **Completion definition** | The scan test passes and the screen index is complete |

---

## 3. P2 — Architecture and data safety

### T-ARC-01 — Add a domain-level concurrency token

| Field | Detail |
|---|---|
| **Purpose** | Make a lost update impossible in a multi-workstation laboratory |
| **Current-state finding** | The domain layer has **no concurrency token** on any aggregate. The application layer already defines a ConcurrencyException, so the intent exists but was never carried into the domain or the mapping |
| **Required change** | Introduce a concurrency version value object and add it to the aggregates that can be edited concurrently — principally OrderTest, PatientOrder and Payment. It is a domain concept: "has this changed since I read it" is a business question |
| **Layers** | Domain primarily; Application and Infrastructure follow in T-DB-03 |
| **Prerequisites** | None |
| **Acceptance criteria** | The token is present on the three aggregates; it is set on creation and changed on every accepted mutation; it is exposed so a caller can pass it back |
| **Tests** | Domain unit tests: a token is assigned on creation; it changes on mutation; it does not change when a mutation is rejected |
| **Deliverables** | A value object and three aggregate changes |
| **Risks** | Low in the domain. The risk is entirely in the mapping and the handlers, which T-DB-03 and T-ARC-02 own |
| **Completion definition** | Every concurrent aggregate carries a version that changes on every accepted change |

### T-ARC-02 — Enforce the token in the application layer and translate conflicts

| Field | Detail |
|---|---|
| **Purpose** | Turn the token into a detected, actionable conflict |
| **Current-state finding** | Handlers call the unit of work directly; no handler compares a token. The ConcurrencyException exists but nothing throws it |
| **Required change** | Every mutating handler that targets a concurrently-edited aggregate loads the aggregate with its token, compares the caller's token against the stored one, and raises ConcurrencyException on a mismatch. Add the token to the relevant request contracts |
| **Layers** | Application |
| **Prerequisites** | T-ARC-01 |
| **Acceptance criteria** | A stale token produces ConcurrencyException and no write occurs; a current token succeeds; the domain exception never escapes the application layer |
| **Tests** | Application tests through the real pipeline: stale token rejected, current token accepted, and the error is surfaced as a conflict rather than a validation failure |
| **Deliverables** | Handler changes; request-contract changes |
| **Risks** | Medium. The token must be threaded through the request contracts and the view models, so the presentation layer needs a matching change in T-I18N-03 |
| **Completion definition** | A stale write is rejected in a test and reported to the operator as a conflict |

### T-DB-01 — Map the concurrency token as a SQL Server row version

| Field | Detail |
|---|---|
| **Purpose** | Make the database the final arbiter of the conflict |
| **Current-state finding** | EF Core optimistic concurrency is not configured anywhere; there is no row-version mapping |
| **Required change** | Configure the token as a SQL Server row-version column in the fluent configurations. The database constraint, not the application, must be the enforcement point |
| **Layers** | Infrastructure |
| **Prerequisites** | T-ARC-01 |
| **Acceptance criteria** | A concurrent update at the database level fails with a concurrency error even when the application check is bypassed |
| **Tests** | A persistence test that issues two raw updates against the same row and asserts the second fails |
| **Deliverables** | Configuration changes |
| **Risks** | Low |
| **Completion definition** | The database rejects a stale write on its own |

### T-DB-02 — Generate and review the concurrency migration

| Field | Detail |
|---|---|
| **Purpose** | Deliver the schema change safely |
| **Current-state finding** | Five migrations exist. Applying a migration is an owner decision and an applied migration is never modified |
| **Required change** | Generate the new migration, review the generated script by hand — confirming it adds the column, backfills every existing row, and applies the row-version constraint — and prepare the deployment script. **Do not apply it** |
| **Layers** | Infrastructure |
| **Prerequisites** | T-DB-01, and the owner's approval to apply |
| **Acceptance criteria** | The migration applies cleanly to an empty database and to a database populated from the previous migration; the generated script is reviewed and signed off |
| **Tests** | The migration test, extended to run the full chain on a real SQL Server |
| **Deliverables** | The migration, the reviewed script, the rollback note |
| **Risks** | Low. The change is additive and non-destructive |
| **Completion definition** | The chain applies cleanly on a real server and the owner has approved it |

### T-DB-03 — Make identity allocation conflict-safe

| Field | Detail |
|---|---|
| **Purpose** | Guarantee two workstations never receive the same order identifier |
| **Current-state finding** | The identifier allocator exists and encodes date, operator and sequence. There is no concurrency protection on the allocation path, and the legacy system's identifier was the join key for every deletion statement |
| **Required change** | Make the allocation path atomic at the database level, so two concurrent allocations cannot produce the same identifier. The 13-character layout is preserved |
| **Layers** | Domain, Application, Infrastructure |
| **Prerequisites** | T-ARC-01, T-DB-01 |
| **Acceptance criteria** | A concurrency test with parallel allocations produces no duplicate identifier |
| **Tests** | A real-SQL-Server test that allocates identifiers from two connections simultaneously and asserts uniqueness |
| **Deliverables** | An atomic allocation path |
| **Risks** | Medium. The identifier is an operational protocol; the layout must not change |
| **Completion definition** | Parallel allocation never produces a duplicate |

### T-DB-04 — Add a cancellation state and record

| Field | Detail |
|---|---|
| **Purpose** | Give the laboratory a way to cancel an order without destroying clinical history |
| **Current-state finding** | There is no cancellation concept. The legacy system had none either — it deleted 64 tables per patient before rewriting. The modern order has a Close method and a status derivation, but no cancellation, and RemoveTest has no guard, so a printed test can be removed from an order |
| **Required change** | **Blocked pending owner decision R-02.** Implement the approved behaviour: a cancellation state on the order, a cancellation record carrying who cancelled, when and why, and a guard preventing removal of a printed or handed-over test. Results are **never deleted** |
| **Layers** | Domain, Application, Infrastructure |
| **Prerequisites** | **Owner decision R-02** and, if a schema change follows, T-DB-02's pattern |
| **Acceptance criteria** | The behaviour matches the approved decision exactly; a cancellation is auditable; a printed result cannot be removed |
| **Tests** | Domain and application tests for the approved behaviour, including the refusal paths |
| **Deliverables** | The cancellation capability and its audit record |
| **Risks** | Medium — clinical and audit consequences. This is why it is gated |
| **Completion definition** | The approved cancellation behaviour works and is fully audited |

---

## 4. P3 — Bilingual operation and right-to-left

*The largest workstream. It changes the presentation layer across every surface, and it must not be allowed
to silently regress. The existing guard test that enforces the disjoint dictionaries must be replaced, not
weakened.*

### T-I18N-01 — Replace the disjoint dictionaries with one key namespace

| Field | Detail |
|---|---|
| **Purpose** | Make bilingual parity a structural property rather than a review exercise |
| **Current-state finding** | The English dictionary has 253 keys, the Arabic dictionary 46, and the key sets are **disjoint — zero overlap**. A presentation boundary guard test asserts that disjointness. The two files therefore cannot translate each other and 207 English strings have no Arabic counterpart |
| **Required change** | Consolidate into one dictionary with one key per translatable string, each carrying an English value and an Arabic value. Replace the disjointness guard test with a **parity** test that asserts the two languages are complete for every key |
| **Layers** | Presentation, tests |
| **Prerequisites** | The Arabic content source — the verified label register — is extended first (T-I18N-05) |
| **Acceptance criteria** | Every key has both values; the parity test passes; the old disjointness assertion is removed, and the removal is recorded in the change log so no one restores it |
| **Tests** | A parity test over the dictionary; a non-empty-value test |
| **Deliverables** | One dictionary; a parity guard test replacing the disjointness test |
| **Risks** | **High** if the Arabic values are invented rather than sourced. The parity test guarantees completeness, not correctness — the correctness guarantee comes from the label register |
| **Completion definition** | The parity test passes and every Arabic value traces to the verified label register |

### T-I18N-02 — Implement the runtime language switch

| Field | Detail |
|---|---|
| **Purpose** | Let the user switch between Arabic and English — the core of the requirement |
| **Current-state finding** | **No switch exists.** No culture-switching call appears anywhere in the source. All 296 resource lookups are StaticResource, resolved once at load, so even a toggle would not take effect without a reload |
| **Required change** | Introduce a localisation service that owns the active language. Change every translatable lookup to DynamicResource. Add a language-switch command and a visible control. The switch must take effect without restarting the application |
| **Layers** | Presentation |
| **Prerequisites** | T-I18N-01 |
| **Acceptance criteria** | The user switches language and every visible string changes immediately, with no restart and no window reload; the switch is reachable from the shell |
| **Tests** | A presentation test that switches the language and asserts the visible strings change; a test that the preference survives a restart |
| **Deliverables** | A localisation service; a switch command and control; the resource-resolution change |
| **Risks** | Medium. Dynamic resources and the data grids interact; this must be tested on the real grids, not a simplified mock |
| **Completion definition** | The switch works live on every screen, in both directions |

### T-I18N-03 — Bind the layout direction to the active language

| Field | Detail |
|---|---|
| **Purpose** | Make right-to-left a property of the language rather than of each screen |
| **Current-state finding** | Twenty-six FlowDirection declarations are hard-coded: 25 surfaces are unconditionally left-to-right, and only the Arabic patient panel is right-to-left, with its inner numeric fields explicitly reset. There is no culture binding |
| **Required change** | Remove the hard-coded declarations and bind the root window's flow direction to the active language. Audit every panel, grid, group box, tab control and scroll viewer for correct inheritance. Numeric and code columns must stay readable in both directions |
| **Layers** | Presentation |
| **Prerequisites** | T-I18N-02 |
| **Acceptance criteria** | Switching to Arabic mirrors the layout; switching back restores it; no grid, form or dialog renders incorrectly in either direction |
| **Tests** | A direction test per screen family; a grid-readability test in both directions |
| **Deliverables** | Culture-bound direction; an audited XAML tree |
| **Risks | **High** — this is where layout defects surface. The audit must be screen by screen, with a qualified reviewer, not a sweep |
| **Completion definition** | Every screen has been visually reviewed in both directions |

### T-I18N-04 — Make dates, numbers and currency culture-aware

| Field | Detail |
|---|---|
| **Purpose** | Stop the application from formatting values with invariant conventions |
| **Current-state finding** | CultureInfo.CurrentCulture is read **twice** in the entire codebase — both in the shell status strip. Everything else, including every monetary amount and every reference-range limit, uses InvariantCulture. On a machine whose culture is Arabic, a decimal amount can render with a comma separator and be read as a different number |
| **Required change** | Bind the formatting culture to the active language throughout: dates, times, decimal amounts, percentages and units. Numeric columns in grids must remain unambiguous in both directions |
| **Layers** | Presentation, and the report renderer (see T-I18N-07) |
| **Prerequisites** | T-I18N-02 |
| **Acceptance criteria** | A decimal amount renders correctly in both languages; a date renders in the active culture; no value is ever ambiguous |
| **Tests** | A formatting test per value type in both cultures; a grid test asserting a decimal column is unambiguous in Arabic |
| **Deliverables** | Culture-aware formatting |
| **Risks | **High** — this is a clinical safety issue. A mis-rendered decimal can be read as the wrong number on a report |
| **Completion definition** | Every numeric and date rendering is correct in both cultures, verified by test |

### T-I18N-05 — Extend the Arabic label register and store the preference locally

| Field | Detail |
|---|---|
| **Purpose** | Make every Arabic string traceable, and remember the user's choice |
| **Current-state finding** | The register currently covers the strings in use. There is no language property on the laboratory settings, and the requirement is a per-user choice |
| **Required change** | Extend the verified label register to cover every new string, with an explicit owner approval per entry. Store the chosen language **locally per workstation**, not centrally — a shared setting would let one operator change every other operator's screen |
| **Layers** | Presentation, documentation |
| **Prerequisites** | T-I18N-01 |
| **Acceptance criteria** | Every Arabic string in the dictionary traces to an approved register entry; the preference persists across restarts; the preference is per workstation |
| **Tests** | A register-traceability test; a persistence test for the preference |
| **Deliverables** | An extended register; a local preference store |
| **Risks** | Low, provided the register discipline is not relaxed |
| **Completion definition** | No Arabic string exists that is not in the approved register |

### T-I18N-06 — Normalise the report's reference-range heading

| Field | Detail |
|---|---|
| **Purpose** | Ensure the printed report has one correct heading in both languages |
| **Current-state finding** | The legacy report corpus carried 12 different spellings of the reference-range heading, including a vendor typo. The modern report renders the heading from a string, so it must be normalised and localised rather than inherited |
| **Required change** | Define one canonical heading string, with both language values, and use it in every report template |
| **Layers** | Infrastructure (report renderer), Presentation (localisation) |
| **Prerequisites** | T-I18N-01 |
| **Acceptance criteria** | Every report renders exactly one reference-range heading, in the active language, with no spelling variants |
| **Tests** | A report-content test asserting the heading appears once, in the expected language |
| **Deliverables** | A canonical heading in the dictionary |
| **Risks** | Very low |
| **Completion definition** | One heading, two languages, no variants |

### T-I18N-07 — Make the report renderer culture-aware

| Field | Detail |
|---|---|
| **Purpose** | Produce a correct Arabic printed report — the laboratory's primary output |
| **Current-state finding** | The renderer has no cultural formatting contract. Arabic report text would need correct shaping, alignment, right-to-left ordering and correct numeric formatting on paper. None of this is established |
| **Required change** | Extend the report render request with the active language and direction. Apply correct shaping, alignment, margins and numeric formatting. Produce the report right-to-left in Arabic and left-to-right in English, on both paper sizes |
| **Layers** | Infrastructure, Application |
| **Prerequisites** | T-I18N-01, T-I18N-04 |
| **Acceptance criteria** | An Arabic report renders with correct shaping, correct alignment, correct numeric formatting and correct margins; the text is extracted correctly from the generated PDF by the existing PDF text reader used in the tests |
| **Tests** | A report test that generates an Arabic report and asserts the extracted text and the layout; a paper-size test for A4 and A5 |
| **Deliverables** | A culture-aware renderer |
| **Risks** | **High** — the printed report is the product's main output. A qualified Arabic reader must review the result, not only the test suite |
| **Completion definition** | An Arabic report is produced, its text is machine-verified, and a qualified reviewer accepts it |

### T-I18N-08 — Localise validation messages, errors and notifications

| Field | Detail |
|---|---|
| **Purpose** | Make every message the operator sees available in their language |
| **Current-state finding** | Domain and application exception messages are English literals. The domain exception hierarchy is clean and the error presenter is centralised, which makes this a contained change — but the domain layer must stay culture-neutral, so the messages need identifiers alongside their text |
| **Required change** | Give each domain and application message a stable identifier and a localised rendering. The domain keeps its neutral text; the presenter resolves the identifier against the active language and falls back to the domain text if a translation is missing |
| **Layers** | Domain (identifiers), Application (identifiers), Presentation (presentation) |
| **Prerequisites** | T-I18N-01 |
| **Acceptance criteria** | Every error a user can encounter has both language renderings; the fallback is visible in development so a missing translation is noticed |
| **Tests** | A test per message family in both languages; a test that a missing translation falls back rather than showing an empty message |
| **Deliverables** | Message identifiers; a localised presenter |
| **Risks** | Medium. The domain layer's "no packages" rule means identifiers must be plain constants, not a resource type |
| **Completion definition** | No user-facing message is English-only |

### T-I18N-09 — Complete the screen-by-screen bilingual pass

| Field | Detail |
|---|---|
| **Purpose** | Reach genuine parity across every surface |
| **Current-state finding** | 207 of 253 English strings have no Arabic counterpart. The English surfaces — reception, the result-entry screen, the catalogue, settings, reporting, microbiology, accounting, parties, operators, statistics and audit — are effectively English-only |
| **Required change** | Work screen by screen through all 14 screens and 5 panels. For each: complete the strings, review the layout in Arabic, and add the Arabic values to the verified label register |
| **Layers** | Presentation, documentation |
| **Prerequisites** | T-I18N-01, T-I18N-03, T-I18N-04, T-I18N-08 |
| **Acceptance criteria** | Every screen renders completely in Arabic and completely in English; the parity test passes for every key; no screen is left in a mixed state |
| **Tests** | The parity test; a per-screen review checklist signed off by a qualified Arabic reader |
| **Deliverables** | The completed screens; an extended label register |
| **Risks | **High effort, low technical risk.** The effort is in the volume and in the review, not in the mechanism |
| **Completion definition** | Every screen is complete in both languages and signed off |

### T-I18N-10 — Add the permanent bilingual guards

| Field | Detail |
|---|---|
| **Purpose** | Make bilingual regression impossible to merge |
| **Current-state finding** | The project has 25 architecture guard tests, all enforced. The localisation surface currently has one guard, and it enforces the **wrong** behaviour |
| **Required change** | Add permanent guards: key parity; no empty values; every Arabic value traceable to the register; no hard-coded user-visible text in XAML or code; a prohibition on reintroducing SMS, e-mail or external result sharing; a prohibition on reintroducing any branch concept |
| **Layers** | Tests |
| **Prerequisites** | T-I18N-01 |
| **Acceptance criteria** | Each guard fails when its property is violated, and all pass on the current code |
| **Tests** | The guards themselves, each with a negative case |
| **Deliverables** | The new guard suite |
| **Risks** | Low |
| **Completion definition** | Bilingual and constraint regressions both fail the build |

---

## 5. P4 — Catalogue, results, reporting and clinical content

### T-CAT-01 — Seed the clinical sub-group catalogue

| Field | Detail |
|---|---|
| **Purpose** | Give a new or migrated installation its 48 clinical sub-groups |
| **Current-state finding** | The sub-group catalogue holds **48 rows** with codes 1–35, 37–45, 47–50 — codes 36 and 46 do not exist. 40 rows carry the delete-protected flag. **All 48 Arabic names are empty.** The entity supports Code, Name and ArabicName |
| **Required change** | Create a repeatable, idempotent seeding operation that loads the 48 sub-groups with their exact codes and names, preserves the delete-protected flags, and leaves the Arabic name empty until the laboratory supplies it. The operation must be re-runnable without duplicating rows |
| **Layers** | Application (an administrative operation), Infrastructure (the data) |
| **Prerequisites** | An owner decision on whether seeding is an application operation or a deployment script — **recommend a deployment script**, so a laboratory operator cannot accidentally alter the clinical catalogue |
| **Acceptance criteria** | The 48 sub-groups exist with the exact codes and names measured from the legacy store; running the seed twice changes nothing; the Arabic names remain empty until supplied |
| **Tests** | A test asserting the exact code set and count; an idempotency test |
| **Deliverables** | A seeding script; a reconciliation report |
| **Risks** | Low |
| **Completion definition** | The catalogue matches the measured legacy content exactly, and is idempotent |

### T-CAT-02 — Seed the test catalogue, reference ranges, units, conversions and abbreviations

| Field | Detail |
|---|---|
| **Purpose** | Load the clinical reference data a laboratory needs to work |
| **Current-state finding** | The legacy store holds **609 tests across 38 columns**, **1,152 reference ranges across 18 columns** covering 319 distinct tests with 469 distinct range descriptions and 50 units, plus 70 units, 167 conversion factors, 650 abbreviations and the clinical constants. The legacy test names include **Arabic names** for many rows, which are owner-authored content and therefore migratable |
| **Required change** | Build an import that loads this content, preserving the Arabic test names that exist. Validate every imported reference range against an imported test, and report any reference range whose test is missing |
| **Layers** | Infrastructure (a data-import tool) |
| **Prerequisites** | An owner decision on whether legacy catalogue data is migrated at all (deliverable 11) |
| **Acceptance criteria** | Every imported test has a matching sub-group; every reference range matches an imported test; a reconciliation report shows row counts per table against the measured legacy figures |
| **Tests** | An import test that loads a sample and asserts the reconciliation |
| **Deliverables** | The import tool; the reconciliation report |
| **Risks | Medium — a catalogue import is a data operation and needs a dry run and a rollback |
| **Completion definition** | The reconciliation matches the measured legacy counts with zero orphans |

### T-CAT-03 — Obtain the Arabic sub-group names from the laboratory

| Field | Detail |
|---|---|
| **Purpose** | Complete the Arabic face of the clinical catalogue |
| **Current-state finding** | All 48 Arabic sub-group names are empty in the legacy store. There is nothing to migrate and nothing to machine-translate |
| **Required change** | Present the 48 English sub-group names to the laboratory and obtain the approved Arabic equivalent for each. Add them to the verified label register, then to the catalogue through the administrative operation that already exists |
| **Layers** | Documentation (register), Application (the existing administrative use case) |
| **Prerequisites** | **Owner content.** This is the point at which the laboratory must contribute |
| **Acceptance criteria** | All 48 sub-groups have an approved Arabic name; every name traces to the register |
| **Tests** | A test asserting that every active sub-group has a non-empty Arabic name, enabled only once the content is complete |
| **Deliverables** | 48 approved Arabic names; the extended register |
| **Risks** | **Low technically, high procedurally.** The risk is inventing the names. The register discipline prevents it |
| **Completion definition** | All 48 are named, approved and registered |

### T-RES-01 … T-RES-04 — Map the discipline profiles into the normalised model

| Field | Detail |
|---|---|
| **Purpose** | Bring the legacy discipline coverage into the modern model without recreating its structure |
| **Current-state finding** | The legacy store holds **48 discipline result tables**, of which 39 carry the 8-to-40-column analyte shape, plus 38 tables in the two patient and master stores. The modern model replaced them with a single normalised OrderTests table (decision Q1) |
| **Required change** | For each discipline, confirm that every legacy analyte has a corresponding test in the modern catalogue, and that its reference ranges are present. Produce a per-discipline coverage report. Where an analyte has no modern equivalent, decide and record how it is represented |
| **Layers** | Catalogue data, and a reconciliation report |
| **Prerequisites** | T-CAT-02 |
| **Acceptance criteria** | A per-discipline coverage report exists for all 48 disciplines, showing complete coverage or an explicit, approved exception for every gap |
| **Tests** | The reconciliation is itself the verification, and is repeatable |
| **Deliverables** | The coverage report; the catalogue additions needed to close it |
| **Risks | Medium. The legacy analyte-to-test mapping is the part that needs human judgement |
| **Completion definition** | Every discipline is fully covered or has a recorded, approved exception |

### T-RES-05 — Confirm the cross-matching boundary

| Field | Detail |
|---|---|
| **Purpose** | Record the boundary of a specialty that looks larger than the evidence supports |
| **Current-state finding** | Cross-matching is one of the 48 discipline tables, with **84 columns — the widest in the schema** — and appears in the report-discipline list as CROSS MATCHING. The evidence establishes **no donor model, no matching rules and no dedicated blood-bank workflow**. It is an ordinary per-test result profile whose parameters attach to test codes |
| **Required change** | Map the documented parameters as ordinary analyte results against ordinary test codes, with reference ranges from the reference-range catalogue. Record explicitly in the knowledge base that no blood-bank capability exists and why |
| **Layers** | Catalogue, documentation |
| **Prerequisites** | T-CAT-02 |
| **Acceptance criteria** | Cross-matching behaves as an ordinary test with its parameters as ordinary results; the knowledge base states the boundary and the reason |
| **Tests** | The existing catalogue and result tests cover it as an ordinary test |
| **Deliverables** | The mapping; the boundary record |
| **Risks | **Medium** — the temptation is to build a blood-bank subsystem. That would be an invention, and it is explicitly out of bounds without owner authorisation |
| **Completion definition** | The profile works as an ordinary test and the boundary is recorded |

### T-RES-06 — Confirm the semen-analysis parameter model

| Field | Detail |
|---|---|
| **Purpose** | Model the semen parameters correctly |
| **Current-state finding** | The semen table is one of the 48 discipline tables, with 60 columns. Its documented parameters are associated with test codes and reference-range records. The repository's own legacy corpus already describes it as a per-test profile |
| **Required change** | Model each documented parameter as an ordinary analyte result against its test code, with its reference ranges from the catalogue. Do **not** create a separate entity and do **not** alter the schema |
| **Layers** | Catalogue |
| **Prerequisites** | T-CAT-02 |
| **Acceptance criteria** | Every documented parameter is an ordinary result on an ordinary test; no new entity exists |
| **Tests** | The standard catalogue and result tests apply unchanged |
| **Deliverables** | The catalogue entries |
| **Risks | Low |
| **Completion definition** | No bespoke semen entity exists and all parameters are reachable |

### T-RES-07 — Resolve the pregnancy and smoking factor gap

| Field | Detail |
|---|---|
| **Purpose** | Close a recorded fidelity gap in the reference-range selection |
| **Current-state finding** | ReferenceRange carries a pregnancy-smoking factor that is **deliberately unused in selection** — a recorded legacy-fidelity gap, not an oversight |
| **Required change** | Determine with the laboratory whether the factor must participate in range selection. If yes, define the precedence explicitly and implement it in the selection policy with tests. If no, remove the unused field or record the decision to keep it inert |
| **Layers** | Domain, Application |
| **Prerequisites** | A laboratory decision on the clinical rule |
| **Acceptance criteria** | The behaviour is either implemented and tested, or the field is documented as intentionally inert |
| **Tests** | Selection tests covering the affected bands |
| **Deliverables** | The implemented rule or the recorded decision |
| **Risks | Medium — a clinical selection rule |
| **Completion definition** | The gap is closed either way |

### T-RES-08 — Define the failure-result representation

| Field | Detail |
|---|---|
| **Purpose** | Let a failed test be recorded correctly |
| **Current-state finding** | The legacy model stores failure information as **text in the result field**, with no dedicated failure column, and the result text fields cap at 200 characters. The modern ResultValue makes text the source of truth with a derived numeric value — a good fit for a text token. But **no failure representation is defined** |
| **Required change** | **Blocked pending owner decision R-01.** Implement the approved representation. The recommended option is a defined text token in the result field, which fits the existing value object and needs no schema change — but it must be confirmed clinically, because a failed test and a numeric result are different things to a physician |
| **Layers** | Domain, Presentation |
| **Prerequisites** | **Owner decision R-01** |
| **Acceptance criteria** | The behaviour matches the approved decision; the classification logic distinguishes a failure from a numeric result; the printed report shows the failure unambiguously |
| **Tests** | Domain tests for the failure value; a report test for the failure display |
| **Deliverables** | The approved failure representation |
| **Risks | Medium — clinical interpretation |
| **Completion definition** | A failed test is recorded, classified and reported per the approved decision |

### T-RES-09 — Implement the approved cancellation behaviour

| Field | Detail |
|---|---|
| **Purpose** | Let the laboratory cancel an order safely |
| **Current-state finding** | There is no cancellation concept. RemoveTest has no guard, so a printed or handed-over test can be removed from an order |
| **Required change** | **Blocked pending owner decision R-02.** Implement the approved behaviour with the guard on removal, plus the audit record from T-DB-04 |
| **Layers** | Domain, Application, Presentation |
| **Prerequisites** | **Owner decision R-02** |
| **Acceptance criteria** | The approved behaviour works; results are never deleted; a printed result cannot be removed; every cancellation is audited |
| **Tests** | Domain, application and presentation tests for the approved behaviour and its refusals |
| **Deliverables** | The cancellation capability |
| **Risks | Medium — clinical and audit consequences |
| **Completion definition** | The approved behaviour works end to end and is audited |

### T-RES-10 — Confirm the combined enter-result-and-issue-report workflow

| Field | Detail |
|---|---|
| **Purpose** | Turn an implemented workflow into a recorded product decision |
| **Current-state finding** | The repository contains a combined use case and a shared report builder used by both the combined action and the standalone print actions. The handoff explicitly notes that this is **not automatically an accepted owner decision**; the commit records it as an implemented change |
| **Required change** | **Owner confirmation required.** Present the workflow to the laboratory: what it does, how it differs from entering results and printing separately, and how it reuses one report builder so the two paths cannot diverge. Record the decision either way |
| **Layers** | Documentation (the decision record); no code change unless the decision rejects the combined action |
| **Prerequisites** | None |
| **Acceptance criteria** | The decision is recorded, and the knowledge base reflects it |
| **Tests** | The existing tests for the combined path stand |
| **Deliverables** | A recorded owner decision |
| **Risks | Low if confirmed; medium if rejected, because the combined path and its shared builder would need to be unwound |
| **Completion definition** | The workflow is confirmed or replaced by an explicit decision |

### T-DER-01 — Confirm the international-sensitivity-index formula

| Field | Detail |
|---|---|
| **Purpose** | Close a clinical derivation the code itself flags as unconfirmed |
| **Current-state finding** | The derivation code states that the legacy formula was **not recoverable** and that the behaviour is flagged for owner confirmation. The derivation is implemented and tested against an assumed formula |
| **Required change** | Confirm the formula with the laboratory against its own practice, or obtain a documented alternative. Record the provenance of the formula in the knowledge base |
| **Layers** | Domain, documentation |
| **Prerequisites** | A laboratory answer |
| **Acceptance criteria** | The formula is confirmed by the laboratory and its provenance is recorded |
| **Tests** | The existing derivation tests, updated to the confirmed formula if it changes |
| **Deliverables** | A confirmed formula; a provenance record |
| **Risks | **High if it is wrong** — a wrong clinical derivation is a patient-safety issue |
| **Completion definition** | The laboratory has confirmed the formula in writing |

### T-DER-02 — Resolve the haematocrit constant against the evidence

| Field | Detail |
|---|---|
| **Purpose** | Align an implemented derivation with the evidence that contradicts it |
| **Current-state finding** | The domain places the haematocrit factor **3.3** in a constant slot. The project's own evidence register records the shipped row as a different set of values and states explicitly that **the factor 3.3 is not stored in the table** |
| **Required change | | Reconcile: either the evidence register is wrong, or the constant is. Determine which, with the laboratory, and correct the wrong one. Record the resolution and its basis |
| **Layers** | Domain, documentation, evidence register |
| **Prerequisites** | None |
| **Acceptance criteria** | The constant and the evidence agree; the discrepancy is recorded as a correction with its basis |
| **Tests** | The derivation test, plus a test that pins the constant's provenance |
| **Deliverables** | The correction and its record |
| **Risks | **High if left unresolved** — the derivation is implemented and would be silently wrong |
| **Completion definition** | The constant and the evidence agree, and the agreement is recorded |

---

## 6. P5 — Testing and quality

### T-TST-01 — Extend the view-model coverage guard to all 20 view models

| Field | Detail |
|---|---|
| **Purpose** | Close the largest coverage gap in the project |
| **Current-state finding** | **17 of 20** view models have no test file, including reception, result entry, accounting, settings, microbiology, statistics and the shell |
| **Required change** | Write behavioural tests for every untested view model, and add a guard test that fails when any view model lacks a test file — the same technique already used successfully for the 25 architecture guards |
| **Layers** | Tests |
| **Prerequisites** | A Windows-capable test agent for the presentation project |
| **Acceptance criteria** | Every view model has a test file; the guard passes; the guard fails when a test file is removed |
| **Tests** | The tests themselves, and the guard with a negative case |
| **Deliverables** | The test files; the guard |
| **Risks | Medium — volume, not difficulty |
| **Completion definition** | The guard passes and fails as intended |

### T-TST-02 — Stand up a Windows test agent

| Field | Detail |
|---|---|
| **Purpose** | Make the presentation and integration suites runnable in practice |
| **Current-state finding** | The presentation test project targets Windows and executes only on Windows. The integration suite's real-SQL-Server path is selected by an environment variable. **No CI exists**, so both depend on a developer remembering to run them |
| **Required change** | Establish a Windows agent that runs the full suite, and wire it into the pipeline from T-DEP-17 |
| **Layers** | Tooling and infrastructure |
| **Prerequisites** | None |
| **Acceptance criteria** | One command runs all five test projects on Windows, including the real-SQL-Server integration path, and reports a pass or a fail |
| **Tests** | The pipeline itself |
| **Deliverables** | A runnable test command; an agent definition |
| **Risks | Low. It is a scheduling and configuration matter |
| **Completion definition** | The full suite runs unattended and reports a result |

### T-TST-03 — Replace source-text contract tests with behavioural ones

| Field | Detail |
|---|---|
| **Purpose** | Make the WPF layer verifiable by behaviour |
| **Current-state finding** | There are **no UI-driving tests at all**. The WPF layer is verified only by 18 static source-text contract tests that read the XAML and source as text — a deliberate choice made because the build agent had no WPF runtime, and explicitly stated in those tests |
| **Required change** | Keep the structural contract tests as a fast supplementary guard. Add behavioural tests for what they cannot cover: that a string renders, that a converter produces the right output, that a layout mirrors correctly. Introduce a UI-driving framework, or drive the views directly through the presentation test host |
| **Layers** | Tests, and possibly the presentation project |
| **Prerequisites** | T-TST-02 |
| **Acceptance criteria** | The localisation properties — rendering, direction, formatting — are verified by behavioural tests rather than by reading source text |
| **Tests** | The behavioural tests |
| **Deliverables** | A behavioural presentation suite |
| **Risks | Medium. UI-driving frameworks add a dependency and can be brittle; driving the views through the existing host avoids a new dependency and is the recommended first step |
| **Completion definition** | The critical localisation properties are behaviourally tested |

### T-TST-04 — Add the concurrency test suite

| Field | Detail |
|---|---|
| **Purpose** | Prove that a lost update is impossible |
| **Current-state finding** | The application layer defines a ConcurrencyException that nothing throws, and the domain has no token |
| **Required change** | Implement the three tests from deliverable 09 section 3.2 — lost update, distinct row, and parallel identifier allocation — against **real SQL Server**, not SQLite only |
| **Layers** | Tests |
| **Prerequisites** | T-ARC-02, T-DB-03, T-TST-02 |
| **Acceptance criteria** | All three tests pass on real SQL Server, and the distinct-row test proves concurrency control does not become over-locking |
| **Tests** | The three tests |
| **Deliverables** | The suite |
| **Risks | Low |
| **Completion definition** | The concurrency suite passes on a real server |

### T-TST-05 — Add the permanent constraint guards

| Field | Detail |
|---|---|
| **Purpose** | Make the prohibited capabilities impossible to reintroduce |
| **Current-state finding** | Nothing prevents a future contributor from adding an SMS sender, an e-mail sender or a branch concept, because the legacy documentation actively describes all three |
| **Required change** | Add permanent guards proving: no SMS code, no e-mail sender, no external result-sharing integration, no branch column, no branch table, no branch-switching command, no branch filter, and no branch field on any report. Pair them with the localisation guards from T-I18N-10 |
| **Layers** | Tests |
| **Prerequisites** | None |
| **Acceptance criteria** | Each guard fails when its property is violated |
| **Tests** | The guards with negative cases |
| **Deliverables** | The guard suite |
| **Risks** | Very low |
| **Completion definition** | A reintroduced prohibited capability fails the build |

---

## 7. P6 — Deployment, operations and infrastructure

*Detail for each task is in deliverable 10. This section states the order and the dependencies.*

| ID | Task | Depends on | Key acceptance |
|---|---|---|---|
| T-DEP-01 | Write the server specification | — | The owner can hand it to whoever provisions the machine |
| T-DEP-02 | Install and harden SQL Server | T-DEP-01 | Windows authentication only; a documented recovery model; no mixed-mode |
| T-DEP-03 | Create the database and apply the migration chain from a reviewed script | T-DEP-02, T-DB-02 | The five migrations apply cleanly; the schema matches the snapshot |
| T-DEP-04 | **Remove the production-dangerous LocalDB fallback** | — | A packaged build with no configuration fails loudly; it never starts against a local database. **The highest-consequence task in this workstream** |
| T-DEP-05 | Define the workstation prerequisites | — | A one-page prerequisite sheet |
| T-DEP-06 | Produce a versioned installation package | T-DEP-04 | A clean machine installs and reaches the sign-in screen against the server |
| T-DEP-07 | Write the installation and configuration guide | T-DEP-05, T-DEP-06 | An IT colleague installs a workstation unaided |
| T-DEP-08 | Define the printer-role deployment | T-DEP-05 | The same report prints identically from every workstation |
| T-DEP-09 | Define the barcode and label device behaviour | T-DEP-05 | A device failure produces a clear error, never a silent blank |
| T-DEP-10 | Write the backup procedure | T-DEP-03 | A scheduled backup runs and a copy is verified readable |
| T-DEP-11 | **Write and rehearse the restore procedure** | T-DEP-10 | A restore is performed end to end and the row counts reconcile. **A backup that has never been restored is not a backup** |
| T-DEP-12 | Define the recovery objective and the disaster procedure | T-DEP-11 | A failed server is recoverable from backup |
| T-DEP-13 | Define the server-rebuild procedure | T-DEP-12 | A replaced server is rebuilt without improvisation |
| T-DEP-14 | Define the operator account policy | — | Accounts are created, authorised and revoked by a named role |
| T-DEP-15 | Define the workstation security baseline | — | Every action is attributable to one person |
| T-DEP-16 | Review the permission set against real job functions | T-DEP-14 | Every job function has a permission set and no excess |
| T-DEP-17 | Introduce a build pipeline | T-TST-02 | A push runs the full gate and reports pass or fail |
| T-DEP-18 | Introduce a release pipeline | T-DEP-06, T-DEP-17 | A release artefact traces to a commit |

---

## 8. P7 — Release, handover and production readiness

### T-REL-01 — Reconcile the legacy catalogue and patient data

| Field | Detail |
|---|---|
| **Purpose** | Bring the laboratory's clinical reference data into the modern system |
| **Current-state finding** | The structure of the migratable content is known exactly: 609 tests across 38 columns, 48 sub-groups with empty Arabic names, 1,152 reference ranges across 18 columns, 70 units, 167 conversion factors, 650 abbreviations, the clinical constants, the price list, and the printable price lists |
| **Required change** | Execute the catalogue import (T-CAT-02) with a dry run, a reconciliation report and a rollback plan. Patient and historical result migration is a separate owner decision (deliverable 11) |
| **Layers** | Infrastructure, and the data |
| **Prerequisites** | T-CAT-02, T-DEP-03, and the owner decision on data migration |
| **Acceptance criteria** | The reconciliation matches the measured legacy counts with zero orphaned reference ranges and zero unmatched sub-group codes |
| **Tests** | The repeatable reconciliation |
| **Deliverables** | The migration report; the rollback plan |
| **Risks | **High** — this is a data operation on clinical content. It must be rehearsed on a copy and reconciled before it touches anything real |
| **Completion definition** | The reconciliation is clean and the owner has approved the cutover |

### T-REL-02 — Run the acceptance scenario in both languages

| Field | Detail |
|---|---|
| **Purpose** | Prove the product works for the laboratory, not just for the test suite |
| **Current-state finding** | No acceptance scenario exists |
| **Required change** | Write a scenario script covering registration, ordering, result entry, review, printing, hand-over, billing, the audit trail, the send-out queue, the catalogue and the settings — and run it **in Arabic and in English**, with a qualified laboratory professional |
| **Layers** | All |
| **Prerequisites** | P3, P4, P6 complete |
| **Acceptance criteria** | The scenario completes in both languages with no defect of severity above minor |
| **Tests** | The scenario itself, recorded as the acceptance evidence |
| **Deliverables** | The scenario script; the acceptance record |
| **Risks | Medium. This is where real workflow mismatches surface |
| **Completion definition** | The laboratory has completed the scenario in both languages |

### T-REL-03 — Produce the operator handbook

| Field | Detail |
|---|---|
| **Purpose** | Let the laboratory use the system without a developer |
| **Current-state finding** | No user documentation exists |
| **Required change** | Write the operator handbook in both languages: each screen, each workflow, the result-entry conventions, the reference-range behaviour, what a failure result means, the print roles, and the common errors |
| **Layers** | Documentation |
| **Prerequisites** | T-REL-02 |
| **Acceptance criteria** | A new technologist can work a patient through the whole cycle using only the handbook |
| **Tests** | The handbook is validated by walking the acceptance scenario with a reader who has not seen the system |
| **Deliverables** | The operator handbook in both languages |
| **Risks** | Low |
| **Completion definition** | A new technologist completes the cycle unaided |

### T-REL-04 — Produce the administrator and support handbook

| Field | Detail |
|---|---|
| **Purpose** | Make the system operable and recoverable by the laboratory |
| **Current-state finding** | There is no backup, restore, recovery, account-management or troubleshooting documentation |
| **Required change** | Write the administrator handbook: server and workstation setup, the backup schedule, the restore procedure, the disaster procedure, account and permission management, the printer mapping, the troubleshooting guide, and the escalation path |
| **Layers** | Documentation |
| **Prerequisites** | T-DEP-07, T-DEP-10, T-DEP-11, T-DEP-12, T-DEP-14 |
| **Acceptance criteria** | An administrator can restore the system and add an operator using only this handbook |
| **Tests** | The restore is performed by a reader following only the handbook |
| **Deliverables** | The administrator handbook |
| **Risks | Low |
| **Completion definition** | The restore is performed from the handbook alone and succeeds |

### T-REL-05 — Run the full release gate

| Field | Detail |
|---|---|
| **Purpose** | Prove everything before the laboratory relies on it |
| **Current-state finding** | The gates are defined in deliverable 09 section 6 but have never been run as a set |
| **Required change** | Execute all thirteen gates and record the result |
| **Layers** | All |
| **Prerequisites** | All prior tasks |
| **Acceptance criteria** | Every gate passes, or the owner accepts a recorded exception |
| **Tests** | The gates |
| **Deliverables** | The release record |
| **Risks** | Low |
| **Completion definition** | All thirteen gates pass |

### T-REL-06 — Hand over and agree the support model

| Field | Detail |
|---|---|
| **Purpose** | Make the support arrangement explicit |
| **Current-state finding** | Undefined |
| **Required change** | Agree first-line and second-line support, the defect-intake route, the change-control rule for schema changes, and the routine maintenance calendar |
| **Layers** | Documentation and process |
| **Prerequisites** | T-REL-04 |
| **Acceptance criteria** | A written support agreement exists |
| **Tests** | Not applicable |
| **Deliverables** | The support agreement; the maintenance calendar |
| **Risks** | Very low |
| **Completion definition** | The agreement is signed off |

---

## 9. Task index

| ID | Title | Phase | Priority | Blocked by |
|---|---|---|---|---|
| T-DOC-01 | Repair the use-case drift guard | P1 | **Critical** | — |
| T-DOC-02 | Close the documentation gate's blind spot | P1 | High | T-DOC-01 |
| T-DOC-03 | Establish the documentation precedence | P1 | High | T-DOC-01 |
| T-DOC-04 | Correct the six contradictions | P1 | High | T-DOC-01, T-DOC-03 |
| T-DOC-05 | Tooling hygiene and the screen-index gap | P1 | Medium | — |
| T-ARC-01 | Add a domain concurrency token | P2 | **Critical** | — |
| T-ARC-02 | Enforce the token in the application layer | P2 | **Critical** | T-ARC-01 |
| T-DB-01 | Map the token as a row version | P2 | High | T-ARC-01 |
| T-DB-02 | Generate and review the concurrency migration | P2 | High | T-DB-01 |
| T-DB-03 | Make identity allocation conflict-safe | P2 | High | T-ARC-01, T-DB-01 |
| T-DB-04 | Add a cancellation state and record | P2 | Medium | **Owner decision R-02** |
| T-I18N-01 | One key namespace with parallel values | P3 | **Critical** | T-I18N-05 |
| T-I18N-02 | Implement the runtime language switch | P3 | **Critical** | T-I18N-01 |
| T-I18N-03 | Bind the layout direction to the language | P3 | **Critical** | T-I18N-02 |
| T-I18N-04 | Culture-aware dates, numbers and currency | P3 | **Critical** | T-I18N-02 |
| T-I18N-05 | Extend the label register; store the preference | P3 | High | — |
| T-I18N-06 | Normalise the report heading | P3 | Low | T-I18N-01 |
| T-I18N-07 | Make the report renderer culture-aware | P3 | **Critical** | T-I18N-01, T-I18N-04 |
| T-I18N-08 | Localise validation messages | P3 | High | T-I18N-01 |
| T-I18N-09 | Screen-by-screen bilingual completion | P3 | **Critical** | T-I18N-01, 03, 04, 08 |
| T-I18N-10 | Add the permanent bilingual guards | P3 | High | T-I18N-01 |
| T-CAT-01 | Seed the 48 sub-groups | P4 | High | Owner decision on seeding method |
| T-CAT-02 | Seed the catalogue and reference data | P4 | High | **Owner decision on migration** |
| T-CAT-03 | Obtain the Arabic sub-group names | P4 | High | **Owner content** |
| T-RES-01…04 | Map the discipline profiles | P4 | High | T-CAT-02 |
| T-RES-05 | Confirm the cross-matching boundary | P4 | Medium | T-CAT-02 |
| T-RES-06 | Confirm the semen-analysis model | P4 | Medium | T-CAT-02 |
| T-RES-07 | Resolve the pregnancy/smoking factor | P4 | Low | **Laboratory decision** |
| T-RES-08 | Define the failure representation | P4 | Medium | **Owner decision R-01** |
| T-RES-09 | Implement the cancellation behaviour | P4 | Medium | **Owner decision R-02** |
| T-RES-10 | Confirm the combined workflow | P4 | Low | **Owner confirmation R-03** |
| T-DER-01 | Confirm the ISI formula | P4 | Medium | **Laboratory answer** |
| T-DER-02 | Resolve the haematocrit constant | P4 | **Critical** | — |
| T-TST-01 | Cover all 20 view models | P5 | High | T-TST-02 |
| T-TST-02 | Stand up a Windows test agent | P5 | High | — |
| T-TST-03 | Behavioural presentation tests | P5 | High | T-TST-02 |
| T-TST-04 | Concurrency test suite | P5 | High | T-ARC-02, T-DB-03 |
| T-TST-05 | Permanent constraint guards | P5 | Medium | — |
| T-DEP-01 … 18 | Deployment and operations | P6 | High | See deliverable 10 |
| T-REL-01 | Reconcile the catalogue and data | P7 | High | T-CAT-02, T-DEP-03, owner decision |
| T-REL-02 | Acceptance scenario in both languages | P7 | **Critical** | P3, P4, P6 |
| T-REL-03 | Operator handbook | P7 | High | T-REL-02 |
| T-REL-04 | Administrator handbook | P7 | High | T-DEP-07, 10, 11, 12, 14 |
| T-REL-05 | Run the release gate | P7 | **Critical** | All |
| T-REL-06 | Support model handover | P7 | Low | T-REL-04 |

**Total: 52 tasks across 7 phases.** Nine require an owner decision or owner content; the remaining 43 are
engineering work with a defined acceptance condition.
