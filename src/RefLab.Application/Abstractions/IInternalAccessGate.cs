namespace RefLab.Application.Abstractions;

/// <summary>
/// The internal-access gate of the laboratory: the second lock on the windows
/// the reference system protects with its internal password.
/// </summary>
/// <remarks>
/// <para>
/// The gate is held in the process, like the session of the operator. It is
/// verified once and it is cleared when the session ends.
/// </para>
/// </remarks>
public interface IInternalAccessGate
{
    /// <summary>Whether the internal access has been verified in this session.</summary>
    bool IsVerified { get; }

    /// <summary>Records that the internal access has been verified.</summary>
    void Verify();

    /// <summary>Clears the verification of the internal access.</summary>
    void Clear();
}
