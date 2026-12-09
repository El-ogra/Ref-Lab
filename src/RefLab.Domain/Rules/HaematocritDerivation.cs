using RefLab.Domain.Exceptions;

namespace RefLab.Domain.Rules;

/// <summary>
/// The two derivations of a haematocrit, and the reasons a derivation is not
/// available.
/// </summary>
/// <remarks>
/// <para>
/// The haematocrit is derived from the red cell count and the mean
/// corpuscular volume, or from the haemoglobin and a multiplier the laboratory
/// configured. Neither derivation is available on its own: the first needs
/// both measurements and the second needs a multiplier that was approved for
/// the method in use.
/// </para>
/// </remarks>
public static class HaematocritDerivation
{
    /// <summary>
    /// Derives the haematocrit from the red cell count and the mean corpuscular
    /// volume.
    /// </summary>
    /// <param name="redCellCount">The red cell count.</param>
    /// <param name="meanCorpuscularVolume">The mean corpuscular volume.</param>
    /// <returns>The haematocrit.</returns>
    /// <exception cref="InvalidClinicalDerivationException">
    /// One of the two measurements is missing or is not a positive number.
    /// </exception>
    public static decimal FromRedCells(decimal redCellCount, decimal meanCorpuscularVolume)
    {
        if (redCellCount <= 0m)
        {
            throw new InvalidClinicalDerivationException("The red cell count must be a positive number.");
        }

        if (meanCorpuscularVolume <= 0m)
        {
            throw new InvalidClinicalDerivationException("The mean corpuscular volume must be a positive number.");
        }

        return Math.Round(redCellCount * meanCorpuscularVolume / 10m, 2, MidpointRounding.AwayFromZero);
    }

    /// <summary>
    /// Derives the haematocrit from the haemoglobin and the multiplier the
    /// laboratory configured.
    /// </summary>
    /// <param name="haemoglobin">The haemoglobin.</param>
    /// <param name="multiplier">The multiplier.</param>
    /// <returns>The haematocrit.</returns>
    /// <exception cref="InvalidClinicalDerivationException">
    /// One of the two values is not a positive number.
    /// </exception>
    public static decimal FromHaemoglobin(decimal haemoglobin, decimal multiplier)
    {
        if (haemoglobin <= 0m)
        {
            throw new InvalidClinicalDerivationException("The haemoglobin must be a positive number.");
        }

        if (multiplier <= 0m)
        {
            throw new InvalidClinicalDerivationException("The multiplier must be a positive number.");
        }

        return Math.Round(haemoglobin * multiplier, 2, MidpointRounding.AwayFromZero);
    }
}
