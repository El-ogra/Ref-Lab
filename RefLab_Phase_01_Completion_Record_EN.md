# RefLab — Phase 1 Completion Record

**Document type:** Phase completion record, delivered with the archive.
**Phase:** Phase 1 — Repair the inert screens, the unsafe financial operations and the authorisation gaps.
**Baseline:** the repository commit `e9b996add357019ba50ab3f407d8159c2a22b041`, cloned read-only and worked on as a local editable copy.
**Delivered archive:** `RefLab_v0.zip` (the first archive of the sequence).
**Completion date:** 2026-12-10.
**Handoff mode:** Mode B — a new agent in a new conversation. No earlier archive existed, so the baseline was the repository commit.
**Owner decisions applied:** DEC-21.11 = **OPT-A** and DEC-21.12 = **OPT-C**, both binding and both implemented. **No other decision was taken, and no other option was preselected.**

---

## 1. Task-by-task completion

All seventeen tasks of the phase are complete. The evidence column names the change and the test that proves it.

| Task | Title | Status | Completion evidence |
|---|---|---|---|
| P1-01 | Give the reception screen its view model | **Complete** | `ReceptionView` declares a constructor that takes `ReceptionViewModel` and assigns the `DataContext`. `ScreenRegistrationGuard` refuses at registration time to register a screen view that cannot receive its view model. `ScreenParityContractTests` asserts the constructor shape of all 14 screen views. The reception desk loads the print-audit trail of the selected case. |
| P1-02 | Load the method sheet and the critical values | **Complete** | `PatientWorkViewModel.OnSelectedTestChanged` issues the load through the existing `GetMethodSheetQuery` / `GetCriticalValuesQuery`; `MethodSheetPanelViewModel` carries the test code and the panel's own `LoadCommand` is bound to a refresh control. |
| P1-03 | Give the six unreachable operator functions a control | **Complete** | `ComputeCommissionCommand`, `SetDefaultAccountTypeCommand`, `AllocateIdentifierCommand`, `AttachPictureCommand`, `SaveAdditionalResultCommand` and `RecordDispositionCommand` are bound in `AccountingView.xaml`, `PatientWorkView.xaml` and `SendOutQueueView.xaml`, each with the input it needs. `OperatorFunctionContractTests` proves the binding. The dictionary parity script passes (277 keys in both dictionaries). |
| P1-04 | Make the hand-over settle the account and make the payment number safe | **Complete** | The hand-over refuses an order whose balance is unsettled and reports the outstanding balance; the balance rule lives in `src/RefLab.Domain/Rules/`; the payment number is allocated by one service that Phase 3 can make database-backed without a rewrite. |
| P1-05 | Send the correct field to the default account type | **Complete** | `AccountingViewModel.DefaultAccountType` is a field of its own, bound to its own control, and is the only value sent to `SetDefaultAccountTypeCommand`. The payment comment is never sent. |
| P1-06 | Amend the abbreviation text | **Complete** | `Abbreviation.UpdateText` was added with its own validation and the handler calls it when the text differs. The meaning remains amendable. |
| P1-07 | Make sign-in failures indistinguishable and throttle repeated attempts | **Complete** | One exception type and one message for every failure cause; a constant-time verification against a dummy hash when the operator does not exist; a short per-operator lockout; the failure is recorded. The password policy, the hashing algorithm and the permission model are unchanged. |
| P1-08 | Restore authorisation granularity on laboratory-wide reads | **Complete** | `ViewStatistics` on the two statistics queries, `ManageAccounting` on the payments ledger, `ManageSettings` on the print audit trail, `SearchPatients` on the follow-up register; the attendance write requires an authenticated session. **No permission was added to the enum.** |
| P1-09 | Correct the results-grid headers and dispose of the unbound derivation Clear command | **Complete** | The workflow-state column is headed `Column.State` and the classification column `Column.Classification`; the new caption was added to both dictionaries in the wording of the verified label source. The derivation `Clear` command was **deleted** — the reference documents no clear action. |
| P1-10 | Add the regression guards that prevent recurrence | **Complete** | Three guards in `tests/RefLab.Application.Tests/Architecture/`: `ScreenWiringTests`, `CommandReachabilityTests` (per view model, against the view that hosts it) and `OperationReachabilityTests`. The operation guard carries an explicit, reviewed allow-list of the twenty operations that Phase 2 exposes. |
| P1-11 | Guard the last administrator | **Complete** | The domain rule `AdministratorGuard` refuses to deactivate the last active holder of administrative authority, refuses to remove that authority from it, and refuses a self-deactivation. It is defined against the effective authority, not against the flag alone. |
| P1-12 | Bound the payment amount | **Complete** | `Money` and `Payment` refuse a negative amount; the payment path refuses a payment above the outstanding balance. The refusal of an over-payment is the safe default and is recorded in §7. |
| P1-13 | Resolve the administrator model | **Complete** | **OPT-A implemented.** The bypass is materialised in `SessionCurrentUser`: an `IsAdministrator` account receives all fifteen permissions at sign-in. `UpdateOperatorCommand` can set and clear the flag, the dead `Operator.Has()` is deleted, and the operator-administration screen shows the authority the product enforces. |
| P1-14 | Record authorisation refusals | **Complete** | The authorisation behaviour records its own refusals — request type, operator and required permission, never the payload — so the behaviour order is unchanged and validation still precedes authorisation. |
| P1-15 | Attribute the payment to its operator | **Complete** | **OPT-C implemented.** The payment carries the operator id and the operator name, both write paths set them, and the audit attributes that already carried an operator name carry the id alongside it. The columns are added in Phase 3; **Phase 1 changes no schema** and a test proves the EF model is unchanged. |
| P1-16 | Release-guard the order-test mutators | **Complete** | The eight `OrderTest` mutators refuse to change a result that has been reviewed, printed or handed over, in the style of `RequireReviewed()`. The reference-value refresh path satisfies the guard rather than bypassing it. |
| P1-17 | Establish the protected developer administrator account and normalise the remaining accounts | **Complete** | The `developer` account is protected in the domain and in the application layer: it cannot be renamed, deactivated, demoted, re-granted or have its credential reset by any operator action, and every refusal names the account. The owner-run provisioning path reduces every other account to a normal user and reports the before and after of each. |

