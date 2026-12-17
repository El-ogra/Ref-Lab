using RefLab.Domain.Exceptions;
using RefLab.Domain.ValueObjects;

namespace RefLab.Domain.Patients;

/// <summary>
/// An imaging examination the patient underwent.
/// </summary>
/// <remarks>
/// The reference system records the imaging the patient had in the two days
/// before the sample was taken, because an imaging that is recent changes what
/// the result may mean. The record is the patient's own clinical content.
/// </remarks>
public sealed class PatientImaging
{
    private PatientImaging()
    {
    }

    /// <summary>The identifier of the examination.</summary>
    public Guid Id { get; private set; }

    /// <summary>The patient the examination belongs to.</summary>
    public PatientId PatientId { get; private set; }

    /// <summary>The description of the examination, as the laboratory records it.</summary>
    public string Description { get; private set; } = string.Empty;

    /// <summary>The day the examination was performed.</summary>
    public DateOnly PerformedOn { get; private set; }

    /// <summary>The note recorded with the examination.</summary>
    public string? Notes { get; private set; }

    /// <summary>Creates an examination.</summary>
    public static PatientImaging Create(
        PatientId patientId,
        string description,
        DateOnly performedOn,
        string? notes = null)
    {
        if (patientId.Value == Guid.Empty)
        {
            throw new InvalidPatientOrderException("An imaging examination must belong to a patient.");
        }

        if (string.IsNullOrWhiteSpace(description))
        {
            throw new InvalidPatientOrderException("An imaging examination must carry a description.");
        }

        return new PatientImaging
        {
            Id = Guid.NewGuid(),
            PatientId = patientId,
            Description = description.Trim(),
            PerformedOn = performedOn,
            Notes = Normalize(notes),
        };
    }

    /// <summary>Amends the note of the examination.</summary>
    public void SetNotes(string? notes) => Notes = Normalize(notes);

    private static string? Normalize(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
