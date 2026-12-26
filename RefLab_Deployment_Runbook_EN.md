# Ref Lab — Deployment Runbook

**Document ID:** RL-DEP-001
**Applies to:** the Phase 8, Phase 9 and Phase 10 deliveries of Ref Lab (build 0.2.0)
**Audience:** the project owner and the local coding agents of the owner

> ### What this runbook is, and what it is not
>
> Every step in this runbook is **run by the owner or by the owner's local
> agents, against the owner's own laboratory database**. The cloud
> implementation could not run any of them: it has no access to the owner's
> SQL Server, and applying a migration or restoring a backup against a
> laboratory that holds patient data is the owner's decision alone.
>
> The runbook is the *procedure*. The product contains the code the procedure
> drives — the migrations, the catalogue seeder, the operator provisioning and
> the diagnostic log — and the procedure tells the owner exactly how to drive
> it, what to look at, and what evidence to keep.

---

## 1. Prerequisites

| Requirement | Detail |
|---|---|
| SQL Server | **SQL Server 2012 or later.** SQL Server 2019, 2022 or SQL Server Express 2019/2022 are the recommended editions. The product targets SQL Server exclusively; there is no other engine. **The installer installs SQL Server Express 2022 itself**, with the instance named **REFLAB** (decision 21.15). |
| .NET SDK | **.NET SDK 8.0** (the project stays on .NET 8 — DEC-21.9). |
| Tool | `dotnet-ef` 8.0, installed explicitly: `dotnet tool install --global dotnet-ef --version 8.*` |
| Tool | `sqlcmd` (SQL Server Client Command Line Utilities) for the backup and the restore of §7. |
| Permissions | A login that may `CREATE DATABASE`, `ALTER DATABASE`, `BACKUP DATABASE` and `RESTORE DATABASE`, and that owns the schemas of the laboratory database. |
| Connection | The connection string of the laboratory database, in the workstation configuration file of §2 or in the `REFLAB_CONNECTION_STRING` environment variable. |

**Check the prerequisites before anything else:**

```powershell
dotnet --version          # expect 8.0.x
dotnet ef --version       # expect 8.0.x
sqlcmd -?                 # expect the command line utility
```

---

## 2. The workstation configuration (P9-01)

The product reads its configuration from `reflab.workstation.json`, a file
placed **next to the application executable**. The file that ships with the
product is a template without any credential:

**Where the file is read from and written to.** The file is *read* from the
folder of the application, and — when that folder holds no file — from the
application data folder of the operator
(`%APPDATA%\\RefLab\\reflab.workstation.json`). It is *written* to the
folder of the application when that folder can be written, and to the folder
of the operator when it cannot: a laboratory installs the product under
Program Files, and that folder is writable by the administrators of the
machine alone. A workstation installed there therefore keeps its profile in
the folder of its own operator, and the laboratory is not unreachable
because of a file that may not be written. A profile that cannot be cached
never stops the laboratory from opening.

```json
{
  "connectionString": "",
  "outputFolder": "",
  "logPath": "",
  "laboratoryName": "",
  "laboratoryNameArabic": "",
  "laboratoryStrapline": "",
  "laboratoryContact": "",
  "currencyCode": "EGP"
}
```

| Setting | Meaning |
|---|---|
| `connectionString` | The laboratory database. **The only secret the file can hold.** |
| `outputFolder` | The folder the printed documents are written to. |
| `logPath` | The file the diagnostic log is written to. When it is empty the log is written to `%APPDATA%\\RefLab\\logs\\reflab.log`. |
| `laboratoryName` … | The identity of the laboratory, as it is printed on a document. |

**Resolution order of the connection string:** the explicit argument of the
host → the `REFLAB_CONNECTION_STRING` environment variable → the
`connectionString` of the configuration file. The environment variable
therefore **overrides** the file, which is what a developer and an automated
run use; a customer edits the file.

