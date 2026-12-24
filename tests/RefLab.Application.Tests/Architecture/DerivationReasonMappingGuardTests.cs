using System.Text.RegularExpressions;

namespace RefLab.Application.Tests.Architecture;

/// <summary>
/// Guards that every reason the laboratory can show to the operator is
/// localised.
/// </summary>
/// <remarks>
/// <para>
/// The reasons that a derivation refuses with are produced by the domain and
/// the application, and they reach the operator through the presentation
/// layer. A reason that the presentation layer does not know is returned
/// unchanged, and it therefore reaches the Arabic interface in English —
/// silently, because nothing fails.
/// </para>
/// <para>
/// The guard below makes that silence loud: a reason that carries a sentence
/// and that the presentation layer does not know has to be registered here,
/// with the reason it is not a message of the interface. A new reason
/// therefore fails the build until it is either localised or classified.
/// </para>
/// <para>
/// The second guard checks the other end of the chain: every key the
/// derivation mapper resolves has to exist in both dictionaries, so that a
/// message is never a key the operator reads.
/// </para>
/// </remarks>
public sealed class DerivationReasonMappingGuardTests
{
    /// <summary>
    /// The constants that carry a sentence and that the presentation layer
    /// does not localise, with the reason of each.
    /// </summary>
    private static readonly IReadOnlyDictionary<string, string> ClinicalOrReportContent =
        new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["ArabicReportTitle"] =
                "The Arabic title of the printed report. It is the title of a clinical document and it is deliberately in Arabic.",
            ["DerivedEntryComment"] =
                "The comment written into the record of a derived result. It is the content of the laboratory's own record.",
            ["PreviousResultSectionName"] =
                "The heading of the previous-result section of the printed report. It is the content of a clinical document.",
            ["SampleOutsideLabComment"] =
                "The comment printed beside a result whose specimen was taken outside the laboratory. It is the content of a clinical document.",
            ["FailureMessage"] =
                "The refusal of a sign-in. It is carried by the key Msg.SignInFailed of the dictionaries since Phase 8, and the constant is the application's own copy of the same sentence.",
            ["InternationalSensitivityIndex"] =
                "The internal name of a derived quantity. It is an identifier and never a message of the interface.",
        };

    /// <summary>
    /// Every reason the domain and the application can show is localised, or
    /// it is classified here.
    /// </summary>
    [Fact]
    public void Every_reason_the_laboratory_can_show_is_localised_or_classified()
    {
        var presentation = PresentationSources()
            .Select(file => RemoveComments(File.ReadAllText(file)))
            .ToArray();

        var unclassified = new List<string>();

        foreach (var constant in MessageConstants())
        {
            var localised = presentation.Any(
                source => Regex.IsMatch(source, @"\b" + Regex.Escape(constant.Name) + @"\b"));

            if (localised)
            {
                continue;
            }

            if (ClinicalOrReportContent.ContainsKey(constant.Name))
            {
                continue;
            }

            unclassified.Add(constant.Name + " (" + constant.File + ")");
        }

        Assert.Empty(unclassified);
    }

    /// <summary>
    /// The classifications the guard carries are themselves real.
    /// </summary>
    [Fact]
    public void Every_classified_constant_exists()
    {
        var names = MessageConstants().Select(constant => constant.Name).ToHashSet(StringComparer.Ordinal);

        foreach (var classified in ClinicalOrReportContent.Keys)
        {
            Assert.True(names.Contains(classified), "The classified constant " + classified + " does not exist.");
        }
    }

    /// <summary>
    /// Every message the derivation mapper resolves exists in both
    /// dictionaries.
    /// </summary>
    [Fact]
    public void Every_message_the_derivation_mapper_resolves_exists_in_both_dictionaries()
    {
        var mapper = File.ReadAllText(
            Path.Combine(RepositoryRoot, "src", "RefLab.Presentation", "Common", "DerivationProblemText.cs"));

        var keys = Regex.Matches(mapper, @"UiText\.(Resolve|Format)\(\s*""(?<key>[^""]+)""")
            .Select(match => match.Groups["key"].Value)
            .Distinct(StringComparer.Ordinal)
            .ToArray();

        Assert.NotEmpty(keys);

        var english = DictionaryEntries(Path.Combine("Resources", "Strings.xaml"));
        var arabic = DictionaryEntries(Path.Combine("Resources", "Strings.ar.xaml"));

        foreach (var key in keys)
        {
            Assert.True(english.ContainsKey(key), "The message " + key + " is missing from the English dictionary.");
            Assert.True(arabic.ContainsKey(key), "The message " + key + " is missing from the Arabic dictionary.");
            Assert.False(string.IsNullOrWhiteSpace(english[key]), "The message " + key + " is empty in English.");
            Assert.False(string.IsNullOrWhiteSpace(arabic[key]), "The message " + key + " is empty in Arabic.");
        }
    }

    private static IReadOnlyDictionary<string, string> DictionaryEntries(string relativePath)
    {
        var path = Path.Combine(RepositoryRoot, "src", "RefLab.Presentation", relativePath);

        var document = System.Xml.Linq.XDocument.Load(path);

        var entries = new Dictionary<string, string>(StringComparer.Ordinal);

        foreach (var element in document.Root?.Elements() ?? Enumerable.Empty<System.Xml.Linq.XElement>())
        {
            var key = element
                .Attribute(System.Xml.Linq.XNamespace.Get("http://schemas.microsoft.com/winfx/2006/xaml") + "Key")
                ?.Value;

            if (key is not null)
            {
                entries[key] = element.Value;
            }
        }

        return entries;
    }

    private static IEnumerable<(string Name, string File)> MessageConstants()
    {
        var declaration = new Regex(
            @"public const string (\w+)\s*=\s*(?<value>.*?);",
            RegexOptions.Singleline | RegexOptions.Compiled);

        var literal = new Regex(@"""((?:[^""\\]|\\.)*)""", RegexOptions.Compiled);

        foreach (var file in DomainAndApplicationSources())
        {
            var text = File.ReadAllText(file);

            foreach (Match match in declaration.Matches(text))
            {
                var value = string.Concat(
                    literal.Matches(match.Groups["value"].Value).Select(part => part.Groups[1].Value));

                if (!value.Contains(' '))
                {
                    // A constant that carries no word is an identifier, not a
                    // sentence an operator could read.
                    continue;
                }

                yield return (match.Groups[1].Value, Path.GetFileName(file));
            }
        }
    }

    private static IEnumerable<string> DomainAndApplicationSources() =>
        Directory.EnumerateFiles(Path.Combine(RepositoryRoot, "src"), "*.cs", SearchOption.AllDirectories)
            .Where(path => path.Contains(Path.DirectorySeparatorChar + "RefLab.Domain" + Path.DirectorySeparatorChar, StringComparison.Ordinal)
                         || path.Contains(Path.DirectorySeparatorChar + "RefLab.Application" + Path.DirectorySeparatorChar, StringComparison.Ordinal))
            .Where(path => !path.Contains(Path.DirectorySeparatorChar + "obj" + Path.DirectorySeparatorChar, StringComparison.Ordinal))
            .Where(path => !path.Contains(Path.DirectorySeparatorChar + "bin" + Path.DirectorySeparatorChar, StringComparison.Ordinal));

    private static IEnumerable<string> PresentationSources() =>
        Directory.EnumerateFiles(
                Path.Combine(RepositoryRoot, "src", "RefLab.Presentation"),
                "*.cs",
                SearchOption.AllDirectories)
            .Where(path => !path.Contains(Path.DirectorySeparatorChar + "obj" + Path.DirectorySeparatorChar, StringComparison.Ordinal))
            .Where(path => !path.Contains(Path.DirectorySeparatorChar + "bin" + Path.DirectorySeparatorChar, StringComparison.Ordinal));

    private static string RemoveComments(string source) =>
        Regex.Replace(
            Regex.Replace(source, @"/\*.*?\*/", string.Empty, RegexOptions.Singleline),
            @"//.*$",
            string.Empty,
            RegexOptions.Multiline);

    /// <summary>The root of the repository, found by walking up to the solution file.</summary>
    private static string RepositoryRoot { get; } = FindRepositoryRoot();

    private static string FindRepositoryRoot()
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
            "The repository root could not be found from '" + AppContext.BaseDirectory + "'.");
    }
}
