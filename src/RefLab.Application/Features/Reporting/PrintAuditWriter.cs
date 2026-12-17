using RefLab.Application.Abstractions;
using RefLab.Domain.Auditing;
using RefLab.Domain.Enums;

namespace RefLab.Application.Features.Reporting;

/// <summary>
/// Writes the audit record of a printed document.
/// </summary>
/// <remarks>
/// <para>
/// Every document the laboratory issues leaves a record: who printed it, when,
/// which document it was and the number it carries. The record is what lets
/// the administrator establish who printed what, how many times and when.
/// </para>
/// <para>
/// The writer is the single place that writes the record, so that every
/// document producer records the same things in the same way.
/// </para>
/// </remarks>
public sealed class PrintAuditWriter
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IPrintSequenceGenerator _sequence;
    private readonly ICurrentUser _currentUser;
    private readonly IClock _clock;

    /// <summary>Initialises a new writer.</summary>
    public PrintAuditWriter(
        IUnitOfWork unitOfWork,
        IPrintSequenceGenerator sequence,
        ICurrentUser currentUser,
        IClock clock)
    {
        _unitOfWork = unitOfWork;
        _sequence = sequence;
        _currentUser = currentUser;
        _clock = clock;
    }

    /// <summary>
    /// Writes the audit record of a printed document.
    /// </summary>
    /// <param name="orderTestId">
    /// The order test the document belongs to, when it belongs to one.
    /// </param>
    /// <param name="category">The commercial category the document is filed under.</param>
    /// <param name="documentKind">The kind of the document.</param>
    /// <param name="sequenceNumber">
    /// The number the document carries, when it already carries one.
    /// </param>
    public async Task WriteAsync(
        Guid? orderTestId,
        ReportCategory category,
        string documentKind,
        long? sequenceNumber = null)
    {
        var audit = PrintAudit.Create(
            orderTestId,
            _currentUser.OperatorName ?? "unknown",
            _clock.UtcNow,
            sequenceNumber ?? _sequence.Next(),
            category,
            documentKind);

        _unitOfWork.Add(audit);

        await _unitOfWork.SaveChangesAsync();
    }
}
