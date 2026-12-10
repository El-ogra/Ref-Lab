using System.Diagnostics.CodeAnalysis;
using MediatR;
using Microsoft.Extensions.Logging;
using RefLab.Application.Abstractions;
using RefLab.Application.Common;
using RefLab.Application.Features.Identity;
using RefLab.Domain.Auditing;
using RefLab.Domain.Enums;
using RefLab.Domain.Identity;

namespace RefLab.Application.Features.Identity;

/// <summary>
/// Signs an operator into the laboratory.
/// </summary>
public sealed record SignInCommand(string OperatorName, string Password) : IRequest<SignInResultDto>
{
    /// <summary>
    /// The message that every refused sign-in carries.
    /// </summary>
    /// <remarks>
    /// <para>
    /// An unknown operator, a wrong password, an inactive account and an
    /// attempt that the throttle has refused are all reported with this one
    /// message. The sign-in screen therefore cannot be used to discover which
    /// operator names exist, and the refusal carries no information beyond the
    /// fact that the sign-in failed.
    /// </para>
    /// <para>
    /// The reason for the refusal is recorded in the log instead, where the
    /// administrator of the laboratory can read it.
    /// </para>
    /// </remarks>
    public const string FailureMessage = "The operator name or the password is incorrect.";
}

/// <summary>
/// Handles the operator sign-in.
/// </summary>
/// <remarks>
/// <para>
/// The handler is written so that a caller cannot tell the causes of a
/// refusal apart: they all raise the same exception with the same message,
/// they all cost the same time, and the failure itself is recorded in the
/// log.
/// </para>
/// <para>
/// The reason a refusal is recorded rather than shown is that the reasons
/// are exactly what an attacker is looking for. The operator roster is not
/// public, and telling a caller that an account exists but is inactive
/// hands out the roster one name at a time.
/// </para>
/// </remarks>
public sealed class SignInHandler : IRequestHandler<SignInCommand, SignInResultDto>
{
    private readonly IAppDbContext _db;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IPasswordHasher _passwordHasher;
    private readonly ISignInThrottle _throttle;
    private readonly IClock _clock;
    private readonly ILogger<SignInHandler> _logger;

    /// <summary>Initialises a new handler.</summary>
    public SignInHandler(
        IAppDbContext db,
        IUnitOfWork unitOfWork,
        IPasswordHasher passwordHasher,
        ISignInThrottle throttle,
        IClock clock,
        ILogger<SignInHandler> logger)
    {
        _db = db;
        _unitOfWork = unitOfWork;
        _passwordHasher = passwordHasher;
        _throttle = throttle;
        _clock = clock;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<SignInResultDto> Handle(SignInCommand request, CancellationToken cancellationToken)
    {
        var normalizedName = request.OperatorName.Trim();

        // The comparison is made on the upper-cased form of the name. EF Core
        // cannot translate the string.Equals overload that takes a
        // StringComparison into SQL, so the case-insensitive match is
        // expressed in a form every provider can translate.
        var comparisonName = normalizedName.ToUpper();

        // The throttle is consulted before the credentials are examined, so
        // that an attempt that has been slowed down is refused even when the
        // password is right. The refusal is the same refusal as any other, so
        // the throttle cannot be detected from the outside either.
        //
        // The throttle counts the name as it was typed and normalises it
        // itself, so that the count is the same whatever the case of the
        // name is.
        var throttled = _throttle.IsBlocked(normalizedName);

        var @operator = _db.Set<Operator>()
            .FirstOrDefault(candidate => candidate.Name.ToUpper() == comparisonName);

        if (@operator is null)
        {
            // The hash is still verified, against a dummy value, so that the
            // refusal of an unknown operator takes the same time as the
            // refusal of a wrong password: the time a refusal takes must not
            // tell the caller which operator names exist.
            _passwordHasher.VerifyDummy(request.Password);

            Refuse(normalizedName, throttled ? "the attempt is throttled" : "the operator is unknown");
        }

        // The password is verified before the account is examined, so that an
        // inactive account costs the same as a wrong password.
        var passwordAccepted = _passwordHasher.Verify(request.Password, @operator.PasswordHash);

        if (throttled)
        {
            Refuse(normalizedName, "the attempt is throttled");
        }

        if (!passwordAccepted)
        {
            Refuse(normalizedName, "the password is incorrect");
        }

        if (!@operator.IsActive)
        {
            Refuse(normalizedName, "the account is not active");
        }

        // The operator is known to the laboratory, so the failed attempts
        // counted against the name are cleared.
        _throttle.RecordSuccess(normalizedName);

        var now = _clock.UtcNow;

        @operator.RecordAttendanceStart(now);
        @operator.RecordLastVisit(now);

        var attendance = AttendanceEntry.Create(
            @operator.Id,
            @operator.Name,
            AttendanceEventType.StartedWork,
            now);

        _unitOfWork.Update(@operator);
        _unitOfWork.Add(attendance);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return new SignInResultDto(OperatorDto.FromDomain(@operator), now);
    }

    /// <summary>
    /// Records the failed attempt and refuses the sign-in.
    /// </summary>
    /// <param name="operatorName">The name the attempt was made with.</param>
    /// <param name="reason">The reason, for the audit trail.</param>
    /// <remarks>
    /// The attempted password is never recorded. The entry is a security
    /// record of a refused attempt, and a credential must never reach it.
    /// </remarks>
    [DoesNotReturn]
    private void Refuse(string operatorName, string reason)
    {
        _throttle.RecordFailure(operatorName);

        _logger.LogWarning(
            "A sign-in attempt for the operator {OperatorName} from {Source} was refused: {Reason}.",
            operatorName,
            _throttle.Source,
            reason);

        throw new ForbiddenException(SignInCommand.FailureMessage);
    }
}
