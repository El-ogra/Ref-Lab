> **⚠ PARTLY SUPERSEDED — see revision-01/**
> Section 6 (the documentary baseline) and section 7 (the central architectural fact) stand. The database and deployment characterisations elsewhere in the first-round set are corrected by R1-01 and R1-02; this document's constraint table, repository baseline and technology foundation are unaffected.
>
> The unmodified original text of this document follows below.

# 01 — Mission Understanding and Project Baseline

**Deliverable 1 of the RefLab understanding-and-roadmap mission**
**Prepared:** 2026-12-07 · **Repository assessed at:** commit c61ed014ea07bf4394361dd1d0e34f0142aa3a4b (branch main)
**Nature of this document:** analysis and planning only. No code was written, no migration was generated or
applied, no build or test was executed, no deployment operation was performed, and no repository file was
modified.

---

## 1. What this mission is

To convert two bodies of knowledge into one executable development strategy:

| Input | What it is | What it is **not** |
|---|---|---|
| The legacy reference laboratory system, as documented by completed analysis | The **functional and operational specification** — what the laboratory business actually does | Not an implementation to copy. The legacy technology is explicitly not to be reproduced |
| The RefLab GitHub repository | The **modern architectural and implementation foundation** | Not assumed complete. Its actual state had to be established from the source, not from its own documentation |

The objective is **functional and operational alignment**, not technological duplication.

## 2. Scope

### 2.1 In scope

- Understanding the target system's workflows, rules, catalogues, data structures, specialties, reporting,
  configuration, integrations and operational expectations.
- Completing the accumulated knowledge: resolving contradictions, ambiguities and incomplete descriptions
  from the supplied materials and the current repository.
- Establishing the **actual** state of RefLab from the source at a named commit.
- A traceable comparison of target capability against current implementation.
- A target architecture, a database and domain plan, a bilingual and single-site operating model.
- An end-to-end development roadmap of small, independently actionable tasks.
- A testing strategy, a deployment and production-readiness plan, and an owner-decision register.

### 2.2 Out of scope for this mission

Implementing any feature · modifying any source file · generating, applying or reverting a migration ·
running builds, tests, knowledge-base generators or deployment scripts · installing tools · executing the
legacy application or any archived executable · repeating, auditing or revalidating the completed
reverse-engineering work.

## 3. Constraints that bind every deliverable

These are **owner decisions**, not recommendations. They are reproduced here because every downstream
document depends on them.

| # | Constraint | Effect on the plan |
|---|---|---|
| **A** | **Bilingual Arabic and English**, with a user-visible switch. An English-only application is not acceptable. RTL must be complete, not just translated labels. | Applies to every screen, form, validation message, notification, report, printed document, date/number format and layout. A dedicated workstream (§07). |
| **B** | **Single site only.** One laboratory location. No branches, no branch switching, no branch-level configuration, no branch reporting. Multiple computers on one LAN are not branches. | The legacy branch store, the branch column and the branch digit in the order identifier are all out. A central database serves all workstations. |
| **C** | **No SMS, no e-mail result delivery, no external result-sharing portal, no unrequested external patient-result distribution.** | The legacy SMS gateway, the e-mail helper and any portal integration are excluded even though the legacy system has them. Internal laboratory operations are unaffected. |
| **D** | **No unauthorised scope expansion.** Where a requirement appears to conflict with an explicit constraint, the constraint wins. | |
| **E** | **Preserve the modern architecture.** No replacement by the legacy system; no rebuild on obsolete technology; no speculative redesign. | Architectural changes must be justified by evidence, with affected layers, dependencies, risks, migration and testing implications stated. |
| **F** | **Clinical rule catalogue is definition-only.** The Westgard 2 CV rule is registered, not evaluated. | Must never be described as implemented or behaviourally tested. |
| **G** | **Physiological condition catalogue is owner-configurable.** A free-text, laboratory-definable code list, not a hard-coded enumeration. | Accepted decision; preserved. |
| **H** | **Database changes are owner-gated.** Migrations are never applied automatically and an applied migration is never modified. | Every schema task in the roadmap carries an owner-approval gate. |
| **I** | **Arabic strings come only from the verified label register.** New Arabic text is never invented. | Any Arabic UI work must extend that register under owner approval. |

## 4. Repository baseline

| Item | Value | Status |
|---|---|---|
| Repository | github.com/El-ogra/Ref-Lab | [Verified] |
| Branch | main | [Verified] |
| Remote HEAD inspected | **c61ed014ea07bf4394361dd1d0e34f0142aa3a4b** | [Verified] — cloned and read at this exact commit |
| Handoff baseline | c61ed014ea07bf4394361dd1d0e34f0142aa3a4b | [Verified] — **identical to HEAD. No divergence.** |
| Earlier audited baseline | 67cbbc2a91c393602bedbb7a56a1e7dfd0f97fb9 | [Historical] — superseded |
| Commit subject | Ref Lab: approved decisions (Westgard defined-only, configurable ConditionCode catalogue), Phase 0 factual baseline corrections, R-03 combined enter-results and issue-report, platform-independent KB fingerprint, operations runbook corrected | [Verified] |
| Commit date | 2026-12-07T00:07:06+02:00 | [Verified] |
| Tracked files | 1,136 (317 under src/, 121 under tests/) | [Verified] |
| Working tree after analysis | unmodified | [Verified] |

**There is no gap between the recorded baseline and the live repository.** The two known commit hashes in the
handoff refer to the same commit, so no "changes since baseline" analysis was required. The handoff's own
warning that the baseline "is not a guarantee that it is still the latest commit" was checked and did not
materialise.

## 5. Technology foundation — confirmed from source

| Concern | Technology | Status |
|---|---|---|
| Language | C# 12 | [Verified] |
| Framework | .NET 8 | [Verified] |
| Desktop UI | WPF, net8.0-windows10.0.17763.0, MVVM | [Verified] |
| Architecture | Clean Architecture, four projects | [Verified] |
| Request handling | CQRS with MediatR, pinned to 12.x (licence) | [Verified] |
| ORM | Entity Framework Core 8 | [Verified] |
| Database | Microsoft SQL Server 2019+ | [Verified] |

The dependency rule is enforced, not merely documented:

    Presentation ──▶ Application ──▶ Domain ◀── Infrastructure
            └──────────── Composition Root only ─────────────

The Domain layer has **zero package references and zero project references**, enforced by a build-level
test and by the project file itself. The Application layer references neither the persistence nor the
presentation assembly, and does not reference Infrastructure.

## 6. The documentary baseline — and where it is already stale

The project carries a substantial internal knowledge base. It is well organised, and it is the correct
navigational layer. But it contains **confirmed drift** against the code, which matters because a future
implementer will trust it.

| Document | Claim | Verified state | Verdict |
|---|---|---|---|
| Repository README | "74 / 74 use cases … 741 tests passing" at commit f4daec94 | The commit referenced is **two commits behind HEAD**; the KB entry point states 79 use cases | **Stale** |
| README repository layout | "Docs/USE_CASE_INVENTORY.md — generated … 74 use cases" | The generated folder **is** present and tracked (8 index artefacts); the **count** in the inventory is stale | **Stale count** |
| KB entry point | 79 use cases, 28 tables, 14 screens, 14 areas, 15 permissions, 4 behaviours, 25 guards | Consistent with the source inventory | **Current** |
| Data model document | "28 tables" | 28 confirmed; five migrations, the first creating 27 and the fifth adding the condition catalogue | **Current** |
| Data model document | revision stamp f4daec94 | Behind HEAD | **Minor drift** |
| Legacy evidence tree | Present under Docs/KB/legacy/ | Present and rich — the legacy knowledge is already in the project | **Current, and a strength** |

**This is the single most useful structural finding of the mission: the legacy knowledge is already inside
the project.** The problem is not discovery. The problem is reconciliation — the legacy corpus, the
generated indexes, the README and the code are four different views of the same product, and they have
drifted apart.

## 7. The central architectural fact

The legacy system is not a configurable laboratory information system. It is **one compiled engine per
discipline**, each hard-wired to its own physical table of analyte columns, its own report layout file and
its own form instance, with the schema mutated at run time by ALTER statements shipped inside the binary.

RefLab has already made the correct architectural call — decision **Q1** replaces the legacy profile
tables with a single unified order-test-result table, and the branch apparatus was removed by owner
decision. **The modern architecture is sound and must be preserved.** The work ahead is completeness,
not redesign.

## 8. Where the deliverable set lives

All deliverables are written to a working output area, separate from the repository, so that nothing in
the repository is overwritten.

| # | Document | Content |
|---|---|---|
| 00 | Executive summary (Arabic) | Owner-facing outcome summary |
| 01 | This document | Mission, scope, constraints, baseline |
| 02 | Target-system functional understanding | The legacy behaviour, distilled into product terms |
| 03 | Knowledge gaps and resolutions | Every open question, what was checked, what was resolved |
| 04 | RefLab current-state assessment | Actual architecture, implementation, data, UI, tests, deployment |
| 05 | Capability traceability matrix | Target capability → RefLab state → roadmap disposition |
| 06 | Architecture and data impact assessment | Proposed domain, application, UI, persistence, security, deployment changes |
| 07 | Bilingual and single-site operating requirements | The two binding operating constraints in full |
| 08 | End-to-end development roadmap | Sequenced tasks with dependencies, acceptance criteria, tests |
| 09 | Testing and quality strategy | Test levels, coverage, acceptance conditions, release gates |
| 10 | Deployment and production-readiness plan | Installation, LAN, backup, restore, rollback, handover |
| 11 | Owner decisions and blockers | Only what genuinely needs the owner |
| 12 | Archive intake ledger | What was received, hashed, extracted and read |
