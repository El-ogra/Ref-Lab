namespace RefLab.Infrastructure.Configuration;

/// <summary>
/// Raised when the configuration of a workstation cannot be used.
/// </summary>
/// <remarks>
/// <para>
/// The exception carries a message the operator can read and act on. The
/// application shows that message and stops, rather than showing the stack
/// trace of an exception the operator cannot do anything with.
/// </para>
/// <para>
/// A message of the interface is a key of the resource dictionaries and not a
/// literal, so that the operator reads it in the language of the workstation.
/// The exception therefore carries an optional key: when it has one, the
/// application resolves it in the language the operator chose, and when it
/// has none, it shows the plain message.
/// </para>
/// </remarks>
public sealed class WorkstationConfigurationException : Exception
{
    /// <summary>Initialises a new exception.</summary>
    /// <param name="message">The message the operator reads.</param>
    public WorkstationConfigurationException(string message)
        : base(message)
    {
    }

    /// <summary>Initialises a new exception with an inner cause.</summary>
    /// <param name="message">The message the operator reads.</param>
    /// <param name="innerException">The cause of the failure.</param>
    public WorkstationConfigurationException(string message, Exception innerException)
        : base(message, innerException)
    {
    }

    /// <summary>Initialises a new exception whose message is a key of the dictionaries.</summary>
    /// <param name="message">The plain message, kept for the log and for the tests.</param>
    /// <param name="resourceKey">The key of the message of the interface.</param>
    /// <param name="arguments">The arguments of the message.</param>
    public WorkstationConfigurationException(
        string message,
        string resourceKey,
        params object?[] arguments)
        : base(message)
    {
        ResourceKey = resourceKey;
        Arguments = arguments;
    }

    /// <summary>
    /// The key of the message of the interface, when the message is one.
    /// </summary>
    public string? ResourceKey { get; }

    /// <summary>
    /// The arguments of the message of the interface.
    /// </summary>
    public IReadOnlyList<object?> Arguments { get; } = Array.Empty<object?>();
}