---

## 2. Phase-level acceptance criteria

| Criterion | Status | Evidence |
|---|---|---|
| (a) All 14 screen views receive their view model | **Met** | `ScreenParityContractTests` and `ScreenWiringTests`; the registration guard. |
| (b) Every `[RelayCommand]` in a screen view model is bound in its hosting view, or is a documented internal helper | **Met** | `CommandReachabilityTests` — the reviewed internal-helper list is **empty**. |
| (c) No order can be completed without its balance settled, and no negative or over-payment can be persisted | **Met** | The hand-over gate and the payment guards, with unit and integration tests. |
| (d) A sign-in failure is indistinguishable in message and in timing, and repeated failures are throttled | **Met** | `SignInFailureTests`, `SignInThrottleTests`, `SignInIntegrationTests`, `Pbkdf2DummyVerificationTests`. |
| (e) No operator operation can leave the laboratory without administrative access | **Met** | `AdministratorGuard` — gate VG-13. |
| (f) An authorisation refusal is recorded | **Met** | `AuthorizationRefusalLoggingTests` and `AuthorizationRefusalIntegrationTests` — gate VG-12. |
| (g) Every payment records the operator id and name | **Met** | The payment write paths and the DTO. |
| (h) No released result can be mutated | **Met** | `OrderTestReleaseGuardTests`. |
| (i) The `developer` account is established, protected, and every other account is reduced to a normal user | **Met, with the owner's direction of 2026-12-10** — see §6. | |
| (j) The administrator bypass is materialised and the dead `Operator.Has()` is gone | **Met** | `AdministratorSessionTests`, `OperatorTests`. |
| (k) The screen-wiring, command-reachability and operation-reachability regression tests exist and pass | **Met** | `tests/RefLab.Application.Tests/Architecture/`. |
| (l) Build 0/0; the suite green on the suites that run; the presentation suite preserved and reported as not executed | **Met** | §3 and §4. |
| (m) All seventeen tasks are complete | **Met** | §1. |

---

## 3. Test execution summary

Every suite is reported in exactly one of the four categories of the delivery protocol.

| Suite | Category | Result |
|---|---|---|
| `RefLab.Domain.Tests` | **Passed** | 446 passed, 0 failed |
| `RefLab.Application.Tests` | **Passed** | 407 passed, 0 failed |
| `RefLab.Infrastructure.Tests` | **Passed** | 100 passed, 0 failed |
| `RefLab.Integration.Tests` | **Passed** | 101 passed, 0 failed |
| `RefLab.Presentation.Tests` | **Not executed — environment limitation** | The project targets `net8.0-windows10.0.17763.0` and needs the `Microsoft.WindowsDesktop.App` runtime, which does not exist on Debian. The test host aborts with `You must install or update .NET to run this application`. **Every test was preserved**: none was deleted, disabled, weakened or rewritten. The suite carries **31** test attributes — the 30 of the baseline plus the one this phase added. |

