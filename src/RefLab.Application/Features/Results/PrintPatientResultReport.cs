using MediatR;
using RefLab.Application.Abstractions;
using RefLab.Application.Behaviors;
using RefLab.Application.Common;
using RefLab.Application.Features.Billing;
using RefLab.Domain.Auditing;
using RefLab.Domain.ClinicalKnowledge;
using RefLab.Domain.Configuration;
using RefLab.Domain.Enums;
using RefLab.Domain.Identity;
using RefLab.Domain.Patients;
using RefLab.Domain.Rules;

namespace RefLab.Application.Features.Results;

/// <summary>
/// One result line of a patient result report.
/// </summary>
public sealed record PatientResultRowDto(
    string TestName,
    string? Result,
    string? Unit,
    string? ReferenceRangeText,
    string? Classification,
    string? CasePrint);

/// <summary>
/// One clinical group of a patient result report.
/// </summary>
public sealed record PatientResultSectionDto(
    int SubGroupCode,
    string SubGroupName,
    IReadOnlyList<PatientResultRowDto> Rows);

/// <summary>
/// The outcome of printing the result report of a patient order.
/// </summary>
public sealed record PatientResultReportDto(
    Guid OrderId,
    string PatientName,
    string? OrderIdentifier,
    long SequenceNumber,
    string FileName,
    string FullPath,
    string Category,
    IReadOnlyList<PatientResultSectionDto> Sections,
    PrintOutcome? Print = null);

/// <summary>
/// Prints the result report of a patient order — every result of the order,
/// grouped by clinical sub-group.
/// </summary>
/// <remarks>
/// <para>
/// Legacy evidence: the reference system prints the result report of a patient
/// from a query that joins the requested tests to the clinical sub-groups and
/// to the reference-range text frozen on each result row:
/// <c>SELECT patienttest.resultt, …, patienttest.normalrang, patienttest.RESULTCASEPRINT,
/// patienttest.arrangnum, patienttest.subgroupcode, subgrouptable.subgroupname
/// FROM patienttest INNER JOIN subgrouptable ON patienttest.subgroupcode = subgrouptable.subgroupcode
/// WHERE patienttest.patientid = …</c>.
/// </para>
/// <para>
/// The report therefore carries every result of the visit, ordered by the
/// arrangement number of the test, grouped by the clinical sub-group, with the
/// reference range and the printed case of each result. Only reviewed results
/// are printed — the reference system refuses the print with <c>Not found any
/// Verified selected tests or result to print it</c>.
/// </para>
/// </remarks>
public sealed record PrintPatientResultReportCommand(
    Guid OrderId,
    ReportCategory Category,
    string DestinationDirectory) : IRequest<PatientResultReportDto>, IRequirePermission
{
    /// <inheritdoc />
    public Permission Permission => Permission.PrintReports;
}

