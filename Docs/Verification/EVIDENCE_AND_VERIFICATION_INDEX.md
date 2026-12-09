# Evidence and Verification Index

**Repository:** github.com/El-ogra/Ref-Lab
**Branch:** main
**Commit assessed:** the commit recorded in Docs/KB/generated/kb-manifest.json, verified against the
working tree at the time of the run.
**Phase:** safety, integrity and delivery verification

**Purpose.** Every conclusion of this phase is stated here with the evidence that supports it, so that
a reader can check the claim without repeating the work. Where a claim could not be established, it is
recorded as unestablished rather than asserted.

---

## 1. Method, and its limits

| Aspect | What was done |
|---|---|
| Source reading | The request records, handlers, validators, domain entities, rules, EF configurations, the presentation view models and XAML, the seeder and its payload, the documentation tooling scripts, and the generated knowledge-base indexes |
| Targeted search | For concurrency tokens, for the print-sequence allocation, for LOINC and UCUM, for backup and packaging artefacts, for prohibited capabilities, for the stale numeric claims in the top-level documentation |
| Executed validation | A full release build, four test projects, the use-case inventory generator, the knowledge-base build and the knowledge-base check |
| The supplied archives | Opened and read **as data**. The reference application and every archived tool were **never executed**, and no reverse engineering was repeated |

**Limits stated plainly.**

- The .NET 8 runtime is **not installed** on the agent; only the .NET 9 runtime is present. The test
  host was run with a major-version roll-forward. **That is not evidence that the application has been
  validated on its target runtime.**
- No Windows environment is available, so the 24 presentation tests were **not executed**. They are
  not counted as passing anywhere.
- No SQL Server is available, so the real-server integration path was not exercised; the suite ran
  against the in-memory SQLite fixture.
- No database was written to, no migration was applied, and the catalogue seeder was run only against
  the throw-away in-memory database of the test fixture.

---

## 2. The validation gates, exactly as they were run

| # | Gate | Exact command | Passed | Failed | Not executed |
|---|---|---|---:|---:|---:|
| 1 | Restore | dotnet restore RefLab.sln | — | — | — |
| 2 | Build | dotnet build RefLab.sln -c Release | 0 warnings, 0 errors | 0 | — |
| 3 | Domain tests | dotnet test tests/RefLab.Domain.Tests/RefLab.Domain.Tests.csproj -c Release --no-build | 346 | 0 | 0 |
| 4 | Application tests | dotnet test tests/RefLab.Application.Tests/RefLab.Application.Tests.csproj -c Release --no-build | 308 | 0 | 0 |
| 5 | Infrastructure tests | dotnet test tests/RefLab.Infrastructure.Tests/RefLab.Infrastructure.Tests.csproj -c Release --no-build | 77 | 0 | 0 |
| 6 | Integration tests | dotnet test tests/RefLab.Integration.Tests/RefLab.Integration.Tests.csproj -c Release --no-build | 63 | 0 | 0 |
| 7 | Presentation tests | dotnet test tests/RefLab.Presentation.Tests/RefLab.Presentation.Tests.csproj -c Release | 0 | 0 | **24** |
| 8 | Use-case inventory | python scripts/generate_use_case_inventory.py | exit 0 | — | — |
| 9 | Knowledge-base build | python scripts/kb_build.py | exit 0 | — | — |
| 10 | Knowledge-base check | python scripts/kb_check.py | SUCCESS (26 pre-existing warnings) | 0 | — |

**Total executed and passing: 794 test cases across four projects.** The 24 presentation tests are
recorded as **not executed** and are counted nowhere as passing.

**The environment the gates ran in:**

| Item | Value |
|---|---|
| Operating system | Debian GNU/Linux 12 (bookworm), x86-64 |
| SDK installed | 9.0.316 |
| Product target framework | net8.0 (domain, application, infrastructure, integration tests); net8.0-windows10.0.17763.0 (presentation and its tests) |
| .NET 8 runtime installed | **No** — only the .NET 9 runtime is present |
| Roll-forward used by the test host | DOTNET_ROLL_FORWARD=Major |
| SQL Server available | **No** — the in-memory SQLite fixture was used |
| Windows available | **No** |

---

## 3. Evidence for each conclusion of this phase

### 3.1 Task A — the operator permission defect was real and is now closed

