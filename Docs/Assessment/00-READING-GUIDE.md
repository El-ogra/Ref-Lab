# RefLab — Understanding, Knowledge Completion and Development Roadmap

**Mission:** transform the accumulated knowledge of the legacy reference laboratory system and the actual
state of RefLab into a complete, reliable, executable development strategy.

**Repository assessed at:** commit c61ed014ea07bf4394361dd1d0e34f0142aa3a4b (branch main) — verified to
be identical to the recorded handoff baseline, so no divergence analysis was needed.
**Nature:** analysis and planning only. No code was written, no migration was generated or applied, no
build or test was executed, no deployment operation was performed, and no repository file was modified.
**Working area:** all deliverables live in this output directory, separate from the repository.

> **REVISION 02 — READ THIS FIRST.** The complete functional completion audit — the full 79-use-case
> inventory, the end-to-end workflow assessment, the exclusions audit, the consolidated roadmap, the owner
> decisions and the single next implementation task — is in **revision-02/**. Start at
> **revision-02/README.md**.
>
> **REVISION 01** corrected the database, deployment, concurrency and localisation sections of the first-round
> documents below, which are **superseded in part** by **revision-01/**. Each first-round document carries a
> banner naming exactly which sections are affected.

---

## Read in this order

| # | Document | Read it for |
|---|---|---|
| **00** | **Executive summary (Arabic)** | The owner-facing outcome summary — start here |
| 01 | Mission understanding and project baseline | Scope, constraints, repository baseline, documentation drift |
| 02 | Target-system functional understanding | The legacy behaviour, distilled into product terms |
| 03 | **Knowledge gaps and resolutions** | Every open question and numerical conflict, what was examined, how it was resolved |
| 04 | RefLab current-state assessment | The actual architecture, implementation, data, UI, tests and deployment state |
| 05 | **Capability traceability matrix** | 83 target capabilities mapped to RefLab state and roadmap disposition |
| 06 | Architecture and data impact assessment | The five proposed changes, with layers, risks and migration implications |
| 07 | Bilingual and single-site operating requirements | The two binding operating constraints in full |
| 08 | **End-to-end development roadmap** | 52 sequenced tasks with dependencies, acceptance criteria and tests |
| 09 | Testing and quality strategy | Test levels, coverage expectations, 13 release gates |
| 10 | Deployment and production-readiness plan | Server, workstations, backup, restore, recovery, handover |
| 11 | **Owner decision register** | The 12 items that genuinely need the owner |
| 12 | Archive intake ledger | What was received, hashed, extracted and read |
| 13 | Annex — Application and Infrastructure inventory | The raw, file-level inventory of those two layers, for audit of the claims in 04 and 05 |

## The four headline findings

1. **The application is not bilingual.** It is dual-surface. The English and Arabic resource dictionaries
   use disjoint key sets — enforced by a guard test — there is no runtime language switch, and the layout
   direction is hard-coded per surface. The requirement is a switchable bilingual application. This is the
   largest workstream.
2. **The application cannot yet be operated as a multi-workstation LAN system.** There is no server model,
   no installer, no configuration file, no backup or restore, and no concurrency protection. A workstation
   with a missing configuration variable currently starts silently against a local database.
3. **The project's own drift guard fails at the assessed commit.** The source yields 79 use cases; the
   guard expects 78. The generated inventory is two commits stale. Six documentation contradictions are
   provable against the source.
4. **The clinical domain is genuinely complete.** Of 83 assessed capabilities, 34 are complete and every
   one of the 18 missing capabilities sits in four areas — bilingual operation, LAN deployment and
   recovery, concurrency, and documentation integrity. No missing capability is in the clinical model, the
   result lifecycle, the catalogue, billing, microbiology or the audit trail.

## What was resolved, and how

The three numerical conflicts carried by the handoff were resolved by **direct measurement against the
exported live data**, never by preference:

| Conflict | Resolution | Basis |
|---|---|---|
| 78 vs 79 use cases | **79** | The generator's own discovery logic replicated read-only against the source |
| 48 vs 38 sub-groups | **No conflict** | 48 = sub-group rows; 38 = test-catalogue columns. Two different measures |
| 852 vs 1,152 reference ranges | **1,152** | The supplied package itself annotates 852 as contradicted by the live store |
| 37 vs 38 catalogue columns | **38** | 38 distinct keys across all 609 exported rows |
| ~96 result profiles | **A storage-bloat metric across three stores and two revisions** | 48 discipline tables in the current deployment; not a scope number |
| 22 reporting disciplines | **Confirmed** | The discipline titles enumerated in the report-template corpus |

## Status labels used throughout

[Verified] · [Needs Verification] · [Prior-Agent Claim] · [Accepted Decision] · [Pending Owner Approval] ·
[Resolved from Available Materials] · [Unresolved — Owner Input Required]
