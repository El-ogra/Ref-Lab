using Microsoft.Data.Sqlite;
using RefLab.Integration.Tests.Integration;

namespace RefLab.Integration.Tests.Persistence;

/// <summary>
/// The reconciliation reports of Phase 3 are proved by running them.
/// </summary>
/// <remarks>
/// <para>
/// A report that is never run is a report that is never trusted. Each script is
/// read from the folder it ships in and executed against a table of the same
/// name and shape that carries the duplicates it is written to find, so that
/// the script that is proved is the script that is delivered.
/// </para>
/// <para>
/// The reports are proved against a scratch table rather than against the
/// laboratory's own schema, because two of the indexes the reports gate are
/// already part of that schema: a duplicate cannot be created in a table that
/// already refuses one, which is the very point of the report.
/// </para>
/// </remarks>
public sealed class ReconciliationScriptTests
{
    [Fact]
    public async Task The_payment_report_lists_a_receipt_number_that_is_taken_twice()
    {
        var rows = await RunAsync(
            "R01_Payments_Number_Duplicates.sql",
            "CREATE TABLE Payments (Number INTEGER NOT NULL)",
            new[]
            {
                "INSERT INTO Payments (Number) VALUES (900001)",
                "INSERT INTO Payments (Number) VALUES (900001)",
                "INSERT INTO Payments (Number) VALUES (900002)",
            });

        Assert.Contains(rows, row => row.Key == "900001" && row.Count == 2);
        Assert.DoesNotContain(rows, row => row.Key == "900002");
    }

    [Fact]
    public async Task The_operator_report_lists_an_operator_name_that_is_taken_twice()
    {
        var rows = await RunAsync(
            "R02_Operators_Name_Duplicates.sql",
            "CREATE TABLE Operators (Name TEXT NOT NULL)",
            new[]
            {
                "INSERT INTO Operators (Name) VALUES ('lab.tech')",
                "INSERT INTO Operators (Name) VALUES ('lab.tech')",
            });

        Assert.Contains(rows, row => row.Key == "lab.tech" && row.Count == 2);
    }

    [Fact]
    public async Task The_price_list_report_lists_a_logical_key_that_is_taken_twice()
    {
        var rows = await RunAsync(
            "R03_PriceLists_Logical_Key_Duplicates.sql",
            "CREATE TABLE PriceLists (TestSimpleName TEXT NOT NULL, PriceListName TEXT NOT NULL)",
            new[]
            {
                "INSERT INTO PriceLists VALUES ('Glucose', 'list-a')",
                "INSERT INTO PriceLists VALUES ('Glucose', 'list-a')",
                "INSERT INTO PriceLists VALUES ('Glucose', 'list-b')",
            });

        Assert.Contains(rows, row => row.Key == "Glucose" && row.Part == "list-a" && row.Count == 2);
        Assert.DoesNotContain(rows, row => row.Part == "list-b");
    }

    [Fact]
    public async Task The_accession_number_report_lists_a_number_that_is_taken_twice()
    {
        var rows = await RunAsync(
            "R04_PatientOrders_LegacyIdentifier_Duplicates.sql",
            "CREATE TABLE PatientOrders (LegacyIdentifier TEXT NULL)",
            new[]
            {
                "INSERT INTO PatientOrders (LegacyIdentifier) VALUES ('9912345678901')",
                "INSERT INTO PatientOrders (LegacyIdentifier) VALUES ('9912345678901')",
                "INSERT INTO PatientOrders (LegacyIdentifier) VALUES (NULL)",
                "INSERT INTO PatientOrders (LegacyIdentifier) VALUES (NULL)",
            });

        Assert.Contains(rows, row => row.Key == "9912345678901" && row.Count == 2);

        // The visits that carry no accession number are reported as a group of
        // their own, so that the owner sees how many there are. The unique
        // index is created over the rows that carry one, so this group does
        // not block it.
        Assert.Contains(rows, row => row.Key == "(none)" && row.Count == 2);
    }

    [Fact]
    public async Task The_barcode_report_lists_a_barcode_that_is_taken_twice()
    {
        var rows = await RunAsync(
            "R05_PatientOrders_Barcode_Duplicates.sql",
            "CREATE TABLE PatientOrders (Barcode TEXT NULL)",
            new[]
            {
                "INSERT INTO PatientOrders (Barcode) VALUES ('BC-0001')",
                "INSERT INTO PatientOrders (Barcode) VALUES ('BC-0001')",
            });

        Assert.Contains(rows, row => row.Key == "BC-0001" && row.Count == 2);
    }

    private static async Task<IReadOnlyList<(string Key, string Part, int Count)>> RunAsync(
        string scriptName,
        string createTable,
        IReadOnlyList<string> inserts)
    {
        var path = Path.GetFullPath(Path.Combine(
            AppContext.BaseDirectory,
            "..", "..", "..", "..", "..",
            "scripts", "reconciliation", scriptName));

        Assert.True(File.Exists(path), $"The reconciliation script {scriptName} is missing from the delivered solution.");

        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();

        await using (var create = connection.CreateCommand())
        {
            create.CommandText = createTable;
            await create.ExecuteNonQueryAsync();
        }

        foreach (var insert in inserts)
        {
            await using var command = connection.CreateCommand();
            command.CommandText = insert;
            await command.ExecuteNonQueryAsync();
        }

        var rows = new List<(string Key, string Part, int Count)>();

        await using (var command = connection.CreateCommand())
        {
            command.CommandText = File.ReadAllText(path);

            await using var reader = await command.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                rows.Add((
                    reader.IsDBNull(0) ? "(none)" : reader.GetString(0),
                    reader.FieldCount > 2 && !reader.IsDBNull(1) ? reader.GetString(1) : string.Empty,
                    reader.GetInt32(reader.FieldCount - 1)));
            }
        }

        return rows;
    }
}
