using RefLab.Application.Abstractions;

namespace RefLab.Application.Security;

/// <summary>
/// The internal-access gate, held in the process.
/// </summary>
/// <remarks>
/// The laboratory is a single-workstation desktop application, so the gate
/// is held in the process rather than in the database. The Infrastructure
/// layer replaces this implementation with the session itself, so that the
/// verification is cleared when the session ends.
/// </remarks>
public sealed class InMemoryInternalAccessGate : IInternalAccessGate
{
    private bool _isVerified;

    /// <inheritdoc />
    public bool IsVerified => _isVerified;

    /// <inheritdoc />
    public void Verify() => _isVerified = true;

    /// <inheritdoc />
    public void Clear() => _isVerified = false;
}
