using System.Diagnostics;

namespace RefLab.Integration.Tests.Package;

/// <summary>
/// The script that builds the offline package of the laboratory.
/// </summary>
/// <remarks>
/// <para>
/// A package that is built without one of its prerequisites fails on the
/// machine of the laboratory, which is the moment the owner can least afford
/// it. The script therefore refuses to build such a package, and it names the
/// prerequisite that is missing.
/// </para>
/// <para>
/// The script needs PowerShell to run. The build agent of the Linux
/// laboratory has none, and the test then proves nothing; the machine of the
/// owner has one, and the script is proved there.
/// </para>
/// </remarks>
public sealed class OfflinePackageScriptTests : IDisposable
{
    private readonly string _root = Path.Combine(
        Path.GetTempPath(),
        "reflab-package-" + Guid.NewGuid().ToString("N"));

    /// <summary>
    /// A package without the media of the engine is not built.
    /// </summary>
    [Fact]
    public void A_package_without_the_media_of_the_engine_is_not_built()
    {
        var shell = PowerShell();

        if (shell is null)
        {
            return;
        }

        var publish = Prepare("publish");
        var media = Prepare("media");

        File.Delete(Path.Combine(media, "setup.exe"));

        var result = Run(shell, publish, media, Path.Combine(_root, "runtime.exe"));

        Assert.True(result.ExitCode != 0, result.Output);
        Assert.Contains("setup.exe", result.Output);
        Assert.False(File.Exists(Path.Combine(_root, "out", "package-manifest.sha256")));
    }

    /// <summary>
    /// A package without the runtime of the desktop is not built.
    /// </summary>
    [Fact]
    public void A_package_without_the_runtime_of_the_desktop_is_not_built()
    {
        var shell = PowerShell();

        if (shell is null)
        {
            return;
        }

        var publish = Prepare("publish");
        var media = Prepare("media");

        var result = Run(shell, publish, media, Path.Combine(_root, "runtime-that-is-not-there.exe"));

        Assert.True(result.ExitCode != 0, result.Output);
        Assert.Contains("desktop runtime", result.Output);
    }

    /// <summary>
    /// A package with every prerequisite is built, and it carries the
    /// reconciliation reports of the laboratory.
    /// </summary>
    [Fact]
    public void A_package_with_every_prerequisite_is_built_and_carries_its_reports()
    {
        var shell = PowerShell();

        if (shell is null)
        {
            return;
        }

        var publish = Prepare("publish");
        var media = Prepare("media");
        var runtime = Path.Combine(_root, "runtime.exe");

        File.WriteAllText(runtime, "runtime");

        var result = Run(shell, publish, media, runtime);

        Assert.True(result.ExitCode == 0, result.Output);

        var output = Path.Combine(_root, "out");

        Assert.True(File.Exists(Path.Combine(output, "package-manifest.sha256")));
        Assert.True(File.Exists(Path.Combine(output, "application", "reconciliation", "R01_Payments_Number_Duplicates.sql")));
        Assert.True(File.Exists(Path.Combine(output, "application", "RefLab.Installer.exe")));
        Assert.True(File.Exists(Path.Combine(output, "dotnet-desktop-runtime", "runtime.exe")));
        Assert.True(File.Exists(Path.Combine(output, "docs", "LICENSE.txt")));
    }

    /// <summary>
    /// Prepares a folder that stands for the published application or for the
    /// media of the engine.
    /// </summary>
    /// <param name="name">The name of the folder.</param>
    /// <returns>The path of the folder.</returns>
    private string Prepare(string name)
    {
        var folder = Path.Combine(_root, name);

        Directory.CreateDirectory(folder);

        if (name == "publish")
        {
            File.WriteAllText(Path.Combine(folder, "RefLab.Presentation.exe"), "application");
            File.WriteAllText(Path.Combine(folder, "RefLab.Installer.exe"), "installer");
        }
        else
        {
            File.WriteAllText(Path.Combine(folder, "setup.exe"), "setup");
            File.WriteAllText(Path.Combine(folder, "LICENSE.txt"), "licence");
            File.WriteAllText(Path.Combine(folder, "EULA.txt"), "eula");
            File.WriteAllText(Path.Combine(folder, "REDISTRIBUTION-NOTICE.txt"), "notice");
        }

        return folder;
    }

    /// <summary>
    /// Runs the script that builds the package.
    /// </summary>
    /// <param name="shell">The shell of PowerShell.</param>
    /// <param name="publish">The folder of the published application.</param>
    /// <param name="media">The folder of the media of the engine.</param>
    /// <param name="runtime">The installer of the .NET 8 desktop runtime.</param>
    /// <returns>What the run did.</returns>
    private (int ExitCode, string Output) Run(string shell, string publish, string media, string runtime)
    {
        var script = Path.GetFullPath(Path.Combine(
            AppContext.BaseDirectory,
            "..", "..", "..", "..", "..",
            "scripts", "build_offline_package.ps1"));

        Assert.True(File.Exists(script), "The script that builds the package is missing from the delivered solution.");

        var process = Process.Start(new ProcessStartInfo(shell)
        {
            ArgumentList =
            {
                "-NoProfile",
                "-File",
                script,
                "-OutputPath", Path.Combine(_root, "out"),
                "-PublishPath", publish,
                "-SqlMediaPath", media,
                "-DotnetRuntimePath", runtime,
            },
            RedirectStandardError = true,
            RedirectStandardOutput = true,
            UseShellExecute = false,
            WorkingDirectory = _root,
        });

        var output = process!.StandardOutput.ReadToEnd() + process.StandardError.ReadToEnd();

        process.WaitForExit();

        return (process.ExitCode, output);
    }

    /// <summary>
    /// The shell of PowerShell on this machine, when there is one.
    /// </summary>
    /// <returns>The path of the shell, or <see langword="null"/> when there is none.</returns>
    private static string? PowerShell()
    {
        foreach (var candidate in new[] { "pwsh", "powershell" })
        {
            var path = FindOnPath(candidate);

            if (path is not null)
            {
                return path;
            }
        }

        return null;
    }

    /// <summary>
    /// The program of the machine with the given name.
    /// </summary>
    /// <param name="name">The name of the program.</param>
    /// <returns>The path of the program, or <see langword="null"/> when there is none.</returns>
    private static string? FindOnPath(string name)
    {
        var path = Environment.GetEnvironmentVariable("PATH");

        if (string.IsNullOrWhiteSpace(path))
        {
            return null;
        }

        foreach (var folder in path.Split(Path.PathSeparator))
        {
            var candidate = Path.Combine(folder, name);

            if (File.Exists(candidate))
            {
                return candidate;
            }
        }

        return null;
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
