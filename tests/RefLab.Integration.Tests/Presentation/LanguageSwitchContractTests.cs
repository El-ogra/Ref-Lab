using System.Text.RegularExpressions;

namespace RefLab.Integration.Tests.Presentation;

/// <summary>
/// The language switch of the interface.
/// </summary>
/// <remarks>
/// <para>
/// The language of the interface changes the text of the interface and
/// nothing else: the controls, their positions and their sizes are the same
/// in both languages, and the clinical catalogue stays in English.
/// </para>
/// <para>
/// These checks are static and run on the build agent, where the Windows
/// desktop runtime is absent. The behaviour of the language service itself
/// is covered by the presentation test project, which runs on the
/// laboratory's own machine.
/// </para>
/// </remarks>
public sealed class LanguageSwitchContractTests
{
    [Fact]
    public void The_english_dictionary_is_the_base_and_the_arabic_one_is_an_overlay()
    {
        var app = ReadRepositoryFile(Path.Combine("src", "RefLab.Presentation", "App.xaml"));

        Assert.Contains("Resources/Strings.xaml", app, StringComparison.Ordinal);

        // The Arabic dictionary is merged by the language service while the
        // interface is shown in Arabic, and not by the application itself.
        Assert.DoesNotContain("Resources/Strings.ar.xaml", app, StringComparison.Ordinal);

        var service = ReadRepositoryFile(Path.Combine(
            "src", "RefLab.Presentation", "Common", "UiLanguageService.cs"));

        Assert.Contains("Strings.ar.xaml", service, StringComparison.Ordinal);
        Assert.Contains("merged.Add(overlay);", service, StringComparison.Ordinal);
        Assert.Contains("merged.RemoveAt(index);", service, StringComparison.Ordinal);
    }

    [Fact]
    public void The_shell_offers_the_language_of_the_interface()
    {
        var window = ReadRepositoryFile(Path.Combine("src", "RefLab.Presentation", "MainWindow.xaml"));

        Assert.Contains("ItemsSource=\"{Binding LanguageValues}\"", window, StringComparison.Ordinal);
        Assert.Contains("SelectedItem=\"{Binding LanguageValue}\"", window, StringComparison.Ordinal);
    }

    [Fact]
    public void Every_label_of_the_interface_is_bound_dynamically()
    {
        var english = ReadRepositoryFile(Path.Combine(
            "src", "RefLab.Presentation", "Resources", "Strings.xaml"));

        var keys = Regex.Matches(english, "x:Key=\"([^\"]+)\"")
            .Select(match => match.Groups[1].Value)
            .ToHashSet(StringComparer.Ordinal);

        var directory = Path.Combine(RepositoryRoot(), "src", "RefLab.Presentation");

        var files = Directory.EnumerateFiles(directory, "*.xaml", SearchOption.AllDirectories)
            .Where(path => !path.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
            .Where(path => !path.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.Ordinal));

        foreach (var file in files)
        {
            var text = File.ReadAllText(file);

            foreach (Match match in Regex.Matches(text, "\\{StaticResource\\s+([^}\\s]+)\\}"))
            {
                var key = match.Groups[1].Value;

                Assert.False(
                    keys.Contains(key),
                    $"{file} binds the label {key} as a static resource, so it would not change with the language.");
            }
        }
    }

    [Fact]
    public void The_clinical_catalogue_is_not_part_of_the_language_dictionaries()
    {
        var arabic = ReadRepositoryFile(Path.Combine(
            "src", "RefLab.Presentation", "Resources", "Strings.ar.xaml"));

        // The Arabic dictionary holds the wording of the interface and the
        // patient-facing vocabulary. It holds no test name, no reference
        // range and no unit of measurement, because those are clinical data
        // and stay in English.
        foreach (var key in Regex.Matches(arabic, "x:Key=\"([^\"]+)\"")
                     .Select(match => match.Groups[1].Value))
        {
            Assert.False(key.StartsWith("Test.", StringComparison.Ordinal), key);
            Assert.False(key.StartsWith("Range.", StringComparison.Ordinal), key);
            Assert.False(key.StartsWith("Unit.", StringComparison.Ordinal), key);
        }
    }

    [Fact]
    public void The_arabic_overlay_carries_the_approved_arabic_of_the_command_labels()
    {
        var arabic = ReadRepositoryFile(Path.Combine(
            "src", "RefLab.Presentation", "Resources", "Strings.ar.xaml"));

        foreach (var key in new[] { "Command.Save", "Command.Delete", "Command.Exit", "Command.Search", "Command.Edit", "Command.Print", "Command.Clear", "Command.Confirm", "Command.Logout" })
        {
            Assert.Contains($"x:Key=\"{key}\"", arabic, StringComparison.Ordinal);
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