| Claim | Evidence | Where it is recorded |
|---|---|---|
| The screen displayed AvailablePermissions while the command sent a separate collection that nothing populated | The list control's selected-items collection is not bindable from markup, so the XAML could not connect the two; the view model now holds one collection of per-permission items, each with its own selection state | src/RefLab.Presentation/ViewModels/OperatorAdministrationViewModel.cs; src/RefLab.Presentation/ViewModels/PermissionChoice.cs |
| An empty submission revoked every permission | The handler revokes what is absent from the submitted set; it now refuses an empty set unless the caller states the removal is intentional | src/RefLab.Application/Features/Identity/AssignOperatorPermissions.cs — ConfirmClearAll |
| The empty-set guard is in the application, not only in the screen | The guard is in the handler; a screen that failed to collect a selection cannot cause a revocation | Same file; covered by an executed application test |
| The operator's existing permissions are loaded and shown | Selecting an operator loads them, and the selected operator is reloaded from the database after a save | OperatorAdministrationViewModel.cs |
| Removing one permission removes only that one | The handler revokes precisely the permissions absent from the submitted set | Executed test: Removing_one_permission_keeps_the_others |
| The operator register is no longer readable without the management permission | The read query now carries the permission requirement | src/RefLab.Application/Features/Identity/GetOperators.cs; executed test: The_operator_register_cannot_be_read_without_the_management_permission |
| No screen is reachable before sign-in | The navigation service refuses any destination other than sign-in without a session; the operator-administration control is bound to the session state | src/RefLab.Presentation/Navigation/NavigationService.cs; src/RefLab.Presentation/MainWindow.xaml; src/RefLab.Presentation/Common/OperatorSession.cs |

### 3.2 Task B — the password authorisation was unsafe and is now separated

| Claim | Evidence | Where it is recorded |
|---|---|---|
| The former command took a target identifier and established nothing about who was asking | The single command was replaced by two | src/RefLab.Application/Features/Identity/ChangeOwnPassword.cs; src/RefLab.Application/Features/Identity/ResetOperatorPassword.cs; the former ChangePassword.cs was deleted |
| Self-service targets the session, never the request | The command carries no target identifier; the handler takes the operator from the current-user abstraction and refuses an unauthenticated caller | ChangeOwnPassword.cs; executed tests: An_unauthenticated_caller_cannot_change_a_password; The_change_applies_to_the_signed_in_operator_and_to_no_other |
| Administrative reset requires the management permission | The command implements the permission requirement; the handler does not require the target's current password | ResetOperatorPassword.cs; executed tests: An_administrator_resets_the_password_of_another_operator; An_operator_without_the_management_permission_cannot_reset_a_password |
| The password policy and the hashing were not weakened | The policy validation and the hasher are called exactly as before; the policy rules and the PBKDF2 implementation were not modified | Executed tests: A_weak_new_password_is_rejected (twice, once per command) |

### 3.3 Task C — the seeding report was inaccurate and is now reliable

| Claim | Evidence | Where it is recorded |
|---|---|---|
| The rejected counter was never incremented | The counter existed and was reported but never advanced; the seeder now advances it only on a genuine rejection | src/RefLab.Infrastructure/Persistence/Seeding/ClinicalCatalogueSeeder.cs |
| The 106 empty catalogue slots are excluded at extraction, not counted by the seeder | The payload carries a source-summary block stating what the source held; the seeder reports those numbers and does not claim to have counted them | SeedData/clinical-catalogue.json, sourceSummary; Docs/Verification/CATALOGUE_SEEDING_RECONCILIATION.md |
| The five rejected ranges name tests the catalogue does not contain | Their identifiers are 151, 152, 153, 154 and 887; they are carried into the seeder so that it refuses them itself | Executed test: The_five_ranges_that_name_no_catalogue_test_are_rejected_and_named |
| A same-key/different-content record is a conflict, not a duplicate | The seeder compares content and reports a conflict without overwriting | Executed test: A_record_that_already_exists_with_different_content_is_reported_as_a_conflict |
| A dry run writes nothing | The dry-run path performs no save | Executed test: A_dry_run_writes_nothing_but_reports_what_it_would_do |
| A repeated seed creates no duplicates | The second run reports everything as already present and writes nothing | Executed test: Seeding_twice_changes_nothing |

### 3.4 Task D — the documentation is now measured rather than asserted

| Claim | Evidence | Where it is recorded |
|---|---|---|
| The README's use-case count was stale | The README said 74; the source held 79; after this phase's split of the password command it holds **80** | README.md; Docs/USE_CASE_INVENTORY.md |
| The top-level documentation was excluded from the numeric-claim check | The check now validates the top-level project documents against the generated indexes, with the same legacy-context exemption the curated documents already had | scripts/kb_check.py — V12 |
| The check catches real problems | It was written first and immediately reported a stale use-case count and a legacy-database count that needed the legacy exemption | The run history of the check during this phase |
| The frozen revision hashes were stale | They now point at the generated manifest, so provenance follows the tree | Docs/KB/START-HERE.md; Docs/KB/CONVENTIONS.md |
| The new cross-cutting files are represented in the indexes | The architecture document names them, and the generated file inventory carries them | Docs/KB/ARCHITECTURE.md; Docs/KB/generated/file-inventory.csv |
| The counts the generator reports | 80 use cases, 53 commands, 27 queries, 78 with a validator, 53 requiring a permission, 80 referenced by a test, 14 feature areas | The generator's own output, exit 0 |

