using MediatR;
using RefLab.Application.Abstractions;
using RefLab.Application.Common;
using RefLab.Application.Features.Auditing;
using RefLab.Domain.Auditing;
using RefLab.Domain.Identity;
using RefLab.Domain.Rules;

namespace RefLab.Application.Features.Auditing;

/// <summary>
/// Returns the overtime and the lateness derived from the attendance register.
/// </summary>
/// <remarks>
/// The rule and all of its numbers are in the domain. The handler only
/// supplies the register and the policy of the installation, and gates the
/// result to the administrator.
/// </remarks>
public sealed record GetAttendanceSummaryQuery(
    DateTimeOffset? From,
    DateTimeOffset? To,
    int? OperatorId) : IRequest<IReadOnlyList<AttendanceDaySummaryDto>>;

/// <summary>
/// Handles the attendance summary query.
/// </summary>
public sealed class GetAttendanceSummaryHandler
    : IRequestHandler<GetAttendanceSummaryQuery, IReadOnlyList<AttendanceDaySummaryDto>>
{
    private readonly IAppDbContext _db;
    private readonly ICurrentUser _currentUser;
    private readonly AttendancePolicy _policy;

    /// <summary>Initialises a new handler.</summary>
    public GetAttendanceSummaryHandler(
        IAppDbContext db,
        ICurrentUser currentUser,
        AttendancePolicy policy)
    {
        _db = db;
        _currentUser = currentUser;
        _policy = policy;
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<AttendanceDaySummaryDto>> Handle(
        GetAttendanceSummaryQuery request,
        CancellationToken cancellationToken)
    {
        if (!_currentUser.HasPermission(Permission.ManageSettings))
        {
            throw new ForbiddenException(
                "The operation requires the 'ManageSettings' permission.");
        }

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

        return Task.FromResult<IReadOnlyList<AttendanceDaySummaryDto>>(
            AttendanceDerivationRule
                .Derive(entries, _policy)
                .Select(AttendanceDaySummaryDto.FromDomain)
                .ToArray());
    }
}
