namespace RefLab.Infrastructure.Deployment.Server;

/// <summary>
/// The fourteen steps of the server role.
/// </summary>
/// <remarks>
/// <para>
/// The role is a sequence of steps that are each re-runnable on their own.
/// The keys below are the identifiers the installation log and the report of
/// the role carry, so that a failure can be looked up in the documentation and
/// a repeated run can be compared with the run before it.
/// </para>
/// </remarks>
public static class ServerInstallationSteps
{
    /// <summary>The machine is checked before anything is changed on it.</summary>
    public const string Prerequisites = "prerequisites";

    /// <summary>SQL Server Express 2022 is installed silently.</summary>
    public const string InstallSqlServer = "install-sql-server";

    /// <summary>The instance is named REFLAB.</summary>
    public const string ConfigureInstance = "configure-instance";

    /// <summary>The service of the instance runs under the documented account.</summary>
    public const string ConfigureServiceAccount = "configure-service-account";

    /// <summary>TCP/IP and Named Pipes are enabled.</summary>
    public const string ConfigureProtocols = "configure-protocols";

    /// <summary>The SQL Server Browser is enabled and starts automatically.</summary>
    public const string ConfigureBrowser = "configure-browser";

    /// <summary>The TCP port of the database is opened to the laboratory network.</summary>
    public const string OpenSqlPort = "open-sql-port";

    /// <summary>The UDP port of the browser is opened to the laboratory network.</summary>
    public const string OpenBrowserPort = "open-browser-port";

    /// <summary>The laboratory database is created.</summary>
    public const string CreateDatabase = "create-database";

    /// <summary>The connection profile of the workstation is written.</summary>
    public const string WriteProfile = "write-profile";

    /// <summary>The pending migrations of the schema are applied.</summary>
    public const string ApplySchema = "apply-schema";

    /// <summary>The clinical catalogue is seeded, after a dry run.</summary>
    public const string SeedCatalogue = "seed-catalogue";

    /// <summary>The protected administrator account is established.</summary>
    public const string ProvisionAdministrator = "provision-administrator";

    /// <summary>
    /// The server identity is written to the installation record, the log
    /// folder is created with its permissions, and the readiness of the
    /// laboratory is checked.
    /// </summary>
    public const string Finalise = "finalise";

    /// <summary>The fourteen steps, in the order the role carries them out.</summary>
    public static IReadOnlyList<string> All { get; } = new[]
    {
        Prerequisites,
        InstallSqlServer,
        ConfigureInstance,
        ConfigureServiceAccount,
        ConfigureProtocols,
        ConfigureBrowser,
        OpenSqlPort,
        OpenBrowserPort,
        CreateDatabase,
        WriteProfile,
        ApplySchema,
        SeedCatalogue,
        ProvisionAdministrator,
        Finalise,
    };

    /// <summary>The title of a step, as the report carries it.</summary>
    /// <param name="step">The key of the step.</param>
    /// <returns>The title of the step.</returns>
    public static string TitleOf(string step) => step switch
    {
        Prerequisites => "The prerequisites of the machine were checked",
        InstallSqlServer => "SQL Server Express 2022 was installed",
        ConfigureInstance => "The instance was named " + ServerInstallationOptions.InstanceName,
        ConfigureServiceAccount => "The service account of the instance was set",
        ConfigureProtocols => "TCP/IP and Named Pipes were enabled",
        ConfigureBrowser => "The SQL Server Browser was enabled",
        OpenSqlPort => "The TCP port of the database was opened to the laboratory network",
        OpenBrowserPort => "The UDP port of the browser was opened to the laboratory network",
        CreateDatabase => "The laboratory database was created",
        WriteProfile => "The connection profile was written",
        ApplySchema => "The pending migrations were applied",
        SeedCatalogue => "The clinical catalogue was seeded",
        ProvisionAdministrator => "The protected administrator account was established",
        Finalise => "The installation record, the log folder and the readiness check were completed",
        _ => step,
    };
}
