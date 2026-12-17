using MediatR;
using RefLab.Application.Abstractions;
using RefLab.Application.Behaviors;
using RefLab.Application.Common;
using RefLab.Domain.ClinicalKnowledge;
using RefLab.Domain.Identity;

namespace RefLab.Application.Features.Catalogue;

/// <summary>
/// A comment the laboratory registered against an analyte.
/// </summary>
public sealed record TestCommentDto(int Id, int TestCode, string Text)
{
    /// <summary>Projects a comment onto its DTO.</summary>
    public static TestCommentDto FromDomain(TestComment comment) =>
        new(comment.Id, comment.TestCode, comment.Text);
}

/// <summary>
/// Registers a comment against an analyte, or amends the text of one.
/// </summary>
/// <remarks>
/// The comment is offered to the operator in a drop-down under the result, so
/// that the bench does not retype the same sentence every day.
/// </remarks>
public sealed record ManageTestCommentsCommand(int Id, int TestCode, string Text)
    : IRequest<TestCommentDto>, IRequirePermission
{
    /// <inheritdoc />
    public Permission Permission => Permission.ManageTestCatalogue;
}

/// <summary>
/// Removes a comment from the register.
/// </summary>
public sealed record DeleteTestCommentCommand(int Id) : IRequest<NoResult>, IRequirePermission
{
    /// <inheritdoc />
    public Permission Permission => Permission.ManageTestCatalogue;
}

/// <summary>
/// Returns the comments registered against an analyte.
/// </summary>
public sealed record GetTestCommentsQuery(int TestCode) : IRequest<IReadOnlyList<TestCommentDto>>;

/// <summary>
/// Handles the ManageTestComments use case.
/// </summary>
public sealed class ManageTestCommentsHandler : IRequestHandler<ManageTestCommentsCommand, TestCommentDto>
{
    private readonly IAppDbContext _db;
    private readonly IUnitOfWork _unitOfWork;

    /// <summary>Initialises a new handler.</summary>
    public ManageTestCommentsHandler(IAppDbContext db, IUnitOfWork unitOfWork)
    {
        _db = db;
        _unitOfWork = unitOfWork;
    }

    /// <inheritdoc />
    public async Task<TestCommentDto> Handle(
        ManageTestCommentsCommand request,
        CancellationToken cancellationToken)
    {
        var comment = _db.Set<TestComment>()
            .FirstOrDefault(candidate => candidate.Id == request.Id);

        if (comment is null)
        {
            comment = TestComment.Create(request.Id, request.TestCode, request.Text);

            _unitOfWork.Add(comment);
        }
        else
        {
            comment.SetText(request.Text);

            _unitOfWork.Update(comment);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return TestCommentDto.FromDomain(comment);
    }
}

/// <summary>
/// Handles the DeleteTestComment use case.
/// </summary>
public sealed class DeleteTestCommentHandler : IRequestHandler<DeleteTestCommentCommand, NoResult>
{
    private readonly IAppDbContext _db;
    private readonly IUnitOfWork _unitOfWork;

    /// <summary>Initialises a new handler.</summary>
    public DeleteTestCommentHandler(IAppDbContext db, IUnitOfWork unitOfWork)
    {
        _db = db;
        _unitOfWork = unitOfWork;
    }

    /// <inheritdoc />
    public async Task<NoResult> Handle(
        DeleteTestCommentCommand request,
        CancellationToken cancellationToken)
    {
        var comment = _db.Set<TestComment>()
            .FirstOrDefault(candidate => candidate.Id == request.Id)
            ?? throw new NotFoundException(nameof(TestComment), request.Id);

        _unitOfWork.Remove(comment);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return new NoResult();
    }
}

/// <summary>
/// Handles the GetTestComments use case.
/// </summary>
public sealed class GetTestCommentsHandler
    : IRequestHandler<GetTestCommentsQuery, IReadOnlyList<TestCommentDto>>
{
    private readonly IAppDbContext _db;

    /// <summary>Initialises a new handler.</summary>
    public GetTestCommentsHandler(IAppDbContext db)
    {
        _db = db;
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<TestCommentDto>> Handle(
        GetTestCommentsQuery request,
        CancellationToken cancellationToken)
    {
        var comments = _db.Set<TestComment>()
            .Where(comment => comment.TestCode == request.TestCode)
            .OrderBy(comment => comment.Id)
            .Select(comment => TestCommentDto.FromDomain(comment))
            .ToArray();

        return Task.FromResult<IReadOnlyList<TestCommentDto>>(comments);
    }
}
