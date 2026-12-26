using MediatR;
using RefLab.Application.Abstractions;
using RefLab.Application.Common;
using RefLab.Application.Features.Auditing;
using RefLab.Domain.Auditing;
using RefLab.Domain.Identity;

namespace RefLab.Application.Features.Auditing;

/// <summary>
/// Returns the print audit trail for a requested test or for the whole laboratory.
/// </summary>
/// <remarks>
/// <para>
/// The trail has two shapes and they are two different records.
/// </para>
/// <list type="bullet">
/// <item><description>
/// The trail of <b>one test</b> is the record of the documents issued for that
/// test. It is the patient's own record and the reception desk shows it
/// beside the case, so it is open to any signed-in operator.
/// </description></item>
/// <item><description>
/// The trail of <b>the whole laboratory</b> is the administrative audit of every
/// document the laboratory has issued. It is an administrator's record, and
/// it is gated with the permission that governs the printers and the report
/// layout.
/// </description></item>
/// </list>
/// <para>
/// The gate therefore lives in the handler, which can see the scope of the
/// request, and not in the request itself. The refusal is explicit and it
/// names the permission it needs.
/// </para>
/// </remarks>
public sealed record GetPrintAuditTrailQuery(Guid? OrderTestId, PageRequest Page)
    : IRequest<PagedResult<PrintAuditDto>>;

/// <summary>
/// Handles the print audit trail query.
/// </summary>
public sealed class GetPrintAuditTrailHandler
    : IRequestHandler<GetPrintAuditTrailQuery, PagedResult<PrintAuditDto>>
{
    private readonly IAppDbContext _db;
    private readonly ICurrentUser _currentUser;

    /// <summary>Initialises a new handler.</summary>
    public GetPrintAuditTrailHandler(IAppDbContext db, ICurrentUser currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    /// <inheritdoc />
    public Task<PagedResult<PrintAuditDto>> Handle(
        GetPrintAuditTrailQuery request,
        CancellationToken cancellationToken)
    {
        if (request.OrderTestId is null)
        {
            // The trail of the whole laboratory is an administrator's record.
            if (!_currentUser.HasPermission(Permission.ManageSettings))
            {
                throw new ForbiddenException(
                    "The operation requires the 'ManageSettings' permission.");
            }
        }
        else if (!_currentUser.IsAuthenticated)
        {
            // The trail of one test is the patient's own record, and it is
            // read by the bench.
            throw new ForbiddenException(
                "An operator must be signed in to read the print audit trail.");
        }
        else if (!_currentUser.HasPermission(Permission.SearchPatients))
        {
            // The trail of one test names the documents issued for a case of
            // the laboratory, and it carries the identifier of that case. An
            // operator who may not open a case may not read the documents
            // issued for it — the permission that governs the search of a
            // patient governs the reading of its print history.
            throw new ForbiddenException(
                "The operation requires the 'SearchPatients' permission.");
        }

        var query = _db.Set<PrintAudit>().AsQueryable();

        if (request.OrderTestId.HasValue)
        {
            query = query.Where(audit => audit.OrderTestId == request.OrderTestId.Value);
        }

        var totalCount = query.Count();

        var items = query
            .OrderByDescending(audit => audit.PrintedAt)
            .Skip(request.Page.Skip)
            .Take(request.Page.Take)
            .Select(audit => PrintAuditDto.FromDomain(audit))
            .ToArray();

        return Task.FromResult(new PagedResult<PrintAuditDto>(
            items,
            totalCount,
            request.Page.PageNumber,
            request.Page.PageSize));
    }
}
