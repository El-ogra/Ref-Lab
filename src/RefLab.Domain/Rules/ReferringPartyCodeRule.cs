using RefLab.Domain.Exceptions;

namespace RefLab.Domain.Rules;

/// <summary>
/// The rules that govern the code of a party on the party register.
/// </summary>
/// <remarks>
/// <para>
/// The party code is the short handle the laboratory uses for a party on the
/// order, on the payment and on the receipt. It must therefore be unique
/// across the register, and it must be short enough to be typed at the cash
/// desk.
/// </para>
/// <para>
/// The rule lives in the domain, so that the screen, the use cases and any
/// future import path all refuse the same duplicate code.
/// </para>
/// </remarks>
public static class ReferringPartyCodeRule
{
    /// <summary>The prefix of a generated party code.</summary>
    public const string CodePrefix = "P";

    /// <summary>The number of digits of the sequence of a generated code.</summary>
    public const int SequenceDigits = 3;

    /// <summary>
    /// Generates the next free party code.
    /// </summary>
    /// <param name="existingCodes">
    /// The codes already on the register. The generated code does not repeat
    /// any of them.
    /// </param>
    /// <returns>The generated code.</returns>
    public static string NextCode(IEnumerable<string> existingCodes)
    {
        ArgumentNullException.ThrowIfNull(existingCodes);

        var highest = 0;

        foreach (var code in existingCodes)
        {
            if (string.IsNullOrWhiteSpace(code))
            {
                continue;
            }

            var trimmed = code.Trim();

            if (!trimmed.StartsWith(CodePrefix, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var sequence = trimmed[CodePrefix.Length..];

            if (!int.TryParse(sequence, out var value) || value <= 0)
            {
                continue;
            }

            if (value > highest)
            {
                highest = value;
            }
        }

        return CodePrefix + (highest + 1).ToString(System.Globalization.CultureInfo.InvariantCulture)
            .PadLeft(SequenceDigits, '0');
    }

    /// <summary>
    /// Refuses a party code that is already on the register.
    /// </summary>
    /// <param name="code">The code being taken.</param>
    /// <param name="existingCodes">
    /// The codes already on the register, without the code of the party that
    /// is being amended.
    /// </param>
    /// <exception cref="InvalidPaymentException">
    /// The code is empty or is already on the register.
    /// </exception>
    public static void EnsureUnique(string code, IEnumerable<string> existingCodes)
    {
        ArgumentNullException.ThrowIfNull(existingCodes);

        if (string.IsNullOrWhiteSpace(code))
        {
            throw new InvalidPaymentException("A referring party must have a code.");
        }

        var candidate = code.Trim();

        var taken = existingCodes.Any(existing =>
            !string.IsNullOrWhiteSpace(existing) &&
            string.Equals(existing.Trim(), candidate, StringComparison.OrdinalIgnoreCase));

        if (taken)
        {
            throw new InvalidPaymentException(
                $"The party code '{candidate}' is already on the register.");
        }
    }
}
