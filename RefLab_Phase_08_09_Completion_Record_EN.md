# RefLab — Phase 8 and Phase 9 Completion Record

**Document ID:** RL-P89-COR-001
**Delivered:** 2026-12-17, in the archive `RefLab_Phases_8_9_Implementation.zip`
**Baseline:** commit `b56fb990f66cc996e6b6a47b3f9cba8cdd9423d6` (the head of `origin/main` when the work began)
**Target framework:** .NET 8 — unchanged (DEC-21.9)

## 1. Owner decisions applied

| Decision | How it was applied |
|---|---|
| **P8-01** | The agent wrote the final Arabic wording of every runtime message. 211 distinct messages across 270 locations, plus the sentences of `RequestExecutor.Describe`. No wording is marked *Pending Confirmation*. |
| **DEC-21.6** | The unit configured for the test is the authoritative unit of the report. It is configurable in the catalogue administration screen, persisted on `TestDefinitions.Unit`, and read by the report composition. An entered unit never overrides it, and no numeric conversion is performed. |
| **DEC-21.7 (OPT-C)** | The derived haematocrit and the derived international sensitivity index are **unavailable**: no value is produced and the reason — clinical approval pending — is reported. The haemoglobin percentage is unaffected. |
| **DEC-21.8** | The age is advanced from the recorded age, its unit and the date it was recorded, to the encounter date, with calendar arithmetic (days, calendar months, calendar years). The recorded age and its date are preserved. |
| **DEC-21.9** | The project stays on .NET 8. No package was added, no target framework was changed, and no architecture was changed to make a .NET 10 migration easier. |
| **P9-02 / P9-05** | The migration and the backup/restore rehearsals are the owner's. Their status is `LOCAL_OWNER_VALIDATION_REQUIRED`. |

## 2. Task-by-task completion

| Task | Status | What the build carries |
|---|---|---|
| **P8-01** | COMPLETED | 211 messages in both dictionaries, resolved through `UiText`; a guard test fails the build on a user-facing literal; a second guard test fails it on a placeholder that is not positional. |
| **P8-02** | COMPLETED | The direction follows the language at run time; no view hard-codes it except the documented patient panel. |
| **P8-03** | COMPLETED | The dates, the numbers and the amounts follow the culture of the workstation; the printed report carries the Arabic title of the laboratory report and renders Arabic clinical data with the Arabic-capable font. |
| **P9-01** | COMPLETED | `reflab.workstation.json` next to the application; the environment variable overrides it; an invalid configuration fails with an operator-readable message; the status strip names the laboratory database. |
| **P9-02** | PARTIALLY COMPLETED | The procedure, the tool and the runbook are delivered. **The two rehearsals are the owner's and are not performed.** |
| **P9-03** | COMPLETED | The first administrator is provisioned by the deployment procedure through `Operator.Create`, `PasswordPolicy` and `Pbkdf2PasswordHasher`; the credential is asked for at execution time. |
| **P9-04** | COMPLETED | A durable file log with a 2 MB rollover and three rolls kept; the path is named by the about screen and by the support information file; no patient identifier is written. |
| **P9-05** | PARTIALLY COMPLETED | The documented procedure is delivered. **The rehearsal is the owner's and is not performed.** |
| **P9-06** | COMPLETED | The version is on the status strip and on a new about screen; the operator can write the support information file; the release notes and the runbook are written; the version was incremented to 0.2.0. |

## 3. The schema of this delivery

One additive migration was **generated and not applied**:

```
20261217212909_AddPatientAgeRecordingDateAndTestUnit
  + Patients.AgeRecordedOn          date, nullable
  + TestDefinitions.Unit           nvarchar(16), nullable
```

The chain is now sixteen migrations. **No migration was applied and no
database was reached** by the agent.

## 4. Build and test result

| Item | Result |
|---|---|
| `dotnet build RefLab.sln -c Release` | **0 errors, 0 warnings** |
| RefLab.Domain.Tests | **505 passed**, 0 failed |
| RefLab.Application.Tests | **504 passed**, 0 failed |
| RefLab.Infrastructure.Tests | **140 passed**, 0 failed |
| RefLab.Integration.Tests | **148 passed**, 4 skipped, 0 failed |
| RefLab.Presentation.Tests | Compiles; **cannot execute** on the build agent (net8.0-windows, no desktop runtime) |
| `scripts/check_dict_parity.py` | **PARITY OK** — 548 keys in both dictionaries |

The four skipped tests are the document tests that need the owner's SQL
Server.

## 5. Deviations

1. **The English message templates were corrected.** The 59 templates that
   carried a value named the placeholder after the expression it was written
   from (`{result.TotalCount}`); the formatter of the framework takes the
   values positionally and would have refused every one of them. The
   templates now name the values by their position, and a guard test holds
   that.
2. **The configuration class of the workstation lives in the Infrastructure
   layer** rather than in the presentation layer, so that its tests run on
   the build agent.
3. **The product does not force the password change at the first sign-in.**
   The protected administrator account is, by a rule of the product, an
   account that no operator action may modify; a forced change would modify
   exactly that account. The change is a step of the deployment procedure
   instead.
4. **The patient panel keeps its deliberate right-to-left direction.** It is
   the Arabic patient-facing surface of the reference product. Every other
   view follows the language the operator chose.

## 6. Limitations

1. The **migration rehearsal** (P9-02) and the **backup and restore
   rehearsal** (P9-05) are the owner's: the cloud environment has no access
   to the owner's SQL Server.
2. The **presentation test suite** cannot execute on the build agent. The
   direction, the culture and the about screen are therefore verified by
   contract tests and by compilation here, and by execution on the owner's
   machine.
3. The **operator-facing messages that originate below the presentation
   layer** — the FluentValidation messages and the domain exception texts —
   are still English. The authorised inventory of P8-01 was the runtime
   messages of the presentation layer, and that inventory is complete; the
   two families above are outside it and are named in the handoff.

## 7. Next phase

Phase 10 — the unified deployment, one installer and two roles — is the
phase that packages this build. It is **not** part of this delivery.
