# R1 — 06: Change Summary

**Purpose:** a concise account of what changed in the previous assessment and roadmap, and why.

---

## 1. The substance of the correction

The previous assessment used one axis — present or absent — and reported every absence against the current
build as a deficiency. That produced three errors, all now corrected:

1. **The development environment was read as the product.** LocalDB was described as the project's
   database platform and the single developer machine as its operating model. Both are the intended
   development arrangement. The application is a SQL Server application that already uses a central
   database; the LocalDB connection string is the *default value of a runtime parameter*, not a
   constraint on the product.
2. **Production-readiness material was listed as missing build capability.** No server, installer, backup
   runbook or LAN model were presented as gaps in the current implementation. They are production
   requirements, correctly scheduled in the deployment phase, not defects in the build.
3. **One assumption was presented as a fact.** The order-identifier task assumed the system generates
   identifier sequences. It does not — the operator supplies the identifier. The task was aimed at a
   mechanism that does not exist, and it is replaced by a task on the mechanism that does.

## 2. What changed in the findings

| Finding | Before | After |
|---|---|---|
| Database platform | Implied LocalDB | **Verified — Implemented:** SQL Server, unconditionally, via UseSqlServer |
| Central database architecture | "Not specified" | **Verified — Implemented** in the data layer; only two multi-writer mechanisms remain pending |
| Connection configuration | "Application configuration from a file — absent", as a capability gap | **Partially Implemented** — a runtime parameter and an environment variable exist; a per-workstation file and a loud failure in packaged builds are pending |
| LocalDB fallback | "Remove the production-dangerous fallback", the highest-consequence task | **Intentional Development Configuration.** The fallback stays for development; the packaged build must fail loudly instead |
| Concurrency | "Not implemented", highest-risk defect | **Partially Implemented** — detection absent, error path and operator message already implemented and wired; pending for the multi-workstation target |
| Order identifier | An assumed system-generated sequence | **Operator-supplied**; the real gap is the absence of a uniqueness constraint |
| Print sequence | Not assessed | **Process-local counter**; the persisted origin already exists and is unused — a precise task needing no schema change |
| Multi-workstation operation | "Cannot be operated as a multi-workstation LAN system" | The legacy 1.605 product **already had** a central-database client-server model; the target keeps it and drops only the branch dimension |
| Legacy operating model | "A single-workstation desktop application with a local Access file" | **Wrong for 1.605** — SQL Server installed once in the laboratory, database on the master computer, remote clients connecting to it |
| Bilingual application | "Newly discovered deficiency", highest priority, plus an owner decision | A **known and explicitly required product requirement**; each element scheduled in the construction phase; the owner decision removed |
| The "~96 profile tables" | "Three stores and two revisions" | **Four captured sources spanning two program versions and two auxiliary stores** |
| Backup and restore | Listed as a build gap | **Production Requirement — Pending** — the largest operational item, unchanged in substance, rescheduled and gated |
| Use-case drift guard, documentation contradictions, test coverage, clinical domain | As reported | **Unchanged** |

## 3. What changed in the roadmap

| Change | Detail |
|---|---|
| **Structure** | Seven overlapping phases became three: **Construction**, **Deployment readiness**, **Release and handover**. The separation stops production material from being read as missing build capability |
| **Size** | 52 → **65 tasks**. Thirteen added, none dropped without a stated reason |
| **T-DB-03 replaced** | "Make identity allocation conflict-safe" → **DB-01** (uniqueness constraint, owner-gated) and **DB-02** (reconciliation report) |
| **T-DEP-04 rewritten** | "Remove the LocalDB fallback" → "per-workstation configuration file and loud failure in packaged builds, retaining the development fallback". The task as written would have broken the development workflow |
| **Concurrency split into four** | ARC-01 token · ARC-02 enforcement · ARC-03 migration · ARC-04 narrowing the write pattern — because the Update() whole-entity pattern is a distinct hazard from the absent token |
| **New tasks** | ARC-05 execution strategy · DB-01 and DB-02 identifier uniqueness and reconciliation · DEP-10 database-backed print sequence · DEP-11 change-tracker policy · TST-06 CI pipeline |
| **New gate** | **G6 — Restore proven**, before the first production day, and **G7 — Configuration safety**, which directly addresses the silent-fallback risk |
| **Critical path recomputed** | Two co-critical chains of eight hops each: the bilingual requirement, and multi-writer readiness through to the rehearsed restore |
| **Owner decisions pruned** | From 12 to **10**, and the two removed were already-established requirements. Six new decisions surfaced from the deeper investigation, of which the accession-number question (OD-10) is genuinely new and now blocks DB-01 |

## 4. What did not change

- **The clinical domain, the result lifecycle, the catalogue, billing, microbiology, the audit trail and
  the permissions** — no classification changes. They were assessed correctly and remain correct.
- **The use-case resolution** — 79 is correct and the guard constant is wrong by one.
- **The numerical resolutions** — 48 sub-groups, 38 catalogue columns, 609 tests, 1,152 reference ranges,
  22 reporting disciplines. All measured against the exported live rows.
- **The documentary findings** — the six provable contradictions, the checker's blind spot, the broken
  guard, the presentation-layer test gap.
- **The prohibitions** — no SMS, no e-mail, no external result sharing, no branch concept.
- **The architectural decisions** — Q1, Q4, Q6, Q7 and the single-site removal all stand, and the plan
  proposes no change to the architecture.

## 5. What was added that the previous assessment had missed entirely

| Finding | Why it matters |
|---|---|
| The print sequence is a **process-local counter** while the persisted origin already exists and is unused | In the multi-workstation target two operators would allocate the same print numbers, making the print audit ambiguous. The task needs no schema change |
| The **order identifier has no uniqueness constraint** | Two orders can share an accession number, and the accession number is what the laboratory files the visit under and prints on the label |
| **No SQL Server execution strategy** | A transient fault on the LAN is not retried |
| **Every read is tracked, and the context is process-long by design** | The change tracker accumulates every entity ever loaded across a working day |
| **Each use case is already atomic** | One SaveChanges per use case means one implicit transaction per use case. This strengthens the conclusion that the persistence layer needs no structural change |

## 6. Boundaries observed

No application code was written. No schema was modified and no migration was generated or applied. No
configuration was changed. No build, test, deployment or installation was executed. No archived tool or
legacy executable was run. The reverse-engineering work was not repeated, and the previously completed
investigations were re-read only where a specific evidentiary question required it — the database
configuration, the concurrency mechanism, the write path, the sequence allocation, the index set, the
backup position, and the version separation.

The repository was inspected read-only at c61ed014ea07bf4394361dd1d0e34f0142aa3a4b and is unmodified. The
supplied archives were opened read-only and are unmodified. All deliverables are written outside the
repository, and the first-round documents are preserved on disk with their corrections recorded here and in
the correction register.