**A workstation that is not configured fails loudly.** The application reads
the file before it builds its host, validates the connection string, and — if
the configuration is missing or unreadable — shows the operator a message
naming the setting to fix and stops. It never starts against a fallback
database, and it never shows a stack trace.

**Evidence to keep:** a screenshot of the failure message of a workstation
with an empty configuration file, and the status strip of a configured
workstation showing the **name of the laboratory database**.

---

## 3. The schema deployment (P9-02)

> **The agent never applies a migration and never runs this procedure
> against the owner's database.** The two rehearsals of this section —
> §3.4.1 and §3.4.2 — are the owner's, and the result of each is recorded in
> §9.

### 3.1 The procedure, as a script

```powershell
# From the root of the repository.
$env:REFLAB_CONNECTION_STRING = "Server=.;Database=RefLabDb;Trusted_Connection=True;TrustServerCertificate=True"

# 1. The schema.
dotnet run --project tools/RefLab.Provisioning -- --migrate

# 2. The catalogue, as a dry run, and the report of the dry run.
dotnet run --project tools/RefLab.Provisioning -- --seed-dry-run --report .\\deployment\\seed-dry-run-report.txt

# 3. The catalogue itself.
dotnet run --project tools/RefLab.Provisioning -- --seed --report .\\deployment\\seed-report.txt
```

### 3.2 The same procedure, by hand

```powershell
# The migrations.
dotnet ef database update --project src/RefLab.Infrastructure --startup-project src/RefLab.Infrastructure

# What the seeder would do, and nothing else.
dotnet run --project tools/RefLab.Provisioning -- --seed-dry-run --report .\\deployment\\seed-dry-run-report.txt
```

The tool **never applies a migration by itself** except through the explicit
`--migrate` command, and the composition root of the application **never**
resolves the database initialiser — a guard test
(`PresentationLayerBoundaryTests`) holds that.

### 3.3 What the dry run is for

The dry run computes what the seeding would do and **writes nothing**: no
row is inserted, and no entity is even registered with the change tracker.
Its report is the file the installer inspects:

* the counts of every catalogue (received, eligible, seeded, already present, rejected);
* the **conflicts** — a record the laboratory already holds whose content differs from the carried content, with the fields that differ;
* the **rejections** — a record that could not be carried faithfully;
* the **warnings**.

The run exits with the code **4** when anything was rejected, so that the
deployment script stops and the owner reads the report.

### 3.4 The two rehearsals

#### 3.4.1 On an empty database

1. Create an empty database: `CREATE DATABASE RefLabRehearsalEmpty;`
2. Apply the **complete** migration chain to it:
   ```powershell
   $env:REFLAB_CONNECTION_STRING = "Server=.;Database=RefLabRehearsalEmpty;Trusted_Connection=True;TrustServerCertificate=True"
   dotnet ef database update --project src/RefLab.Infrastructure --startup-project src/RefLab.Infrastructure
   ```
3. **Expected schema check** — the migration history holds every migration
   of the chain, and the baseline tables are there:
   ```sql
   SELECT MigrationId FROM __EFMigrationsHistory ORDER BY MigrationId;
   SELECT COUNT(*) FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_NAME = 'Patients';
   ```
   The history must hold **16** rows for build 0.2.0 — the baseline
   `20261110103458_InitialCreate` and the fifteen additive migrations that
   follow it, the last of which is
   `20261217212909_AddPatientAgeRecordingDateAndTestUnit`.
4. Run the dry run of §3.1 against it and keep the report.
5. **Cleanup** — drop the database that was created for the rehearsal and
   nothing else: `DROP DATABASE RefLabRehearsalEmpty;`

#### 3.4.2 On a database at the previous migration

1. Create a second empty database and bring it to the migration that
   precedes the last one:
   ```powershell
   $env:REFLAB_CONNECTION_STRING = "Server=.;Database=RefLabRehearsalUpgrade;Trusted_Connection=True;TrustServerCertificate=True"
   dotnet ef database update 20261217141250_AddPatientSearchIndexes --project src/RefLab.Infrastructure --startup-project src/RefLab.Infrastructure
   ```
