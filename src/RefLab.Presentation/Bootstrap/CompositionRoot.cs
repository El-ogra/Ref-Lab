using System.IO;
using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using RefLab.Application;
using RefLab.Infrastructure;
using RefLab.Infrastructure.Configuration;
using RefLab.Infrastructure.Discovery;
using RefLab.Infrastructure.Logging;
using RefLab.Presentation.Common;
using RefLab.Presentation.Navigation;

namespace RefLab.Presentation.Bootstrap;

/// <summary>
/// The composition root of the application.
/// </summary>
/// <remarks>
/// <para>
/// The composition root is the only place in the solution where the four
/// layers are wired together. It builds a generic host, registers the
/// Application, Infrastructure and Presentation layers, and then shows the
/// WPF main window, which it resolves from the container so that the window
/// receives its view model through dependency injection.
/// </para>
/// <para>
/// ⚠ <b>The namespace <c>RefLab.Application</c> shadows the WPF type
/// <c>System.Windows.Application</c> inside this project.</b> Any unqualified
/// reference to <c>Application</c> in this file resolves to the namespace and
/// fails to compile with CS0118. The WPF type is therefore never referenced by
/// name here, and any new file in this project that needs it must use the
/// fully qualified <c>System.Windows.Application</c> form. This is a
/// project-wide rule, not a local precaution.
/// </para>
/// <para>
/// The database schema is never changed by the shell. The
/// <c>DatabaseInitializer</c> is registered by <c>AddPersistenceLayer</c> but
/// is deliberately never resolved: applying a migration to a laboratory
/// database is an owner-gated operation performed from the command line.
/// </para>
/// <para>
/// <b>Phase 9 (P9-01, P9-04): the workstation is configured by a file.</b>
/// The configuration of the workstation — the laboratory database, the folder
/// the documents are written to and the path of the diagnostic log — is read
/// from the configuration file next to the application, and it is validated
/// before the host is built, so that a wrong configuration fails with a
/// message the operator can act on rather than with a stack trace. The
/// environment variable still overrides the connection string, which is what
/// a developer and an automated run use.
/// </para>
/// </remarks>
public static class CompositionRoot
{
    /// <summary>The name of the environment variable that carries the connection string.</summary>
    public const string ConnectionStringVariable = WorkstationConfiguration.ConnectionStringVariable;

    /// <summary>Builds the host and shows the main window.</summary>
    /// <param name="connectionString">
    /// The SQL Server connection string. When <see langword="null"/>, the
    /// <see cref="ConnectionStringVariable"/> environment variable is used,
    /// and the configuration file of the workstation after it.
    /// </param>
    /// <returns>The host that owns the application's services.</returns>
    /// <exception cref="WorkstationConfigurationException">
    /// The workstation is not configured well enough to be used.
    /// </exception>
    public static IHost BuildHost(string? connectionString = null)
    {
        var configuration = WorkstationConfiguration.Read();

        var resolved = connectionString;

        if (string.IsNullOrWhiteSpace(resolved))
        {
            resolved = Environment.GetEnvironmentVariable(ConnectionStringVariable);
        }

        if (string.IsNullOrWhiteSpace(resolved))
        {
            resolved = configuration.ConnectionString;
        }

        if (string.IsNullOrWhiteSpace(resolved))
        {
            // The workstation carries no laboratory database. The client of
            // the laboratory finds the server itself: the browser of SQL
            // Server is asked for the instances of the network, and the
            // profile of the workstation is the fallback. When neither
            // answers, the failure is reported before the host is built, so
            // that the operator reads what to do about it rather than a
            // stack trace.
            resolved = DiscoverLaboratoryServer(configuration);
        }

        configuration.Validate(resolved);

        var builder = Host.CreateApplicationBuilder();

        // The logging of the workstation. The console and the debug output
        // carry the warnings and the errors, and the support log file — the
        // file the configuration names, or the file under the application
        // data directory when the configuration names none — carries the
        // whole trail. The Entity Framework records below Warning are not
        // written to the file, and the text of the others is withheld from
        // it.
        builder.Logging.AddWorkstationLogging(LogPathOf(configuration));

        // The culture of the workstation is applied before the first
        // message is formatted, so that a number or a date in a message is
        // written in the culture of the operator rather than in the culture
        // of the operating system of the machine.
        var culture = new UiCultureService();

        culture.Apply(UiLanguage.English);

        builder.Services.AddSingleton(configuration);
        builder.Services.AddSingleton<IUiCultureService>(culture);
        builder.Services.AddSingleton(new WorkstationPaths(
            LogPathOf(configuration),
            WorkstationProfilePaths.ReadPath() ?? WorkstationProfilePaths.Primary));

        builder.Services.AddSingleton<WorkstationDatabase>(new WorkstationDatabase(
            WorkstationConfiguration.DatabaseNameOf(resolved),
            WorkstationConfiguration.ServerNameOf(resolved)));

        builder.Services.AddApplicationLayer();
        builder.Services.AddInfrastructureLayer();
        builder.Services.AddPersistenceLayer(resolved);
        builder.Services.AddPresentationLayer();

        return builder.Build();
    }

