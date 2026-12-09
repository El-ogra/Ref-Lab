# R1 — 04: Updated Task Dependencies, Critical Path and Gates

**Companion to** R1-03-REVISED-ROADMAP.md. This document states the sequencing: what must be true before
each task may start, which tasks may run in parallel, what the critical path is, and what must be proven
before the laboratory relies on the system.

---

## 1. Phase entry and exit criteria

| Phase | Entry condition | Exit condition |
|---|---|---|
| **A — Construction** | The repository at c61ed014 with the use-case guard repaired | Every requirement in the target specification is either implemented or recorded as owner-gated; the full test suite passes on a Windows agent; the knowledge-base check succeeds; no prohibited capability exists in the source |
| **B — Deployment readiness** | Phase A exit criteria met; the server specification agreed and hardware available | The production environment exists; the database is created from a reviewed script; the configuration is file-based and fails loudly when absent; **a restore has been rehearsed and reconciled**; the two multi-writer mechanisms are proven against two concurrent clients |
| **C — Release and handover** | Phase B exit criteria met | The acceptance scenario passes in both languages; both handbooks exist and have been validated by a reader who did not write them; all release gates pass; the support agreement is signed |

## 2. Two co-critical chains

Both chains must complete. They are independent of one another and can be worked simultaneously.

**Chain 1 — the bilingual requirement** (the longest chain, 8 hops)

    I18N-05  verified Arabic label register extended
       |
    I18N-01  one key namespace, parallel values, parity test
       |
    I18N-02  runtime language switch + dynamic resource resolution
       |
       +--> I18N-03  culture-bound layout direction
       +--> I18N-04  culture-aware dates, numbers, currency
                   |
                I18N-07  culture-aware report renderer
       |
    I18N-08  localised messages  -->  I18N-09  screen-by-screen completion
       |
    TST-04  behavioural presentation tests
       |
    REL-02  acceptance scenario in both languages  -->  REL-05  release gate

**Chain 2 — multi-writer readiness** (8 hops)

    ARC-01  concurrency token
       |
    ARC-02  application-layer enforcement and conflict translation
       |
    ARC-03  concurrency migration (owner-gated)
       |
    DB-01   order-identifier uniqueness constraint (owner-gated)
       |
    DEP-03  database creation and owner-gated migration application
       |
    DEP-12  backup procedure  -->  DEP-13  restore procedure  -->  DEP-16  restore rehearsal [GATE]
       |
    REL-05  release gate

**Chain 3 — the deployment spine** (does not gate the critical path but gates the first production day)

    DEP-01 server specification --> DEP-02 hardening --> DEP-03 database
       --> DEP-04 configuration file --> DEP-05 prerequisites --> DEP-06 installation package
       --> DEP-07 installation guide --> REL-04 administrator handbook

## 3. Parallel work groups

| Group | Tasks that may run simultaneously | Shared constraint |
|---|---|---|
| **P1** | DOC-01, DOC-05, ARC-05, DB-02, I18N-05, TST-05 | none |
| **P2** | DOC-02, DOC-03, ARC-01, CAT-01, CAT-02, TST-01 | DOC-01 must be done first |
| **P3** | ARC-02, ARC-04, I18N-01, TST-06 | ARC-01 and I18N-05 respectively |
| **P4** | ARC-03, I18N-02, I18N-06, RES-01, RES-02, RES-03, TST-02, TST-04 | requires the owner decisions where stated |
| **P5** | I18N-03, I18N-04, I18N-08, DB-01, RES-04, RES-05, RES-06, RES-07, DER-01, DER-02 | owner-gated items wait on the decision register |
| **P6** | I18N-07, I18N-09, I18N-10, TST-03 | TST-03 waits on ARC-02 and DB-01 |
| **P7** | DEP-01, DEP-04, DEP-05, DEP-17 | DEP-04 and DEP-05 are independent of the server |
| **P8** | DEP-02, DEP-06, DEP-08, DEP-09, DEP-11 | DEP-02 follows DEP-01 |
| **P9** | DEP-03, DEP-12 | DEP-03 waits on ARC-03 and DB-01 |
| **P10** | DEP-07, DEP-13, DEP-18, DEP-19 | — |
| **P11** | DEP-14, DEP-16, REL-01, REL-02 | REL-02 waits on both phases |

