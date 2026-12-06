using System.Globalization;
using RefLab.Application.Common;
using RefLab.Domain.Configuration;
using RefLab.Domain.Enums;
using RefLab.Domain.Patients;

namespace RefLab.Application.Features.Results;

/// <summary>
/// Builds the document of a laboratory report from an order, a patient and
/// the result of a requested test.
/// </summary>
/// <remarks>
/// <para>
/// The document of a laboratory report is the same whether the report is
/// issued on its own or issued together with the entry of the result it
/// carries. Building it in one place keeps the two paths identical, so a
/// combined operation cannot produce a different document from the separate
/// one.
/// </para>
/// <para>
/// This type prepares data and calls no service: rendering and exporting the
/// document belong to the Infrastructure layer.
/// </para>
/// </remarks>
internal static class LaboratoryReportBuilder
{
    /// <summary>
    /// Builds the render request of the laboratory report of one result.
    /// </summary>
    /// <param name="orderTest">The requested test that carries the result.</param>
    /// <param name="order">The order the test belongs to.</param>
    /// <param name="patient">The patient the order belongs to.</param>
    /// <param name="settings">The laboratory settings, when they exist.</param>
    /// <param name="category">The filing category of the report.</param>
    /// <param name="now">The moment the report is issued.</param>
    /// <returns>The data needed to render the report.</returns>
    public static ReportRenderRequest Build(
        OrderTest orderTest,
        PatientOrder order,
        Patient patient,
        LaboratorySettings? settings,
        ReportCategory category,
        DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(orderTest);
        ArgumentNullException.ThrowIfNull(order);
        ArgumentNullException.ThrowIfNull(patient);

        var interval = orderTest.ReferenceSnapshot?.Interval;

        var classification = orderTest.Classification;

        // The report heading mode decides which results the document carries.
        var included = settings?.HeadingMode switch
        {
            ReportHeadingMode.Normal => classification is ResultClassification.Normal,
            ReportHeadingMode.Abnormal => classification is ResultClassification.High
                or ResultClassification.Low
                or ResultClassification.Critical,
            _ => true,
        };

        var rows = new List<ReportRow>();

        if (included)
        {
            rows.Add(new ReportRow(new[]
            {
                orderTest.TestName ?? orderTest.TestSimpleName,
                orderTest.Result?.Text ?? string.Empty,
                orderTest.TestUnit ?? string.Empty,
                interval?.RangeText ?? string.Empty,
                classification?.ToString() ?? string.Empty,
                interval?.CriticalInterval.CriticalRangeText ?? string.Empty,
            }));
        }

        var sections = new List<ReportSection>
        {
            new ReportSection(
                "REFERENCE RESULT",
                new[]
                {
                    new ReportRow(new[]
                    {
                        "Sex",
                        patient.Sex.ToString(),
                        "Age",
                        patient.Age?.ToString(CultureInfo.InvariantCulture) ?? string.Empty,
                        "Normal range for test",
                        interval?.RangeText ?? string.Empty,
                    }),
                }),
            new ReportSection(
                orderTest.TestName ?? orderTest.TestSimpleName,
                rows.ToArray()),
        };

        // The comment line. The reference system prints the comment of the
        // result under the table, and the standard comment of a specimen taken
        // outside the laboratory is its own entry.
        var comments = new List<string>();

        if (orderTest.SampleTakenOutsideLab)
        {
            comments.Add(PrintResultReportCommand.SampleOutsideLabComment);
        }

        if (!string.IsNullOrWhiteSpace(orderTest.Comment))
        {
            comments.Add(orderTest.Comment);
        }

        if (comments.Count > 0)
        {
            sections.Add(new ReportSection(
                "Comment",
                comments.Select(comment => new ReportRow(new[] { "Comment : " + comment })).ToArray()));
        }

        var reportingDate = now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        return new ReportRenderRequest(
            "LABORATORY REPORT",
            orderTest.TestName ?? orderTest.TestSimpleName,
            patient.Name,
            order.LegacyIdentifier?.Value,
            patient.Sex.ToString(),
            patient.Age?.ToString(CultureInfo.InvariantCulture),
            order.RequestDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            reportingDate,
            settings?.GlobalHeaderText,
            $"Issued on: {reportingDate}    Sent to: {patient.Name}",
            sections,
            settings?.DoctorSignature,
            settings?.DoctorName,
            settings?.ThanksText,
            settings?.LabLogoPath,
            settings?.ReportLogoPath,
            settings?.LogoWidthPx,
            settings?.LogoHeightPx,
            category,
            settings?.HeadingMode ?? ReportHeadingMode.All);
    }
}
