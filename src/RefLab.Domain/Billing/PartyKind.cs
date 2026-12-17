using RefLab.Domain.Exceptions;

namespace RefLab.Domain.Billing;

/// <summary>
/// The kind of a party on the laboratory's party register.
/// </summary>
/// <remarks>
/// <para>
/// The reference laboratory kept one register for every party the laboratory
/// deals with and told the three kinds apart by a discriminator: an external
/// party that sends work to the laboratory, a laboratory the laboratory
/// itself refers work to, and an individual physician.
/// </para>
/// <para>
/// The discriminator is a property of the party rather than a property of the
/// price list, so that the register can hold all three kinds and the
/// laboratory can tell them apart on the screen and in the reports. It
/// defaults to <see cref="ExternalParty"/>, which is the kind that the
/// existing rows of the register carry.
/// </para>
/// </remarks>
public enum PartyKind
{
    /// <summary>
    /// An external party that sends work to the laboratory — a clinic, a
    /// hospital or an agency.
    /// </summary>
    ExternalParty = 1,

    /// <summary>
    /// A laboratory that the laboratory refers work to.
    /// </summary>
    Laboratory = 2,

    /// <summary>
    /// An individual physician who sends work to the laboratory.
    /// </summary>
    Physician = 3,
}

/// <summary>
/// The rules that govern the party register.
/// </summary>
public static class PartyKindRule
{
    /// <summary>
    /// Whether the kind is one the product knows.
    /// </summary>
    /// <param name="kind">The kind to test.</param>
    public static bool IsKnown(PartyKind kind) =>
        kind is PartyKind.ExternalParty or PartyKind.Laboratory or PartyKind.Physician;

    /// <summary>
    /// Refuses a kind the product does not know.
    /// </summary>
    /// <exception cref="InvalidPaymentException">The kind is not one the product knows.</exception>
    public static void EnsureKnown(PartyKind kind)
    {
        if (!IsKnown(kind))
        {
            throw new InvalidPaymentException("The kind of the party is not one the product knows.");
        }
    }
}
