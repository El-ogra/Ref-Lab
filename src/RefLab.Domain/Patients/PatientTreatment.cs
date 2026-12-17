using RefLab.Domain.Exceptions;
using RefLab.Domain.ValueObjects;

namespace RefLab.Domain.Patients;

/// <summary>
/// A treatment the patient is receiving.
/// </summary>
/// <remarks>
/// The reference system records the treatments of the patient with the
/// results, so that the clinician reading a report knows what the patient
/// was taking. The treatment is the patient's own clinical content.
/// </remarks>
public sealed class PatientTreatment
{
    private PatientTreatment()
    {
    }

    /// <summary>The identifier of the treatment.</summary>
    public Guid Id { get; private set; }

    /// <summary>The patient the treatment belongs to.</summary>
    public PatientId PatientId { get; private set; }

    /// <summary>The name of the treatment, as the laboratory records it.</summary>
    public string Name { get; private set; } = string.Empty;

    /// <summary>The day the treatment started, when it is known.</summary>
    public DateOnly? StartedOn { get; private set; }

    /// <summary>The day the treatment stopped, when it has stopped.</summary>
    public DateOnly? StoppedOn { get; private set; }

    /// <summary>The note recorded with the treatment.</summary>
    public string? Notes { get; private set; }

    /// <summary>Creates a treatment.</summary>
    public static PatientTreatment Create(
        PatientId patientId,
        string name,
        DateOnly? startedOn = null,
        string? notes = null)
    {
        if (patientId.Value == Guid.Empty)
        {
            throw new InvalidPatientOrderException("A treatment must belong to a patient.");
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            throw new InvalidPatientOrderException("A treatment must carry a name.");
        }

        return new PatientTreatment
        {
            Id = Guid.NewGuid(),
            PatientId = patientId,
            Name = name.Trim(),
            StartedOn = startedOn,
            Notes = Normalize(notes),
        };
    }

    /// <summary>Records the day the treatment stopped.</summary>
    public void Stop(DateOnly stoppedOn) => StoppedOn = stoppedOn;

    /// <summary>Amends the note of the treatment.</summary>
    public void SetNotes(string? notes) => Notes = Normalize(notes);

    private static string? Normalize(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
