using System.Text.RegularExpressions;

namespace RefLab.Integration.Tests.Presentation;

/// <summary>
/// The direction of the layout.
/// </summary>
/// <remarks>
/// <para>
/// The direction of the interface follows the language the operator has
/// chosen, and it is applied to the root of the application. A view that
/// carries a direction of its own defeats that: the screen would keep the
/// direction it was written with, and the operator would see half the
/// application reversed and half of it not.
/// </para>
/// <para>
/// The one exception is the patient-record panel. It is the Arabic
/// patient-facing surface of the reference product, and it is laid out right
/// to left by design, with the order identifier, the barcode and the amounts
/// keeping a left-to-right direction of their own so that they read
/// unambiguously. That boundary is deliberate and documented, and the test
/// below holds it in place.
/// </para>
/// <para>
/// These checks are static and run on the build agent, where the Windows
/// desktop runtime is absent. The behaviour of the direction service itself
/// is covered by the presentation test project.
/// </para>
/// </remarks>
public sealed class LayoutDirectionContractTests
{
    /// <summary>
    /// The view that keeps a direction of its own, and the reason it does.
    /// </summary>
    private const string PatientPanel =
        "src/RefLab.Presentation/Views/Controls/PatientPanelControl.xaml";

    [Fact]
    public void No_view_carries_a_direction_of_its_own()
    {
        var root = RepositoryRoot();

        var offenders = new List<string>();

        foreach (var file in Directory.EnumerateFiles(
                     Path.Combine(root, "src", "RefLab.Presentation"),
                     "*.xaml",
                     SearchOption.AllDirectories))
        {
            if (file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal) ||
                file.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
            {
                continue;
            }

            var relative = Path.GetRelativePath(root, file);

            if (relative.Replace('\\', '/') == PatientPanel)
            {
                continue;
            }

            var content = File.ReadAllText(file);

            if (Regex.IsMatch(content, "FlowDirection\\s*="))
            {
                offenders.Add(relative);
            }
        }

        Assert.True(
            offenders.Count == 0,
            "These views hard-code the direction of the layout, so they keep it when the "
            + "operator changes the language:" + Environment.NewLine +
            string.Join(Environment.NewLine, offenders));
    }

    [Fact]
    public void The_patient_panel_keeps_its_deliberate_right_to_left_direction()
    {
        var content = File.ReadAllText(Path.Combine(RepositoryRoot(), PatientPanel));

        // The panel itself is right to left, because it is the Arabic
        // patient-record surface of the reference product.
        Assert.Contains("FlowDirection=\"RightToLeft\"", content, StringComparison.Ordinal);

        // The clinical values inside it keep a left-to-right direction of
        // their own: the thirteen-character order identifier, the barcode and
        // the amounts have to read unambiguously in either language.
        var overrides = Regex.Matches(content, "FlowDirection=\"LeftToRight\"").Count;

        Assert.Equal(7, overrides);
    }

    [Fact]
    public void The_language_service_drives_the_culture_of_the_workstation()
    {
        var service = ReadRepositoryFile(Path.Combine(
            "src", "RefLab.Presentation", "Common", "UiLanguageService.cs"));

        Assert.Contains("_culture.Apply(language);", service, StringComparison.Ordinal);

        var direction = ReadRepositoryFile(Path.Combine(
            "src", "RefLab.Presentation", "Common", "LayoutDirectionService.cs"));

        Assert.Contains("UiLanguage.Arabic => FlowDirection.RightToLeft", direction, StringComparison.Ordinal);
        Assert.Contains("_ => FlowDirection.LeftToRight", direction, StringComparison.Ordinal);
    }

    [Fact]
    public void The_roots_of_the_application_carry_the_direction_and_the_culture()
    {
        foreach (var window in new[] { "MainWindow.xaml.cs", "SignInWindow.xaml.cs" })
        {
            var content = ReadRepositoryFile(Path.Combine("src", "RefLab.Presentation", window));

            Assert.Contains("_direction.Apply(this, _language.Current);", content, StringComparison.Ordinal);

            Assert.Contains(
                "Language = XmlLanguage.GetLanguage(_culture.Current.Name);",
                content,
                StringComparison.Ordinal);
        }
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