## 4. Dependency table

| Task | Depends on |
|---|---|
| DOC-01 | — |
| DOC-02 | DOC-01 |
| DOC-03 | DOC-01 |
| DOC-04 | DOC-01, DOC-03 |
| DOC-05 | — |
| ARC-01 | — |
| ARC-02 | ARC-01 |
| ARC-03 | ARC-01, owner approval to apply |
| ARC-04 | ARC-01 |
| ARC-05 | — |
| DB-01 | ARC-03 (migration pattern), owner decision on accession re-use |
| DB-02 | — |
| I18N-01 | I18N-05 |
| I18N-02 | I18N-01 |
| I18N-03 | I18N-02 |
| I18N-04 | I18N-02 |
| I18N-05 | — |
| I18N-06 | I18N-01 |
| I18N-07 | I18N-01, I18N-04 |
| I18N-08 | I18N-01 |
| I18N-09 | I18N-01, I18N-03, I18N-04, I18N-08 |
| I18N-10 | I18N-01 |
| CAT-01 | owner decision on the seeding method |
| CAT-02 | owner decision on data migration |
| CAT-03 | owner content |
| RES-01 | CAT-02 |
| RES-02 | CAT-02 |
| RES-03 | CAT-02 |
| RES-04 | laboratory decision |
| RES-05 | owner decision |
| RES-06 | owner decision |
| RES-07 | owner confirmation |
| DER-01 | laboratory confirmation |
| DER-02 | laboratory confirmation |
| TST-01 | — |
| TST-02 | TST-01 |
| TST-03 | ARC-02, DB-01, TST-01 |
| TST-04 | TST-01 |
| TST-05 | — |
| TST-06 | TST-01 |
| DEP-01 | — |
| DEP-02 | DEP-01 |
| DEP-03 | DEP-02, ARC-03, DB-01 |
| DEP-04 | — |
| DEP-05 | — |
| DEP-06 | DEP-04, DEP-05 |
| DEP-07 | DEP-06 |
| DEP-08 | DEP-05 |
| DEP-09 | DEP-05 |
| DEP-10 | DEP-03 |
| DEP-11 | ARC-04 |
| DEP-12 | DEP-03 |
| DEP-13 | DEP-12 |
| DEP-14 | DEP-13 |
| DEP-15 | DEP-14 |
| DEP-16 | DEP-13 |
| DEP-17 | — |
| DEP-18 | DEP-17 |
| DEP-19 | DEP-17 |
| REL-01 | CAT-01, CAT-02, DEP-03, owner decision on data migration |
| REL-02 | Phase A exit, Phase B exit |
| REL-03 | REL-02 |
| REL-04 | DEP-07, DEP-12, DEP-13, DEP-14, DEP-16, DEP-17 |
| REL-05 | all prior tasks |
| REL-06 | REL-04 |

## 5. Gates

A gate is a point at which work cannot continue until something is **proven**, not merely done.

| Gate | Where | What must be proven | Consequence if not met |
|---|---|---|---|
| **G1 — Documentation integrity** | End of Phase A | The drift guard exits 0; the knowledge-base check succeeds; the six contradictions are corrected | The next implementer inherits a codebase whose documentation misleads them |
| **G2 — Bilingual parity** | End of Phase A | The key-parity test passes; the acceptance reviewer confirms both languages render completely | The bilingual requirement is unmet, and the constraint is explicit |
| **G3 — Clinical safety** | End of Phase A | The haematocrit constant agrees with the evidence; the ISI formula is confirmed; the failure representation and cancellation behaviour are implemented as approved | An implemented derivation or a result-handling rule may be clinically wrong |
| **G4 — Multi-writer correctness** | End of Phase A, verified in Phase B | The concurrency suite passes on real SQL Server; two concurrent clients never lose an update; parallel allocation never duplicates | The laboratory's own data becomes unreliable under daily use |
| **G5 — Schema agreement** | Before DEP-03 | The migration chain applies cleanly to an empty database and to a populated one; the model snapshot matches | The production database diverges from the tested schema |
| **G6 — Restore proven** | Before the first production day | DEP-16: a restore performed from the written procedure, with the row counts reconciled | The laboratory believes it has a backup and does not. **This is the single highest-consequence gate in the plan** |
| **G7 — Configuration safety** | Before the first production day | A packaged build with no configuration fails loudly and never starts against a local database | A technologist enters a patient into an invisible, unbacked-up database |
| **G8 — Constraint integrity** | Before the first production day | The permanent guards pass; no SMS, e-mail, external sharing or branch concept exists in the source | A prohibited capability is reintroduced from the legacy documentation |
| **G9 — Acceptance** | End of Phase C | The acceptance scenario passes in both languages with a qualified laboratory professional | The system is not fit for the laboratory's actual workflow |
| **G10 — Release gate** | End of Phase C | All thirteen release gates from deliverable 09 pass | — |

