using MediatR;
using RefLab.Application.Abstractions;
using RefLab.Application.Behaviors;
using RefLab.Application.Common;
using RefLab.Domain.Auditing;
using RefLab.Domain.Configuration;
using RefLab.Domain.Enums;
using RefLab.Domain.Identity;
using RefLab.Domain.Patients;
using RefLab.Domain.ValueObjects;

namespace RefLab.Application.Features.Results;

/// <summary>
/// The outcome of entering a result and issuing its report in one action.
/// </summary>
public sealed record EnterResultAndIssueReportDto(
    Guid OrderTestId,
    long SequenceNumber,
    string FileName,
    string FullPath,
    string Category);

/// <summary>
/// Enters a result and issues the report that carries it, as one action.
/// </summary>
/// <remarks>
/// <para>
/// The reference system lets the operator enter a result and take the report
/// that carries it in one step, and the owner has confirmed that this is the
/// intended action. The command therefore performs the whole sequence — enter,
/// confirm as reviewed, issue the report and record the print — and persists
/// it in a single transaction: either the result is entered and the report is
/// issued, or neither happened.
/// </para>
/// <para>
/// The action needs two permissions, because it performs two operations. The
/// request carries the result-entry permission, which the pipeline checks, and
/// the handler checks the report permission itself before it issues anything.
/// </para>
/// </remarks>
public sealed record EnterResultAndIssueReportCommand(
    Guid OrderTestId,
    string Value,
    string? Unit = null,
    string? Comment = null,
    bool? SampleTakenOutsideLab = null,
    ReportCategory Category = ReportCategory.Individual,
    string? DestinationDirectory = null) : IRequest<EnterResultAndIssueReportDto>, IRequirePermission
{
    /// <inheritdoc />
    public Permission Permission => Permission.EnterResults;
}

/// <summary>
/// Handles the combined entry of a result and the issuing of its report.
/// </summary>
public sealed class EnterResultAndIssueReportHandler
    : IRequestHandler<EnterResultAndIssueReportCommand, EnterResultAndIssueReportDto>
{
    private readonly IAppDbContext _db;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUser _currentUser;
    private readonly IClock _clock;
    private readonly IReportRenderer _reportRenderer;
    private readonly IPdfExporter _pdfExporter;
    private readonly IPrintSequenceGenerator _printSequence;
    private readonly ICultureProvider _culture;


    /// <summary>Initialises a new handler.</summary>
    public EnterResultAndIssueReportHandler(
        IAppDbContext db,
        IUnitOfWork unitOfWork,
        ICurrentUser currentUser,
        IClock clock,
        IReportRenderer reportRenderer,
        IPdfExporter pdfExporter,
        IPrintSequenceGenerator printSequence,
        ICultureProvider culture)
    {
        _culture = culture;

        _db = db;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
        _clock = clock;
        _reportRenderer = reportRenderer;
        _pdfExporter = pdfExporter;
        _printSequence = printSequence;
    }

    /// <inheritdoc />
    public async Task<EnterResultAndIssueReportDto> Handle(
        EnterResultAndIssueReportCommand request,
        CancellationToken cancellationToken)
    {
        // The action issues a report as well as entering a result, so the
        // operator must hold the report permission as well as the
        // result-entry permission the pipeline has already checked.
        if (!_currentUser.HasPermission(Permission.PrintReports))
        {
            throw new ForbiddenException(
                "The operation requires the 'PrintReports' permission.");
        }

        var orderTest = _db.Set<OrderTest>()
            .FirstOrDefault(candidate => candidate.Id == request.OrderTestId)
            ?? throw new NotFoundException(nameof(OrderTest), request.OrderTestId);

        var order = _db.Set<PatientOrder>()
            .FirstOrDefault(candidate => candidate.Id == orderTest.OrderId)
            ?? throw new NotFoundException(nameof(PatientOrder), orderTest.OrderId);

        var patient = _db.Set<Patient>()
            .FirstOrDefault(candidate => candidate.Id == order.PatientId)
            ?? throw new NotFoundException(nameof(Patient), order.PatientId.Value);

        var now = _clock.UtcNow;
        var operatorName = _currentUser.OperatorName ?? "unknown";

        var settings = _db.Set<LaboratorySettings>().FirstOrDefault();

        var operatorId = _currentUser.OperatorId;

        orderTest.EnterResult(ResultValue.Create(request.Value, request.Unit), now, operatorName, null, operatorId);

        if (!string.IsNullOrWhiteSpace(request.Comment))
        {
            orderTest.SetComment(request.Comment, now, operatorName, operatorId);
        }

        if (request.SampleTakenOutsideLab.HasValue)
        {
            orderTest.SetSampleTakenOutsideLab(request.SampleTakenOutsideLab.Value, now, operatorName, operatorId);
        }

        // The report of a result may only be issued once the result has been
        // confirmed as reviewed.
        orderTest.ConfirmReviewed(now, operatorName, operatorId);

        var document = _reportRenderer.RenderLaboratoryReport(
            LaboratoryReportBuilder.Build(orderTest, order, patient, settings, request.Category, now, _culture.Current));

        var sequenceNumber = _printSequence.Next();

        var exported = await _pdfExporter.ExportAsync(
            document,
            request.DestinationDirectory ?? string.Empty,
            cancellationToken);

        orderTest.MarkPrinted(operatorName, now, sequenceNumber, operatorId);

        var audit = PrintAudit.Create(
            orderTest.Id,
            operatorName,
            now,
            sequenceNumber,
            request.Category);

        _unitOfWork.Update(orderTest);
        _unitOfWork.Add(audit);

        // One save, one transaction: the result, the review, the printed flag
        // and the print audit are committed together or not at all.
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return new EnterResultAndIssueReportDto(
            orderTest.Id,
            sequenceNumber,
            exported.FileName,
            exported.FullPath,
            request.Category.ToString());
    }
}