2. **Expected check before the upgrade** — the history holds fifteen
   migrations and the last one is `20261217141250_AddPatientSearchIndexes`;
   the column `AgeRecordedOn` of `Patients` and the column `Unit` of
   `TestDefinitions` **do not exist yet**:
   ```sql
   SELECT COUNT(*) FROM INFORMATION_SCHEMA.COLUMNS
   WHERE TABLE_NAME = 'Patients' AND COLUMN_NAME = 'AgeRecordedOn';
   SELECT COUNT(*) FROM INFORMATION_SCHEMA.COLUMNS
   WHERE TABLE_NAME = 'TestDefinitions' AND COLUMN_NAME = 'Unit';
   ```
   Both counts must be **0**.
3. Apply the remaining migration:
   ```powershell
   dotnet ef database update --project src/RefLab.Infrastructure --startup-project src/RefLab.Infrastructure
   ```
4. **Expected check after the upgrade** — the history holds sixteen
   migrations, the last of which is
   `20261217212909_AddPatientAgeRecordingDateAndTestUnit`, and the two
   columns above now exist. The counts of §3.4.2 are **1** and **1**.
5. **Cleanup** — `DROP DATABASE RefLabRehearsalUpgrade;`

> **Never point a rehearsal at the laboratory database itself.** The
> rehearsals of this section are performed against databases that were
> created for them and that are dropped afterwards.

---

## 4. The first administrator (P9-03)

A fresh installation has no way in: the sign-in needs an operator row, and
nothing in the application creates one. The account is therefore established
by the deployment procedure, not by the application.

```powershell
# Reports what the provisioning would do. Nothing is changed.
dotnet run --project tools/RefLab.Provisioning -- --inspect

# Establishes the protected administrator account. No other account is changed.
dotnet run --project tools/RefLab.Provisioning -- --apply

# Reduces every account except the protected one to a normal user. The tool
# asks for a confirmation before it writes anything.
dotnet run --project tools/RefLab.Provisioning -- --demote-others
```

| Property | How it is met |
|---|---|
| A fresh installation can be signed into | The `--apply` run creates the protected administrator account `developer`. |
| **No other account is changed** | The `--apply` run creates one account and touches nothing else: the administrator flag, the active state and every grant of every other account are left exactly as they were. Which grants an account needs is the laboratory's decision, and a run that establishes the first administrator has no business making it. |
| The reduction of the other accounts is a separate action | `--demote-others` reduces every account that is not the protected administrator account to a normal user: the administrator flag is cleared and the permission that administers the operators is removed, while the functional grants are kept. It is never part of `--apply`, and it asks for the confirmation `DEMOTE` before it writes. |
| The account carries administrator rights | The account is created with the administrator flag and is active. |
| The password is stored only as a PBKDF2 hash | The credential is hashed by the existing `Pbkdf2PasswordHasher`; the plain value is never stored, never logged and never written to a file. |
| The password is changed after the first sign-in | The credential is asked for at execution time and is a **temporary** one. The owner signs in with it and changes it immediately, through the self-service `ChangeOwnPassword` operation of the operator screen. |

The credential is **asked for at execution time** — it is never taken from a
file, from the command line or from an environment variable, and it is never
echoed. It is validated by the existing `PasswordPolicy` (twelve characters
or more, a letter and a digit).

> **Why the product does not force the password change.** The protected
> administrator account is, by a rule of the product, an account that **no
> operator action may modify**: it cannot be renamed, demoted, deactivated or
> have its credential reset. A flag that forced a password change at the next
> sign-in would modify exactly that account. The procedure therefore carries
> the change as a step the owner performs, and the handoff lists it as the
> owner's first action after the installation.

**Evidence to keep:** the transcript of the `--inspect` run, the transcript
of the `--apply` run **with the credential masked**, and a screenshot of the
successful sign-in with the new administrator account.

---

## 5. The diagnostic log (P9-04)

Every request, its duration and its failure are written to the diagnostic log
of the workstation. The log is a file:

