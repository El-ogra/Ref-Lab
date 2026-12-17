using RefLab.Domain.Patients;

namespace RefLab.Domain.Rules;

/// <summary>
/// The medical background of a patient.
/// </summary>
/// <remarks>
/// <para>
/// The reference system records three classes of medical background with the
/// patient: the treatments the patient is receiving, the conditions the
/// patient suffers from and the imaging the patient underwent in the two days
/// before the sample was taken.
/// </para>
/// <para>
/// The condition the patient suffers from is held on the patient itself
/// (<see cref="Patient.ConditionCode"/>) and qualifies the reference ranges
/// that are selected for that patient. The treatments and the recent imaging
/// are recorded here.
/// </para>
/// </remarks>
public static class MedicalBackgroundRule
{
    /// <summary>
    /// The number of days the reference system looks back for the imaging of
    /// a patient.
    /// </summary>
    public const int RecentImagingDays = 2;

    /// <summary>
    /// The imaging the patient underwent in the days before the sample.
    /// </summary>
    /// <param name="imaging">The imaging recorded for the patient.</param>
    /// <param name="on">The day the sample was taken.</param>
    /// <returns>
    /// The examinations performed in the two days before the day of the
    /// sample, newest first.
    /// </returns>
    public static IReadOnlyList<PatientImaging> RecentImaging(
        IEnumerable<PatientImaging> imaging,
        DateOnly on)
    {
        ArgumentNullException.ThrowIfNull(imaging);

        var from = on.AddDays(-RecentImagingDays);

        return imaging
            .Where(examination => examination.PerformedOn >= from && examination.PerformedOn <= on)
            .OrderByDescending(examination => examination.PerformedOn)
            .ToArray();
    }
}
