namespace RefLab.Application.Abstractions;

/// <summary>
/// Hashes and verifies operator passwords.
/// </summary>
/// <remarks>
/// The algorithm is an infrastructure concern and is deliberately not referenced
/// from the Domain layer. The Domain layer owns the <em>policy</em>;
/// this abstraction owns the <em>implementation</em>.
/// </remarks>
public interface IPasswordHasher
{
    /// <summary>Produces a storable hash for the given clear-text password.</summary>
    string Hash(string password);

    /// <summary>Verifies a clear-text password against a stored hash.</summary>
    bool Verify(string password, string hash);

    /// <summary>
    /// Performs a verification against a dummy value, at the same cost as a
    /// real verification, and reports whether the password matched.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The sign-in path calls this when the operator does not exist, so that
    /// the refusal of an unknown operator takes the same time as the refusal
    /// of a wrong password. Without it the time the refusal takes would tell
    /// the caller which operator names exist.
    /// </para>
    /// <para>
    /// The result is always <see langword="false"/>: the value that is
    /// verified against is a dummy, and no password can match it.
    /// </para>
    /// </remarks>
    bool VerifyDummy(string password);
}
