using RefLab.Domain.Patients;
using RefLab.Domain.ValueObjects;

namespace RefLab.Application.Features.Patients;

/// <summary>
/// Resolves the age of a patient on the day the laboratory needs it.
/// </summary>
/// <remarks>
/// <para>
/// The age of a patient is established in one of three ways, and the rule
/// reads them in the order of their authority:
/// </para>
/// <list type="bullet">
/// <item>
/// <description>
/// The <b>date of birth</b> is the strongest statement and is read on the
/// day wanted, in every unit the catalogue uses.
/// </description>
/// </item>
/// <item>
/// <description>
/// The <b>recorded age</b> and the <b>day it was recorded</b> are advanced to
/// the day wanted with calendar arithmetic, so that a patient recorded as
/// one month old on the fifteenth is not still one month old a month later.
/// </description>
/// </item>
/// <item>
/// <description>
/// A <b>recorded age with no day</b> is known in the unit it was recorded in
/// and in no other, and is never converted.
/// </description>
/// </item>
/// </list>
/// <para>
/// The rule is the single place where the age semantics of the product are
/// decided, so that the ordering of a test and the refresh of a range read
/// the age of a patient in exactly one way.
/// </para>
/// </remarks>
internal static class PatientAgeResolver
{
    /// <summary>
    /// The age of the patient on the day wanted.
    /// </summary>
    /// <param name="patient">The patient.</param>
    /// <param name="on">The day the age is wanted on.</param>
    /// <returns>The age of the patient on that day.</returns>
    public static PatientAge For(Patient patient, DateOnly on)
    {
        ArgumentNullException.ThrowIfNull(patient);

        if (patient.BirthDate is { } birthDate && on >= birthDate)
        {
            return PatientAge.FromBirthDate(birthDate, on);
        }

        if (patient.Age is { } recorded &&
            patient.AgeUnit is { } recordedUnit &&
            patient.AgeRecordedOn is { } recordedOn &&
            on >= recordedOn)
        {
            return PatientAge.FromRecordedAgeOn(recorded, recordedUnit, recordedOn, on);
        }

        if (patient.Age is { } age && patient.AgeUnit is { } unit)
        {
            return PatientAge.FromRecordedAge(age, unit);
        }

        return PatientAge.Unknown();
    }

    /// <summary>
    /// The age of the patient on the day of their most recent visit, or on
    /// the day their age was recorded when they have no visit yet.
    /// </summary>
    /// <param name="patient">The patient.</param>
    /// <param name="orders">The orders of the patient.</param>
    /// <returns>The age of the patient on that day.</returns>
    public static PatientAge ForPatient(
        Patient patient,
        IEnumerable<PatientOrder> orders)
    {
        ArgumentNullException.ThrowIfNull(patient);
        ArgumentNullException.ThrowIfNull(orders);

        var encounter = orders
            .OrderByDescending(order => order.RequestDate)
            .Select(order => DateOnly.FromDateTime(order.RequestDate.UtcDateTime))
            .FirstOrDefault();

        var on = encounter != default
            ? encounter
            : patient.AgeRecordedOn ?? DateOnly.FromDateTime(DateTime.UtcNow);

        return For(patient, on);
    }
}
