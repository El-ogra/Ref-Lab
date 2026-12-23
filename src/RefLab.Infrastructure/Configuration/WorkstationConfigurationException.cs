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
}
