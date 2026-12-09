> **⚠ PARTLY SUPERSEDED — see revision-01/**
> Sections 3 (concurrency architecture), 4 (configuration and deployment) and the summary table are corrected by R1-01 and R1-02. The concurrency change is re-scoped into four tasks including ARC-04, which narrows the whole-entity Update pattern; the configuration change is re-scoped to the packaged build only, retaining the development fallback (C-05); and the architectural changes not proposed remain as stated.
>
> The unmodified original text of this document follows below.

# 06 — Architecture and Data Impact Assessment

**Purpose:** what must change in the architecture and the data model to close the gaps, with the reasoning,
the layers affected, the dependencies, the risks, and the migration and testing implications.
**Principle:** the modern architecture is sound and is preserved. Every change below is justified by a
documented requirement, and nothing here is a speculative redesign.

---

## 1. The architectural position

**RefLab's architecture is correct and should be kept.** Four layers, a strict dependency rule enforced by
25 automated guard tests, a pure domain layer with no package reference, CQRS with a four-stage pipeline, a
normalised 28-table model, and an owner-gated migration discipline. There is no architectural problem here.

**The gaps are not architectural gaps — they are capability gaps that need small, well-shaped architectural
support.** The largest one, bilingual operation, needs a localisation architecture. The second,
multi-workstation operation, needs a deployment and concurrency architecture. The rest are small.

## 2. Change 1 — A localisation architecture

### Why it is needed
The requirement is that the user can switch between Arabic and English. The current design deliberately does
the opposite: the two dictionaries use **disjoint key sets** so that *"a surface always renders in the
language it was designed for"*. That design choice is **enforced by a guard test** — the presentation
boundary suite asserts that the Arabic and English dictionaries use disjoint key sets. It is a coherent
design — it simply implements a different product from the one the owner requires.

### What it solves
Every one of the 18 missing capabilities in section 11 of the traceability matrix that concerns language,
direction, formatting and message localisation.

### Layers and components affected

| Layer | Change |
|---|---|
| Domain | **None.** The domain layer must stay culture-neutral — clinical content is not language-dependent. One exception: **domain exception messages** need a localisation identifier alongside the English text, so the presenter can render them in the active language |
| Application | **None** for the mechanism. The application already carries a clean exception hierarchy — NotFound, Conflict, Forbidden, Concurrency and RequestValidation — so the error presenter can map them to localised text |
| Infrastructure | **None** |
| Presentation | **The whole localisation surface**: one key namespace with parallel values, a localisation service, a language-switch command, dynamic resource resolution, culture binding for direction, a persisted preference, and the completion of every screen's strings |

### The three design decisions that matter

| Decision | Recommendation | Why |
|---|---|---|
| **Dictionary structure** | **One dictionary with parallel value sets**, not two files | Two files with disjoint keys cannot translate each other and guarantee drift. A single key with an English value and an Arabic value makes parity **structurally checkable** — the parity test becomes a machine check rather than a review |
| **Resource resolution** | **DynamicResource for every translatable string** | All 296 current lookups are StaticResource, resolved once at load. A live language switch is impossible with static resolution. The cost is a small binding overhead, irrelevant at this scale |
| **Direction** | **Bind the root FlowDirection to the active culture**, and remove the 26 hard-coded declarations | Today the direction is a property of each surface, not of the language. Binding it to the culture makes one mechanism serve both languages and removes the possibility of a surface being left in the wrong direction |

### Dependencies
- The **verified Arabic label register** must be extended with every new Arabic string. No Arabic string may be invented — this is the existing governance rule and it is correct.
- The **Arabic sub-group names** are a separate owner-content task (T-CAT-03). The localisation work can proceed without them; the screens will show an untranslated name until they are supplied.
- The report renderer must become culture-aware (T-I18N-07). This is the largest single task in the workstream.

### Risks

| Risk | Severity | Mitigation |
|---|---|---|
| A live switch exposes layout defects that a single-language surface hides | **High** | The workstream must include a right-to-left pass over every screen, not just a string pass |
| Arabic clinical terminology is wrong | **High** — this is a clinical safety issue | The verified label register plus mandatory laboratory review before release |
| The existing disjointness guard test fails and is "fixed" by weakening it | **Medium** | Replace it with a **parity** test that is strictly stronger, and make that change explicit in the task definition |
| Dynamic resources interact badly with the data grids | **Medium** | Test grid behaviour in both directions before declaring the workstream done |

### Migration and testing implications
**No database migration is required.** The language preference is a workstation setting — the decision is
whether it is stored centrally, in the laboratory settings table, or locally per workstation.
**Recommendation: store it locally per workstation**, because each workstation may serve a different
operator, and a central setting would mean one operator's choice silently changes every other operator's
screen. The test strategy is in deliverable 09 section 3.1.

## 3. Change 2 — A concurrency architecture

### Why it is needed
The single-site operating model requires several workstations against one database. The domain has **no
concurrency token anywhere**, so two operators can edit the same result and one edit is silently lost. The
application layer already defines a ConcurrencyException — the intent exists but was never carried into the
domain or the persistence mapping.

### What it solves
Lost updates on results, orders and payments in a multi-workstation laboratory.

### Layers affected

| Layer | Change |
|---|---|
| Domain | A concurrency token on the aggregates that can be edited concurrently — principally OrderTest, PatientOrder and Payment. The token is a domain concept, not a persistence detail, because "has this changed since I read it" is a business question |
| Application | The handlers must compare the token on save and translate a mismatch into ConcurrencyException |
| Infrastructure | The token must be mapped as a SQL Server row-version column, with EF configured for optimistic concurrency |
| Presentation | The conflict must be presented to the operator in plain language, in both languages, with a recovery action — reload and re-enter, not a generic error |

### Dependencies
- A **migration** adding the row-version columns. This is an owner-gated schema change under the standing rule that migrations are never applied automatically and an applied migration is never modified.
- The identity allocation path must become conflict-safe (T-ARC-02).

### Risks

| Risk | Severity | Mitigation |
|---|---|---|
| Over-locking makes two operators on the same order fight each other | **Medium** | The token is per row, not per order. Two operators editing **different** results of the same order must both succeed — that case must be an explicit test |
| Legacy rows migrated without a token | **Medium** | The migration must give every existing row a token, and the constraint must be applied at the database level so no row can escape it |

### Testing implications
The lost-update and distinct-row tests in deliverable 09 section 3.2, run against **real SQL Server**, not
SQLite only — SQLite's locking behaviour does not reproduce SQL Server's concurrency semantics.

## 4. Change 3 — Configuration and deployment

### Why it is needed
There is no configuration file. The connection string comes from one environment variable, with a
**hard-coded LocalDB fallback**. In a laboratory, a workstation with a missing or mistyped variable starts
successfully against a **local database** — a technologist would enter a patient into a database nobody else
can see and that is never backed up. This is the highest-consequence defect in the current build.

### What it solves
A safe production configuration, a real installation path, and the LAN operating model.

### Layers affected

| Layer | Change |
|---|---|
| Domain | None |
| Application | None |
| Infrastructure | The connection-string resolution moves to a configuration file with an explicit, loud failure |
| Presentation | The composition root reads the configuration file; the language preference is stored locally |

### Risks

| Risk | Mitigation |
|---|---|
| The fallback is reintroduced for convenience | The packaged build must have **no** fallback, and the behaviour is asserted by an automated test |
| A configuration file is edited wrongly on one workstation | The file is validated at start-up and the diagnostic names the failing field |

### Testing implications
A test that a packaged build with no configuration fails with a clear diagnostic rather than starting.

## 5. Change 4 — Data model impact

**The data model is not the problem.** The 28-table model covers the catalogue, the patient spine, billing,
auditing, send-out, microbiology and settings. Only three schema changes are proposed, and **all three are
optional and owner-gated**.

| Proposed change | Why | Migration | Risk | Recommendation |
|---|---|---|---|---|
| **Concurrency tokens** on the concurrently-edited aggregates | Required for the LAN operating model | Yes — add row-version columns | Low | **Do it.** Without it the multi-workstation target is unsafe |
| **A cancellation state** on the order | Required by owner decision R-02 | Yes — a status column and a cancellation record | Low | **Decide first.** The behaviour depends on the R-02 outcome |
| **A local workstation preference store** for the language | Required by the localisation workstream | No — a local file, not the database | Very low | **Do it.** Keeps a per-operator preference off the shared database |

### What must **not** change

| Item | Why |
|---|---|
| The 28-table structure | Decision Q1 already resolved the structural bloat. Reopening it would be a redesign without evidence |
| The unified OrderTests model | It is the correct replacement for the 48 discipline tables and is already implemented and tested |
| The owned-value-object prefix convention | It solves a real column-collision trap; changing it would be pure risk |
| The 15-member permission set | It is already reconciled with the legacy 17 and with the single-site decision |
| The 5-migration lineage | Existing migrations must never be modified; new work adds new migrations |

### The one data-driven task with real content
The **catalogue seed** for a migrated or new installation: the 609-test catalogue with its 38 columns, the
48 sub-groups with their **empty** Arabic names, the 1,152 reference ranges with their 18 columns, the
units, the conversions, the abbreviations and the clinical constants. The **structure** of this is known
exactly, because it was measured. The **Arabic sub-group names are the only part that requires the
laboratory**, and they must not be fabricated.

## 6. Change 5 — Documentation integrity

### Why it is needed
Six provable contradictions between the README, the operations guide, the generated inventory and the code;
plus a drift guard that cannot pass; plus a knowledge-base checker whose scope excludes the very documents
that are wrong.

### What it solves
A future implementer — human or agent — being misled by the project's own documentation, which is the single
most likely cause of rework.

### Layers affected
No production layer. Tooling and documentation only.

| Change | Detail |
|---|---|
| **T-DOC-01** | Correct EXPECTED_TOTAL to 79 and regenerate the inventory |
| **T-DOC-02** | Extend the knowledge-base checker's scope to the README, the agent instructions and the generated inventory |
| **T-DOC-03** | Add a **precedence statement**: the code is authoritative; the generated indexes describe the code; the curated knowledge base explains intent; the legacy corpus is provenance only. Encode it as a checkable rule so drift becomes visible automatically |
| **T-DOC-04** | Correct the six contradictions |
| **T-DOC-05** | Resolve the tooling hygiene items: the hard-coded credential, the hard-coded path, the two empty tracked files, the tracked backup snapshot |

### Risks
Low. The one real risk is that the extended checker produces false failures on the curated documents; that
is a short tuning exercise and is far cheaper than the drift it prevents.

## 7. Architectural changes explicitly **not** proposed

| Candidate | Why not |
|---|---|
| Replace the WPF desktop client with a web application | The requirement is a LAN desktop application for laboratory workstations. A web application would be a redesign without a requirement, and would add a server tier the single-site model does not need |
| Introduce an event bus or domain events | The domain has no events today and the scale does not need them. Adding them would be speculative complexity |
| Introduce repository interfaces | There is none today, and the application-side context abstraction already achieves the separation the architecture rule requires. Adding a repository layer would be pure indirection |
| Split the monolith into services | The single-site model with one database and one deployment unit does not need it, and the constraint forbids unauthorised scope expansion |
| Move off .NET 8 | The project specification itself recommends .NET 10 LTS, but that is an owner decision with a build-wide impact. It is raised in deliverable 11, not assumed here |
| Introduce central package management | The current inline versions are explicit and work. This is a preference, not a need |
| Introduce MediatR 13 | The licence is commercial. The existing pin is correct |
| Build a quality-control subsystem so the Westgard rule can be evaluated | Accepted decision D1 says the rule is registered only. Building the subsystem requires explicit owner authorisation and is a separate project |

## 8. Summary of the architectural impact

| Change | Schema impact | Risk | Effort | Owner gate |
|---|---|---|---|---|
| Localisation architecture | None | Medium | **High** | Arabic content approval |
| Concurrency architecture | 1 migration | Low | Medium | Migration approval |
| Configuration and deployment | None | Low | Medium | — |
| Cancellation (conditional) | 1 migration | Low | Low | **Decision R-02** |
| Catalogue seed | Data only | Low | Medium | Arabic content |
| Documentation integrity | None | Very low | Low | — |
| **Total proposed schema changes** | **At most 2 migrations** | | | |

**The existing architecture survives this plan intact.** Four layers, 28 tables, 79 use cases, 25 guards and
the normalised result model all stay. What is added is a localisation mechanism, a concurrency token, a
configuration file and a deployment model — four additions, each independently justifiable, none a redesign.