| | |
|---|---|
| Default path | `%APPDATA%\\RefLab\\logs\\reflab.log` |
| Configurable | the `logPath` of the configuration file of §2 |
| Retention | the file is rolled over at 2 MB and three rolls are kept (`reflab.log.1` … `reflab.log.3`), so the log never grows without bound |
| Content | the name of the request, its duration, its failure — **never a patient identifier**, because the behaviour logs the name of the request and not its payload |

**The log path is discoverable from the application:** the *About* screen of
the shell names it, and the support information file of §8 carries it.

**Windows permissions:** the **server role** of the installer sets the
permissions of the folder the profile names — the folder the log of the
workstation is actually written to — and of the folder of the installation.
The **client role** and the running application do not, so on a client
workstation run this in PowerShell, signed in as the Windows user who runs
Ref Lab (the folder keeps access for that user, the local administrators
and the system):

```powershell
icacls "$env:APPDATA\RefLab\logs" /inheritance:r /grant:r "${env:USERDOMAIN}\${env:USERNAME}:(OI)(CI)F" "*S-1-5-32-544:(OI)(CI)F" "*S-1-5-18:(OI)(CI)F"
```

If `logPath` is configured, apply it to that folder instead. Entity Framework
records below Warning are not written, and the text of the others is withheld.

**Evidence to keep:** the log file of a workstation on which a command was
made to fail, showing the error record.

---

## 6. The laboratory identity

The identity of the laboratory — its name, its Arabic name, its strapline,
its contact line and the currency it bills in — is a **setting of the
laboratory**, not a constant of the product. It is configured on the
*Laboratory settings* screen and it is printed on every document. The
workstation configuration file of §2 carries the same values as the defaults
of a fresh installation.

---

## 7. The backup and the restore (P9-05)

> **A restore rehearsal is a release gate.** The rehearsal of §7.4 is the
> owner's; the cloud implementation could not perform it and did not claim it.

### 7.1 The schedule

| What | When |
|---|---|
| The full backup of the laboratory database | **Every night**, after the laboratory has closed. |
| The log backup | Every night, together with the database. |
| The restore rehearsal | **Every month**, against a disposable database, following §7.4. |
| A copy of the backup away from the laboratory machine | **Not required by this runbook.** The laboratory manager may copy, move or send the backup files wherever they wish — to a USB disk, to a network share, to a cloud drive, or keep them on the laboratory machine. The choice belongs to the laboratory. |

### 7.2 The backup

```sql
BACKUP DATABASE [RefLabDb]
TO DISK = N'C:\\Backups\\RefLabDb_20261217_2300.bak'
WITH FORMAT, STATS = 10;
```

> **`COMPRESSION` is deliberately not in this command.** SQL Server **Express**
> refuses it — *"BACKUP DATABASE WITH COMPRESSION is not supported on Express
> Edition"* — and the laboratory runs SQL Server Express. The backup is
> therefore written without compression: the file is larger, and it is
> written at all. (An earlier version of this runbook carried
> `WITH COMPRESSION` and stated that the option works in every edition from
> SQL Server 2012 onward. **That statement was wrong for Express**, and it is
> corrected here.)

**Verify the backup before it is trusted**, and keep the output of every
backup run in the laboratory's own log book:

```sql
RESTORE VERIFYONLY FROM DISK = N'C:\\Backups\\RefLabDb_20261217_2300.bak';
```

The answer **"The backup set on file 1 is valid."** is the evidence. A
backup that has not been verified is a file, not yet a backup.

#### Who may read the backup files

The backup files hold the laboratory's patient data. They are readable by
**the laboratory manager and the SQL Server service, and by nobody else.**
Run these in PowerShell, signed in as the manager, and replace
`<manager-account>` with the Windows account of the laboratory manager:

