# The reconciliation reports of Phase 3

Every unique index that Phase 3 creates needs a report of the duplicates that
already exist, because the index cannot be applied while a duplicate is
there. Each report is a script of its own, and each index is created in a
migration of its own, so that a migration is applied only after its own
report is empty.

The reports are for the owner. They read; they never delete and never
rewrite a row, and the agent that wrote them did not touch the data of the
laboratory.

## The reports, in the order the migrations are applied

| Report | The index it gates | The script |
|---|---|---|
| R01 | the unique index on `Payments.Number` - the receipt number | `R01_Payments_Number_Duplicates.sql` |
| R02 | the unique index on `Operators.Name` - the operator name, which is already part of the schema, so the report is the check that it holds | `R02_Operators_Name_Duplicates.sql` |
| R03 | the unique index on `PriceLists(TestSimpleName, PriceListName)` - the price-list logical key | `R03_PriceLists_Logical_Key_Duplicates.sql` |
| R04 | the unique index on `PatientOrders.LegacyIdentifier` - the accession number | `R04_PatientOrders_LegacyIdentifier_Duplicates.sql` |
| R05 | the unique index on `PatientOrders.Barcode` - the barcode | `R05_PatientOrders_Barcode_Duplicates.sql` |

## How the owner runs a report

Every script is written in the subset of SQL that SQL Server and SQLite
share, so the same text runs against the laboratory's database and against
the integration-test database. In SQL Server Management Studio a report is
run as a query; the rows it returns are the duplicates, with the key they
share and the number of rows that carry it.

From a command line the same report is run with `sqlcmd`, against the
laboratory's database:

```
sqlcmd -S <your-server> -d <your-database> -E -i scripts/reconciliation/R01_Payments_Number_Duplicates.sql
```

The owner substitutes their own server and database; no connection string is
written down in this repository.

An **empty result set** means the index can be applied. A **row in the result
set** means the index cannot be applied yet: the owner resolves the
duplicate out of band, and runs the report again until it is empty.

Two of the keys are nullable - the accession number and the barcode. The
unique indexes over them are created **over the rows that carry a value**,
because a unique index over a nullable column admits only one absent value
in SQL Server. The grouping in R04 and R05 treats the absent value as one
group of its own, so the owner also sees how many rows carry no identifier
at all; that group does not block the index.

## How the reports are proved

`tests/RefLab.Integration.Tests/Persistence/ReconciliationScriptTests.cs`
reads each script from this folder, runs it against the test database and
asserts that it lists the duplicates that were created for the test. The
script itself is proved, not a copy of it.
