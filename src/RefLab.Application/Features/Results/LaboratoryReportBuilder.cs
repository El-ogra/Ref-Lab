using System.Globalization;
using RefLab.Application.Common;
using RefLab.Application.Features.Patients;
using RefLab.Domain.Configuration;
using RefLab.Domain.Enums;
using RefLab.Domain.Patients;
using RefLab.Domain.Rules;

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
/// The builder also carries the <b>history-inclusion rule</b>: a repeated
/// test's previous result is shown on the report, unless the laboratory has
/// switched the history off. The rule is governed by
/// <see cref="LaboratorySettings.HistoryDisplayMode"/>.
/// </para>
/// <para>
/// This type prepares data and calls no service: rendering and exporting the
/// document belong to the Infrastructure layer.
/// </para>
/// </remarks>
internal static class LaboratoryReportBuilder
{
    /// <summary>The heading of the section that carries the previous result.</summary>
    public const string PreviousResultSectionName = "PREVIOUS RESULT";

    /// <summary>
    /// Builds the render request of the laboratory report of one result.
    /// </summary>
    /// <param name="orderTest">The requested test that carries the result.</param>
    /// <param name="order">The order the test belongs to.</param>
    /// <param name="patient">The patient the order belongs to.</param>
    /// <param name="settings">The laboratory settings, when they exist.</param>
    /// <param name="category">The filing category of the report.</param>
    /// <param name="now">The moment the report is issued.</param>
    /// <param name="previousResult">
    /// The patient's previous result of the same analyte, when there is one and
    /// when the laboratory shows the history.
    /// </param>
    /// <param name="culture">
    /// The culture the document is written in. When the laboratory has not
    /// chosen one, the invariant form is used.
    /// </param>
    /// <returns>The data needed to render the report.</returns>
    public static ReportRenderRequest Build(
        OrderTest orderTest,
        PatientOrder order,
        Patient patient,
        LaboratorySettings? settings,
        ReportCategory category,
        DateTimeOffset now,
        CultureInfo? culture = null,
        OrderTest? previousResult = null)
    {
        culture ??= CultureInfo.InvariantCulture;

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
                // The flag is rendered in the form the laboratory chose: as a
                // letter, as a word or as a symbol.
                ResultFlagRenderer.Render(classification, FlagModeOf(settings)),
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
                        AgeOf(patient, order, culture),
                        "Normal range for test",
                        interval?.RangeText ?? string.Empty,
                    }),
                }),
            new ReportSection(
                orderTest.TestName ?? orderTest.TestSimpleName,
                rows.ToArray()),
        };

        // The history-inclusion rule: the previous result of a repeated
        // analyte is printed under the test it belongs to, unless the
        // laboratory has switched the history off.
        if (ShowsPreviousResult(settings) && previousResult is not null)
        {
            sections.Add(PreviousResultSection(previousResult, culture));
        }

        AddComments(sections, new[] { orderTest });

        var reportingDate = now.ToString("d", culture);

        var appearance = ReportAppearance.Of(settings);

        return new ReportRenderRequest(
            "LABORATORY REPORT",
            orderTest.TestName ?? orderTest.TestSimpleName,
            patient.Name,
            order.LegacyIdentifier?.Value,
            patient.Sex.ToString(),
            AgeOf(patient, order, culture),
            order.RequestDate.ToString("d", culture),
            reportingDate,
            settings?.GlobalHeaderText,
            FooterOf(settings, reportingDate, patient.Name),
            sections,
            settings?.DoctorSignature,
            settings?.DoctorName,
            settings?.ThanksText,
            settings?.LabLogoPath,
            settings?.ReportLogoPath,
            settings?.LogoWidthPx,
            settings?.LogoHeightPx,
            category,
            settings?.HeadingMode ?? ReportHeadingMode.All,
            appearance.Layout,
            appearance.Identity,
            order.TreatingPhysicianCode);
    }

    /// <summary>
    /// Builds the render request of a report that carries a selected set of
    /// the tests of one order, in the order the operator selected them.
    /// </summary>
    /// <param name="orderTests">
    /// The requested tests the document carries, in the order they are printed.
    /// </param>
    /// <param name="order">The order the tests belong to.</param>
    /// <param name="patient">The patient the order belongs to.</param>
    /// <param name="settings">The laboratory settings, when they exist.</param>
    /// <param name="category">The filing category of the report.</param>
    /// <param name="now">The moment the report is issued.</param>
    /// <param name="previousResults">
    /// The patient's previous result of the repeated analytes, keyed by the
    /// identifier of the requested test they belong to.
    /// </param>
    /// <param name="culture">
    /// The culture the document is written in. When the laboratory has not
    /// chosen one, the invariant form is used.
    /// </param>
    /// <returns>The data needed to render the report.</returns>
    public static ReportRenderRequest Build(
        IReadOnlyList<OrderTest> orderTests,
        PatientOrder order,
        Patient patient,
        LaboratorySettings? settings,
        ReportCategory category,
        DateTimeOffset now,
        IReadOnlyDictionary<Guid, OrderTest>? previousResults = null,
        CultureInfo? culture = null)
    {
        culture ??= CultureInfo.InvariantCulture;

        ArgumentNullException.ThrowIfNull(orderTests);
        ArgumentNullException.ThrowIfNull(order);
        ArgumentNullException.ThrowIfNull(patient);

        var sections = new List<ReportSection>
        {
            PatientSection(patient, order, culture),
        };

        foreach (var orderTest in orderTests)
        {
            var section = TestSection(orderTest, settings);

            if (section is not null)
            {
                sections.Add(section);
            }

            if (ShowsPreviousResult(settings) &&
                previousResults is not null &&
                previousResults.TryGetValue(orderTest.Id, out var previousResult) &&
                previousResult is not null)
            {
                sections.Add(PreviousResultSection(previousResult, culture));
            }
        }

        AddComments(sections, orderTests);

        var reportingDate = now.ToString("d", culture);

        var appearance = ReportAppearance.Of(settings);

        return new ReportRenderRequest(
            "LABORATORY REPORT",
            null,
            patient.Name,
            order.LegacyIdentifier?.Value,
            patient.Sex.ToString(),
            AgeOf(patient, order, culture),
            order.RequestDate.ToString("d", culture),
            reportingDate,
            settings?.GlobalHeaderText,
            FooterOf(settings, reportingDate, patient.Name),
            sections,
            settings?.DoctorSignature,
            settings?.DoctorName,
            settings?.ThanksText,
            settings?.LabLogoPath,
            settings?.ReportLogoPath,
            settings?.LogoWidthPx,
            settings?.LogoHeightPx,
            category,
            settings?.HeadingMode ?? ReportHeadingMode.All,
            appearance.Layout,
            appearance.Identity,
            order.TreatingPhysicianCode);
    }

    /// <summary>
    /// The age of the patient on the day of the visit, as the document states
    /// it.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The document carries the age the patient **is** on the day of the
    /// visit, not the age that was recorded on some earlier day: the recorded
    /// age and the day it was recorded on are advanced to the day of the
    /// encounter with calendar arithmetic, and the age that comes out of that
    /// is the age the reference range was selected with. The number the
    /// operator sees on the document and the number the range was chosen with
    /// are therefore one and the same.
    /// </para>
    /// </remarks>
    /// <param name="patient">The patient the document carries.</param>
    /// <param name="order">The order the work belongs to.</param>
    /// <param name="culture">The culture the document is written in.</param>
    /// <returns>The age of the patient, as the document states it.</returns>
    private static string AgeOf(Patient patient, PatientOrder order, CultureInfo culture)
    {
        var age = PatientAgeResolver.For(
            patient,
            DateOnly.FromDateTime(order.RequestDate.UtcDateTime));

        return age.PresentedAge?.ToString(culture) ?? string.Empty;
    }

    /// <summary>
    /// The mode in which the laboratory renders the flag of an abnormal result.
    /// </summary>
    /// <param name="settings">The laboratory settings, when they exist.</param>
    /// <returns>
    /// The configured mode, or the default of the product — the word — when the
    /// laboratory has configured none.
    /// </returns>
    private static int FlagModeOf(LaboratorySettings? settings) =>
        settings?.FlagRenderingMode ?? LaboratorySettings.FlagRenderingWord;

    /// <summary>
    /// The footer of the document.
    /// </summary>
    /// <param name="settings">The laboratory settings, when they exist.</param>
    /// <param name="reportingDate">The date the document is issued on.</param>
    /// <param name="patientName">The name of the patient the document carries.</param>
    /// <returns>
    /// The footer the laboratory configured, and the issue line of the product
    /// when the laboratory has configured none.
    /// </returns>
    public static string FooterOf(
        LaboratorySettings? settings,
        string reportingDate,
        string patientName) =>
        string.IsNullOrWhiteSpace(settings?.ReportFooterText)
            ? $"Issued on: {reportingDate}    Sent to: {patientName}"
            : settings!.ReportFooterText!;

    /// <summary>
    /// Whether the laboratory shows the previous result of a repeated analyte.
    /// </summary>
    /// <param name="settings">The laboratory settings, when they exist.</param>
    /// <returns>
    /// <see langword="true"/> when the previous result is shown. A laboratory
    /// that has not configured the history display mode at all shows it, and
    /// the mode that switches it off is any other value.
    /// </returns>
    public static bool ShowsPreviousResult(LaboratorySettings? settings) =>
        settings is null || settings.IsPreviousResultDisplayed;

    /// <summary>
    /// Builds the identity block of a report that carries several tests.
    /// </summary>
    /// <remarks>
    /// A report that carries several tests cannot carry one range under the
    /// identity block, because every test has its own frozen range and the
    /// range is printed with the test it belongs to. The block therefore
    /// carries the identity of the patient alone.
    /// </remarks>
    private static ReportSection PatientSection(Patient patient, PatientOrder order, CultureInfo culture) =>
        new(
            "PATIENT",
            new[]
            {
                new ReportRow(new[] { "Patient", patient.Name }),
                new ReportRow(new[] { "Sex", patient.Sex.ToString() }),
                new ReportRow(new[]
                {
                    "Age",
                    AgeOf(patient, order, culture),
                }),
                new ReportRow(new[]
                {
                    "Order identifier",
                    order.LegacyIdentifier?.Value ?? string.Empty,
                }),
            });

    /// <summary>
    /// Builds the section that carries one result.
    /// </summary>
    private static ReportSection? TestSection(OrderTest orderTest, LaboratorySettings? settings)
    {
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

        if (!included)
        {
            return null;
        }

        var rows = new List<ReportRow>
        {
            new ReportRow(new[]
            {
                orderTest.TestName ?? orderTest.TestSimpleName,
                orderTest.Result?.Text ?? string.Empty,
                orderTest.TestUnit ?? string.Empty,
                interval?.RangeText ?? string.Empty,
                // The flag is rendered in the form the laboratory chose: as a
                // letter, as a word or as a symbol.
                ResultFlagRenderer.Render(classification, FlagModeOf(settings)),
                interval?.CriticalInterval.CriticalRangeText ?? string.Empty,
            }),
        };

        return new ReportSection(
            orderTest.TestName ?? orderTest.TestSimpleName,
            rows.ToArray());
    }

    /// <summary>
    /// Builds the section that carries the previous result of a repeated analyte.
    /// </summary>
    private static ReportSection PreviousResultSection(OrderTest previousResult, CultureInfo culture) =>
        new(
            PreviousResultSectionName,
            new[]
            {
                new ReportRow(new[]
                {
                    previousResult.TestName ?? previousResult.TestSimpleName,
                    previousResult.Result?.Text ?? string.Empty,
                    // The unit of the configured test governs the document,
                    // even for a result that was entered before the unit was
                    // configured; the entered unit is the fallback for a test
                    // that has no unit of its own.
                    previousResult.TestUnit ?? previousResult.Result?.Unit ?? string.Empty,
                    previousResult.RequestDate.ToString("d", culture),
                }),
            });

    /// <summary>
    /// Adds the comment section to the document, when there is a comment.
    /// </summary>
    private static void AddComments(List<ReportSection> sections, IReadOnlyList<OrderTest> orderTests)
    {
        var comments = new List<string>();

        foreach (var orderTest in orderTests)
        {
            // The reference system prints the comment of the result under the
            // table, and the standard comment of a specimen taken outside the
            // laboratory is its own entry.
            if (orderTest.SampleTakenOutsideLab)
            {
                comments.Add(PrintResultReportCommand.SampleOutsideLabComment);
            }

            if (!string.IsNullOrWhiteSpace(orderTest.Comment))
            {
                comments.Add(orderTest.Comment!);
            }
        }

        if (comments.Count > 0)
        {
            sections.Add(new ReportSection(
                "Comment",
                comments.Select(comment => new ReportRow(new[] { "Comment : " + comment })).ToArray()));
        }
    }
}