```powershell
# The folder: the manager and the SQL Server service may write into it.
icacls "C:\Backups" /inheritance:r /grant:r "NT SERVICE\MSSQL$:(OI)(CI)(M)" "<manager-account>:(OI)(CI)(F)"

# The backup file itself: readable by the manager and by the SQL Server
# service, and by nobody else.
icacls "C:\Backups\RefLabDb_20261217_2300.bak" /inheritance:r /grant:r "NT SERVICE\MSSQL$:(R)" "<manager-account>:(R)"

# Check what the file is readable by.
icacls "C:\Backups\RefLabDb_20261217_2300.bak"
```

`NT SERVICE\MSSQL$` is the account SQL Server Express runs under by default.
If the laboratory installed the service under an account of its own, that
account is the one to name instead.

> The SQL Server service needs **write** access to the *folder* — it writes
> the backup file there — and **read** access to the *file*, which it reads
> when the database is restored. The manager needs both.

#### A backup cannot be restored onto an older engine

The format of a backup is read by the engine that wrote it and by **later**
engines only. A backup taken on SQL Server 2022 cannot be restored on SQL
Server 2019 or older, and a backup taken on SQL Server Express 2019 cannot be
restored on SQL Server 2012.

The minimum engine this product runs on is **SQL Server 2012** (§1). The
laboratory runs SQL Server Express 2019 or 2022, so a backup taken there is
restorable on that engine and on every later one — and on **no older
engine**. When the engine of the laboratory is upgraded, the backups taken
before the upgrade can no longer be restored on the new engine: restore
them on the old engine first, or keep the old engine until they are no
longer needed.

### 7.3 The restore

```sql
-- The target database is restored with MOVE, because the names of the files
-- of the source and of the target have to differ. Each MOVE names the
-- logical file of the source and the physical file of the target, with TO
-- between them.
RESTORE DATABASE [RefLabDbRestore]
FROM DISK = N'C:\\Backups\\RefLabDb_20261217_2300.bak'
WITH MOVE N'RefLabDb' TO N'C:\\Backups\\RefLabDbRestore.mdf',
     MOVE N'RefLabDb_log' TO N'C:\\Backups\\RefLabDbRestore_log.ldf',
     RECOVERY,
     STATS = 10;
```

> The earlier version of this runbook wrote the clause as
> `MOVE N'RefLabDb', N'...'` — without the `TO`. SQL Server refuses that
> form ("Incorrect syntax near ','"), and the restore of §7.4 could not run.
> The clause above is the one that was run against the engine.

> The logical file names of the backup are the ones of the laboratory
> database. **Confirm them before the rehearsal** rather than assuming them:
> ```sql
> SELECT name, physical_name FROM sys.master_files
> WHERE database_id = DB_ID('RefLabDb');
> ```

### 7.4 The rehearsal, and what a successful restore looks like

A backup that was taken is not a backup that can be restored. The rehearsal
restores the backup into a **separate, disposable** database and reconciles
it:

1. Restore as in §7.3, into `RefLabDbRestore`.
2. **The schema is complete** — the tables of the baseline and of every
   additive migration are there:
   ```sql
   SELECT COUNT(*) FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_NAME = 'Patients';
   SELECT COUNT(*) FROM __EFMigrationsHistory;
   ```
   The second count must be **17** for build 0.2.0, and the first must
   match the laboratory database.
3. **The data is complete** — the row counts of the principal tables of the
   laboratory database and of the restored database are compared and are
   equal:
   ```sql
   SELECT COUNT(*) FROM Patients;
   ```
   The names of the tables are the names of the laboratory's own schema:
   confirm them with `SELECT TABLE_NAME FROM INFORMATION_SCHEMA.TABLES`
   rather than assuming them.
4. **The history is complete** — the last migration of the restored
   database is the last migration of the laboratory database:
   ```sql
   SELECT TOP 1 MigrationId FROM __EFMigrationsHistory ORDER BY MigrationId DESC;
   ```
5. **The restored database is usable** — the application is started against
   it (a workstation whose configuration file points at it), an operator signs
   in, and the report of a patient is printed. A restore that produced a
   database the application cannot open is not a successful restore.
6. **Cleanup** — `DROP DATABASE RefLabDbRestore;` and the backup file is
   deleted if the rehearsal made it.