**Total executed:** **1054 tests passed, 0 failed.** The baseline at `e9b996a` was 902 passed, 0 failed — the phase added 152 tests and removed none.

**Commands**

```
dotnet build RefLab.sln -c Release
DOTNET_ROLL_FORWARD=LatestMajor dotnet test tests/RefLab.Domain.Tests        -c Release --no-build
DOTNET_ROLL_FORWARD=LatestMajor dotnet test tests/RefLab.Application.Tests   -c Release --no-build
DOTNET_ROLL_FORWARD=LatestMajor dotnet test tests/RefLab.Infrastructure.Tests -c Release --no-build
DOTNET_ROLL_FORWARD=LatestMajor dotnet test tests/RefLab.Integration.Tests   -c Release --no-build
DOTNET_ROLL_FORWARD=LatestMajor dotnet test tests/RefLab.Presentation.Tests  -c Release --no-build   # environment limitation
python3 scripts/check_dict_parity.py
```

**The `DOTNET_ROLL_FORWARD` variable is an environment fact, not a change to the product.** The build agent has the .NET 9 SDK only, the projects target `net8.0`, and no .NET 8 runtime is installed; the variable lets the net8.0 test host run on the .NET 9 runtime.

---

## 4. Build result

`dotnet build RefLab.sln -c Release` → **Build succeeded. 0 Warning(s), 0 Error(s).**

`TreatWarningsAsErrors` is set in `Directory.Build.props`, so the zero-warning build is an enforced constraint. The dictionary parity script reports **PARITY OK** — 277 keys in both dictionaries, no empty Arabic value and the clinical content untranslated.

---

## 5. Migration status

**Phase 1 made no schema change. No migration file was generated, and no migration was applied, executed or run against any database.**

- The six existing migrations in `src/RefLab.Infrastructure/Persistence/Migrations/` are untouched, and `RefLabDbContextModelSnapshot.cs` is byte-for-byte the baseline file.
- The new operator-id properties of P1-15 are **excluded from the EF model** (`builder.Ignore(...)`), so the model is unchanged. A test asserts that the model does not contain them. The columns are added in **Phase 3 (P3-04)**, which owns the schema.
- `dotnet ef database update`, `Database.Migrate()` and migration SQL were never executed by the development agent. The integration harness creates and drops its own disposable test database; the owner's database was never touched.
- The owner-run provisioning tool `tools/RefLab.Provisioning` **never applies a migration**: it reports that the schema is missing and stops.

---

## 6. The administrator model and the operator accounts

**The model implemented under DEC-21.11 = OPT-A.** There is exactly one administrator model in the codebase:

- The dead `Operator.Has()` was deleted. It was the only member of its kind that was never called, and it conferred nothing.
- The bypass is **materialised in the session**. `SessionCurrentUser.SignIn` grants an account flagged `IsAdministrator` all fifteen permissions, and grants every other account exactly the permissions granted to it.
- `UpdateOperatorCommand` carries `IsAdministrator`, so an operator holding `ManageOperators` can grant and clear the flag after the account has been created.
- `Operator.HoldsAdministrativeAuthority` states the effective authority — the flag or the explicit `ManageOperators` grant — and the last-administrator invariant is defined against it, so it holds whichever way the authority was conferred.
- The operator-administration screen shows the **effective** authority of the selected account, and refuses to replace the grants of an administrator, because the flag and not the list is the source of that authority.

**The protected account.** The account named `developer` is protected in the domain (`ProtectedAccountPolicy`) and in the application layer. No operator action may rename it, deactivate it, demote it, remove its administrator flag, replace its grants or reset its credential; each refusal is explicit, names the account, and is covered by a test.

**The owner's direction of 2026-12-10.** The owner states that the `developer` account already exists and that its password is already set, and that the account must not be touched in any respect. The provisioning path was therefore changed so that it **never modifies an existing protected account** — not its name, not its active flag, not its administrator flag, not its grants and not its credential — and it asks for the credential only when the laboratory holds no protected account at all and one has to be created. The credential was never requested, never received, never written to a file and never logged. This is a deliberate deviation from the wording of P1-17 in the roadmap, which has been updated accordingly.

**The before and after of the accounts.** The account rows are the laboratory's data, and the development agent neither modified nor inspected the owner's database. The reduction is applied by the owner-run path, which reports the before and after of every account:

```
tools/RefLab.Provisioning --inspect     # reports; changes nothing
tools/RefLab.Provisioning --apply       # reduces the other accounts; reports
```

