using MediatR;
using RefLab.Application.Abstractions;
using RefLab.Application.Common;
using RefLab.Application.Features.Auditing;
using RefLab.Domain.Auditing;
using RefLab.Domain.Identity;

namespace RefLab.Application.Features.Auditing;

/// <summary>
/// Reads the attendance register back, paged, for the administrator.
/// </summary>
/// <remarks>
/// The register is the laboratory's record of its own operators. Like the
/// print audit of the whole laboratory, it is an administrator's view and is
/// gated in the handler, where the scope of the request is visible.
/// </remarks>
public sealed record GetAttendanceRegisterQuery(
    DateTimeOffset? From,
    DateTimeOffset? To,
    int? OperatorId,
    PageRequest Page) : IRequest<PagedResult<AttendanceEntryDto>>;

/// <summary>
/// Handles the attendance register query.
/// </summary>
public sealed class GetAttendanceRegisterHandler
    : IRequestHandler<GetAttendanceRegisterQuery, PagedResult<AttendanceEntryDto>>
{
    private readonly IAppDbContext _db;
    private readonly ICurrentUser _currentUser;

    /// <summary>Initialises a new handler.</summary>
    public GetAttendanceRegisterHandler(IAppDbContext db, ICurrentUser currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    /// <inheritdoc />
    public Task<PagedResult<AttendanceEntryDto>> Handle(
        GetAttendanceRegisterQuery request,
        CancellationToken cancellationToken)
    {
        if (!_currentUser.HasPermission(Permission.ManageSettings))
        {
            throw new ForbiddenException(
                "The operation requires the 'ManageSettings' permission.");
        }

        // The period and the identity filters are applied after the register
        // has been read: SQLite cannot translate a comparison on a
        // datetimeoffset column, and the register is a small desk record.
        var entries = _db.Set<AttendanceEntry>().ToArray();

        if (request.From.HasValue)
        {
            entries = entries.Where(entry => entry.OccurredAt >= request.From.Value).ToArray();
        }

        if (request.To.HasValue)
        {
            entries = entries.Where(entry => entry.OccurredAt <= request.To.Value).ToArray();
        }

        if (request.OperatorId.HasValue)
        {
            entries = entries.Where(entry => entry.OperatorId == request.OperatorId.Value).ToArray();
        }

        var ordered = entries
            .OrderByDescending(entry => entry.OccurredAt)
            .ToArray();

        var items = ordered
            .Skip(request.Page.Skip)
            .Take(request.Page.Take)
            .Select(AttendanceEntryDto.FromDomain)
            .ToArray();

        return Task.FromResult(new PagedResult<AttendanceEntryDto>(
            items,
            ordered.Length,
            request.Page.PageNumber,
            request.Page.PageSize));
    }
}
