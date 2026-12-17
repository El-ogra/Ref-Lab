using RefLab.Domain.Exceptions;

namespace RefLab.Domain.Microbiology;

/// <summary>
/// The attribute of an antibiotic that the culture report prints.
/// </summary>
/// <remarks>
/// The reference system lets the laboratory choose, for the report of the
/// culture, which attribute of the antibiotic is printed: the
/// susceptibility, the reference name or the commercial name. The choice is
/// the laboratory's.
/// </remarks>
public enum AntibioticDisplayMode
{
    /// <summary>The susceptibility of the antibiotic is printed.</summary>
    Susceptibility = 1,

    /// <summary>The reference name of the antibiotic is printed.</summary>
    ReferenceName = 2,

    /// <summary>The commercial name of the antibiotic is printed.</summary>
    CommercialName = 3,
}

/// <summary>
/// The rules that govern the antibiotic catalogue.
/// </summary>
public static class AntibioticDisplayRule
{
    /// <summary>
    /// The attribute of the antibiotic that the report prints.
    /// </summary>
    /// <param name="antibiotic">The antibiotic.</param>
    /// <param name="mode">The mode the laboratory configured.</param>
    /// <returns>
    /// The attribute to print. The reference name is printed when the mode
    /// asks for the commercial name and the catalogue carries no commercial
    /// name, and the susceptibility is printed when nothing else is known.
    /// </returns>
    public static string DisplayName(Antibiotic antibiotic, AntibioticDisplayMode mode)
    {
        ArgumentNullException.ThrowIfNull(antibiotic);

        return mode switch
        {
            AntibioticDisplayMode.ReferenceName => antibiotic.ScientificName,
            AntibioticDisplayMode.CommercialName => antibiotic.CommonNames.FirstOrDefault()
                ?? antibiotic.ScientificName,
            _ => antibiotic.Sensitivity ?? antibiotic.ScientificName,
        };
    }

    /// <summary>
    /// Refuses a mode the product does not know.
    /// </summary>
    /// <exception cref="InvalidTestDefinitionException">The mode is not one the product knows.</exception>
    public static void EnsureKnown(AntibioticDisplayMode mode)
    {
        if (mode is not (AntibioticDisplayMode.Susceptibility
            or AntibioticDisplayMode.ReferenceName
            or AntibioticDisplayMode.CommercialName))
        {
            throw new InvalidTestDefinitionException(
                "The antibiotic display mode is not one the product knows.");
        }
    }
}
