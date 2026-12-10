using RefLab.Domain.Patients;

namespace RefLab.Application.Features.Reporting;

/// <summary>
/// The previous result the patient already has for an analyte, as it is
/// recorded on a history sheet.
/// </summary>
public sealed record RecordedPreviousResult(
    int TestCode,
    string TestName,
    string? Value,
    string? Unit);

/// <summary>
/// Writes the previous result of a repeated analyte onto a history sheet, and
/// reads it back.
/// </summary>
/// <remarks>
/// <para>
/// The history sheet of the legacy system carries twenty free-form columns
/// whose meaning the laboratory defined for itself and that was never
/// documented. Ref Lab therefore defines the meaning of the first four of
/// them, and leaves the other sixteen free for the laboratory's own use.
/// </para>
/// <list type="table">
/// <item><term>1</term><description>The code of the analyte the previous result belongs to.</description></item>
/// <item><term>2</term><description>The name of that analyte.</description></item>
/// <item><term>3</term><description>The value that was reported.</description></item>
/// <item><term>4</term><description>The unit the value was reported in.</description></item>
/// </list>
/// <para>
/// The capture that writes the sheet and the report that reads it share this
/// type, so that the sheet the laboratory records and the document it issues
/// can never disagree about what was carried forward.
/// </para>
/// </remarks>
public static class PatientHistorySheet
{
    /// <summary>The slot that carries the code of the analyte.</summary>
    public const int TestCodeSlot = 1;

    /// <summary>The slot that carries the name of the analyte.</summary>
    public const int TestNameSlot = 2;

    /// <summary>The slot that carries the value that was reported.</summary>
    public const int ValueSlot = 3;

    /// <summary>The slot that carries the unit the value was reported in.</summary>
    public const int UnitSlot = 4;

    /// <summary>
    /// Writes the previous result of a repeated analyte onto a history sheet.
    /// </summary>
    /// <param name="sheet">The sheet to write on.</param>
    /// <param name="previousResult">The result that was reported before.</param>
    public static void WritePreviousResult(PatientHistory sheet, OrderTest previousResult)
    {
        ArgumentNullException.ThrowIfNull(sheet);
        ArgumentNullException.ThrowIfNull(previousResult);

        sheet.SetSlot(TestCodeSlot, previousResult.TestCode.ToString(System.Globalization.CultureInfo.InvariantCulture));
        sheet.SetSlot(TestNameSlot, previousResult.TestName ?? previousResult.TestSimpleName);
        sheet.SetSlot(ValueSlot, previousResult.Result?.Text);
        sheet.SetSlot(UnitSlot, previousResult.Result?.Unit ?? previousResult.TestUnit);
    }

    /// <summary>
    /// Reads the previous result that a history sheet carries.
    /// </summary>
    /// <param name="sheet">The sheet to read.</param>
    /// <returns>
    /// The recorded previous result, or <see langword="null"/> when the sheet
    /// carries none.
    /// </returns>
    public static RecordedPreviousResult? ReadPreviousResult(PatientHistory sheet)
    {
        ArgumentNullException.ThrowIfNull(sheet);

        var value = sheet.GetSlot(ValueSlot);

        if (value is null)
        {
            return null;
        }

        var code = sheet.GetSlot(TestCodeSlot);

        return new RecordedPreviousResult(
            int.TryParse(code, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out var testCode)
                ? testCode
                : 0,
            sheet.GetSlot(TestNameSlot) ?? string.Empty,
            value,
            sheet.GetSlot(UnitSlot));
    }
}
