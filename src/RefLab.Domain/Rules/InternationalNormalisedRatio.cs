using RefLab.Domain.Exceptions;

namespace RefLab.Domain.Rules;

/// <summary>
/// The international normalised ratio of a prothrombin time.
/// </summary>
/// <remarks>
/// <para>
/// The standard equation of the international normalised ratio:
/// <c>INR = (Patient PT / MNPT) ^ ISI</c>. The mean normal prothrombin time
/// and the sensitivity index are the calibration of the laboratory's own
/// thromboplastin lot on its own measurement system, and they are supplied by
/// the laboratory; this rule never assumes them.
/// </para>
/// </remarks>
public static class InternationalNormalisedRatio
{
    /// <summary>
    /// Computes the international normalised ratio of a prothrombin time.
    /// </summary>
    /// <param name="patientProthrombinTime">The patient's prothrombin time.</param>
    /// <param name="meanNormalProthrombinTime">The mean normal prothrombin time.</param>
    /// <param name="internationalSensitivityIndex">The sensitivity index.</param>
    /// <returns>The ratio, to two decimal places.</returns>
    /// <exception cref="InvalidClinicalDerivationException">
    /// One of the three values is not a positive number.
    /// </exception>
    public static decimal Calculate(
        decimal patientProthrombinTime,
        decimal meanNormalProthrombinTime,
        decimal internationalSensitivityIndex)
    {
        if (patientProthrombinTime <= 0m)
        {
            throw new InvalidClinicalDerivationException(
                "The patient's prothrombin time must be a positive number of seconds.");
        }

        if (meanNormalProthrombinTime <= 0m)
        {
            throw new InvalidClinicalDerivationException(
                "The mean normal prothrombin time must be a positive number of seconds.");
        }

        if (internationalSensitivityIndex <= 0m)
        {
            throw new InvalidClinicalDerivationException(
                "The international sensitivity index must be a positive number.");
        }

        var ratio = Math.Pow(
            (double)(patientProthrombinTime / meanNormalProthrombinTime),
            (double)internationalSensitivityIndex);

        return Math.Round((decimal)ratio, 2, MidpointRounding.AwayFromZero);
    }
}
