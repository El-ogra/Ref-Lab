using System.Windows;
using System.Xml.Linq;

namespace RefLab.Presentation.Tests.Fakes;

/// <summary>
/// Loads the English dictionary of the interface for the tests, so that the
/// runtime messages resolve to the text the operator sees in English.
/// </summary>
/// <remarks>
/// <para>
/// The runtime messages are carried by the resource dictionary under a key
/// per message, and the view models resolve the key through
/// <see cref="RefLab.Presentation.Common.UiText"/>. A test that reads a
/// message therefore needs the dictionary, and the dictionary is a WPF
/// resource of the running application — which a test has no application for.
/// </para>
/// <para>
/// The helper reads the dictionary from the repository instead and registers
/// it with the resolver, so that the assertions of the suite are made against
/// the text the laboratory sees and not against a key.
/// </para>
/// </remarks>
public static class TestDictionary
{
    private static bool _registered;

    /// <summary>
    /// Registers the English dictionary of the interface, once.
    /// </summary>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.Synchronized)]
    public static void Register()
    {
        if (_registered)
        {
            return;
        }

        _registered = true;

        var dictionary = new ResourceDictionary();

        var path = Path.Combine(
            RepositoryRoot(),
            "src",
            "RefLab.Presentation",
            "Resources",
            "Strings.xaml");

        if (!File.Exists(path))
        {
            return;
        }

        var document = XDocument.Load(path);

        foreach (var element in document.Root?.Elements() ?? Enumerable.Empty<XElement>())
        {
            var key = element.Attribute(XNamespace.Get("http://schemas.microsoft.com/winfx/2006/xaml") + "Key")?.Value;

            if (key is null)
            {
                continue;
            }

            dictionary[key] = element.Value;
        }

        RefLab.Presentation.Common.UiText.Use(dictionary);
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
