using System.Globalization;
using System.Windows;

namespace RefLab.Presentation.Common;

/// <summary>
/// Resolves the runtime messages of the application in the language of the
/// workstation.
/// </summary>
/// <remarks>
/// <para>
/// A runtime message — a validation refusal, a status confirmation, the
/// explanation of an operation that could not be completed — is not a
/// literal in the code any more: it is a key in the resource dictionary,
/// and this class turns the key into the text of the language the operator
/// chose. The Arabic overlay carries the same keys, so the message follows
/// the language of the interface.
/// </para>
/// <para>
/// The dictionary the texts are read from is the one of the running
/// application, and the language service merges the Arabic overlay into it
/// while the interface is shown in Arabic. The resolution therefore follows
/// the language without any further notification.
/// </para>
/// </remarks>
public static class UiText
{
    private static ResourceDictionary? _resources;

    private static IReadOnlyDictionary<string, string>? _messages;

    /// <summary>
    /// Uses the resource dictionary the runtime messages are read from.
    /// </summary>
    /// <param name="resources">
    /// The dictionary of the running application. The application registers
    /// it once, at start-up.
    /// </param>
    public static void Use(ResourceDictionary? resources) => _resources = resources;

    /// <summary>
    /// Uses a plain map of the runtime messages.
    /// </summary>
    /// <param name="messages">
    /// The messages of the laboratory, by their key.
    /// </param>
    /// <remarks>
    /// <para>
    /// The running application resolves its messages from the resource
    /// dictionary of WPF, which is a live object bound to the thread that
    /// owns the application. A reader that has no application — the test
    /// reader of the interface dictionaries — resolves the same messages from
    /// a plain map instead, so that it creates no WPF object at all and needs
    /// no single-threaded apartment of its own.
    /// </para>
    /// <para>
    /// The two forms are the same contract: a key that is not carried is
    /// visible as the key itself, and a value that is carried is the text the
    /// operator reads.
    /// </para>
    /// </remarks>
    public static void Use(IReadOnlyDictionary<string, string>? messages) => _messages = messages;

    /// <summary>
    /// The text of a message in the language of the workstation.
    /// </summary>
    /// <param name="key">The key of the message.</param>
    /// <returns>
    /// The text of the message, or the key itself when the dictionary does
    /// not carry it — a missing message is visible rather than silent.
    /// </returns>
    public static string Resolve(string key)
    {
        if (string.IsNullOrEmpty(key))
        {
            return string.Empty;
        }

        if (_messages is not null && _messages.TryGetValue(key, out var message))
        {
            return message;
        }

        if (_resources is not null && _resources.Contains(key))
        {
            if (_resources[key] is string text)
            {
                return text;
            }
        }

        return key;
    }

    /// <summary>
    /// The text of a message with its arguments, in the language of the
    /// workstation.
    /// </summary>
    /// <param name="key">The key of the message.</param>
    /// <param name="arguments">The arguments of the message.</param>
    /// <returns>
    /// The formatted text of the message. A message whose arguments do not
    /// fit its placeholders is returned unformatted rather than throwing: a
    /// message is never the reason an operation fails.
    /// </returns>
    public static string Format(string key, params object?[] arguments)
    {
        var template = Resolve(key);

        try
        {
            return string.Format(CultureInfo.CurrentCulture, template, arguments);
        }
        catch (FormatException)
        {
            return template;
        }
    }
}
