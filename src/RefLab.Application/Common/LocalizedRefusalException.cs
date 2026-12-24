namespace RefLab.Application.Common;

/// <summary>
/// A refusal whose text the interface shows in the language of the workstation.
/// </summary>
/// <remarks>
/// <para>
/// A refusal the operator has to act on — a request that cannot be carried
/// out until the laboratory records something — is written once in the
/// resource dictionary of the interface, in English and in Arabic. The
/// Application layer cannot read the dictionary of the presentation layer, so
/// it names the message and lets the interface show it in the language the
/// operator chose.
/// </para>
/// </remarks>
public sealed class LocalizedRefusalException : ApplicationException
{
    /// <summary>Initialises a new exception.</summary>
    /// <param name="resourceKey">The key of the message in the resource dictionary.</param>
    /// <param name="arguments">The arguments of the message.</param>
    public LocalizedRefusalException(string resourceKey, params object?[] arguments)
        : base(resourceKey)
    {
        ResourceKey = resourceKey;
        Arguments = arguments;
    }

    /// <summary>The key of the message in the resource dictionary of the interface.</summary>
    public string ResourceKey { get; }

    /// <summary>The arguments of the message.</summary>
    public IReadOnlyList<object?> Arguments { get; }
}