### 3.5 Task E — the age-scoped range is no longer selected for a patient of unknown age

| Claim | Evidence | Where it is recorded |
|---|---|---|
| A missing age used to be treated as 0 years | The query supplied 0; the age is now carried through exactly as recorded and the query raises a clear validation message when an age-scoped range is needed | src/RefLab.Application/Features/Catalogue/GetReferenceRangeForPatient.cs; src/RefLab.Application/Features/Results/OrderTests.cs |
| A band matches only in the patient's own unit | The band comparison requires the unit to be identical, because no conversion rule has been approved | src/RefLab.Domain/ValueObjects/AgeBand.cs; src/RefLab.Domain/Rules/ReferenceRangeSelector.cs; src/RefLab.Domain/ClinicalKnowledge/ReferenceRange.cs |
| A patient of unknown age receives no age-scoped band | Executed test: An_unknown_age_selects_no_age_scoped_band |
| A patient whose age is in another unit receives no band in that unit | Executed test: A_band_does_not_match_a_patient_whose_age_is_in_another_unit |
| A patient recorded in years does not receive a band expressed in days | Executed test: A_patient_in_years_does_not_receive_a_band_expressed_in_days |
| A condition-qualified band is still selected when the age is unknown | Executed test: A_condition_qualified_band_is_still_selected_when_the_age_is_unknown |
| 317 ranges cannot currently be selected because of an age-unit mismatch | 161 expressed in months and 156 in days, against 835 in years; the seeder reports the figure | Executed test: The_seeder_reports_the_ranges_that_cannot_be_selected_because_of_the_age_unit |
| Ten condition bands carry no condition code, and no range carries the sex-and-condition marker | Measured from the payload: the condition marker appears on 10 rows, none of which carries a code, and the sex-and-condition marker appears on none | Executed tests: The_seeder_reports_that_no_range_carries_the_sex_and_condition_marker; and the seeding reconciliation report |

---

## 4. The test evidence, by feature

| Feature | File | Cases | Executed |
|---|---|---:|---|
| Self-service password change | tests/RefLab.Application.Tests/Features/Identity/ChangeOwnPasswordHandlerTests.cs — class ChangeOwnPasswordHandlerTests | 5 | **Yes** — 5 passed |
| Administrative password reset | tests/RefLab.Application.Tests/Features/Identity/ChangeOwnPasswordHandlerTests.cs — class ResetOperatorPasswordHandlerTests | 4 | **Yes** — 4 passed |
| Permission assignment | tests/RefLab.Application.Tests/Features/Identity/OperatorPermissionAssignmentTests.cs | 7 | **Yes** — 7 passed |
| Age-scoped range selection | tests/RefLab.Domain.Tests/Rules/ReferenceRangeAgeSelectionTests.cs | 5 | **Yes** — 5 passed |
| Catalogue seeding | tests/RefLab.Infrastructure.Tests/Persistence/ClinicalCatalogueSeederTests.cs | 12 | **Yes** — 12 passed |
| Operator-administration screen | tests/RefLab.Presentation.Tests/ViewModels/OperatorAdministrationViewModelTests.cs | 7 | **No** — Windows runtime absent |

**33 new test cases were executed and passed. 7 new test cases were not executed.** The seven
unexecuted ones are listed in full in Docs/Verification/TESTS_NOT_EXECUTED.md.

**What the 29 executed cases actually assert**, by name:

*Self-service password change (5):* the password of the signed-in operator is replaced · an
incorrect current password is rejected · a weak new password is rejected · an unauthenticated caller
cannot change a password · the change applies to the signed-in operator and to no other.

*Administrative password reset (4):* an administrator resets the password of another operator · an
operator without the management permission cannot reset a password · a weak new password is rejected
· an unknown operator is rejected.

*Permission assignment (7):* an unchanged selection preserves the permissions · a permission is
added · removing one permission keeps the others · removing every permission is refused without an
explicit confirmation · removing every permission is applied when it is confirmed · an operator
without the management permission cannot assign permissions · the operator register cannot be read
without the management permission.

*Age selection (5):* a band does not match a patient whose age is not recorded · a band does not
match a patient whose age is in another unit · an unknown age selects no age-scoped band · a
condition-qualified band is still selected when the age is unknown · a patient in years does not
receive a band expressed in days.