**The difference between a successful backup and a successful restore:** a
successful backup is a file that exists and has a plausible size; a
successful restore is a database that was rebuilt from that file and that
reconciles with the laboratory database on the schema, on the data and on the
migration history, and that the application can work with. Only the second
one is evidence.

### 7.5 The recovery steps

When the laboratory database itself has to be recovered:

1. Stop the application on every workstation.
2. Restore the backup of §7.3 **over the laboratory database**, using the
   `WITH REPLACE` of the restore, after taking a copy of the damaged
   database under a different name for the record.
3. Run the migration of §3.1 — the restored database is restored to the state
   of the backup, which may be older than the current schema:
   ```powershell
   dotnet run --project tools/RefLab.Provisioning -- --migrate
   ```
4. Check the migration history as in §7.4.
5. Start the workstations, sign in, and check the patient work screen.


---

## 10. The installer (Phase 10)

The installer is `tools/RefLab.Installer`. It is run once on each machine of
the laboratory, it asks once which role the machine plays, and it does
exactly that.

```powershell
# On the laboratory server, from an elevated prompt:
RefLab.Installer.exe --role server --network 192.168.10.0/24 --sql-media "<folder of the unpacked SQL Server Express 2022 media>"

# On every other machine of the laboratory:
RefLab.Installer.exe --role client
```

| Argument | Meaning |
|---|---|
| `--role <server|client>` | The role of the machine. It is asked for when it is not given. |
| `--network <cidr>` | **The network of the laboratory**, for example `192.168.10.0/24`. The server role opens its two ports to this network **and to nothing else**; a run that does not name it opens no port at all and says so. |
| `--sql-media <path>` | The folder the media of SQL Server Express 2022 was unpacked into. The installer never downloads anything. |
| `--server <address>` | The address of the laboratory server, when the operator names it instead of letting the client role find it. |
| `--database <name>` | The name of the laboratory database. The default is `RefLabDb`. |
| `--log-folder <path>` | The folder the diagnostic log of the workstation is written to. |
| `--report-folder <path>` | The folder the reports of the installation are written to. |
| `--discover-timeout <seconds>` | How long the client role waits for the answers of the network. The default is three seconds. |
| `--non-interactive` | Never ask. |

### 10.1 The server role

The server role carries out **fourteen steps**, and every one of them is
re-runnable: a step that finds its work already done reports that it changed
nothing.

| # | Step | What it does |
|---|---|---|
| 1 | Prerequisites | The machine must be Windows and the session must be elevated. |
| 2 | SQL Server Express 2022 | Installed silently from the media of the package, with the instance named **REFLAB**, with TCP/IP and Named Pipes enabled, with the browser starting automatically, and with the licence terms accepted. |
| 3 | The instance | The instance is switched to mixed mode, so that it accepts SQL authentication as well as Windows authentication. |
| 4 | The service account | The service of the instance runs under `NT Service\MSSQL$REFLAB`. |
| 5 | The protocols | TCP/IP and Named Pipes are enabled and the service is restarted. |
| 6 | The browser | The SQL Server Browser starts automatically and is running. |
| 7 | The TCP port | The rule for the TCP port 1433 is opened **to the network of the laboratory**. |
| 8 | The UDP port | The rule for the UDP port 1434 is opened **to the network of the laboratory**. |
| 9 | The database | The laboratory database is created. |
| 10 | The connection profile | `reflab.workstation.json` is written. It carries the server, the instance **REFLAB** and the database, and **no credential**. |
| 11 | The schema | The pending migrations are applied. |
| 12 | The catalogue | The clinical catalogue is seeded **after a dry run**, and the report of the dry run and the report of the run are both kept. |
| 13 | The administrators | The protected administrator account `developer` is established with a credential the owner supplies at that moment, and the SQL administration login is created. |
| 14 | The finishing | The installation record is written, the log folder is created with the permissions of §5, and the readiness of the laboratory is checked. |

