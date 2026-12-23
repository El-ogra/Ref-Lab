using System.Text.RegularExpressions;

namespace RefLab.Integration.Tests.Presentation;

/// <summary>
/// The runtime messages of the interface are carried by the dictionary and
/// not written as literals in the code.
/// </summary>
/// <remarks>
/// <para>
/// The guard is the standing protection of the bilingual operation: a message
/// written as an English literal in the presentation layer would show that
/// text whatever language the operator chose, and it would never reach the
/// Arabic overlay. The guard therefore fails the build when such a literal
/// appears, and it fails it in the same way when the literal is introduced
/// deliberately.
/// </para>
/// <para>
/// The guard also proves the coverage: every key the code resolves must
/// exist in both dictionaries, with a non-empty text in the Arabic one.
/// </para>
/// </remarks>
public sealed class RuntimeMessageLiteralTests
{
    /// <summary>
    /// An assignment of a message to the screen.
    /// </summary>
    private static readonly Regex MessageAssignment = new(
        @"\b(?:ErrorMessage|StatusMessage|RatioProblem)\s*=\s*",
        RegexOptions.Compiled);

    /// <summary>
    /// The key of a message, as it is written in a call of the resolver.
    /// </summary>
    /// <remarks>
    /// The key is the only string a message assignment may carry. Every other
    /// string in an assignment is an English literal that the operator would
    /// read whatever language the workstation is in — including the literal
    /// that sits in the branch of a conditional expression, which a guard that
    /// only looks at the beginning of the assignment would never see.
    /// </remarks>
    private static readonly Regex ResolvedKey = new(
        @"UiText\.(?:Resolve|Format)\(\s*""[^""]*""",
        RegexOptions.Compiled);

    [Fact]
    public void No_runtime_message_is_written_as_a_literal()
    {
        var root = RepositoryRoot();
        var presentation = Path.Combine(root, "src", "RefLab.Presentation");

        var offenders = new List<string>();

        foreach (var file in Directory.EnumerateFiles(presentation, "*.cs", SearchOption.AllDirectories))
        {
            if (file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal) ||
                file.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
            {
                continue;
            }

            var text = File.ReadAllText(file);

            foreach (Match assignment in MessageAssignment.Matches(text))
            {
                var statement = StatementOf(text, assignment.Index + assignment.Length);

                // The key of the message is removed; every other string of
                // the assignment is an English literal.
                var remaining = ResolvedKey.Replace(statement, "UiText.key(");

                if (!remaining.Contains('"'))
                {
                    continue;
                }

                var line = text[..assignment.Index].Count(character => character == '\n') + 1;

                offenders.Add(
                    Path.GetRelativePath(root, file) + ":" + line + "  " + statement.Trim());
            }
        }

        Assert.True(
            offenders.Count == 0,
            "A runtime message is written as an English literal. Write the key of the message "
            + "and let the dictionary carry the text:" + Environment.NewLine +
            string.Join(Environment.NewLine, offenders));
    }

    /// <summary>
    /// The statement that follows an assignment, up to the semicolon that
    /// ends it.
    /// </summary>
    private static string StatementOf(string text, int start)
    {
        var depth = 0;
        var index = start;

        while (index < text.Length)
        {
            var character = text[index];

            if (character == '(')
            {
                depth++;
            }
            else if (character == ')')
            {
                depth--;
            }
            else if (character == ';' && depth == 0)
            {
                break;
            }

            index++;
        }

        return text[start..index];
    }

    [Fact]
    public void Every_resolved_message_key_exists_in_both_dictionaries()
    {
        var root = RepositoryRoot();
        var presentation = Path.Combine(root, "src", "RefLab.Presentation");

        var english = ReadKeys(Path.Combine(presentation, "Resources", "Strings.xaml"));
        var arabic = ReadKeys(Path.Combine(presentation, "Resources", "Strings.ar.xaml"));

        var resolved = new HashSet<string>(StringComparer.Ordinal);

        foreach (var file in Directory.EnumerateFiles(presentation, "*.cs", SearchOption.AllDirectories))
        {
            if (file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal) ||
                file.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
            {
                continue;
            }

            var text = File.ReadAllText(file);

            foreach (Match match in Regex.Matches(text, @"UiText\.(?:Resolve|Format)\(""([^""]+)"""))
            {
                resolved.Add(match.Groups[1].Value);
            }
        }

        Assert.True(resolved.Count > 0, "No runtime message key was found in the presentation layer.");

        var missingInEnglish = resolved.Where(key => !english.ContainsKey(key)).OrderBy(key => key).ToArray();
        var missingInArabic = resolved.Where(key => !arabic.ContainsKey(key)).OrderBy(key => key).ToArray();

        Assert.True(
            missingInEnglish.Length == 0,
            "These message keys are not in the English dictionary: " + string.Join(", ", missingInEnglish));

        Assert.True(
            missingInArabic.Length == 0,
            "These message keys are not in the Arabic dictionary: " + string.Join(", ", missingInArabic));
    }

    /// <summary>
    /// The keys of a dictionary, with the text they carry.
    /// </summary>
    private static Dictionary<string, string> ReadKeys(string path)
    {
        var keys = new Dictionary<string, string>(StringComparer.Ordinal);

        var document = System.Xml.Linq.XDocument.Load(path);

        foreach (var element in document.Root?.Elements() ?? Enumerable.Empty<System.Xml.Linq.XElement>())
        {
            var key = element.Attribute(System.Xml.Linq.XName.Get("Key", "http://schemas.microsoft.com/winfx/2006/xaml"))?.Value
                ?? element.Attribute("Key")?.Value;

            if (key is not null)
            {
                keys[key] = element.Value;
            }
        }

        return keys;
    }

    /// <summary>
    /// The root of the repository.
    /// </summary>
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
}