*Catalogue seeding (12):* the seed carries the measured reference catalogue · the seed states what the
source held before anything was carried forward · the seed invents no Arabic sub-group name · seeding
writes the whole catalogue · the five ranges that name no catalogue test are rejected and named ·
seeding twice changes nothing · a dry run writes nothing but reports what it would do · a record that
already exists with different content is reported as a conflict · the seeder reports the haematocrit
constant discrepancy · the seeder reports the missing Arabic sub-group names · the seeder reports the
ranges that cannot be selected because of the age unit · the seeder reports that no range carries the
sex-and-condition marker.

---

## 5. The measured catalogue evidence

Every figure below was measured from the payload the product loads, and every one of them is
reproducible by the seeder's own report.

| Measurement | Value | Reproduced by |
|---|---:|---|
| Tests received from the source | 609 | The seed's source summary |
| Tests carried forward | 503 | The seeder's report |
| Test rows excluded because they carried no name of any kind | 106 | The seed's source summary |
| Active tests / inactive tests | 95 / 408 | The seeder's report |
| Reference ranges received and carried | 1,152 | The seeder's report |
| Reference ranges rejected | 5 (151, 152, 153, 154, 887) | Executed test |
| Clinical sub-groups | 48 | The seeder's report |
| Sub-groups carrying an Arabic name | **0** | Executed test: the seed invents no Arabic sub-group name |
| Tests carrying an Arabic name | 6 | The seeder's report |
| Units | 70 | The seeder's report |
| Unit names used by the conversion factors with no row in the unit catalogue | 23 | The seeder's report |
| Conversion factors | 167 | The seeder's report |
| Abbreviations | 650 | The seeder's report |
| Clinical constants | 2 | The seeder's report |
| Ranges expressed in days or months, unreachable for a patient recorded in years | **317** | Executed test |
| Condition-qualified ranges carrying no condition code | 10 | Executed test |
| Ranges carrying the sex-and-condition marker | **0** | Executed test |
| Ranges carrying the pregnancy/smoking factor | 3 | The seeder's report |

**The 852 figure that appears in one of the supplied archives is a schema-sample count and was
withdrawn by the analysis itself.** The payload, its own extraction metadata and an independent copy
all report 1,152. The full provenance is in Docs/Verification/ARCHIVE_INTEGRATION_RECORD.md.

---

## 6. What could not be established

| Question | Why it is open | Where it is recorded |
|---|---|---|
| Whether the application behaves correctly on the .NET 8 runtime it targets | The runtime is not installed; the suite ran with a major-version roll-forward on .NET 9 | The test and build report; OD-N in the owner-decisions register |
| Whether the operator-administration screen behaves as the application layer says it does | The Windows desktop runtime is absent; 24 presentation tests were not executed | TESTS_NOT_EXECUTED.md |
| Whether the schema, the concurrency semantics and the print-sequence allocation behave against SQL Server | No server is available; the suite ran against the in-memory SQLite fixture | The test and build report |
| The reference system's rule at an age-band boundary, and its precedence among overlapping bands | Never established by the evidence | C-10; Part E of the owner-decisions register |
| Whether the reference system flagged qualitative results | The outcomes were stored as text; no evidence establishes any flagging | C-3; Part E of the owner-decisions register |
| The reference system's per-discipline validation algorithms | Never recovered | C-3 and C-5; Part E of the owner-decisions register |
| The semantics of three of the five segments of the 13-character order identifier | Never established | EF-07; Part E of the owner-decisions register |
| Whether the reference system honoured the report-sequence origin setting | Never established | EF-02; Part E of the owner-decisions register |

**Every item above is recorded as open. None of them is asserted, and none of them was filled in with
an assumption.**

---

## 7. Where each document of this phase lives

| Document | What it answers |
|---|---|
| IMPLEMENTATION_SUMMARY.md | What was changed, and why |
| Docs/Verification/OWNER_DECISIONS_AND_UNRESOLVED_ISSUES.md | What still needs the owner's authority, and what this phase closed |
| Docs/Verification/REMAINING_CLINICAL_CONFIRMATIONS.md | The clinical confirmations that remain open, item by item |
| Docs/Verification/CATALOGUE_SEEDING_RECONCILIATION.md | The catalogue accounting, in terms a laboratory owner can read |
| Docs/Verification/TEST_AND_BUILD_REPORT.md | Every gate, its exact command and its result |
| Docs/Verification/TESTS_NOT_EXECUTED.md | The tests that were not executed, and why |
| Docs/Verification/EVIDENCE_AND_VERIFICATION_INDEX.md | This document — the evidence behind every claim |
| Docs/Verification/ARCHIVE_INTEGRATION_RECORD.md | What came in from the supplied archives, and how the archive-integrity discrepancy was resolved |
| Docs/Verification/ENGINEERING_FINDINGS_RECORD.md | The six additional engineering findings, and the "double-key mechanism" clarified |
