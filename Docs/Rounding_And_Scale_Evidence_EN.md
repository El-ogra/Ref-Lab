# Ref Lab — the rounding and the scale of a monetary amount

**Phase 3 (P3-05) — the evidence the Phase 6 rounding rules are written from.**

**Delivered by:** the Phase 3 agent, which continued the work the previous agent had
started and completed the two items that were still missing: the note was carried
over, the observation was recorded in the test suite, and the commands of section 4
were checked against the schema the Phase 3 migrations produce.

---

## 1. The question this note answers

Money is declared `decimal(18,4)`: the money columns carry a precision of
eighteen and a scale of four, and the percentage columns carry a precision of
nine and a scale of four. The declaration is in the model
(`ColumnWidths.MoneyPrecision` / `ColumnWidths.MoneyScale` and
`ColumnWidths.PercentagePrecision` / `ColumnWidths.PercentageScale` in
`src/RefLab.Infrastructure/Persistence/Configurations/ValueObjectConfigurations.cs`),
and it is provider-independent: the fluent configuration never names a
provider-specific column type.

The declaration is not the behaviour. The **store** decides what a value with
more decimals than the declared scale becomes. The question is therefore:

> What does the laboratory's database do with a monetary amount that carries
> more than four decimals, and what does it do with a value that sits exactly
> on the half of the fifth decimal?

The Phase 6 rounding rules are written from the answer.

---

## 2. What could not be established here

**No SQL Server instance is reachable from the build agent that produced this
note.** The integration suite of Ref Lab runs against an in-memory SQLite
database by default, and SQL Server is selected only when
`REFLAB_TEST_CONNECTION_STRING` is set.

SQLite has no decimal type. The Entity Framework Core provider for SQLite
maps a `decimal` column onto `TEXT` and **ignores the declared scale**, so
the harness cannot express the question at all: it neither rounds nor
rejects. A value written on the harness therefore tells the reader nothing
about what SQL Server does with the same value.

The verification against SQL Server is consequently **left explicitly
outstanding**. This note records what the harness does, states plainly that
it is not the SQL Server result, and gives the owner the exact commands that
close the gap.

---

## 3. What was observed on the SQLite harness

The observation is recorded by
`tests/RefLab.Integration.Tests/Persistence/RoundingAndScaleTests.cs`.

| Observation | Result on the SQLite harness |
|---|---|
| The declared precision and scale of the money column | `18` and `4` — the model declares the same for both providers |
| The storage type of the column | text — the provider has no decimal type |
| A payment of `10.123456` written and read back | `10.123456` — **nothing is rounded and nothing is rejected** |
| The behaviour of a value exactly on the half of the fifth decimal | not observable — the harness has no scale to round to |

The test that records the observation is marked with the
`[SqliteFact]` attribute, so that it is **reported as skipped against SQL
Server** rather than passed there: on the laboratory's database the result
that counts is the one the owner establishes with the commands of section 4.

> **This table is not the SQL Server evidence.** It is the behaviour of the
> harness, and it must not be read as the behaviour of the laboratory's
> database. The rounding rules of Phase 6 are written from the result of
> section 4.

---

## 4. The commands the owner runs against SQL Server

The owner runs the following against the laboratory's database. None of the
statements writes to the laboratory's data: the statements of section 4.2 use
a temporary table that is dropped again, and the statements of section 4.1
and 4.3 only read.

The owner substitutes their own server and authentication in the command of
section 4.4; no connection string is written down in this repository.

### 4.1 The declared type, precision and scale of the money column

```sql
SELECT TABLE_NAME,
       COLUMN_NAME,
       DATA_TYPE,
       NUMERIC_PRECISION,
       NUMERIC_SCALE
FROM INFORMATION_SCHEMA.COLUMNS
WHERE TABLE_NAME IN ('Payments', 'PriceLists', 'TestDefinitions')
  AND COLUMN_NAME LIKE '%_Amount'
ORDER BY TABLE_NAME, COLUMN_NAME;
```

**To record:** the precision and the scale that the laboratory's database
reports for the money columns.

### 4.2 The rounding of a value that carries more decimals than the column declares

```sql
CREATE TABLE #RefLabRounding ([Amount] decimal(18,4));

INSERT INTO #RefLabRounding ([Amount])
VALUES (10.123456), (10.12345), (10.12344), (-10.12345), (10.1235);

SELECT [Amount] FROM #RefLabRounding;

DROP TABLE #RefLabRounding;
```

**To record:** the value that comes back for each of the five rows.

| Value written | Value read back | Note |
|---|---|---|
| `10.123456` | | more decimals than the scale declares |
| `10.12345` | | exactly on the half of the fifth decimal |
| `10.12344` | | just below the half |
| `-10.12345` | | exactly on the half, below zero — the sign shows whether the rounding is away from zero or towards it |
| `10.1235` | | already at the scale |

### 4.3 The rounding of a sum

The rounding of a sum is the rule that a price list and an invoice depend on.

```sql
CREATE TABLE #RefLabSum ([Amount] decimal(18,4));

INSERT INTO #RefLabSum ([Amount]) VALUES (10.12345), (10.12345);

SELECT SUM([Amount]) AS SumOfTwoHalfValues FROM #RefLabSum;

DROP TABLE #RefLabSum;
```

**To record:** the sum that the database returns, and whether it is the sum of
the rounded values or the rounded sum of the values.

### 4.4 The suite against SQL Server

The integration suite runs against SQL Server when the environment variable
is set. The owner runs it with their own values:

```
set REFLAB_TEST_CONNECTION_STRING=Server=<your-server>;Database=master;Integrated Security=True;TrustServerCertificate=True
dotnet test tests/RefLab.Integration.Tests/RefLab.Integration.Tests.csproj -c Release
dotnet test tests/RefLab.Infrastructure.Tests/RefLab.Infrastructure.Tests.csproj -c Release
```

The suite creates a database of its own and drops it when the run ends; the
database named in the variable is used only to reach the server.

**To record:** the result line of the two runs, and the outcome of the two
facts that are skipped on the harness — the concurrency fact of P3-01
(the row version) and the rounding fact of this note.

---

## 5. The result sheet

The owner fills this sheet in and adds it to this note. Phase 6 writes its
rounding rules from it, and from nothing else.

| Question | Answer | Established by | Date |
|---|---|---|---|
| The precision and the scale of the money column | | the owner, section 4.1 | |
| The rounding of `10.123456` | | the owner, section 4.2 | |
| The rounding of `10.12345` | | the owner, section 4.2 | |
| The rounding of `-10.12345` | | the owner, section 4.2 | |
| The rounding of a sum | | the owner, section 4.3 | |
| The result of the suite against SQL Server | | the owner, section 4.4 | |

---

## 6. What this means for Phase 6

Until the sheet of section 5 is filled in, the rounding rules of Phase 6 are
**not** established, and a rule written from the SQLite observation of
section 3 would be wrong: the harness rounds nothing where the laboratory's
database rounds to the declared scale.

The rules that Phase 6 writes must state, for every money that the product
computes:

1. the scale the amount is rounded to, taken from section 4.2;
2. the direction of the rounding at the half, taken from the two half values
   of section 4.2 — the one below zero is the one that tells the direction;
3. whether a sum is rounded once at the end or term by term, taken from
   section 4.3.
