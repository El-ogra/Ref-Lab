# Ref Lab — Release Notes

## Build 0.2.0 — 2026-12-17

The delivery of **Phase 8 (the bilingual operation and the right-to-left
layout)** and **Phase 9 (deployment, production readiness and release)**.
The build before it was 0.1.0.

### Phase 8 — the bilingual operation

| Task | What the build carries |
|---|---|
| **P8-01** | Every runtime message of the interface — the validation refusals, the status confirmations and the operator explanations — is carried by the dictionary in both languages. **211** distinct messages across **270** locations, translated into Arabic and recorded in `Docs/ui-labels-verified.md`. A guard test fails the build when a user-facing literal is written in the code, and a second guard test fails it when a message names its placeholder after an expression instead of naming it positionally. |
| **P8-02** | The layout direction follows the language the operator has chosen, at run time and without a restart. The hard-coded direction was removed from every view; the patient-record panel keeps its deliberate right-to-left direction, because it is the Arabic patient-facing surface of the reference product. |
| **P8-03** | The dates, the numbers and the amounts follow the culture of the workstation, and the printed report carries the Arabic title of the laboratory report and renders Arabic clinical data — a patient's name — with the Arabic-capable font and from right to left. |

### Phase 9 — deployment and release

| Task | What the build carries |
|---|---|
| **P9-01** | A per-workstation configuration file, `reflab.workstation.json`, next to the application: the laboratory database, the output folder, the path of the diagnostic log and the identity defaults of the laboratory. The environment variable still overrides the connection string. A workstation that is not configured fails with a message the operator can act on, and the status strip names the laboratory database. |
| **P9-02** | The deployment procedure: the owner-run tool applies the pending migrations and runs the catalogue seeding, first as a **dry run** whose report is written to a file the installer inspects. The application never applies a migration and never seeds the catalogue. |
| **P9-03** | The first administrator is provisioned by the deployment procedure: the protected administrator account is created with the credential the owner supplies at execution time, through the existing `Operator.Create`, `PasswordPolicy` and `Pbkdf2PasswordHasher`. |
| **P9-04** | A durable diagnostic log: every request, its duration and its failure are written to a file under the application data directory, rolled over at 2 MB with three rolls kept. The log carries no patient identifier, and its path is named by the about screen and by the support information file. |
| **P9-05** | The documented backup and restore procedure, with the schedule, the commands, the verification and the recovery steps, in `RefLab_Deployment_Runbook_EN.md`. |
| **P9-06** | The build is identifiable: the version is on the status strip and on a new *About* screen, the operator can write a support information file on request, and the release notes are this file. |

### The schema of the build

The build carries **16** migrations. The migration of this delivery is
`20261217212909_AddPatientAgeRecordingDateAndTestUnit`, which adds the
column `AgeRecordedOn` of the table `Patients` and the column `Unit` of
the table `TestDefinitions`. It was **generated, not applied**.

### What the owner still has to do

The two rehearsals of the deployment procedure — the migration rehearsals and
the backup and restore rehearsal — are performed by the owner against the
owner's own laboratory database. Their status is
`LOCAL_OWNER_VALIDATION_REQUIRED`.

### The clinical restrictions of the build

The derived **haematocrit** and the derived **international sensitivity
index** are **unavailable**: the laboratory has not yet approved the factor
and the formula they depend on. The operator is shown the reason rather than
a number nobody approved. The haemoglobin percentage, which the reference
system documents, is unaffected.