The report carries, for every account: the identifier, the name, whether the account is the protected one, the administrator flag before and after, the active state before and after, the grants before and after, and a sentence naming the change. The protected account is reported with the sentence *"it exists, and it was not modified in any respect"*. The integration test `The_provisioning_reduces_the_other_accounts_and_leaves_the_protected_account_untouched` proves the behaviour against the real EF context, including that the credential provider is never called.

The reduction rule, for the owner to confirm before applying it:

| Account | Administrator flag | The permission that administers the operators | The functional grants |
|---|---|---|---|
| the protected `developer` | **not touched** | **not touched** | **not touched** |
| every other account | cleared | removed | **preserved and reported** |

The functional grants of the other accounts are preserved because which grants an account needs is the laboratory's decision and not the tool's. The owner can narrow them afterwards from the operator-administration screen.

---

## 7. Known limitations and anything that could not be verified here

1. **The permission gates have a consequence the owner must plan for.** The follow-up register — the case list of the reception desk and of the patient-work screen — now requires `SearchPatients`, and the payments ledger requires `ManageAccounting`. The accounts that use those screens must hold those grants, and the owner-run provisioning report shows which accounts hold them today. The laboratory-wide print audit trail requires `ManageSettings`; the trail of **one** test is the patient's own record and stays open to any signed-in operator, so the reception desk keeps working. The gate therefore lives in the handler, which can see the scope of the request, and not in the request marker.
2. **The presentation test suite cannot execute on Debian.** It targets `net8.0-windows10.0.17763.0` and needs `Microsoft.WindowsDesktop.App`. Every test was preserved and the suite is reported as not executed. The behaviour it would have covered — the view models of the sign-in screen and the operator-administration screen — is therefore unverified by execution; the tests that were added to it are in the delivered archive and will run on the laboratory's own machine.
3. **No screen was exercised interactively.** The Debian agent has no display and no WPF runtime, so the "UI verification" column of each task was discharged by source-level contract tests that run on the build agent, plus the written walk-throughs in the task statuses of the roadmap. A human walk-through on Windows is still the owner's own check.
4. **The owner-run provisioning path was proven against a disposable SQLite database, not against the laboratory's SQL Server.** The mechanism, the report and the refusals are proven; the run against the production database is the owner's.
5. **Three further identifier allocations carry the same defect that P1-04 found in the payment number.** `ManageUnitsAndConversions`, `CreateReferenceRange` and `CreatePhysiologicalCondition` compute their next identifier as `Select(id).DefaultIfEmpty(0).Max() + 1`, a form Entity Framework Core cannot translate. The defect was found while P1-04 was being implemented and was **corrected in the operator-creation path** (`CreateOperator`), because the protected account and the administrator model depend on it. The three remaining allocations are **not** corrected in this phase — they are outside the seventeen tasks — and they are reported to the owner as a recommendation for Phase 3, whose P3-03 owns the identifier allocations.
6. **The .NET target remains the owner's decision.** The repository pins the .NET 8 SDK in `global.json`; the build agent has only the .NET 9 SDK, so the pin was relaxed **locally** for the build and restored before the archive was produced. The delivered `global.json` is the baseline file, unchanged.

---

## 8. Outstanding owner decisions

**Only DEC-21.11 (OPT-A) and DEC-21.12 (OPT-C) are approved, and only those two were implemented.** Every other decision in roadmap §21.2 remains open, and no option was preselected for any of them:

| Decision | Subject | Blocks |
|---|---|---|
| 21.1 | The internal window password | P4-04 |
| 21.2 | The four commercial and access controls | P4-01, P4-04 |
| 21.3 | The statistics chart presentation | P7-02 |
| 21.4 | The report-template family scope | P6-05 |
| 21.5 | The accession-number re-use rule | P3-03 |
| 21.6 | The unit that is printed | Phase 6 |
| 21.7 | The INR formula and the haematocrit constant | Release (RG-11) |
| 21.8 | The age-normalisation rule for reference-range selection | The catalogue seed (P9-02) |
| 21.9 | The .NET target | The support commitment |
| 21.10 | The qualitative outcome vocabulary | Release (RG-11) |

**One further item is raised by Phase 1 and needs no decision yet:** the attendance write requires an authenticated session but carries no functional permission, because the reference records attendance for *any* operator (F-V2-033) and the fifteen permissions contain none that fits. Adding an attendance permission would be an owner decision (roadmap §21); it was **not** added.

---

## 9. The next phase

**Phase 2 — Make the completed application operations reachable** is the next phase ready to execute. Its execution prompt is delivered as `RefLab_Phase_02_Execution_Prompt_EN.md`, both inside the archive and as a separate file. The next archive is `RefLab_v01.zip`.
