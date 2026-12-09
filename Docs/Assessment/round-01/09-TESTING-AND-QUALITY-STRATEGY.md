> **⚠ PARTLY SUPERSEDED — see revision-01/**
> Section 3.2 (concurrency) is reclassified by R1-01 section 3 S8 and R1-02 correction C-04: detection is absent but the application exception and its operator-facing message are already implemented and wired, so the task set is ARC-01 to ARC-04 and TST-03 rather than a single new capability. The release gates are retained, with G6 and G7 added in R1-04.
>
> The unmodified original text of this document follows below.

# 09 — Testing and Quality Strategy

**Purpose:** the quality strategy that the roadmap implements and that the release gate enforces. This
document states the standard; deliverable 08 states the tasks that achieve it.

---

## 1. The current baseline

| Measure | Value |
|---|---:|
| Test files | 116 across 5 projects |
| Test methods | **724** |
| Executable cases | **781** (765 non-WPF + 16 WPF) |
| Architecture guards | 25 tests / 42 executable cases |
| Skipped tests | **0** |
| Use cases with a test reference | **79 of 79** |
| View models with a test file | **3 of 20** |
| UI-driving tests | **0** |

**The application layer is fully covered. The presentation layer is almost entirely uncovered.** That
asymmetry dictates the strategy: the testing effort of this project must move from the domain and
application layers, where it already is, into the presentation layer, where the product is about to change
most.

## 2. Test levels and what each must cover

| Level | Project | Purpose | Rule |
|---|---|---|---|
| **L1 — Domain unit** | Domain.Tests | Entities, value objects, enums, the 8 rules policies, exception behaviour | Pure, no I/O. Every rule policy must have a test for every branch, including the rejection branches |
| **L2 — Application unit** | Application.Tests | Use cases through the **real** MediatR pipeline over fakes | One test per use case is the floor, not the goal. Validation, authorisation and exception translation must be asserted, not assumed |
| **L3 — Persistence** | Infrastructure.Tests | EF mapping, owned value objects, converters, migration integrity, PDF rendering, hashing | Against **SQLite in-memory** by default and **real SQL Server** when the environment variable is set. Mapping tests must cover the owned-value-object prefix rule |
| **L4 — Integration** | Integration.Tests | End-to-end clinical workflow, clinical safety, print audit, persistence mapping, presentation source contracts | Must run against the **generated migration**, not `EnsureCreated`, on the real-SQL-Server path |
| **L5 — Presentation** | Presentation.Tests | View models, navigation, error presentation, **localisation**, RTL | The **new** home of the quality effort. Must become behavioural rather than source-text |
| **L6 — System / acceptance** | New | The laboratory's real scenarios, end to end, on a real SQL Server, in both languages | Executed with the owner before release. This is the release gate |

## 3. Mandatory new coverage

### 3.1 Localisation — L5, new

| Test | Assertion |
|---|---|
| Key-parity test | Every key present in the English dictionary is present in the Arabic dictionary, and vice versa. **Fails the build otherwise.** This is the single most valuable new test in the project, because it makes bilingual drift impossible |
| Non-empty value test | No key resolves to an empty or whitespace value in either language |
| Switch test | Setting the language changes every visible string on the active surface, without a restart |
| Culture-format test | Dates, times, decimal amounts and percentages render per the active culture; a decimal separator is never confused with a thousands separator |
| Direction test | The root flow direction flips with the culture, and numeric grids remain readable in both directions |
| Persistence test | The language preference survives an application restart |
| Report-rendering test | An Arabic report renders with correct shaping, correct alignment and a correct reference-range heading, in both paper sizes |

### 3.2 Concurrency — L3 and L4, new

| Test | Assertion |
|---|---|
| Lost-update test | Two operators load the same result; the second save is rejected with a clear conflict, not silently applied |
| Distinct-row test | Two operators edit **different** results of the same order; both succeed — concurrency control must not become over-locking |
| Sequence allocation test | Two workstations allocate order identifiers concurrently and never receive the same identifier |

### 3.3 Cancellation and history — L4, conditional on the owner decision

Test behaviour must be written **after** the owner decides, because the two candidate behaviours are
mutually exclusive. The roadmap task therefore carries the test design as part of its definition-of-done.

### 3.4 The presentation layer — L5, new

Seventeen view models have no test. The minimum bar for the release:

| Requirement | Detail |
|---|---|
| Every view model has a test file | A guard test that enumerates the view models and fails if any is untested — the same technique already used successfully for the 25 architecture guards |
| Every navigation entry has a test | Assert the target screen resolves and the parameters bind |
| Every error path has a test | The error presenter is exercised for each exception family |
| The result-entry screen has a behavioural test | Enter a result, review it, print it, hand it over — and assert the state machine advances and that illegal transitions are refused |

## 4. What must not be tested by source-text inspection

The existing presentation contract tests read XAML and source files **as text**. That was the right call
while the layer was static and the build agent had no WPF runtime. It is **not** an acceptable substitute
for behaviour once the localisation work lands, because a source-text test cannot verify that a string
actually renders, that a layout mirrors correctly, or that a converter produces the right output.

**Rule:** the 18 existing source-text contract tests may remain as a **fast supplementary guard** for
structural properties (a screen exists, a resource key is defined). Every behavioural property must be
covered by a real test. The roadmap requires a **Windows-capable test agent** as a release prerequisite.

## 5. Coverage expectations

| Scope | Expectation | Enforcement |
|---|---|---|
| Domain rules policies | 100 % of branches, including every rejection branch | A guard test that fails when a policy has no test file, plus the existing convention test |
| Use cases | 79 of 79 with a test reference — **maintained**, not merely achieved | The use-case generator already checks this and must keep doing so (after its constant is corrected) |
| View models | 20 of 20 | A new guard test |
| Exceptions | Every domain exception type must be thrown by at least one code path and asserted by at least one test | A new guard test — this closes the two dead exception types as a side effect |
| EF configurations and converters | Direct named coverage for the 6 configuration classes and 7 converters | Currently exercised only indirectly |
| Localisation keys | 100 % parity | The key-parity test |

## 6. Release gates

A release candidate may not be shipped unless **every** gate below passes.

| # | Gate | Command / method | Blocking |
|---|---|---|---|
| G1 | Build clean | `dotnet build RefLab.sln -c Release` — **0 warnings, 0 errors** | Yes |
| G2 | All tests pass | `dotnet test RefLab.sln -c Release` — all 5 projects green on a **Windows** agent | Yes |
| G3 | Use-case guard passes | `python scripts/generate_use_case_inventory.py` — exit **0**, count matches the constant | Yes |
| G4 | Knowledge base is current | `python scripts/kb_check.py` — **SUCCESS**, no stale index, no broken link | Yes |
| G5 | Localisation parity | The key-parity test passes | Yes |
| G6 | Migrations are consistent | The model snapshot matches the migrations; **no migration is modified after it has been applied** | Yes |
| G7 | No prohibited capability exists | A grep-and-assert test proves there is no SMS, no e-mail sender and no external result-sharing code in the source | Yes |
| G8 | Single site holds | A test proves no branch concept exists: no branch column, no branch table, no branch-switching command, no branch filter, no branch field on any report | Yes |
| G9 | Migration against a real server | The full migration chain applies to a **real SQL Server** instance successfully, and a rehearsal database is built and dropped | Yes |
| G10 | Backup and restore rehearsed | A backup is taken, the service is stopped, the backup is restored into a fresh database, and a **row-count reconciliation** matches | Yes |
| G11 | Concurrency verified | The lost-update test passes on a real SQL Server, not only on SQLite | Yes |
| G12 | Acceptance run | The owner completes the scenario script in deliverable 08 in **both languages** | Yes |
| G13 | Arabic content authorised | Every Arabic string resolves to an entry in the verified label register | Yes |

**G7 and G8 are deliberately permanent guards.** They exist so that a prohibited capability cannot be
reintroduced by a later contributor who finds it in the legacy documentation.

## 7. Performance and quality non-functional testing

| Concern | Requirement |
|---|---|
| Result-entry responsiveness | The result grid must remain usable with a realistic order size; a method sheet with a full profile must open within an acceptable time on a LAN workstation |
| Report generation | A full patient report must generate and print within an acceptable time; generation must not hold a transaction open |
| Concurrency under load | Two to three concurrent workstations must work without lock contention or timeouts on the same patient |
| Start-up | Application start must not require database writes; the schema is applied by the owner, never at start-up |
| Long-running stability | A full working day of continuous operation must not leak connections or degrade |

## 8. A note on test counts

Every count in this document is a **static reading of source text** — a count of test attributes and their
inline data rows. This mission ran no test and claims no test result. When the gates above are actually
executed, the real numbers must be recorded and this document updated. The historical figures recorded in
the handoff — 781 total with 765 non-WPF and 16 WPF — are **reproduced exactly** by this static count, which
confirms that the handoff's figure is correct for this commit.
