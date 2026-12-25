using RefLab.Infrastructure.Deployment;
using RefLab.Infrastructure.Deployment.Server;

namespace RefLab.Infrastructure.Tests.Deployment;

/// <summary>
/// The uninstaller of the laboratory.
/// </summary>
/// <remarks>
/// The data of a laboratory is the one thing that must never be lost to a
/// convenience: the database is kept unless the owner names it.
/// </remarks>
public sealed class UninstallerTests
{
    [Fact]
    public void The_database_is_kept_by_default()
    {
        var plan = Uninstaller.Decide(new UninstallerOptions
        {
            DatabaseName = "RefLabDb",
        });

        Assert.True(plan.DatabaseKept);
        Assert.False(plan.DatabaseRemoved);
        Assert.Contains(plan.KeptPaths, path => path.Contains("RefLabDb", StringComparison.Ordinal));
    }

    [Fact]
    public void The_database_is_removed_only_when_its_name_is_confirmed()
    {
        var options = new UninstallerOptions
        {
            DatabaseName = "RefLabDb",
            ConfirmedDatabaseName = "RefLabDb",
            RemoveDatabase = true,
        };

        Assert.True(Uninstaller.RemovesDatabase(options));

        var plan = Uninstaller.Execute(options, new RecordingRemoval());

        Assert.False(plan.DatabaseKept);
        Assert.True(plan.DatabaseRemoved);
    }

    [Fact]
    public void A_confirmation_that_does_not_name_the_database_keeps_it()
    {
        var plan = Uninstaller.Decide(new UninstallerOptions
        {
            DatabaseName = "RefLabDb",
            ConfirmedDatabaseName = "RefLab",
            RemoveDatabase = true,
        });

        Assert.True(plan.DatabaseKept);
        Assert.False(plan.DatabaseRemoved);
    }

    [Fact]
    public void The_shared_runtime_is_never_removed()
    {
        var plan = Uninstaller.Decide(new UninstallerOptions
        {
            DatabaseName = "RefLabDb",
            RemoveSharedRuntime = true,
        });

        Assert.Contains(plan.KeptPaths, path => path.Contains("shared .NET runtime", StringComparison.Ordinal));
    }

    [Fact]
    public void The_database_is_kept_when_the_uninstaller_cannot_remove_it()
    {
        var plan = Uninstaller.Execute(new UninstallerOptions
        {
            DatabaseName = "RefLabDb",
            ConfirmedDatabaseName = "RefLabDb",
            RemoveDatabase = true,
        });

        Assert.True(plan.DatabaseKept);
        Assert.False(plan.DatabaseRemoved);
    }

    [Fact]
    public void The_configuration_and_the_log_are_kept_by_default()
    {
        var plan = Uninstaller.Decide(new UninstallerOptions
        {
            DatabaseName = "RefLabDb",
        });

        Assert.Contains(plan.KeptPaths, path => path.Contains("connection profile", StringComparison.Ordinal));
        Assert.Contains(plan.KeptPaths, path => path.Contains("diagnostic log", StringComparison.Ordinal));
    }

    [Fact]
    public void The_files_of_the_application_are_removed_and_the_others_are_kept()
    {
        var root = Path.Combine(Path.GetTempPath(), "reflab-uninstall-" + Guid.NewGuid().ToString("N"));

        Directory.CreateDirectory(root);

        try
        {
            File.WriteAllText(Path.Combine(root, "RefLab.exe"), "application");
            File.WriteAllText(Path.Combine(root, "reflab.workstation.json"), "{}");
            File.WriteAllText(Path.Combine(root, "reflab.log"), "log");

            var plan = Uninstaller.Execute(new UninstallerOptions
            {
                InstallDirectory = root,
                DatabaseName = "RefLabDb",
            });

            Assert.False(File.Exists(Path.Combine(root, "RefLab.exe")));
            Assert.True(File.Exists(Path.Combine(root, "reflab.workstation.json")));
            Assert.True(File.Exists(Path.Combine(root, "reflab.log")));
            Assert.NotEmpty(plan.RemovedFiles);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    /// <summary>
    /// The firewall rules the laboratory server opened are removed.
    /// </summary>
    [Fact]
    public void The_firewall_rules_of_the_laboratory_server_are_removed()
    {
        var firewall = new RecordingFirewall();

        var plan = Uninstaller.Execute(
            new UninstallerOptions { DatabaseName = "RefLabDb" },
            firewall: firewall);

        Assert.Contains(firewall.Removed, rule => rule.Contains("1433", StringComparison.Ordinal));
        Assert.Contains(firewall.Removed, rule => rule.Contains("1434", StringComparison.Ordinal));

        Assert.NotNull(plan.MachineChanges);
        Assert.Contains(plan.MachineChanges!, change => change.Contains("firewall rule", StringComparison.Ordinal));
    }

    /// <summary>
    /// The registry entries the laboratory wrote are restored.
    /// </summary>
    [Fact]
    public void The_registry_entries_of_the_laboratory_are_restored()
    {
        var instance = new RecordingInstanceControl();

        var plan = Uninstaller.Execute(
            new UninstallerOptions { DatabaseName = "RefLabDb" },
            instance: instance);

        Assert.True(instance.Restored);

        Assert.NotNull(plan.MachineChanges);
        Assert.Contains(plan.MachineChanges!, change => change.Contains("registry", StringComparison.Ordinal));
    }

    /// <summary>
    /// A removal that records what it was asked to drop.
    /// </summary>
    private sealed class RecordingRemoval : ILaboratoryDatabaseRemoval
    {
        public List<string> Dropped { get; } = new();

        public void DropDatabase(string database) => Dropped.Add(database);
    }

    /// <summary>
    /// A firewall that records the rules it was asked to remove.
    /// </summary>
    private sealed class RecordingFirewall : IFirewallService
    {
        public List<string> Removed { get; } = new();

        public bool RuleExists(string ruleName) => true;

        public bool EnsureInboundRule(string ruleName, string protocol, int localPort, string remoteNetwork) => false;

        public bool RemoveRule(string ruleName)
        {
            Removed.Add(ruleName);

            return true;
        }
    }

    /// <summary>
    /// An instance that records that its registry was restored.
    /// </summary>
    private sealed class RecordingInstanceControl : ISqlInstanceControl
    {
        public bool Restored { get; set; }

        public bool InstanceExists(string instanceName) => true;

        public string? ServiceNameOf(string instanceName) => "MSSQL$" + instanceName;

        public string? ServiceAccountOf(string instanceName) => "LocalSystem";

        public void RestoreLaboratoryRegistry(string instanceName, string serviceName) => Restored = true;

        public bool IsProtocolEnabled(string instanceName, string protocol) => true;

        public void EnableProtocol(string instanceName, string protocol)
        {
        }

        public bool IsServiceAutomatic(string serviceName) => true;

        public void SetServiceAutomatic(string serviceName)
        {
        }

        public bool IsServiceRunning(string serviceName) => true;

        public void StartService(string serviceName)
        {
        }

        public void RestartService(string serviceName)
        {
        }

        public void SetServiceAccount(string serviceName, string account)
        {
        }

        public bool IsMixedAuthenticationMode(string instanceName) => true;

        public void SetMixedAuthenticationMode(string instanceName)
        {
        }
    }
}
