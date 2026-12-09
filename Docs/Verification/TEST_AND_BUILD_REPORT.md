# Test and Build Report

**Repository:** github.com/El-ogra/Ref-Lab
**Commit assessed:** the commit recorded in Docs/KB/generated/kb-manifest.json, verified against the
working tree at the time of the run.
**Date of the run:** 2026-12-08

---

## 1. Environment

| Item | Value |
|---|---|
| Operating system | Debian GNU/Linux 12 (bookworm), x86-64 |
| SDK installed | 9.0.316 |
| Target framework of the product | net8.0 (domain, application, infrastructure, integration tests) and net8.0-windows10.0.17763.0 (presentation and its tests) |
| .NET 8 runtime installed | **No** — only the .NET 9 runtime is present |
| Roll-forward used for the test host | DOTNET_ROLL_FORWARD=Major |
| SQL Server available | **No** — the integration suite uses the in-memory SQLite fixture; the real-SQL-Server path was not exercised |
| Windows available | **No** |

**The roll-forward is a limitation, not a validation.** Running a net8.0 assembly on the .NET 9 runtime
shows that the code behaves on .NET 9. It does not show that it behaves on the .NET 8 runtime the product
targets. The Windows-dependent assemblies were not executed at all.

---

## 2. Gates, exactly as they were run

| # | Gate | Exact command | Result |
|---|---|---|---|
| 1 | Restore | dotnet restore RefLab.sln | Succeeded |
| 2 | Build | dotnet build RefLab.sln -c Release | Succeeded — 0 warnings, 0 errors |
| 3 | Domain tests | dotnet test tests/RefLab.Domain.Tests/RefLab.Domain.Tests.csproj -c Release --no-build | 346 passed, 0 failed, 0 skipped |
| 4 | Application tests | dotnet test tests/RefLab.Application.Tests/RefLab.Application.Tests.csproj -c Release --no-build | 308 passed, 0 failed, 0 skipped |
| 5 | Infrastructure tests | dotnet test tests/RefLab.Infrastructure.Tests/RefLab.Infrastructure.Tests.csproj -c Release --no-build | 77 passed, 0 failed, 0 skipped |
| 6 | Integration tests | dotnet test tests/RefLab.Integration.Tests/RefLab.Integration.Tests.csproj -c Release --no-build | 63 passed, 0 failed, 0 skipped |
| 7 | Presentation tests | dotnet test tests/RefLab.Presentation.Tests/RefLab.Presentation.Tests.csproj -c Release | **24 not executed** — the project targets the Windows desktop runtime |
| 8 | Use-case inventory | python scripts/generate_use_case_inventory.py | Exit 0 |
| 9 | Knowledge-base build | python scripts/kb_build.py | Exit 0 |
| 10 | Knowledge-base check | python scripts/kb_check.py | SUCCESS — 26 pre-existing warnings, no failures |

**Total executed and passing: 794 test cases across four projects.** The 24 presentation tests are recorded
as not executed and are not counted anywhere as passing.

---

## 3. What the inventory generator reports

| Metric | Value |
|---|---:|
| Use cases implemented | 80 |
| Commands | 53 |
| Queries | 27 |
| With a FluentValidation validator | 78 |
| Requiring a permission | 53 |
| Referenced by a test | 80 |
| Feature areas | 14 |

The count is **80**, not 79: the unsafe password command of the previous round was split into two separate
operations, each with its own file, validator and behaviour. The drift guard was updated to match and the
generator now exits 0.

---

## 4. What the knowledge-base check reports

| Category | Outcome |
|---|---|
| V1 paths | OK |
| V2 symbols | OK — 26 warnings, all pre-existing, all about identifiers that exist only in the legacy corpus |
| V3 index freshness | OK |
| V4 use-case drift | OK |
| V5 coverage | OK |
| V6 links | OK |
| V7 duplicates | OK |
| V8 budgets | OK |
| V9 numeric claims | OK |
| V10 convention guards | OK |
| V11 legacy evidence paths | OK — 247 local references checked |
| **V12 top-level documents** | **OK — 5 count claims checked** |

---

## 5. The gates that were not run, and why

| Gate | Why it was not run |
|---|---|
| The real-SQL-Server integration path | The suite selects it through an environment variable that names a server. No server is available on this agent, so the in-memory SQLite fixture was used |
| The database migration applied to a live database | Applying a migration is owner-gated, and no database may be touched in this phase |
| The catalogue seeder against a live database | The seeder is an owner operation. It was exercised only against the throw-away in-memory database of the test fixture |
| The Windows presentation tests | The Windows desktop runtime is not present |
| A release build of the installer or packaging | No packaging exists yet, and building one is outside this phase |

---

## 6. What a successful build and a green suite do not prove

A clean build and 794 passing test cases show that the code compiles and that the behaviour the tests
cover holds. They do not show that:

- the application runs on the .NET 8 runtime it targets, because the tests ran on .NET 9;
- the user interface behaves correctly, because the presentation tests were not executed;
- the system works against SQL Server, because the suite ran against SQLite;
- the laboratory can operate several workstations against one database, because no such environment exists
  yet;
- the product is production-ready. **It is not.** The remaining work is listed in the owner decisions
  register and in the consolidated roadmap.