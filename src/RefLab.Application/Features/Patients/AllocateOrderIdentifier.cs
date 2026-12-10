using MediatR;
using RefLab.Application.Abstractions;
using RefLab.Application.Common;
using RefLab.Application.Features.Patients;
using RefLab.Domain.Rules;

namespace RefLab.Application.Features.Patients;

/// <summary>
/// Allocates the composite order identifier for a laboratory order.
/// </summary>
/// <remarks>
/// <para>
/// Legacy evidence: the identifier is 13 characters long. In the legacy
/// multi-branch product its ninth position carried the branch code; the
/// laboratory is now single-site, so the position is no longer used and the
/// freed position is absorbed by the adjacent segment whose meaning was never
/// established.
/// </para>
/// <para>
/// The semantics of the leading segment, the middle segment and the trailing
/// character were never established, so the caller supplies them verbatim.
/// </para>
/// <para>
/// <b>The positional order of the segments is the identifier's contract.</b>
/// The segments are declared here in the same order as
/// <see cref="AttachOrderIdentifierCommand"/> and as
/// <see cref="IdentifierAllocator.Allocate"/>: the leading segment, the person
/// key, the middle segment, the display code and the trailing character. The
/// query used to declare the first two the other way round, which meant that a
/// caller that constructed it positionally — which is how the presentation
/// layer constructs every other command — silently transposed positions 1-2
/// and 3-4 and reproduced the accession transposition the product exists to
/// prevent. The order is therefore the same everywhere, and the round-trip
/// test pins it down.
/// </para>
/// </remarks>
public sealed record AllocateOrderIdentifierQuery(
    string LeadingSegment,
    string PersonKey,
    string MiddleSegment,
    string DisplayCode,
    char TrailingCharacter = '0') : IRequest<OrderIdentifierDto>;

/// <summary>
/// Handles the allocation of the composite order identifier.
/// </summary>
public sealed class AllocateOrderIdentifierHandler
    : IRequestHandler<AllocateOrderIdentifierQuery, OrderIdentifierDto>
{
    /// <inheritdoc />
    public Task<OrderIdentifierDto> Handle(
        AllocateOrderIdentifierQuery request,
        CancellationToken cancellationToken)
    {
        // The segments are handed to the domain in the published positional
        // order, so that the identifier the domain assembles is the identifier
        // the operator typed.
        var identifier = IdentifierAllocator.Allocate(
            request.LeadingSegment,
            request.PersonKey,
            request.MiddleSegment,
            request.DisplayCode,
            request.TrailingCharacter);

        var dto = new OrderIdentifierDto(
            identifier.Value,
            identifier.PersonKey,
            identifier.DisplayCode,
            identifier.TrailingCharacter.ToString());

        return Task.FromResult(dto);
    }
}
