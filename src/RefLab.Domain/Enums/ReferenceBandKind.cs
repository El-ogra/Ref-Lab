namespace RefLab.Domain.Enums;

/// <summary>
/// The kind of band a reference-range row represents, which decides how the row
/// takes part in the selection of the range that applies to a patient.
/// </summary>
/// <remarks>
/// <para>
/// Legacy evidence: <c>normalrange.REFRANGE</c> is <c>Text (1)</c> and is
/// mirrored by <c>testtable.REFRANGE</c>. The reference system resolves the
/// range of an analyte with a cascade of queries, and the value of
/// <c>REFRANGE</c> decides which step of that cascade a row answers.
/// </para>
/// <para>
/// The cascade observed in the reference system is:
/// </para>
/// <list type="number">
/// <item>
/// <description>
/// <c>SELECT * FROM normalrange WHERE testcode = N AND REFRANGE = '3' AND pregsmok = X</c> —
/// a band qualified by the patient's physiological condition.
/// </description>
/// </item>
/// <item>
/// <description>
/// <c>SELECT * FROM normalrange WHERE testcode = N AND pregsmok = X</c> — the
/// condition-qualified band, without the marker filter.
/// </description>
/// </item>
/// <item>
/// <description>
/// <c>SELECT * FROM normalrange WHERE testcode = N AND ageunit = U AND firstold &lt;= A</c> —
/// a band scoped by an age window.
/// </description>
/// </item>
/// <item>
/// <description>
/// <c>SELECT * FROM normalrange WHERE testcode = N AND sex = S</c> — the band
/// scoped by the patient's sex.
/// </description>
/// </item>
/// </list>
/// <para>
/// The first two steps answer on the physiological condition and therefore
/// outrank the age and sex steps. The <c>'3'</c> rows are answered on the sex
/// and the condition together, so they apply only to a patient of the sex
/// they were written for. Ref Lab keeps that precedence: a
/// condition-qualified band that matches the condition of the patient
/// outranks every other band of the analyte.
/// </para>
/// <para>
/// The steps are otherwise not mutually exclusive. The sex-scoped query of
/// the reference system filters on the sex alone, without the range marker,
/// so a band that carries the condition marker still answers it when no
/// condition matched. Ref Lab keeps that behaviour as well, so that no band
/// of an analyte is ever lost; a condition-qualified band that names no
/// condition is treated exactly like a sex-scoped band.
/// </para>
/// </remarks>
public enum ReferenceBandKind
{
    /// <summary>
    /// The row is qualified by the patient's physiological condition — the
    /// legacy <c>REFRANGE</c> values <c>'1'</c> and <c>'3'</c>.
    /// </summary>
    Condition = 1,

    /// <summary>
    /// The row is scoped by an age window — the legacy <c>REFRANGE</c> value
    /// <c>'2'</c>.
    /// </summary>
    AgeBand = 2,

    /// <summary>
    /// The row is scoped by the patient's sex — every row whose
    /// <c>REFRANGE</c> is empty or unrecognised.
    /// </summary>
    Sex = 3,

    /// <summary>
    /// The row is scoped by the patient's sex <em>and</em> by the patient's
    /// physiological condition — the legacy <c>REFRANGE</c> value <c>'3'</c>.
    /// </summary>
    /// <remarks>
    /// The reference system filters such a row on the sex and on the condition
    /// together, so a row of this kind applies only to a patient of the sex it
    /// was written for.
    /// </remarks>
    SexCondition = 4,
}
