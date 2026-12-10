using System.Text.RegularExpressions;

namespace RefLab.Application.Tests.Architecture;

/// <summary>
/// Every screen view receives its view model.
/// </summary>
/// <remarks>
/// <para>
/// The reception screen was rendered with an empty grid for its whole life
/// because its view declared only a parameterless constructor and never
/// assigned a <c>DataContext</c>: the view inherited the shell's view model
/// and every one of its bindings resolved against the wrong object. The guard
/// below is the instrument that would have caught it.
/// </para>
/// <para>
/// The guard reads the source of the views, because the presentation
/// assembly targets Windows and cannot be loaded from this test project.
/// </para>
/// </remarks>
public class ScreenWiringTests
{
    private static readonly Regex RegistryEntry = new(
        @"typeof\(Views\.(?<view>[A-Za-z0-9_]+)\)",
        RegexOptions.Compiled);

    [Fact]
    public void Every_registered_screen_view_receives_its_view_model()
    {
        var registry = RepositorySource.Read(
            Path.Combine("src", "RefLab.Presentation", "Navigation", "ScreenRegistry.cs"));

        var views = RegistryEntry.Matches(registry)
            .Select(match => match.Groups["view"].Value)
            .Distinct(StringComparer.Ordinal)
            .ToArray();

        Assert.Equal(14, views.Length);

        var failures = new List<string>();

        foreach (var view in views)
        {
            var source = ReadCodeBehind(view);

            var constructor = new Regex(
                @"public\s+" + Regex.Escape(view) + @"\s*\(\s*(?<viewmodel>[A-Za-z0-9_]*ViewModel)\s+(?<parameter>[A-Za-z0-9_]+)\s*\)",
                RegexOptions.Compiled);

            var match = constructor.Match(source);

            if (!match.Success)
            {
                failures.Add($"{view}: the view does not declare a constructor that takes its view model.");
                continue;
            }

            var expected = RepositorySource.ViewModelOf(view);

            if (!string.Equals(match.Groups["viewmodel"].Value, expected, StringComparison.Ordinal))
            {
                failures.Add($"{view}: the constructor takes {match.Groups["viewmodel"].Value} and not {expected}.");
                continue;
            }

            var parameter = match.Groups["parameter"].Value;

            if (!source.Contains($"DataContext = {parameter}", StringComparison.Ordinal))
            {
                failures.Add($"{view}: the view does not assign its DataContext.");
            }
        }

        Assert.True(
            failures.Count == 0,
            "These screen views do not receive their view model: " + string.Join(" | ", failures));
    }

    [Fact]
    public void No_screen_view_declares_a_parameterless_constructor()
    {
        var registry = RepositorySource.Read(
            Path.Combine("src", "RefLab.Presentation", "Navigation", "ScreenRegistry.cs"));

        var views = RegistryEntry.Matches(registry)
            .Select(match => match.Groups["view"].Value)
            .Distinct(StringComparer.Ordinal);

        var failures = new List<string>();

        foreach (var view in views)
        {
            var source = ReadCodeBehind(view);

            if (Regex.IsMatch(source, @"public\s+" + Regex.Escape(view) + @"\s*\(\s*\)", RegexOptions.Compiled))
            {
                failures.Add(view);
            }
        }

        Assert.True(
            failures.Count == 0,
            "These screen views still declare a parameterless constructor: " + string.Join(", ", failures));
    }

    private static string ReadCodeBehind(string view)
    {
        var path = Path.Combine(
            RepositorySource.Root,
            "src",
            "RefLab.Presentation",
            "Views",
            view + ".xaml.cs");

        Assert.True(File.Exists(path), "The code-behind of " + view + " was not found at " + path + ".");

        return File.ReadAllText(path);
    }
}
