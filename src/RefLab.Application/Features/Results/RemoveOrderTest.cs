using MediatR;
using RefLab.Application.Abstractions;
using RefLab.Application.Behaviors;
using RefLab.Application.Common;
using RefLab.Domain.Auditing;
using RefLab.Domain.Identity;
using RefLab.Domain.Patients;

namespace RefLab.Application.Features.Results;

/// <summary>
/// Removes one requested test from an order.
/// </summary>
/// <remarks>
/// <para>
/// The reference system lets the operator remove a single test from a group
/// that was added to the patient in one action. The removal takes the result
/// and the document of that test with it, so that no orphan is left behind:
/// a removed test leaves no result, no print audit and no history sheet.
/// </para>
/// </remarks>
public sealed record RemoveOrderTestCommand(Guid OrderTestId) : IRequest<RemovedOrderTestDto>, IRequirePermission
{
    /// <inheritdoc />
    public Permission Permission => Permission.OrderTests;
}

/// <summary>
/// The outcome of the removal of a requested test.
/// </summary>
public sealed record RemovedOrderTestDto(Guid OrderTestId, int TestCode, bool HadResult, int RemovedAudits);

/// <summary>
/// Handles the RemoveOrderTest use case.
/// </summary>
public sealed class RemoveOrderTestHandler : IRequestHandler<RemoveOrderTestCommand, RemovedOrderTestDto>
{
    private readonly IAppDbContext _db;
    private readonly IUnitOfWork _unitOfWork;

    /// <summary>Initialises a new handler.</summary>
    public RemoveOrderTestHandler(IAppDbContext db, IUnitOfWork unitOfWork)
    {
        _db = db;
        _unitOfWork = unitOfWork;
    }

    /// <inheritdoc />
    public async Task<RemovedOrderTestDto> Handle(
        RemoveOrderTestCommand request,
        CancellationToken cancellationToken)
    {
        var orderTest = _db.Set<OrderTest>()
            .FirstOrDefault(candidate => candidate.Id == request.OrderTestId)
            ?? throw new NotFoundException(nameof(OrderTest), request.OrderTestId);

        var order = _db.Set<PatientOrder>()
            .FirstOrDefault(candidate => candidate.Id == orderTest.OrderId);

        // The document of the test goes with it: the print audit of a test
        // that is no longer on the order would report a document that the
        // laboratory no longer holds.
        var audits = _db.Set<PrintAudit>()
            .Where(audit => audit.OrderTestId == orderTest.Id)
            .ToArray();

        foreach (var audit in audits)
        {
            _unitOfWork.Remove(audit);
        }

        var hadResult = orderTest.Result is not null;

        order?.RemoveTest(orderTest);

        _unitOfWork.Remove(orderTest);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return new RemovedOrderTestDto(orderTest.Id, orderTest.TestCode, hadResult, audits.Length);
    }
}
