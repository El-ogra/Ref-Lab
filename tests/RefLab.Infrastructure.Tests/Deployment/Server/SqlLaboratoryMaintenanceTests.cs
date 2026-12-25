using RefLab.Infrastructure.Deployment.Server;

namespace RefLab.Infrastructure.Tests.Deployment.Server;

/// <summary>
/// The maintenance of the laboratory database.
/// </summary>
/// <remarks>
/// The reconciliation reports are the gate of the upgrade: they are run
/// before the migrations that create the unique indexes. A folder that is not
/// there gates nothing, and the gate refuses.
/// </remarks>
public sealed class SqlLaboratoryMaintenanceTests
{
    private const string ConnectionString =
        "Server=.\\REFLAB;Database=RefLabDb;Trusted_Connection=True;TrustServerCertificate=True";

    [Fact]
    public void A_folder_that_does_not_exist_is_refused()
    {
        var maintenance = new SqlLaboratoryMaintenance(ConnectionString, ConnectionString);

        var exception = Assert.Throws<InvalidOperationException>(
            () => maintenance.RunReconciliationReports(
                Path.Combine(Path.GetTempPath(), "reflab-reconciliation-" + Guid.NewGuid().ToString("N"))));

        Assert.Contains("does not exist", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void A_folder_that_was_not_named_is_refused()
    {
        var maintenance = new SqlLaboratoryMaintenance(ConnectionString, ConnectionString);

        var exception = Assert.Throws<InvalidOperationException>(
            () => maintenance.RunReconciliationReports(string.Empty));

        Assert.Contains("was not named", exception.Message, StringComparison.Ordinal);
    }
}
