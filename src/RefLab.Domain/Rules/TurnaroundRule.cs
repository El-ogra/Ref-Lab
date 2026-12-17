using RefLab.Domain.Exceptions;

namespace RefLab.Domain.Rules;

/// <summary>
/// The time at which a result is expected, computed from the turnaround
/// period of the test.
/// </summary>
/// <remarks>
/// <para>
/// The reference system carries a turnaround period on every test and shows
/// the operator when the result of a request is due. The arithmetic is not
/// stated by the reference, so the rule takes the period as it is recorded —
/// in minutes — and adds it to the moment the request was raised.
/// </para>
/// <para>
/// A test that carries no turnaround period has no expected time. The rule
/// never invents one: a wrong expected time is worse than none.
/// </para>
/// </remarks>
public static class TurnaroundRule
{
    /// <summary>
    /// The moment the result of a request is expected.
    /// </summary>
    /// <param name="requestedAt">The moment the test was requested.</param>
    /// <param name="turnaroundMinutes">
    /// The turnaround period of the test, in minutes.
    /// </param>
    /// <returns>
    /// The expected moment, or <see langword="null"/> when the test carries no
    /// turnaround period.
    /// </returns>
    public static DateTimeOffset? ExpectedCompletion(
        DateTimeOffset requestedAt,
        int? turnaroundMinutes)
    {
        if (turnaroundMinutes is null)
        {
            return null;
        }

        if (turnaroundMinutes <= 0)
        {
            throw new InvalidPatientOrderException(
                "The turnaround period of a test must be a positive number of minutes.");
        }

        return requestedAt.AddMinutes(turnaroundMinutes.Value);
    }
}
