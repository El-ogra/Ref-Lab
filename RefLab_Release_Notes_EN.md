# Ref Lab — Release Notes

## Build 0.3.0 — 2026-12-26

The **release readiness remediation** of the delivery of **Phase 10 (the
unified deployment)**, and the corrections the audit of the build of 0.2.0
found in the source itself. The build before it was 0.2.0.

### The deployment of the laboratory (Phase 10)

| Correction | What was wrong |
|---|---|
| The server role reaches the laboratory database | The connection string of the laboratory database carried the `Instance` keyword, which `Microsoft.Data.SqlClient` refuses: the connection could not even be constructed, and every step of the role that opens the laboratory database — the schema, the catalogue, the administrator, the readiness — failed after the engine was installed and the database existed. The instance is now written into the data source, `Server=.\\REFLAB`, the form the product's own profile writer uses. |
| The profile of the workstation is cached where it can be written | The profile the discovery writes was written next to the executable with an unguarded write. A workstation installed under Program Files cannot write there, and the failure was not a configuration failure: the laboratory was found, and the workstation refused to start. The profile is now written to the folder of the application when it can be written and to the application data folder of the operator when it cannot, and a profile that cannot be cached never stops the laboratory from opening. |
| The client installation ends with a message and not with an exception | The client role wrote the profile and the installation record into the folder of the installation without asking whether it could, and the runbook told the operator to run it from an ordinary prompt. The installer now measures the folder, refuses with a message that names the folder and the way out when it cannot be written and the session is not elevated, and writes the profile of the operator into the folder of the operator. |
| The log of the installation | The log is written to the application data folder of the operator, and every file carries the moment it was written, so that two installations are never written into one file and an ordinary client installation never has to write into Program Files. |
| The console and the debug output of the workstation | The level was placed as a rule over a **category** named `Console` or `Debug`, and no category of the product is: every real category stayed at the default level of the host, and the two sinks carried every request of the laboratory and, at the error level, the raw text of the exception that failed it. The rule is now placed over the provider, and the Entity Framework records — which carry the values of the records they wrote — reach none of the three sinks. |
| The folder the diagnostic log is written to | The server role hardened the folder of the installation, and the log of the laboratory is not written there: the application writes it to the application data folder of the operator. The profile now names that file, and the installation hardens the folder the profile names. |

### The correctness of the clinical content

| Correction | What was wrong |
|---|---|
| A clinical constant is never read with a group separator | The style that carries the group separator reads "3,3" as 33 and "6,25" as 625. An operator who typed a decimal comma stored a factor a hundred times too large, and every derived haematocrit of the laboratory was wrong without an error and without a warning. A factor like that is now refused with the message of the laboratory, and a number written with a decimal point is still a number. |
| A refreshed range is judged against the age of the visit it refreshes | The age of the patient was resolved on their most recent visit, so a historical result of an infant was silently re-pointed at the band of an adult, and the report printed the new limits as if they had always applied. |
| The band of the female infant carries the limit its own sentence states | The band of the C-reactive protein of a female infant carried a limit of 24.0 while its own printed sentence stated 6.0, and the band of the male infant used 6.0: a value of 10 was not flagged at all in a female infant and was flagged in a male one. |
| The sentence of the band of the female newborn agrees with its limits | The band carried the limits 33 and 55 and the sentence "33 – 65 %"; the band of the male newborn carries the same limits with a sentence that agrees with them. The sentence was corrected, and no limit was changed. |
| The three pregnancy bands can be selected | They carried the pregnancy factor of the reference catalogue but named no condition, so they were removed from the bands that compete for a patient and were never selected for anybody: the thyroid results of a pregnant patient were judged against the band of the general population. They now carry the condition code `PREGNANCY` and the legacy marker of a band that is scoped by the sex and by the condition at once, and the catalogue of the physiological conditions of the laboratory is seeded with the condition they name. |
| The report names the band that contradicts its own sentence | The seeder now names every carried band whose limit is absent from its own printed sentence, and every carried band that the range selector can never return for anybody. The band of the alkaline phosphatase of the adult female is named: it carries a lower limit of 35 while its sentence states only the upper limit of 104. Which of the two is right is a clinical judgement, and the seeder changes no clinical value. |

### The privacy of the audit trail

The trail of **one test** is the record of the documents issued for that
case, and it names the case. It was open to every signed-in operator, and
it is now gated by the permission that governs the search of a patient —
the permission the reception desk and the bench already hold. The trail of
the **whole laboratory** and the attendance register were already gated by
the permission that governs the settings.

The audit screen itself stays open, because it also carries the attendance
of the operators, which every operator records for themselves; the two
records it discloses about the whole laboratory are refused in the handler
that serves them.

### The schema of the build

The build carries **17** migrations, the newest of them
`20261224044552_WidenCatalogueColumnsForCarriedContent`.

**No migration was added, changed or removed by this delivery.** Every
correction is in the code and in the carried catalogue, and the schema of
the laboratory is unchanged: the migrations that exist are the migrations
the build of 0.2.0 carried, and a laboratory that has applied them needs
nothing further.

### What the owner still has to do

The rehearsals of the deployment — the migration rehearsals, the backup and
the restore rehearsal, and the rehearsal of the installer on two clean
Windows machines — are performed by the owner, against the owner's own
laboratory database. Their status is `LOCAL_OWNER_VALIDATION_REQUIRED`,
and the rows of the record are in the runbook of §9 and §9.1.

---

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