**The credential of the SQL administration login.** The owner approved
(decision 21.14) that this credential is generated, shown **exactly once** on
the console, and written **nowhere**: not to the installation log, not to the
installation record, not to the connection profile, not to the report of the
installation, and not to the command line of any process. The engine itself
requires the credential to be changed at the first use of the login, so it
cannot be used as it was handed over.

> **Write the password down when it is shown.** It is not shown again, and
> there is no way to recover it from the product.

### 10.2 The client role

The client role **finds the laboratory server by itself**. The operator types
no address, no instance name and no credential.

1. The client asks the local segment for the instances of SQL Server it
   holds, through the **SQL Server Browser** on the UDP port 1434 (decision
   21.16).
2. When exactly one instance answers, it is taken.
3. When several answer and the profile of the workstation pins the instance
   **REFLAB**, the pinned one is taken.
4. When several answer and nothing pins one of them, the findings are shown
   and the operator chooses. The client **never guesses**: an operator that
   works against the wrong instance writes to the wrong laboratory.
5. When nothing answers, the profile of the workstation is used if it names a
   server, and otherwise the installer says so and points at both mechanisms:
   the browser of the network and the profile of the workstation.

What was found is written into `reflab.workstation.json` and read back at
the next start-up. The status strip of the workstation names the server and
the database it is attached to.

**The folder of the installation and the session of the installer.** The
client role writes the installation record into the folder of the
installation, and that folder is writable by the administrators of the
machine alone when the laboratory installs the product under Program Files.
The installer therefore measures the folder before it writes anything:

- the folder can be written: the installation goes on, from an ordinary
  prompt;
- the folder cannot be written and the session is **elevated**: the
  installation goes on;
- the folder cannot be written and the session is **not** elevated: the
  installation is **refused** with a message that names the folder and the
  way out, and with a non-zero exit code. Nothing is left half-written.

The connection profile of the operator is written into the application data
folder of the operator when the folder of the installation cannot be
written, so that the workstation finds the laboratory either way.

**The log of the installation** is written to the application data folder of
the operator, as `install-<moment>.log`, so that two installations are
never written into one file and an ordinary client installation never has to
write into Program Files.

The environment variable `REFLAB_CONNECTION_STRING` still overrides the
profile of the workstation, for the occasions when it is needed.

Nothing leaves the laboratory network: the discovery is a broadcast on the
local segment, and no telemetry, no external service and no cloud call is
involved.

### 10.3 The upgrade of an installation that already exists

The installer recognises the installation, backs the laboratory database up
and proves that the backup can be read **before** it changes anything, runs
the reconciliation reports of the laboratory before the migrations that create
the unique indexes, applies only the migrations the database itself reports
as pending, and seeds the clinical catalogue only when the laboratory holds
none.

```powershell
RefLab.Installer.exe --upgrade --backup-folder C:\Backups --reconciliation-folder .\scripts\reconciliation
```

| Argument | Meaning |
|---|---|
| `--backup-folder <path>` | The folder the backup of the laboratory database is written to. **The upgrade refuses to change anything when the folder is not named**, and when the backup cannot be taken or cannot be read. |
| `--reconciliation-folder <path>` | The folder the reconciliation reports `R01` to `R05` live in. A report that finds duplicates stops the upgrade and names them. |

The backup is taken **without compression**, because SQL Server Express
refuses it, and it is verified with `RESTORE VERIFYONLY` — a backup that has
not been verified is a file, not yet a backup. The rule of §7.2 governs who
may read the backup file, and the installer does not touch it.

### 10.4 The uninstaller

The uninstaller removes the files of the application and the shortcuts of the
laboratory. **Everything else is kept unless the owner expressly asks for
it.**

```powershell
# The application is removed; the database, the configuration and the log are kept.
RefLab.Installer.exe --uninstall

# The database is removed as well, and only when its name is typed.
RefLab.Installer.exe --uninstall --remove-database --confirm-database RefLabDb
```

