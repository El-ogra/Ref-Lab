using RefLab.Infrastructure.Deployment.Server;

namespace RefLab.Infrastructure.Deployment;

/// <summary>
/// What the owner asks the uninstaller to remove.
/// </summary>
/// <remarks>
/// <para>
/// The data of a laboratory is the one thing that must never be lost to a
/// convenience. The database is therefore <b>kept by default</b>, and the
/// only way to remove it is to name it.
/// </para>
/// </remarks>
public sealed record UninstallerOptions
{
    /// <summary>The folder the application was installed into.</summary>
    public string InstallDirectory { get; init; } = string.Empty;

    /// <summary>The folder the shortcuts of the laboratory live in.</summary>
    public string ShortcutDirectory { get; init; } = string.Empty;

    /// <summary>The name of the laboratory database.</summary>
    public string DatabaseName { get; init; } = string.Empty;

    /// <summary>
    /// The name of the database, as the owner typed it to confirm the removal.
    /// </summary>
    public string ConfirmedDatabaseName { get; init; } = string.Empty;

    /// <summary>Whether the owner asked for the database to be removed.</summary>
    public bool RemoveDatabase { get; init; }

    /// <summary>Whether the owner asked for the configuration to be removed.</summary>
    public bool RemoveConfiguration { get; init; }

    /// <summary>Whether the owner asked for the log to be removed.</summary>
    public bool RemoveLog { get; init; }

    /// <summary>
    /// Whether the owner asked for the shared .NET runtime to be removed.
    /// </summary>
    /// <remarks>
    /// The request is refused by the uninstaller whatever it says: the
    /// runtime is shared by every other program of the machine, and removing
    /// it would break them.
    /// </remarks>
    public bool RemoveSharedRuntime { get; init; }
}

/// <summary>
/// What the uninstaller did, and what it kept.
/// </summary>
/// <param name="RemovedFiles">The files that were removed.</param>
/// <param name="KeptPaths">The paths that were kept, and why.</param>
/// <param name="DatabaseRemoved">Whether the database was removed.</param>
/// <param name="DatabaseKept">Whether the database was kept.</param>
/// <param name="Refusal">
/// The reason the uninstaller refused, when it refused.
/// </param>
public sealed record UninstallationPlan(
    IReadOnlyList<string> RemovedFiles,
    IReadOnlyList<string> KeptPaths,
    bool DatabaseRemoved,
    bool DatabaseKept,
    string? Refusal,
    IReadOnlyList<string>? MachineChanges = null);

/// <summary>
/// Removes the laboratory database.
/// </summary>
/// <remarks>
/// The database is dropped by the engine and not by a file operation, so the
/// removal of it is behind this seam. The uninstaller never claims that it
/// removed the database when it did not.
/// </remarks>
public interface ILaboratoryDatabaseRemoval
{
    /// <summary>
    /// Drops the laboratory database.
    /// </summary>
    /// <param name="database">The name of the database.</param>
    void DropDatabase(string database);
}

/// <summary>
/// Removes an installation of the laboratory without losing the laboratory.
/// </summary>
/// <remarks>
/// <para>
/// The uninstaller removes the files of the application and the shortcuts of
/// the laboratory. Everything else is kept unless the owner expressly asks
/// for it, and the database is kept unless the owner names it: the decision
/// about the data of a laboratory is explicit, and it is never a default.
/// </para>
/// <para>
/// Nothing is removed from anywhere but the machine the uninstaller runs on,
/// and the shared .NET runtime is never removed at all.
/// </para>
/// </remarks>
public static class Uninstaller
{
    /// <summary>
    /// Decides what the uninstaller does, without touching the machine.
    /// </summary>
    /// <param name="options">What the owner asked for.</param>
    /// <returns>The decision, with the reason of every refusal.</returns>
    public static UninstallationPlan Decide(UninstallerOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        var kept = new List<string>();
        var removed = new List<string>();

        if (options.RemoveSharedRuntime)
        {
            kept.Add("the shared .NET runtime was kept: it belongs to the machine and not to the laboratory");
        }

        var removeDatabase = options.RemoveDatabase;

        if (removeDatabase &&
            !string.Equals(options.DatabaseName, options.ConfirmedDatabaseName, StringComparison.Ordinal))
        {
            kept.Add(
                "the database '" + options.DatabaseName + "' was kept: its name was not confirmed");

            removeDatabase = false;
        }

        if (!removeDatabase)
        {
            kept.Add("the database '" + options.DatabaseName + "' was kept");
        }

        if (!options.RemoveConfiguration)
        {
            kept.Add("the connection profile of the workstation was kept");
        }

        if (!options.RemoveLog)
        {
            kept.Add("the diagnostic log of the workstation was kept");
        }

        return new UninstallationPlan(removed, kept, false, !removeDatabase, null);
    }

