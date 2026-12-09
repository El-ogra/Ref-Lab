# Tests Not Executed

**Repository:** github.com/El-ogra/Ref-Lab

---

## 1. The list

| Project | Tests not executed | Reason | What is lost |
|---|---:|---|---|
| RefLab.Presentation.Tests | **24** | The project targets net8.0-windows10.0.17763.0. The WPF desktop runtime is not present on the agent, which runs Debian without Windows, so the test host cannot load the assembly | Every behavioural assertion on the view models is unverified, including the seven tests added in this phase for the operator administration screen |
| RefLab.Integration.Tests — the real-SQL-Server path | the cases behind the server fixture | The path is selected by an environment variable naming a reachable server; none is available. The suite ran against the in-memory SQLite fixture instead | The behaviour of the schema and the concurrency semantics against the production engine is unverified |
| RefLab.Infrastructure.Tests — the schema applied to SQL Server | the migration cases against SQL Server | Same reason. The migration was neither generated nor applied in this phase | The generated SQL for the production engine is unverified |

**Total: 24 automated test cases were not executed, in one project.**

**The 24, by file:** the catalogue panel 5 · the operator-administration screen 7 (all seven added in
this phase) · the patient work screen 7 · the sign-in screen 5.

**The exact reason, as the test host reported it:**

```
Testhost process for source(s) '.../RefLab.Presentation.Tests.dll' exited with error:
You must install or update .NET to run this application.
Framework: 'Microsoft.WindowsDesktop.App', version '8.0.0' (x64)
No frameworks were found.
Test Run Aborted.
```

The Windows desktop framework is not available on a Debian host. The assembly was built successfully
— the build covers it — but the behaviour it asserts was never run.

---

## 2. The seven presentation tests added in this phase

They cover the repair of the operator permission screen and are therefore the tests whose unexecuted
state matters most:

1. Selecting an operator loads that operator's permissions.
2. The assignment command sends exactly the ticked permissions.
3. An empty selection is refused and nothing is sent.
4. The clear-all operation is refused without a confirmation.
5. The clear-all operation states that the removal is intentional.
6. An operator changes their own password through the self-service command.
7. An administrator resets another operator's password through the administrative command.

The behaviour they exercise is also covered from the application side by sixteen tests that **did** run — the
empty set is refused by the application, an unchanged set preserves the permissions, one permission is
removed without disturbing the others, an unauthorised caller is refused, and the self-service change
applies to the signed-in operator and to no other. The presentation tests therefore confirm the screen,
not the rule.

---

## 3. What must happen before these are counted as passing

1. Run the suite on a Windows agent with the .NET 8 desktop runtime installed.
2. Record the environment and the result.
3. Treat the result as the release gate for the presentation layer — not as a formality.

**And note the count.** The figure reported by the previous delivery was 23. The count is **24**: the
identifier-regression test added when the accession-number transposition was repaired is one of the
24, and it was not in the 16 the earlier figure was built from.

Until then, the presentation layer is **implemented but not fully verified**, and is reported as such.