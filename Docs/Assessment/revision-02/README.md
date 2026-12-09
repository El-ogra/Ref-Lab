# revision-02 — Functional Completion Audit

**Scope:** the complete functional inventory, the end-to-end workflow assessment, the exclusions audit, the
consolidated roadmap, the owner decisions, and the single next implementation task.

**Repository assessed at:** c61ed014ea07bf4394361dd1d0e34f0142aa3a4b (branch main) — verified unchanged.
**Historical records preserved:** the first-round set in the parent folder and revision-01 are untouched and
remain the record of the earlier assessment. This folder supersedes them where it is more complete.

---

## Read in this order

| # | Document | Read it for |
|---|---|---|
| **01** | **Executive completion assessment** | The overall status, the actual completeness with its counting method, the five findings that matter, and the immediate next action |
| **02** | **Complete use-case inventory** | **All 79 use cases**, each with purpose, actor, status, evidence, gaps, task, acceptance criteria and tests — plus the six causes behind the 43 partial completions |
| **03** | **End-to-end workflow assessment** | Patient registration, requests and test selection, result entry, reference-range selection, reports and printing, configuration, and the 47-discipline specialised-workflow inventory |
| **04** | **Requirements traceability matrix (CSV)** | 91 rows mapping 26 owner requirements to workflows, use cases, implementation files, completion status, roadmap tasks, acceptance criteria and verification — generated from the inventory, so it cannot drift from it |
| **05** | **Product exclusions register** | The four binding exclusions, the verification performed for each, the existing guards, and where their coverage is too narrow |
| **06** | **Consolidated implementation roadmap** | 103 tasks in five stages, with dependencies, priorities, readiness, the critical path, and the 13 release gates |
| **07** | **Owner decisions and information** | The 14 genuine decisions, the requirements already established and therefore not asked again, the technical matters I resolve independently, and what can be postponed |
| **08** | **Next implementation task** | The one task to perform immediately, with its exact boundaries and acceptance criteria |
| **09** | **Evidence and verification index** | The evidence behind every major conclusion, and what could not be established |

---

## The headline numbers

| Measure | Value | How it was obtained |
|---|---:|---|
| Use cases | **79** — 52 commands, 27 queries, 14 areas | The generator's own regular expressions and directory walk replicated read-only against the source |
| 100% Complete | **24 (30%)** | Behaviour implemented, integrated, and asserted by a test |
| Partially Complete | **55 (70%)** | A specific, identified behavioural gap |
| Not Implemented | **0** | Every capability exists |
| Not Applicable | **0** | The excluded capabilities are absent from the source entirely |
| Implemented but Unverified | **0** | Every use case is either asserted or has a named gap |
| Blocked by Owner Decision | **0 use cases** | Four *behaviours* are blocked, not use cases |
| Roadmap tasks | **118** in five stages | No task exists for a capability that is already implemented and verified |
| Ready for implementation now | **60** | No dependency, no owner decision, no schema change |
| Owner decisions | **15** | Nine take 5 to 30 minutes; two need laboratory content |
| Prohibited capabilities present | **0** | Verified by search and by the full package-reference enumeration |

---

## The six findings that matter most

1. **The accession number is stored transposed.** The operator types 13 characters; the system stores a
   different 13 characters with positions 1-2 and 3-4 exchanged. The domain is correct; the presentation
   layer swaps the segments. **This is the next task.**
2. **A qualitative result can never be flagged abnormal.** A positive pregnancy test, a positive TORCH IgM, a
   positive hepatitis marker, a positive Widal titre — all print an empty classification cell.
3. **The catalogue is empty.** 609 tests, 48 sub-groups, 1,152 reference ranges, units, conversions,
   abbreviations, constants and the price list are all measured exactly, and none of it is loaded.
4. **The report is a generic document whose configuration never reaches it.** Two divergent compositions, nine
   settings that do not arrive, no column headings, no print number, and one test asserting four tokens.
5. **The permission administration surface is unsafe.** Pressing Apply on the operator screen strips every
   permission from the selected operator; a password change has no ownership check; the operator register is
   readable without authentication and its screen is reachable before sign-in.
6. **Sixteen use cases are unreachable from a screen, or their screen cannot express their input**, and the
   exclusion guards cover only one of the four layers.

---

## Boundaries observed

No application code was written. No schema was modified and no migration was generated or applied. No
configuration was changed. No build, test, deployment or installation was executed. No archived tool or
legacy executable was run. The reverse-engineering work was not repeated; the completed investigations were
re-read only where a specific evidentiary question required it — the database configuration, the concurrency
mechanism, the write path, the sequence allocation, the index set, the backup position, the report pipeline,
the reference-range selection, the version separation and the prohibited capabilities.

The repository is unmodified at c61ed014ea07bf4394361dd1d0e34f0142aa3a4b, and the supplied archives are
byte-identical to what was received.
