> **⚠ PARTLY SUPERSEDED — see revision-01/**
> This document is superseded in full by Phase B of R1-03-REVISED-ROADMAP.md and by R1-01 sections 3 S6, S7 and S10. The substantive material is largely retained, but the framing changes: the absence of a server, installer, configuration file and backup runbook is a Production Requirement — Pending rather than a gap in the current build, and T-DEP-04 is rewritten to retain the development fallback while requiring a loud failure in packaged builds (C-05).
>
> The unmodified original text of this document follows below.

# 10 — Deployment and Production-Readiness Plan

**Purpose:** the plan to take RefLab from a developer's machine to a running single-site laboratory with
several workstations on one LAN, with a backup and restore procedure the laboratory can actually execute.

**Status:** this is a plan. No installation, deployment, packaging, backup or restore operation was performed
during this mission.

---

## 1. The gap this plan must close

The legacy system was a **single-workstation desktop application with a local database file**. The target is
a **multi-workstation client-server system on one LAN**. Nothing in the current repository specifies that
operating model.

| Capability | Current state | Required |
|---|---|---|
| Packaging | None — build, copy the folder, run | A versioned installation package per workstation |
| Configuration | One environment variable with a hard-coded LocalDB fallback | A configuration file per workstation, resolved at start-up, with a loud failure if it is wrong |
| Server deployment | Not specified | SQL Server on the laboratory server, database created and migrated by the owner |
| Workstation deployment | Not specified | A repeatable installation procedure |
| Backup | Not specified | An automated, scheduled, verified backup |
| Restore | Not specified | A rehearsed restore procedure with a row-count reconciliation |
| Recovery | Not specified | A recovery objective and a recovery test |
| Concurrency | No concurrency token anywhere | Optimistic concurrency with a clear conflict message |
| Multi-user security | Not specified | Service accounts, least privilege, password policy in practice |
| Printing over a network | Printer roles configurable in the product, but no device guidance | A printer-role mapping that works from every workstation |

## 2. The target topology

    ┌──────────────────────────────────────────────────────────────┐
    │  LABORATORY SERVER (one physical machine, one site)          │
    │                                                              │
    │   SQL Server 2019+  ──►  RefLab database (28 tables)         │
    │   Scheduled backup job ─►►  backup folder (retained copies)  │
    │   Lab file share  ──►►  installation package + print spoolers │
    └──────────────────────────────────────────────────────────────┘
                 ▲                    ▲                    ▲
                 │ LAN                │ LAN                │ LAN
        ┌────────┴───┐        ┌───────┴────┐       ┌───────┴────┐
        │ Workstation│        │ Workstation│       │ Workstation│
        │ Reception  │        │ Results    │       │ Reporting  │
        └────────────┘        └────────────┘       └────────────┘

**Rules of the topology**

| Rule | Reason |
|---|---|
| One database, one site, no cloud | The single-site constraint and the prohibition on unauthorised scope expansion |
| No local database file on any workstation | Otherwise the workstations diverge and the laboratory loses a single consistent data environment |
| The schema is applied by the owner, from a reviewed script | The existing governance rule; the application never applies a migration |
| Every workstation is configured to point at the server | The LocalDB fallback must be inert in production — see task **T-DEP-04** |
| No internet exposure | The database is reachable on the LAN only |
| Backups run on the server, not on workstations | One backup point for one database |

## 3. Workstreams

### W-A — Server preparation

| Task | Content | Acceptance |
|---|---|---|
| **T-DEP-01** | Define the server specification: CPU, RAM, disk sizing for the expected order volume and the retention period, the SQL Server edition, the backup storage location and its retention | A written specification the owner can hand to whoever provisions the machine |
| **T-DEP-02** | Install and harden SQL Server: a dedicated service account, Windows authentication only, the database created with the correct recovery model, the data, log and backup files on separate volumes | A checklist executed and signed off; no mixed-mode authentication; a documented recovery model |
| **T-DEP-03** | Create the application database and apply the migration chain **from a reviewed script**, with the owner present | The five migrations apply cleanly to an empty database; the resulting schema matches the model snapshot |
| **T-DEP-04** | Remove the production-dangerous fallback | The LocalDB fallback must be unreachable in a packaged build. A workstation that cannot reach the database must fail with a clear diagnostic, never silently start against a local database |

**Why T-DEP-04 is not cosmetic:** today, a workstation with a missing or mistyped environment variable starts
successfully against a **local database**. In a laboratory, that means a technologist enters a patient into a
database nobody else can see and that is never backed up. This is the single highest-consequence
configuration defect in the current build.

### W-B — Workstation installation

| Task | Content | Acceptance |
|---|---|---|
| **T-DEP-05** | Define the workstation prerequisites: Windows version, .NET desktop runtime, fonts (including the Arabic font), printer drivers, screen resolution | A one-page prerequisite sheet the owner can hand to IT |
| **T-DEP-06** | Produce a versioned installation package: a publish output, a per-workstation configuration file, an installation script, an uninstall script | A clean machine installs from the package and reaches the sign-in screen against the server database |
| **T-DEP-07** | Write the installation and configuration guide | The owner or a competent IT colleague installs a workstation unaided, following the document |

### W-C — Printers and devices

| Task | Content | Acceptance |
|---|---|---|
| **T-DEP-08** | Define the printer-role deployment: which physical device serves each of the six roles, how a role maps to a shared queue, and how a workstation discovers it | The same report prints identically from every workstation |
| **T-DEP-09** | Define the barcode and label device behaviour, including the identifier symbology and the failure behaviour when a device is unavailable | A barcode that cannot be produced produces a clear, actionable error — never a silent blank |

### W-D — Backup, restore and recovery

| Task | Content | Acceptance |
|---|---|---|
| **T-DEP-10** | Write the backup procedure: what is backed up, the schedule, the retention, where copies live, and how a restore is verified | A scheduled backup exists and a copy is verified readable |
| **T-DEP-11** | Write the restore procedure, step by step, including the pre-restore checks, the exact restore commands, the post-restore reconciliation, and who is authorised to run it | **A restore is rehearsed end to end** and a row-count reconciliation matches |
| **T-DEP-12** | Define the recovery objective and a disaster-recovery procedure: what happens if the server fails, what happens if a workstation fails, what is lost in each case | A written procedure; a failed server is recoverable from backup |
| **T-DEP-13** | Separate the physical machine from the data: define the rebuild procedure for a replaced server | A server can be rebuilt and the data restored without the owner's improvisation |

**T-DEP-11 is the most important task in this document.** A backup that has never been restored is not a
backup. It must be rehearsed at least once before production, and once again after any significant schema
change.

### W-E — Security and access

| Task | Content | Acceptance |
|---|---|---|
| **T-DEP-14** | Define the operator account policy: how accounts are created, who authorises them, the password policy, how access is revoked, and the attendance record's role | A new operator can be created and deactivated by an authorised person, and both actions are recorded |
| **T-DEP-15** | Define the workstation security baseline: screen lock, the accounts that may hold the database credentials, and the prohibition on sharing an operator login | Every action in the audit trail is attributable to one person |
| **T-DEP-16** | Review the permission set against the laboratory's real job functions | Every job function has a permission set; no operator holds a permission the job does not need |

### W-F — Continuous integration and release

| Task | Content | Acceptance |
|---|---|---|
| **T-DEP-17** | Introduce a build pipeline: restore, build, test, and the two knowledge-base scripts | A push runs the full gate and reports a pass or fail |
| **T-DEP-18** | Introduce a release pipeline that produces the versioned installation package with a recorded build number | A release artefact can be traced to a commit |

## 4. Data migration from the legacy system

**This is a separate decision, not part of the deployment plan.** The legacy system holds a live patient
database. Whether any of it is migrated is an owner decision with clinical and legal weight, and it is
recorded in deliverable 11.

If migration is approved, the shape is known and the work is bounded:

| Item | Content |
|---|---|
| What is migratable | The test catalogue (609 tests, 38 columns) · the sub-group catalogue (48 rows, **with no Arabic names**) · reference ranges (1,152 rows, 18 columns) · units, conversions and abbreviations · the constant table · the price list |
| What is migratable with care | Patient records and historical results — only if the laboratory confirms the legacy identifiers, the result semantics and the privacy position |
| What is not migratable | The legacy clear-text credentials · the legacy connection strings stored inside the database · the branch apparatus · the legacy permission-grant columns |
| The identifier | The 13-character layout is preserved in the modern system. A migration must map legacy identifiers onto the modern layout and must account for the branch digit that occupied position 9 |
| The validation | Every migrated row must be reconciled: counts per table, per-test coverage, reference-range coverage against the catalogue, and the Arabic-name completeness for the 48 sub-groups |

## 5. Operational readiness checklist

Before the first production day, every line must be true:

| # | Check | How it is proven |
|---|---|---|
| 1 | The server is provisioned to the written specification | T-DEP-01, T-DEP-02 |
| 2 | The database schema is applied from a reviewed script | T-DEP-03 |
| 3 | A workstation cannot silently fall back to a local database | T-DEP-04, automated test |
| 4 | Every workstation installs from the package and reaches the sign-in screen | T-DEP-06 |
| 5 | Printers are mapped to their roles and print identically from every workstation | T-DEP-08 |
| 6 | A backup runs on schedule and a copy is verified readable | T-DEP-10 |
| 7 | **A restore has been rehearsed and reconciled** | T-DEP-11 |
| 8 | The recovery procedure is written and understood | T-DEP-12, T-DEP-13 |
| 9 | Operator accounts and permissions follow the written policy | T-DEP-14, T-DEP-16 |
| 10 | The application is bilingual, and the switch works on every workstation | The localisation workstream |
| 11 | Both languages are accepted by a qualified laboratory professional | Acceptance script in both languages |
| 12 | Every release gate in deliverable 09 passes | G1 to G13 |
| 13 | The operator handbook and the administrator handbook exist | Written by the owner, reviewed by the laboratory |
| 14 | The support contact and the escalation path are documented | Owner decision |

## 6. Post-implementation support

| Item | Recommendation |
|---|---|
| First-line support | The laboratory's own senior technologist, using the operator handbook |
| Second-line support | The project maintainer, against a defect log |
| Defect intake | A defect record with the reproduction steps, the affected area, the language, and the build number |
| Regression discipline | Every fix ships with a test that would have caught it — this is the practical answer to the presentation-layer coverage gap |
| Backup monitoring | The backup job reports success or failure to someone who will act on it; an unnoticed failed backup is the most common way a laboratory discovers it has no backup |
| Change control | A schema change requires a new migration, an owner approval, and a rehearsed restore before it reaches production |
