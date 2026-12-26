using RefLab.Infrastructure.Configuration;

namespace RefLab.Infrastructure.Deployment.Server;

/// <summary>
/// What the server role of the installer needs to know before it starts.
/// </summary>
/// <remarks>
/// <para>
/// The server role turns a clean Windows machine into the laboratory server.
/// It reads its parameters from here, so that the orchestration itself holds
/// no constant that the laboratory might have to change and so that a test
/// can run the whole role against a scratch directory.
/// </para>
/// <para>
/// <b>The instance name is fixed.</b> The owner approved the instance name
/// <c>REFLAB</c> (decision 21.15), and the product, the discovery and the
/// deployment runbook all carry it. It is therefore a constant of the
/// product and not a parameter of an installation.
/// </para>
/// <para>
/// <b>The laboratory network is required, not optional.</b> The firewall rules
/// of the role are scoped to the laboratory network alone, so a run that does
/// not name the network refuses to open a port rather than opening it to
/// every network the machine is attached to.
/// </para>
/// </remarks>
public sealed record ServerInstallationOptions
{
    /// <summary>The name of the instance of the laboratory.</summary>
    public const string InstanceName = WorkstationConfiguration.LaboratoryInstance;

    /// <summary>The name of the laboratory database.</summary>
    public const string DefaultDatabaseName = "RefLabDb";

    /// <summary>The TCP port the database listens on.</summary>
    public const int DefaultSqlPort = 1433;

    /// <summary>The UDP port the SQL Server Browser listens on.</summary>
    public const int DefaultBrowserPort = 1434;

    /// <summary>The login the laboratory administers the instance with.</summary>
    public const string DefaultSqlAdministrationLogin = "RefLabAdmin";

    /// <summary>The account the service of the instance runs under.</summary>
    public const string DefaultServiceAccount = @"NT Service\MSSQL$REFLAB";

    /// <summary>The name of the instance.</summary>
    public string Instance { get; init; } = InstanceName;

    /// <summary>The name of the laboratory database.</summary>
    public string DatabaseName { get; init; } = DefaultDatabaseName;

    /// <summary>
    /// The network of the laboratory, in the form the firewall understands —
    /// for example <c>192.168.10.0/24</c>.
    /// </summary>
    /// <remarks>
    /// The rule is never opened to every network. When this is empty, the
    /// firewall step refuses to run and says why.
    /// </remarks>
    public string LaboratoryNetwork { get; init; } = string.Empty;

    /// <summary>
    /// The address the laboratory server is reached at from another machine.
    /// </summary>
    /// <remarks>
    /// It is empty on the server itself until the discovery of the laboratory
    /// network has answered, and it is then the address the browser reported.
    /// </remarks>
    public string ServerAddress { get; init; } = string.Empty;

    /// <summary>The folder the SQL Server Express media was unpacked into.</summary>
    public string SqlSetupMediaPath { get; init; } = string.Empty;

    /// <summary>The account the service of the instance runs under.</summary>
    public string ServiceAccount { get; init; } = DefaultServiceAccount;

    /// <summary>The TCP port the database listens on.</summary>
    public int SqlPort { get; init; } = DefaultSqlPort;

    /// <summary>The UDP port the SQL Server Browser listens on.</summary>
    public int BrowserPort { get; init; } = DefaultBrowserPort;

    /// <summary>The login the laboratory administers the instance with.</summary>
    public string SqlAdministrationLogin { get; init; } = DefaultSqlAdministrationLogin;

    /// <summary>The folder the application was installed into.</summary>
    public string InstallDirectory { get; init; } = string.Empty;

    /// <summary>The folder the diagnostic log of the workstation is written to.</summary>
    public string LogFolder { get; init; } = string.Empty;

    /// <summary>The folder the reports of the installation are written to.</summary>
    public string ReportFolder { get; init; } = string.Empty;

    /// <summary>The name of the laboratory, as it is printed on a document.</summary>
    public string LaboratoryName { get; init; } = string.Empty;

    /// <summary>
    /// The connection string the administration of the instance uses.
    /// </summary>
    /// <remarks>
    /// The installer runs on the laboratory server itself, as a member of the
    /// local administrators, and it administers the instance over Windows
    /// authentication. No credential of the laboratory is ever carried by this
    /// string.
    /// </remarks>
    public string AdministrationConnectionString =>
        $"Server=.\\{Instance};Database=master;Integrated Security=True;TrustServerCertificate=True";

    /// <summary>
    /// The connection string the laboratory database is reached at.
    /// </summary>
    /// <param name="server">
    /// The address of the server. The instance is named separately, so that
    /// the instance name of the product is in the connection string of every
    /// workstation and not only in the mind of the installer.
    /// </param>
    /// <returns>The connection string of the laboratory database.</returns>
    /// <remarks>
    /// <para>
    /// The instance is written <b>into the data source</b> — the address
    /// followed by the backslash and the name of the instance — and not as a
    /// keyword of the connection string.
    /// </para>
    /// <para>
    /// There is no <c>Instance</c> keyword in the connection string of SQL
    /// Server. <c>SqlConnectionStringBuilder</c> refuses it with
    /// "Keyword not supported: 'instance'", and a connection string that
    /// carries it cannot even be constructed — so every step of the server
    /// role that opens the laboratory database would fail at the moment it
    /// built its connection, after the engine was installed and the database
    /// existed. The form written here is the form the product's own profile
    /// writer uses and the form the connection string is read back from.
    /// </para>
    /// </remarks>
    public string LaboratoryConnectionString(string server) =>
        $"Server={WorkstationProfileWriter.DataSourceOf(server, Instance)};Database={DatabaseName};Trusted_Connection=True;TrustServerCertificate=True";
}
