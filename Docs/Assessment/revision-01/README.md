# revision-01 — Corrected Assessment and Revised Roadmap

**What this folder is:** the corrected version of the first-round assessment, following the owner's
mandatory methodological correction. The first-round documents remain on disk in the parent folder,
unmodified in substance, each carrying a banner naming the sections this revision supersedes.

**Repository assessed at:** c61ed014ea07bf4394361dd1d0e34f0142aa3a4b (branch main) — verified unchanged.

---

## Read in this order

| # | Document | Read it for |
|---|---|---|
| **R1-07** | **Corrected executive summary (Arabic)** | The corrected position, for the owner |
| **R1-01** | **Corrected assessment** | The ten database and deployment subjects in the five-part form, the new findings, the version separation, the re-classification table |
| **R1-02** | **Correction register** | Every previous conclusion that was wrong, with the evidence and the correction — 7 material, 4 classification, 5 omissions, and 11 items confirmed as correct |
| **R1-03** | **Revised development roadmap** | 65 tasks in 3 phases, each with classification, evidence, required change, acceptance criteria, tests and prerequisites |
| **R1-04** | **Task dependencies, critical path and gates** | Two co-critical chains, 11 parallel work groups, the full dependency table, 10 gates, verification approach per task class, effort bands |
| **R1-05** | **Owner decisions register** | The 10 genuine decisions, plus an explicit list of matters deliberately not put to the owner |
| **R1-06** | **Change summary** | What changed, what did not, and what was added that the first round missed |

## The six things that changed most

1. **The application is a SQL Server application.** LocalDB is the default value of a runtime parameter,
   not a platform limitation. Pointing RefLab at a central production server is configuration, not
   development.
2. **The legacy 1.605 product already had the central-database, multi-client model.** The target is not
   "introduce multi-workstation" — it is "keep that model and drop only the branch dimension", which the
   project has already done.
3. **Concurrency is partially implemented.** Detection is absent, but the application exception and its
   operator-facing message already exist and are already wired. The task set is four tasks, not one new
   capability.
4. **The order identifier is supplied by the operator, not generated.** The first-round task assumed
   otherwise. The real gap is the absence of a uniqueness constraint, which is now an owner decision.
5. **The bilingual requirement is known and established.** It was never a discovery and never a question.
   It is a construction-phase workstream.
6. **The print sequence is a process-local counter while its persisted origin already exists and is
   unused.** This is the sharpest multi-workstation finding, and it needs no schema change.

## Boundaries observed

No application code was written. No schema was modified and no migration was generated or applied. No
configuration was changed. No build, test, deployment or installation was executed. No archived tool or
legacy executable was run. The reverse-engineering work was not repeated; the completed investigations
were re-read only where a specific evidentiary question required it. The repository and the supplied
archives are unmodified.