| Argument | Meaning |
|---|---|
| `--uninstall` | Remove the installation of the laboratory. |
| `--remove-database` | Remove the laboratory database as well. **The removal of the database needs its name**, typed as `--confirm-database <name>`. |
| `--confirm-database <name>` | The name of the database, typed to confirm its removal. A confirmation that does not name the database keeps it. |
| `--remove-configuration` | Remove the connection profile of the workstation as well. |
| `--remove-log` | Remove the diagnostic log of the workstation as well. |
| `--shortcut-folder <path>` | The folder the shortcuts of the laboratory live in. |

The shared .NET runtime is **never** removed: it belongs to the machine and
not to the laboratory, and removing it would break every other program of the
machine. Nothing is removed from anywhere but the machine the uninstaller runs
on.

### 10.5 The offline package

The package of the laboratory carries everything a laboratory machine needs
on a machine with no internet connection: the installer, the published
application, the media of SQL Server Express 2022, the installer of the .NET
8 desktop runtime, the documentation and the licence and attribution of the
media of the product.

```powershell
.\scripts\build_offline_package.ps1 -OutputPath C:\Package -PublishPath C:\RefLab\publish -SqlMediaPath C:\SQLEXPR_2022 -DotnetRuntimePath C:\dotnet-desktop-runtime-8.0.11-win-x64.exe
```

Every argument of the command is **mandatory**: the script refuses to build
a package whose prerequisites are missing, and it names the one that is
missing. The **size of the package is stated** by the script — it is printed
at the end of the run and written into `package-size.txt` of the package —
so that the owner knows what the laboratory has to carry.

The script writes `package-manifest.sha256`, which names every file of the
package with its SHA-256 digest, and **the installer verifies the manifest
before it writes anything to the machine**. A package whose files were
altered or that is missing a file is refused, and the operator is told which
file it was.

Nothing in the package contacts an external service: the setup of the engine
has its update check switched off, and the discovery of the laboratory is a
broadcast on the local segment.

### 10.6 The rehearsal

The whole deployment is proved on clean machines before a laboratory sees it.
The rehearsal is the **owner's**, on a machine with no laboratory on it, and
its record is the record of P10-08. The cloud implementation could not run
any part of it: it has no Windows machine, no SQL Server and no second
machine of the laboratory.

---

## 8. The release (P9-06)

| Artefact | Where |
|---|---|
| The version of the build | The status strip of the shell and the *About* screen. Build 0.3.0 carries this delivery. |
| The release notes | `RefLab_Release_Notes_EN.md`, at the root of the repository. |
| The support information | The *About* screen writes `reflab-support-<timestamp>.txt` into the documents folder of the operator: the version, the build date, the runtime, the culture, the laboratory database, the server, the path of the diagnostic log and the path of the configuration file. |

The support information file carries **no patient identifier, no credential
and no clinical data**.

---

## 9. The rehearsal record

The owner fills this page in and keeps it with the laboratory's own records.

| Rehearsal | Date | Performed by | Result | Evidence kept |
|---|---|---|---|---|
| §3.4.1 — the complete chain on an empty database | | | | |
| §3.4.2 — the upgrade from the previous migration | | | | |
| §3.3 — the catalogue dry run, no unexpected conflicts | | | | |
| §4 — the first administrator | | | | |
| §7.4 — the backup and restore rehearsal | | | | |

**The status of the two rehearsals of §3 and of §7.4 is
`LOCAL_OWNER_VALIDATION_REQUIRED` until the rows above carry a result.**

### 9.1 The rehearsal of the installer (P10-08)

| Rehearsal | Date | Performed by | Result | Evidence kept |
|---|---|---|---|---|
| §10 — the server role on a clean machine | | | | |
| §10 — the client role on a second machine, with nothing typed | | | | |
| §10 — the client role when several instances answer | | | | |
| §10 — the client role when nothing answers | | | | |
| §10 — the server role run a second time | | | | |

**The status of the rehearsal of the installer is
`LOCAL_OWNER_VALIDATION_REQUIRED` until the rows above carry a result.**
