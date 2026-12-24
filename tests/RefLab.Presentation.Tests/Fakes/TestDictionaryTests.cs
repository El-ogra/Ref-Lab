using System.Xml.Linq;

namespace RefLab.Presentation.Tests.Fakes;

/// <summary>
/// The reader of the interface dictionaries, and what it guarantees about
/// them.
/// </summary>
public sealed class TestDictionaryTests
{
    [Fact]
    public void Every_message_of_the_english_dictionary_resolves()
    {
        TestDictionary.Register();

        var keys = TestDictionary.Keys();

        Assert.NotEmpty(keys);

        Assert.All(keys, key =>
        {
            var text = RefLab.Presentation.Common.UiText.Resolve(key);

            Assert.NotEqual(key, text);
            Assert.False(string.IsNullOrWhiteSpace(text));
        });
    }

    /// <summary>
    /// The theme of the interface carries no message, so a reader that does
    /// not read it resolves every message the running application resolves.
    /// </summary>
    [Fact]
    public void The_theme_of_the_interface_carries_no_message()
    {
        var theme = Path.Combine(
            RepositoryRoot(),
            "src",
            "RefLab.Presentation",
            "Resources",
            "Themes",
            "Light.xaml");

        Assert.True(File.Exists(theme));

        var document = XDocument.Load(theme);

        var keys = (document.Root?.Elements() ?? Enumerable.Empty<XElement>())
            .Select(element => element
                .Attribute(XNamespace.Get("http://schemas.microsoft.com/winfx/2006/xaml") + "Key")
                ?.Value)
            .Where(key => key is not null)
            .ToArray();

        Assert.NotEmpty(keys);
        Assert.DoesNotContain(keys, key => key!.StartsWith("Msg.", StringComparison.Ordinal));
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