## 6. Verification approach by task class

| Task class | Verification |
|---|---|
| **Domain behaviour** (ARC-01, RES-05, RES-06, DER-02) | Domain unit tests through the real pipeline; no mock of the unit of work |
| **Persistence and schema** (ARC-03, DB-01) | Migration test on **real SQL Server**, not SQLite — the constraint semantics differ |
| **Concurrency** (ARC-01 to ARC-04, DB-01, DEP-10) | Real SQL Server, **two concurrent connections**, not one. SQLite's locking does not reproduce the target behaviour |
| **Presentation and localisation** (I18N-01 to I18N-10) | Behavioural tests driving the views, plus a qualified Arabic reader reviewing the rendered output. The existing source-text contract tests remain as a supplementary structural guard |
| **Catalogue and data** (CAT-01 to CAT-03, RES-01 to RES-04, REL-01) | A reconciliation report measured against the known legacy counts, repeatable and idempotent |
| **Deployment and operations** (DEP-01 to DEP-19) | **Execution, not review.** Each task's acceptance criterion is an executed action with a record: the server checklist is signed off, the restore is performed, the package installs on a clean machine |
| **Documentation** (DOC-01 to DOC-05) | The tooling itself is the test — the guard exits 0, and a deliberately wrong number fails the check |

## 7. Effort bands

Relative sizing only. No durations are given, because the team size and the laboratory's working calendar
have not been stated.

| Band | Meaning | Typical tasks |
|---|---|---|
| **S** | Under a day of focused work | DOC-01, DOC-03, DOC-05, ARC-05, DB-02, I18N-06, I18N-10, TST-05, DEP-04 |
| **M** | One to three days | DOC-02, DOC-04, ARC-01, ARC-02, ARC-04, I18N-02, I18N-04, I18N-05, I18N-08, TST-01, TST-02, TST-06, CAT-01, CAT-03, RES-02, RES-03, RES-04, RES-07, DEP-05, DEP-17, DEP-18, DEP-19 |
| **L** | Several days to one to two weeks | ARC-03, DB-01, I18N-01, I18N-03, I18N-07, TST-03, TST-04, CAT-02, RES-01, RES-05, RES-06, DER-01, DER-02, DEP-01, DEP-02, DEP-03, DEP-06, DEP-07, DEP-08, DEP-09, DEP-10, DEP-11, DEP-12, DEP-13, DEP-16, DEP-17, REL-01, REL-02, REL-04 |
| **XL** | Multi-week, requiring laboratory participation | I18N-09 (the screen-by-screen bilingual pass with professional review), DEP-15, REL-03, REL-05 |

**The two XL items are both volume-and-review tasks, not design tasks.** I18N-09 is the single largest
engineering item in the plan; REL-03 is the largest documentation item.

## 8. Sequencing recommendation

If the team is small, the plan should be worked as **two parallel streams** with a single owner-facing
checkpoint:

- **Stream 1 — clinical and data integrity:** ARC-01 to ARC-04, ARC-05, DB-01, DB-02, CAT-01, CAT-02,
  CAT-03, RES-01 to RES-07, DER-01, DER-02, and the DOC workstream.
- **Stream 2 — the bilingual requirement and its test capability:** I18N-01 to I18N-10, TST-01, TST-02,
  TST-04, TST-05, TST-06.

The two streams share only the owner decisions and the release gate. Phase B then runs as a third block
once the server hardware is available, and DEP-16 is the last item before the laboratory takes the system.
