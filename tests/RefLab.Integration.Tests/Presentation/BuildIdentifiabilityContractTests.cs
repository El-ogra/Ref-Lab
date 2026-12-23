namespace RefLab.Integration.Tests.Presentation;

/// <summary>
/// The identifiability of the build.
/// </summary>
/// <remarks>
/// <para>
/// A customer has to be able to be told which build is installed, and a
/// support engineer has to be able to establish it in one action. The
/// version therefore appears in the status strip of the shell and on the
/// about screen, and the support information file carries it together with
/// the log path and the configuration path.
/// </para>
/// <para>
/// These checks are static and run on the build agent, where the Windows
/// desktop runtime is absent.
/// </para>
/// </remarks>
public sealed class BuildIdentifiabilityContractTests
{
    [Fact]
    public void The_version_appears_in_the_status_strip_of_the_shell()
    {
        var window = ReadRepositoryFile(Path.Combine("src", "RefLab.Presentation", "MainWindow.xaml"));

        Assert.Contains("Text=\"{Binding VersionText}\"", window, StringComparison.Ordinal);

        var shell = ReadRepositoryFile(Path.Combine(
            "src", "RefLab.Presentation", "ViewModels", "ShellViewModel.cs"));

        Assert.Contains("public string VersionText => SupportInformation.VersionOf();", shell, StringComparison.Ordinal);
    }

    [Fact]
    public void The_about_screen_names_the_build_the_database_and_the_log()
    {
        var view = ReadRepositoryFile(Path.Combine("src", "RefLab.Presentation", "Views", "AboutView.xaml"));

        Assert.Contains("{Binding VersionText}", view, StringComparison.Ordinal);
        Assert.Contains("{Binding DatabaseText}", view, StringComparison.Ordinal);
        Assert.Contains("{Binding LogPathText}", view, StringComparison.Ordinal);
        Assert.Contains("{Binding ConfigurationPathText}", view, StringComparison.Ordinal);
    }

    [Fact]
    public void The_support_information_carries_the_version_the_log_and_the_configuration()
    {
        var information = ReadRepositoryFile(Path.Combine(
            "src", "RefLab.Presentation", "Common", "SupportInformation.cs"));

        Assert.Contains("Version", information, StringComparison.Ordinal);
        Assert.Contains("Diagnostic log", information, StringComparison.Ordinal);
        Assert.Contains("Configuration", information, StringComparison.Ordinal);
    }

    [Fact]
    public void The_build_carries_a_version_and_the_release_notes_exist()
    {
        var props = ReadRepositoryFile(Path.Combine("Directory.Build.props"));

        Assert.Contains("<Version>", props, StringComparison.Ordinal);
        Assert.DoesNotContain("<Version>0.1.0</Version>", props, StringComparison.Ordinal);

        Assert.True(
            File.Exists(Path.Combine(RepositoryRoot(), "RefLab_Release_Notes_EN.md")),
            "The release notes of the build are missing.");
    }

    private static string RepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);

        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "RefLab.sln")))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        throw new InvalidOperationException(
            "The repository root was not found: no RefLab.sln above " + AppContext.BaseDirectory + ".");
    }

    private static string ReadRepositoryFile(string relativePath) =>
        File.ReadAllText(Path.Combine(RepositoryRoot(), relativePath));
}
