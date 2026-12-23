using MediatR;
using RefLab.Application.Abstractions;
using RefLab.Application.Behaviors;
using RefLab.Application.Common;
using RefLab.Application.Features.Billing;
using RefLab.Application.Features.Patients;
using RefLab.Domain.Auditing;
using RefLab.Domain.Configuration;
using RefLab.Domain.Enums;
using RefLab.Domain.Identity;
using RefLab.Domain.Patients;

namespace RefLab.Application.Features.Results;

/// <summary>
/// The outcome of printing a laboratory report.
/// </summary>
public sealed record PrintResultReportDto(
    Guid OrderTestId,
    long SequenceNumber,
    string FileName,
    string FullPath,
    string Category,
    PrintOutcome? Print = null);

/// <summary>
/// Prints a laboratory report for a reviewed result.
/// </summary>
public sealed record PrintResultReportCommand(
    Guid OrderTestId,
    ReportCategory Category,
    string DestinationDirectory) : IRequest<PrintResultReportDto>, IRequirePermission
{
    /// <summary>
    /// The standard comment of a specimen that was taken outside the laboratory.
    /// </summary>
    /// <remarks>
    /// The reference system prints exactly this sentence under the result of a
    /// specimen that was collected away from the laboratory.
    /// </remarks>
    public const string SampleOutsideLabComment = "Sample taken outside lab.";

    /// <inheritdoc />
    public Permission Permission => Permission.PrintReports;
}

/// <summary>
/// Handles the printing of a laboratory report.
/// </summary>
public sealed class PrintResultReportHandler : IRequestHandler<PrintResultReportCommand, PrintResultReportDto>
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
    public PrintResultReportHandler(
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
    public async Task<PrintResultReportDto> Handle(
        PrintResultReportCommand request,
        CancellationToken cancellationToken)
    {
        var orderTest = _db.Set<OrderTest>()
            .FirstOrDefault(candidate => candidate.Id == request.OrderTestId)
            ?? throw new NotFoundException(nameof(OrderTest), request.OrderTestId);

        orderTest.RequireReviewed();

        var order = _db.Set<PatientOrder>()
            .FirstOrDefault(candidate => candidate.Id == orderTest.OrderId)
            ?? throw new NotFoundException(nameof(PatientOrder), orderTest.OrderId);

        var patient = _db.Set<Patient>()
            .FirstOrDefault(candidate => candidate.Id == order.PatientId)
            ?? throw new NotFoundException(nameof(Patient), order.PatientId.Value);

        var now = _clock.UtcNow;
        var operatorName = _currentUser.OperatorName ?? "unknown";
        var operatorId = _currentUser.OperatorId;

        // The laboratory settings carry the branding of the printed document.
        var settings = _db.Set<LaboratorySettings>().FirstOrDefault();

        // The settlement gate: the laboratory may require the account of an
        // order to be settled before its result is printed.
        SettlementGate.EnsureSettled(_db, order, settings);

        var document = _reportRenderer.RenderLaboratoryReport(
            LaboratoryReportBuilder.Build(orderTest, order, patient, settings, request.Category, now, _culture.Current));

        // The sequence number is allocated before the document is produced, so
        // that a gap in the series reveals a report that was never issued.
        var sequenceNumber = _printSequence.Next();

        var exported = await _pdfExporter.ExportAsync(
            document,
            request.DestinationDirectory,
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

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return new PrintResultReportDto(
            orderTest.Id,
            sequenceNumber,
            exported.FileName,
            exported.FullPath,
            request.Category.ToString(),
            exported.Print);
    }
}
