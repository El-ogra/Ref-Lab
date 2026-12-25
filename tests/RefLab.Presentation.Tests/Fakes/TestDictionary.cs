using System.Xml.Linq;

namespace RefLab.Presentation.Tests.Fakes;

/// <summary>
/// Loads the dictionaries of the interface for the tests, so that the
/// runtime messages resolve to the text the operator sees.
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
/// The helper reads the dictionaries from the repository and registers them
/// with the resolver, so that the assertions of the suite are made against
/// the text the laboratory sees and not against a key.
/// </para>
/// <para>
/// <b>The reader resolves what the running application resolves.</b> The
/// application merges the base dictionary, and the language service merges the
/// Arabic overlay over it while the interface is shown in Arabic; the reader
/// does the same, and the overlay shadows the base exactly as it shadows it
/// at runtime. The theme of the interface is not read: it carries the colours
/// and the brushes of the window and no message at all, and
/// <c>TestDictionaryTests</c> proves that it carries none.
/// </para>
/// <para>
/// <b>The reader creates no WPF object.</b> It reads the XAML as text and
/// registers a plain map, so it needs no single-threaded apartment and leaves
/// no dispatcher behind. A test that has to touch a WPF element still creates
/// it on a thread of its own.
/// </para>
/// </remarks>
public static class TestDictionary
{
    private static bool _englishRegistered;

    private static bool _arabicRegistered;

    /// <summary>
    /// Registers the dictionaries of the English interface, once.
    /// </summary>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.Synchronized)]    public static void Register()
    {
        if (!_englishRegistered)
        {
            _englishRegistered = true;
        }

        // The English dictionary is installed every time it is asked for, so
        // that a class which has installed the Arabic overlay does not decide
        // the language of the messages of the classes that follow it.
        RefLab.Presentation.Common.UiText.Use(Read(arabic: false));
    }

    /// <summary>
    /// Registers the dictionaries as the Arabic interface resolves them, once.
    /// </summary>
    /// <remarks>
    /// The Arabic overlay is merged over the base dictionary, so a key the
    /// overlay carries reads the Arabic text and a key it does not carry reads
    /// the English one — the merge of the running application.
    /// </remarks>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.Synchronized)]    public static void RegisterWithArabicOverlay()
    {
        if (!_arabicRegistered)
        {
            _arabicRegistered = true;
        }

        // The Arabic overlay is installed every time it is asked for, for the
        // same reason.
        RefLab.Presentation.Common.UiText.Use(Read(arabic: true));
    }

    /// <summary>
    /// The keys the two dictionaries carry, for the tests that check them.
    /// </summary>
    /// <returns>The key of every message of the base dictionary.</returns>
    public static IReadOnlyCollection<string> Keys() => Read(arabic: false).Keys.ToArray();

    private static IReadOnlyDictionary<string, string> Read(bool arabic)
    {
        var messages = new Dictionary<string, string>(StringComparer.Ordinal);

        foreach (var entry in EntriesOf(Path.Combine("Resources", "Strings.xaml")))
        {
            messages[entry.Key] = entry.Value;
        }

        if (arabic)
        {
            // The overlay is merged over the base dictionary, exactly as the
            // language service merges it over the running application.
            foreach (var entry in EntriesOf(Path.Combine("Resources", "Strings.ar.xaml")))
            {
                messages[entry.Key] = entry.Value;
            }
        }

        return messages;
    }

    private static IReadOnlyList<(string Key, string Value)> EntriesOf(string relativePath)
    {
        var path = Path.Combine(
            RepositoryRoot(),
            "src",
            "RefLab.Presentation",
            relativePath);

        if (!File.Exists(path))
        {
            return Array.Empty<(string, string)>();
        }

        var document = XDocument.Load(path);

        var entries = new List<(string, string)>();

        foreach (var element in document.Root?.Elements() ?? Enumerable.Empty<XElement>())
        {
            var key = element.Attribute(XNamespace.Get("http://schemas.microsoft.com/winfx/2006/xaml") + "Key")?.Value;

            if (key is null)
            {
                continue;
            }

            entries.Add((key, element.Value));
        }

        return entries;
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
