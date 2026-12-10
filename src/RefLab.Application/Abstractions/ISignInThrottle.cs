namespace RefLab.Application.Abstractions;

/// <summary>
/// Slows down repeated failed sign-in attempts.
/// </summary>
/// <remarks>
/// <para>
/// The laboratory is a single-workstation desktop application, so the counter
/// is held in the process. A persisted counter would belong to the Phase 3
/// schema set; until then the counter is lost when the process ends, which
/// is an acceptable trade for a workstation that is restarted at the end of
/// every shift.
/// </para>
/// <para>
/// The count is kept per operator name <em>and</em> per source, so that an
/// operator who is being attacked on one workstation is slowed down there,
/// and so that a source that walks the operator roster is slowed down as
/// well.
/// </para>
/// </remarks>
public interface ISignInThrottle
{
    /// <summary>The source the attempts are counted for.</summary>
    string Source { get; }

    /// <summary>
    /// Reports whether the operator is currently refused by the throttle.
    /// </summary>
    /// <param name="operatorName">The name the attempt is made with.</param>
    /// <returns><see langword="true"/> when further attempts are refused.</returns>
    bool IsBlocked(string operatorName);

    /// <summary>
    /// Records a failed attempt and reports whether the operator is now
    /// refused by the throttle.
    /// </summary>
    /// <param name="operatorName">The name the attempt was made with.</param>
    /// <returns><see langword="true"/> when further attempts are refused.</returns>
    bool RecordFailure(string operatorName);

    /// <summary>
    /// Clears the failed attempts recorded against the operator.
    /// </summary>
    /// <param name="operatorName">The name the attempt was made with.</param>
    void RecordSuccess(string operatorName);
}