    /// <summary>Resolves the main window from the host and shows it.</summary>
    /// <param name="host">The host that owns the services.</param>
    public static void ShowMainWindow(IHost host)
    {
        ArgumentNullException.ThrowIfNull(host);

        var window = host.Services.GetRequiredService<MainWindow>();

        window.Show();

        // The shell is the entry point of the application: it opens on the
        // sign-in screen, which moves on to the patient work screen once the
        // session has been established. The navigation happens here, after the
        // window is shown, so the sign-in view model can reach the shell.
        host.Services.GetRequiredService<INavigationService>().NavigateTo(ScreenKeys.SignIn);
    }

    /// <summary>
    /// Finds the laboratory server on the network of the laboratory.
    /// </summary>
    /// <param name="configuration">The configuration of the workstation.</param>
    /// <returns>
    /// The connection string of the laboratory database, which is also
    /// written into the profile of the workstation, so that the next
    /// start-up reads it back.
    /// </returns>
    /// <remarks>
    /// <para>
    /// The browser of SQL Server is the primary mechanism of the discovery
    /// (decision 21.16): the workstation asks the local segment for the
    /// instances it holds, and the laboratory server answers with its name.
    /// The operator types no address, no instance name and no credential.
    /// </para>
    /// <para>
    /// The profile of the workstation is the fallback: it is what a previous
    /// discovery wrote, and it is what the installer wrote. Nothing leaves
    /// the laboratory network — the discovery is a broadcast on the local
    /// segment, and no external service is involved (EX-4).
    /// </para>
    /// </remarks>
    private static string DiscoverLaboratoryServer(WorkstationConfiguration configuration)
    {
        var discovery = new LaboratoryServerDiscovery(new SqlBrowserClient());

        var result = discovery.Discover(pinnedInstanceName: configuration.InstanceName);

        if (!result.IsFound)
        {
            var reason = result.Outcome == LaboratoryServerDiscoveryOutcome.SeveralCandidates
                ? "Several instances of SQL Server answered on the network, and none of them is the laboratory."
                : "Nothing answered on the network of the laboratory.";

            throw new WorkstationConfigurationException(
                reason + " The laboratory is reached either by the SQL Server Browser, or by the connection profile.",
                "Msg.LaboratoryServerNotFound",
                WorkstationConfiguration.FileName);
        }

        var database = string.IsNullOrWhiteSpace(configuration.DatabaseName)
            ? WorkstationConfiguration.DefaultLaboratoryDatabase
            : configuration.DatabaseName;

        // The instance that answered is the one the workstation writes
        // into its profile. The name of the instance of the laboratory is the
        // default, not an override: a network that holds one instance only,
        // and that instance is not the one the laboratory names, would
        // otherwise be written into the profile as an instance that does not
        // exist.
        var discoveredInstance = string.IsNullOrWhiteSpace(result.Selected!.InstanceName)
            ? WorkstationConfiguration.LaboratoryInstance
            : result.Selected.InstanceName;

        var profile = WorkstationProfileWriter.ForInstance(
            result.Selected.ServerName,
            discoveredInstance,
            database,
            configuration.LaboratoryName,
            configuration.CurrencyCode ?? "EGP");

        // The profile is cached, so that the next start-up reads the address
        // back instead of asking the network again. The cache is written to
        // the folder of the application when that folder can be written, and
        // to the application data folder of the operator when it cannot — a
        // workstation installed under Program Files cannot write into the
        // folder of the application, and the laboratory must not become
        // unreachable because of a file that may not be written.
        //
        // A cache that cannot be written is not a failure of the start-up:
        // the laboratory was found and the connection string was resolved,
        // so the laboratory opens and the address is asked for again on the
        // next start.
        try
        {
            WorkstationProfileWriter.Write(profile, WorkstationProfilePaths.Preferred());
        }
        catch (UnauthorizedAccessException)
        {
            // The address of the laboratory is resolved either way.
        }
        catch (IOException)
        {
            // The address of the laboratory is resolved either way.
        }

        return profile.ConnectionString!;
    }

    /// <summary>
    /// The file the diagnostic log of the workstation is written to.
    /// </summary>
    /// <param name="configuration">The configuration of the workstation.</param>
    /// <returns>The path of the log file.</returns>
    public static string LogPathOf(WorkstationConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        return string.IsNullOrWhiteSpace(configuration.LogPath)
            ? FileLoggerProvider.DefaultPath()
            : configuration.LogPath!;
    }
}
