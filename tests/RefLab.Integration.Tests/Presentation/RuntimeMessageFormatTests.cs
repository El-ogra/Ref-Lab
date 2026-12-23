using System.Text.RegularExpressions;

namespace RefLab.Integration.Tests.Presentation;

/// <summary>
/// The format of the runtime messages.
/// </summary>
/// <remarks>
/// <para>
/// A message that carries a value is written with a placeholder, and the
/// placeholder is positional: the formatter of the framework takes the values
/// in the order they are given and names them by their position. A template
/// that named its placeholder after the expression it was written from would
/// not be formatted at all — the formatter would refuse it and the operator
/// would see an exception instead of a message.
/// </para>
/// <para>
/// The guard below holds that rule in both dictionaries, and it holds the two
/// dictionaries to the same number of placeholders, so that a value is
/// never shown in the Arabic interface where the English interface shows
/// none.
/// </para>
/// </remarks>
public sealed class RuntimeMessageFormatTests
{
    private static readonly Regex Placeholder = new(
        @"\{(?<index>\d+)(?<format>:[^{}]+)?\}",
        RegexOptions.Compiled);

    private static readonly Regex NamedPlaceholder = new(
        @"\{(?<name>[^{}:\d][^{}:]*)\}",
        RegexOptions.Compiled);

    [Fact]
    public void Every_message_placeholder_is_positional()
    {
        foreach (var dictionary in Dictionaries())
        {
            foreach (var (key, text) in Messages(dictionary))
            {
                foreach (Match match in NamedPlaceholder.Matches(text))
                {
                    Assert.Fail(
                        $"The message '{key}' of '{dictionary}' names its placeholder "
                        + $"'{{{match.Groups["name"].Value}}}'. A placeholder is positional: "
                        + "it is written as {0}, {1} and so on.");
                }
            }
        }
    }

    [Fact]
    public void The_placeholders_of_a_message_run_in_order()
    {
        foreach (var dictionary in Dictionaries())
        {
            foreach (var (key, text) in Messages(dictionary))
            {
                var indexes = Placeholder.Matches(text)
                    .Select(match => int.Parse(match.Groups["index"].Value, System.Globalization.CultureInfo.InvariantCulture))
                    .ToArray();

                for (var index = 0; index < indexes.Length; index++)
                {
                    Assert.Equal(index, indexes[index]);
                }
            }
        }
    }

    [Fact]
    public void The_two_dictionaries_carry_the_same_number_of_placeholders()
    {
        var english = Messages(EnglishDictionary());
        var arabic = Messages(ArabicDictionary());

        foreach (var (key, text) in english)
        {
            if (!arabic.TryGetValue(key, out var arabicText))
            {
                continue;
            }

            Assert.Equal(
                Placeholder.Matches(text).Count,
                Placeholder.Matches(arabicText).Count);
        }
    }

    private static string EnglishDictionary() => Path.Combine(
        RepositoryRoot(), "src", "RefLab.Presentation", "Resources", "Strings.xaml");

    private static string ArabicDictionary() => Path.Combine(
        RepositoryRoot(), "src", "RefLab.Presentation", "Resources", "Strings.ar.xaml");

    private static IEnumerable<string> Dictionaries()
    {
        yield return EnglishDictionary();
        yield return ArabicDictionary();
    }

    private static Dictionary<string, string> Messages(string path)
    {
        var messages = new Dictionary<string, string>(StringComparer.Ordinal);

        var document = System.Xml.Linq.XDocument.Load(path);

        foreach (var element in document.Root?.Elements() ?? Enumerable.Empty<System.Xml.Linq.XElement>())
        {
            var key = element.Attribute(
                System.Xml.Linq.XName.Get("Key", "http://schemas.microsoft.com/winfx/2006/xaml"))?.Value;

            if (key is null || !key.StartsWith("Msg.", StringComparison.Ordinal))
            {
                continue;
            }

            messages[key] = element.Value;
        }

        return messages;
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
}
