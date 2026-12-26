using RefLab.Infrastructure.Configuration;
using RefLab.Infrastructure.Deployment;

namespace RefLab.Installer.Tests;

/// <summary>
/// The installer of the laboratory.
/// </summary>
/// <remarks>
/// <para>
/// The installer is run against a scratch folder: it writes the installation
/// record and the connection profile of the workstation beside the
/// application, and it remembers the role of the machine so that the role is
/// not asked for again.
/// </para>
/// <para>
/// The package of the laboratory is verified before anything is written to
/// the machine, and a folder that carries no manifest is refused.
/// </para>
/// </remarks>
public sealed class InstallerTests : IDisposable
{
    private readonly string _root = Path.Combine(
        Path.GetTempPath(),
        "reflab-installer-" + Guid.NewGuid().ToString("N"));

    /// <summary>
    /// The installer writes the installation record and the connection
    /// profile of the workstation.
    /// </summary>
    [Fact]
    public void The_installer_writes_the_installation_record_and_the_profile()
    {
        Directory.CreateDirectory(_root);

        var exitCode = Program.Main(new[]
        {
            "--install-directory", _root,
            "--role", "client",
            "--server", "192.168.10.5",
            "--allow-unpackaged",
        });

        Assert.Equal(0, exitCode);

        var record = InstallationRecordStore.Read(InstallationRecordStore.PathOf(_root));

        Assert.NotNull(record);
        Assert.Equal(InstallationRole.Client, record!.Role);
        Assert.Equal("192.168.10.5", record.ServerAddress);

        Assert.True(File.Exists(Path.Combine(_root, WorkstationConfiguration.FileName)));
    }

    /// <summary>
    /// The role of the machine is asked once and then remembered.
    /// </summary>
    /// <remarks>
    /// The second run names no role and is not interactive: the saved role is
    /// taken, and the run does not ask for one.
    /// </remarks>
    [Fact]
    public void The_role_of_the_machine_is_read_back()
    {
        Directory.CreateDirectory(_root);

        Assert.Equal(
            0,
            Program.Main(new[]
            {
                "--install-directory", _root,
                "--role", "client",
                "--server", "192.168.10.5",
                "--allow-unpackaged",
            }));

        var exitCode = Program.Main(new[]
        {
            "--install-directory", _root,
            "--server", "192.168.10.5",
            "--non-interactive",
            "--allow-unpackaged",
        });

        Assert.Equal(0, exitCode);

        var record = InstallationRecordStore.Read(InstallationRecordStore.PathOf(_root));

        Assert.NotNull(record);
        Assert.Equal(InstallationRole.Client, record!.Role);
    }

    /// <summary>
    /// A folder that carries no manifest cannot be verified, and a package
    /// that cannot be verified is not installed.
    /// </summary>
    [Fact]
    public void A_folder_that_carries_no_manifest_is_refused()
    {
        Directory.CreateDirectory(_root);

        var exitCode = Program.Main(new[]
        {
            "--install-directory", _root,
            "--role", "client",
            "--server", "192.168.10.5",
        });

        Assert.Equal(5, exitCode);
        Assert.False(File.Exists(InstallationRecordStore.PathOf(_root)));
    }

    /// <summary>
    /// A package that carries a manifest is verified, and the run goes on.
    /// </summary>
    [Fact]
    public void A_package_that_carries_a_manifest_is_verified()
    {
        Directory.CreateDirectory(_root);

        File.WriteAllText(Path.Combine(_root, "RefLab.exe"), "application");

        PackageManifest.Write(
            _root,
            Path.Combine(_root, PackageManifest.FileName),
            new[] { "RefLab.exe" });

        var exitCode = Program.Main(new[]
        {
            "--install-directory", _root,
            "--role", "client",
            "--server", "192.168.10.5",
        });

        Assert.Equal(0, exitCode);
    }

    /// <summary>
    /// A client installation into a folder that cannot be written is
    /// refused with a message, and not with an unhandled exception.
    /// </summary>
    /// <remarks>
    /// A laboratory installs the product under Program Files, and that
    /// folder is writable by the administrators of the machine alone. A
    /// client installation that runs from an ordinary prompt therefore
    /// cannot write the installation record into it, and the installation
    /// says so.
    /// </remarks>
    [Fact]
    public void A_client_installation_into_a_folder_that_cannot_be_written_is_refused()
    {
        var plan = ClientInstallationPlan.Decide(
            Path.Combine("C:\\Program Files", "RefLab"),
            isElevated: false,
            installDirectoryIsWritable: false);

        Assert.False(plan.CanProceed);
        Assert.NotNull(plan.Refusal);
        Assert.Contains("Program Files", plan.Refusal!, StringComparison.Ordinal);
        Assert.Contains("elevated", plan.Refusal!, StringComparison.OrdinalIgnoreCase);

        // The connection profile belongs to the operator, so it is written
        // into the folder of the operator even when the installation is
        // refused.
        Assert.Equal(WorkstationProfilePaths.Fallback, plan.ProfilePath);
    }

    /// <summary>
    /// An elevated session may install into a folder that cannot be written
    /// by an ordinary account.
    /// </summary>
    [Fact]
    public void An_elevated_session_may_install_into_the_folder_of_the_installation()
    {
        var plan = ClientInstallationPlan.Decide(
            Path.Combine("C:\\Program Files", "RefLab"),
            isElevated: true,
            installDirectoryIsWritable: false);

        Assert.True(plan.CanProceed);
        Assert.Null(plan.Refusal);
    }

    /// <summary>
    /// The connection profile of a client is written beside the application
    /// when the folder of the installation can be written.
    /// </summary>
    [Fact]
    public void The_profile_of_a_client_is_written_beside_the_application()
    {
        var plan = ClientInstallationPlan.Decide(
            _root,
            isElevated: false,
            installDirectoryIsWritable: true);

        Assert.True(plan.CanProceed);
        Assert.Equal(Path.Combine(_root, WorkstationConfiguration.FileName), plan.ProfilePath);
        Assert.Equal(InstallationRecordStore.PathOf(_root), plan.RecordPath);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, recursive: true);
        }
    }
}