/// <summary>
/// Handles the printing of the result report of a patient order.
/// </summary>
public sealed class PrintPatientResultReportHandler
    : IRequestHandler<PrintPatientResultReportCommand, PatientResultReportDto>
{
    private readonly IAppDbContext _db;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUser _currentUser;
    private readonly IClock _clock;
    private readonly IReportRenderer _reportRenderer;
    private readonly IPdfExporter _pdfExporter;
    private readonly IPrintSequenceGenerator _printSequence;

    /// <summary>Initialises a new handler.</summary>
    public PrintPatientResultReportHandler(
        IAppDbContext db,
        IUnitOfWork unitOfWork,
        ICurrentUser currentUser,
        IClock clock,
        IReportRenderer reportRenderer,
        IPdfExporter pdfExporter,
        IPrintSequenceGenerator printSequence)
    {
        _db = db;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
        _clock = clock;
        _reportRenderer = reportRenderer;
        _pdfExporter = pdfExporter;
        _printSequence = printSequence;
    }

    /// <inheritdoc />
    public async Task<PatientResultReportDto> Handle(
        PrintPatientResultReportCommand request,
        CancellationToken cancellationToken)
    {
        var order = _db.Set<PatientOrder>()
            .FirstOrDefault(candidate => candidate.Id == request.OrderId)
            ?? throw new NotFoundException(nameof(PatientOrder), request.OrderId);

        var patient = _db.Set<Patient>()
            .FirstOrDefault(candidate => candidate.Id == order.PatientId)
            ?? throw new NotFoundException(nameof(Patient), order.PatientId.Value);

        var tests = _db.Set<OrderTest>()
            .Where(test => test.OrderId == order.Id)
            .OrderBy(test => test.ArrangementNumber)
            .ToArray();

        // The reference system prints only the results that carry a value, and
        // it refuses the print when none of them was verified.
        var printable = tests.Where(test => test.Result is not null).ToArray();

        if (printable.Length == 0)
        {
            throw new NotFoundException(nameof(OrderTest), request.OrderId);
        }

        foreach (var test in printable)
        {
            test.RequireReviewed();
        }

        var settings = _db.Set<LaboratorySettings>().FirstOrDefault();

        // The settlement gate: the laboratory may require the account of an
        // order to be settled before its result is printed.
        SettlementGate.EnsureSettled(_db, order, settings);

        var subGroupNames = _db.Set<ClinicalSubGroup>()
            .ToDictionary(subGroup => subGroup.Code, subGroup => subGroup.Name);

        var sections = printable
            .GroupBy(test => test.SubGroupCode)
            .OrderBy(group => group.Key)
            .Select(group => new PatientResultSectionDto(
                group.Key,
                subGroupNames.TryGetValue(group.Key, out var name) ? name : group.Key.ToString(System.Globalization.CultureInfo.InvariantCulture),
                group
                    .Select(test => new PatientResultRowDto(
                        test.TestName ?? test.TestSimpleName,
                        test.Result?.Text,
                        test.TestUnit,
                        test.ReferenceSnapshot?.Interval.RangeText,
                        ResultFlagRenderer.Render(
                            test.Classification,
                            settings?.FlagRenderingMode ?? LaboratorySettings.FlagRenderingWord),
                        test.ResultCasePrint))
                    .ToArray()))
            .ToArray();

        var now = _clock.UtcNow;
        var operatorName = _currentUser.OperatorName ?? "unknown";
        var operatorId = _currentUser.OperatorId;
        var reportingDate = now.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);

        var appearance = ReportAppearance.Of(settings);

        var document = _reportRenderer.RenderLaboratoryReport(new ReportRenderRequest(
            "LABORATORY REPORT",
            null,
            patient.Name,
            order.LegacyIdentifier?.Value,
            patient.Sex.ToString(),
            patient.Age?.ToString(System.Globalization.CultureInfo.InvariantCulture),
            order.RequestDate.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture),
            reportingDate,
            settings?.GlobalHeaderText,
            LaboratoryReportBuilder.FooterOf(settings, reportingDate, patient.Name),
            sections
                .Select(section => new ReportSection(
                    section.SubGroupName,
                    section.Rows
                        .Select(row => new ReportRow(new[]
                        {
                            row.TestName,
                            row.Result ?? string.Empty,
                            row.Unit ?? string.Empty,
                            row.ReferenceRangeText ?? string.Empty,
                            row.Classification ?? string.Empty,
                            row.CasePrint ?? string.Empty,
                        }))
                        .ToArray()))
                .ToArray(),
            settings?.DoctorSignature,
            settings?.DoctorName,
            settings?.ThanksText,
            settings?.LabLogoPath,
            settings?.ReportLogoPath,
            settings?.LogoWidthPx,
            settings?.LogoHeightPx,
            request.Category,
            settings?.HeadingMode ?? ReportHeadingMode.All,
            appearance.Layout,
            appearance.Identity,
            order.TreatingPhysicianCode));

        // The sequence number is allocated before the document is produced, so
        // that a gap in the series reveals a report that was never issued.
        var sequenceNumber = _printSequence.Next();

        var exported = await _pdfExporter.ExportAsync(
            document,
            request.DestinationDirectory,
            cancellationToken);

        foreach (var test in printable)
        {
            test.MarkPrinted(operatorName, now, sequenceNumber, operatorId);

            var audit = PrintAudit.Create(
                test.Id,
                operatorName,
                now,
                sequenceNumber,
                request.Category);

            _unitOfWork.Update(test);
            _unitOfWork.Add(audit);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return new PatientResultReportDto(
            order.Id,
            patient.Name,
            order.LegacyIdentifier?.Value,
            sequenceNumber,
            exported.FileName,
            exported.FullPath,
            request.Category.ToString(),
            sections,
            exported.Print);
    }
}