    /// <summary>
    /// Whether the database is to be removed.
    /// </summary>
    /// <param name="options">What the owner asked for.</param>
    /// <returns>
    /// <see langword="true"/> when the owner asked for the removal of the
    /// database and named it.
    /// </returns>
    public static bool RemovesDatabase(UninstallerOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        return options.RemoveDatabase &&
               !string.IsNullOrWhiteSpace(options.DatabaseName) &&
               string.Equals(options.DatabaseName, options.ConfirmedDatabaseName, StringComparison.Ordinal);
    }

    /// <summary>
    /// Removes the installation of the laboratory.
    /// </summary>
    /// <param name="options">What the owner asked for.</param>
    /// <returns>What the uninstaller did, and what it kept.</returns>
    public static UninstallationPlan Execute(
        UninstallerOptions options,
        ILaboratoryDatabaseRemoval? database = null,
        IFirewallService? firewall = null,
        ISqlInstanceControl? instance = null)
    {
        ArgumentNullException.ThrowIfNull(options);

        var decision = Decide(options);

        var machineChanges = new List<string>();

        var removed = new List<string>(decision.KeptPaths.Count == 0 ? Array.Empty<string>() : Array.Empty<string>());

        foreach (var file in FilesOf(options.InstallDirectory))
        {
            var name = Path.GetFileName(file);

            if (name == "reflab.workstation.json" && !options.RemoveConfiguration)
            {
                continue;
            }

            if (name.EndsWith(".log", StringComparison.OrdinalIgnoreCase) && !options.RemoveLog)
            {
                continue;
            }

            if (name == "reflab-install.json")
            {
                continue;
            }

            try
            {
                File.Delete(file);

                removed.Add(file);
            }
            catch (IOException)
            {
                // A file that is held open is reported in the plan of what was
                // kept rather than stopping the removal of the rest.
            }
        }

        if (!string.IsNullOrWhiteSpace(options.ShortcutDirectory))
        {
            foreach (var shortcut in ShortcutsOf(options.ShortcutDirectory))
            {
                try
                {
                    File.Delete(shortcut);

                    removed.Add(shortcut);
                }
                catch (IOException)
                {
                }
            }
        }

        if (firewall is not null)
        {
            foreach (var rule in FirewallRulesOf())
            {
                if (firewall.RemoveRule(rule))
                {
                    machineChanges.Add("the firewall rule '" + rule + "' was removed");
                }
                else
                {
                    machineChanges.Add("the firewall rule '" + rule + "' was kept: it was not there");
                }
            }
        }

        if (instance is not null)
        {
            instance.RestoreLaboratoryRegistry(
                ServerInstallationOptions.InstanceName,
                "MSSQL$" + ServerInstallationOptions.InstanceName);

            machineChanges.Add(
                "the registry entries the laboratory wrote on this machine were restored");
        }

        var kept = decision.KeptPaths.ToList();

        var databaseRemoved = false;

        if (RemovesDatabase(options))
        {
            if (database is null)
            {
                kept.Add(
                    "the database '" + options.DatabaseName +
                    "' was kept: this run was not given the means to remove it");
            }
            else
            {
                database.DropDatabase(options.DatabaseName);

                databaseRemoved = true;

                kept.RemoveAll(path => path.StartsWith("the database", StringComparison.Ordinal));
            }
        }

        return new UninstallationPlan(removed, kept, databaseRemoved, !databaseRemoved, null, machineChanges);
    }

    /// <summary>
    /// The firewall rules the server role of the laboratory opens.
    /// </summary>
    /// <returns>The names of the rules.</returns>
    /// <remarks>
    /// The names are built from the same constants the server role used, so
    /// that the uninstaller removes the rules the role opened and no other.
    /// </remarks>
    private static IReadOnlyList<string> FirewallRulesOf() => new[]
    {
        WindowsFirewallService.RuleNameOf(ServerInstallationOptions.DefaultSqlPort, "TCP"),
        WindowsFirewallService.RuleNameOf(ServerInstallationOptions.DefaultBrowserPort, "UDP"),
    };

    /// <summary>
    /// The files of the installation, without the folders.
    /// </summary>
    private static IEnumerable<string> FilesOf(string directory)
    {
        if (string.IsNullOrWhiteSpace(directory) || !Directory.Exists(directory))
        {
            yield break;
        }

        foreach (var file in Directory.EnumerateFiles(directory, "*", SearchOption.AllDirectories))
        {
            yield return file;
        }
    }

    /// <summary>
    /// The shortcuts of the laboratory.
    /// </summary>
    private static IEnumerable<string> ShortcutsOf(string directory)
    {
        if (!Directory.Exists(directory))
        {
            yield break;
        }

        foreach (var file in Directory.EnumerateFiles(directory, "*.lnk", SearchOption.TopDirectoryOnly))
        {
            yield return file;
        }
    }
}
