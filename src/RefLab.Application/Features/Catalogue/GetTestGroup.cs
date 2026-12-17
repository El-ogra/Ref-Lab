using MediatR;
using RefLab.Application.Abstractions;
using RefLab.Application.Common;
using RefLab.Domain.ClinicalKnowledge;

namespace RefLab.Application.Features.Catalogue;

/// <summary>
/// One test of a group of tests.
/// </summary>
public sealed record TestGroupMemberDto(int TestCode, string SimpleName, string Name, int ArrangementNumber);

/// <summary>
/// A group of tests that can be added to a patient in one action.
/// </summary>
/// <param name="SubGroupCode">The code of the group.</param>
/// <param name="Name">The name of the group.</param>
/// <param name="MainTestCode">The test that is the main test of the group.</param>
/// <param name="Members">The tests of the group, in their order.</param>
public sealed record TestGroupDto(
    int SubGroupCode,
    string Name,
    int MainTestCode,
    IReadOnlyList<TestGroupMemberDto> Members);

/// <summary>
/// Returns a group of tests, so that the whole group can be added to a
/// patient in one action.
/// </summary>
/// <remarks>
/// The group is the clinical sub-group of the catalogue: the tests that
/// belong to it, in the order the catalogue holds them, and the test that is
/// the main test of the group.
/// </remarks>
public sealed record GetTestGroupQuery(int SubGroupCode) : IRequest<TestGroupDto>;

/// <summary>
/// Handles the GetTestGroup use case.
/// </summary>
public sealed class GetTestGroupHandler : IRequestHandler<GetTestGroupQuery, TestGroupDto>
{
    private readonly IAppDbContext _db;

    /// <summary>Initialises a new handler.</summary>
    public GetTestGroupHandler(IAppDbContext db)
    {
        _db = db;
    }

    /// <inheritdoc />
    public Task<TestGroupDto> Handle(
        GetTestGroupQuery request,
        CancellationToken cancellationToken)
    {
        var subGroup = _db.Set<ClinicalSubGroup>()
            .FirstOrDefault(candidate => candidate.Code == request.SubGroupCode);

        var members = _db.Set<TestDefinition>()
            .Where(definition => definition.SubGroupCode == request.SubGroupCode && definition.IsActive)
            .OrderBy(definition => definition.ArrangementNumber)
            .ThenBy(definition => definition.Code)
            .ToArray();

        if (members.Length == 0)
        {
            throw new NotFoundException(nameof(TestDefinition), request.SubGroupCode);
        }

        var main = members[0];

        return Task.FromResult(new TestGroupDto(
            request.SubGroupCode,
            subGroup?.Name ?? main.SubGroupName ?? request.SubGroupCode.ToString(System.Globalization.CultureInfo.InvariantCulture),
            main.Code,
            members
                .Select(member => new TestGroupMemberDto(
                    member.Code,
                    member.SimpleName,
                    member.Name,
                    member.ArrangementNumber))
                .ToArray()));
    }
}
