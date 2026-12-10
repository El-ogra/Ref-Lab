using System.Text.RegularExpressions;

namespace RefLab.Application.Tests.Architecture;

/// <summary>
/// Reads the source of the repository, for the guards that reason about the
/// structure of the product rather than about its behaviour.
/// </summary>
/// <remarks>
/// <para>
/// The presentation layer targets <c>net8.0-windows</c>, so a <c>net8.0</c>
/// test project cannot load its assembly. The guards that reason about the
/// wiring of the screens therefore read the source, in the same way the
/// integration suite's presentation contract tests do. The guards that reason
/// about the application layer use reflection, because that assembly is
/// ordinary managed code.
/// </para>
/// </remarks>
internal static class RepositorySource
{
    /// <summary>The root of the repository, found by walking up to the solution file.</summary>
    public static string Root { get; } = FindRoot();

    /// <summary>Reads a file of the repository.</summary>
    public static string Read(string relativePath) => File.ReadAllText(Path.Combine(Root, relativePath));

    /// <summary>Every file of a directory, recursively, with the given extension.</summary>
    public static IEnumerable<string> Files(string relativeDirectory, string extension)
    {
        var directory = Path.Combine(Root, relativeDirectory);

        if (!Directory.Exists(directory))
        {
            yield break;
        }

        foreach (var path in Directory.EnumerateFiles(directory, "*" + extension, SearchOption.AllDirectories))
        {
            if (path.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal) ||
                path.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
            {
                continue;
            }

            yield return path;
        }
    }

    /// <summary>The text of every file of a directory, recursively.</summary>
    public static string AllText(string relativeDirectory, string extension) =>
        string.Join("\n", Files(relativeDirectory, extension).Select(File.ReadAllText));

    /// <summary>Whether a command is bound in a XAML file.</summary>
    public static bool IsCommandBound(string commandName)
    {
        var pattern = "Command\\s*=\\s*\"\\{Binding\\s+" + Regex.Escape(commandName) + "\\b";

        foreach (var file in Files(Path.Combine("src", "RefLab.Presentation", "Views"), ".xaml"))
        {
            if (Regex.IsMatch(File.ReadAllText(file), pattern, RegexOptions.Singleline))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>The name of the view model that a screen view is expected to receive.</summary>
    /// <remarks>
    /// The name of a view ends in <c>View</c> and the name of its view model
    /// ends in <c>ViewModel</c>: <c>ReceptionView</c> receives
    /// <c>ReceptionViewModel</c>.
    /// </remarks>
    public static string ViewModelOf(string viewTypeName) =>
        viewTypeName.EndsWith("View", StringComparison.Ordinal)
            ? viewTypeName[..^"View".Length] + "ViewModel"
            : viewTypeName + "ViewModel";

    private static string FindRoot()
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
            $"The repository root was not found from '{AppContext.BaseDirectory}'.");
    }
}
