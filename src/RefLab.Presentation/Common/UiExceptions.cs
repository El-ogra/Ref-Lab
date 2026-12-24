using RefLab.Application.Common;

namespace RefLab.Presentation.Common;

/// <summary>
/// Raised when the Application layer rejected a request and carries the
/// individual validation failures.
/// </summary>
public sealed class UiValidationException : Exception
{
    /// <summary>Initialises a new instance.</summary>
    public UiValidationException(IReadOnlyList<string> errors)
        : base("The request is not valid.")
    {
        Errors = errors;
    }

    /// <summary>The individual validation failures.</summary>
    public IReadOnlyList<string> Errors { get; }
}

/// <summary>
/// Raised when the Application layer refused an operation with a message the
/// interface shows in the language of the workstation.
/// </summary>
public sealed class UiLocalizedException : Exception
{
    /// <summary>Initialises a new instance.</summary>
    public UiLocalizedException(string resourceKey, IReadOnlyList<object?> arguments)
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

/// <summary>
/// Raised when an operation failed for an operator-visible reason.
/// </summary>
public sealed class UiOperationException : Exception
{
    /// <summary>Initialises a new instance.</summary>
    public UiOperationException(string message)
        : base(message)
    {
    }

    /// <summary>Initialises a new instance with an inner cause.</summary>
    public UiOperationException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
