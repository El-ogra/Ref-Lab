namespace RefLab.Domain.Enums;

/// <summary>
/// The way a laboratory obtains the haematocrit of a patient.
/// </summary>
/// <remarks>
/// <para>
/// The method is a configuration of the laboratory, not an assumption of the
/// product. A laboratory whose analyser measures the haematocrit says so, and
/// the product then derives nothing from another measurement.
/// </para>
/// </remarks>
public enum HaematocritMethodKind
{
    /// <summary>The analyser measures the haematocrit and the operator enters it.</summary>
    AnalyserReported = 1,

    /// <summary>The operator measures the haematocrit and enters it.</summary>
    ManualEntry = 2,

    /// <summary>The haematocrit is derived from the red cell count and the volume.</summary>
    DerivedFromRedCells = 3,

    /// <summary>The haematocrit is derived from the haemoglobin and a multiplier.</summary>
    DerivedFromHaemoglobin = 4,
}
