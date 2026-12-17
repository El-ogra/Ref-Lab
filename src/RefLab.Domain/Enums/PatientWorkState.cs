namespace RefLab.Domain.Enums;

/// <summary>
/// The state of the work on a patient's ordered tests, as a search criterion.
/// </summary>
/// <remarks>
/// <para>
/// The reference system's work-control filters let the laboratory list the
/// patients whose work has not reached the next step. They are a state of the
/// requested tests, not a state of the patient: a patient may have finished
/// work on one test and unfinished work on another.
/// </para>
/// <para>
/// A patient matches a state when at least one of the tests of one of his
/// orders is still in it. The four states are named negatively because the
/// reference asks what has <em>not</em> been done.
/// </para>
/// </remarks>
public enum PatientWorkState
{
    /// <summary>The result of at least one ordered test has not been entered.</summary>
    NotEntered = 1,

    /// <summary>The result of at least one ordered test has not been reviewed.</summary>
    NotReviewed = 2,

    /// <summary>At least one ordered test has not been printed.</summary>
    NotPrinted = 3,

    /// <summary>At least one ordered test has not been handed over.</summary>
    NotHandedOver = 4,
}
