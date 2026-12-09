using MediatR;
using RefLab.Application.Abstractions;
using RefLab.Application.Behaviors;
using RefLab.Application.Common;
using RefLab.Domain.ClinicalKnowledge;
using RefLab.Domain.Enums;
using RefLab.Domain.Identity;

namespace RefLab.Application.Features.Catalogue;

/// <summary>
/// The outcome vocabulary of a qualitative test, and the interpretation the
/// laboratory assigns to each of its outcomes.
/// </summary>
/// <remarks>
/// <para>
/// A qualitative test answers in words, and the wording and its meaning belong
/// to the laboratory that runs the test. The same word means different things on
/// different tests, which is why the interpretation is held against the outcome
/// of that test and is looked up among the outcomes of the test that was asked
/// about.
/// </para>
/// </remarks>
public sealed record TestOutcomeDto(
    int Id,
    string OutcomeText,
    OutcomeClassification Classification,
    int DisplayOrder,
    bool IsActive,
    CatalogueReviewState ReviewState,
    CatalogueDataOrigin Origin)
{
    /// <summary>Projects an outcome onto its DTO.</summary>
    public static TestOutcomeDto FromDomain(TestOutcome outcome) =>
        new(
            outcome.Id,
            outcome.OutcomeText,
            outcome.Classification,
            outcome.DisplayOrder,
            outcome.IsActive,
            outcome.ReviewState,
            outcome.Origin);
}

/// <summary>
/// The outcome vocabulary of one test.
/// </summary>
public sealed record TestOutcomeVocabularyDto(
    int TestCode,
    IReadOnlyList<TestOutcomeDto> Outcomes);

/// <summary>
/// Adds an outcome to the vocabulary of a qualitative test, or amends one.
/// </summary>
/// <remarks>
/// <para>
/// The command adds the outcome the laboratory configured, with the
/// interpretation it assigned to it. It never decides what a wording means and
/// it never carries the interpretation of another test into this one.
/// </para>
/// </remarks>
public sealed record ManageTestOutcomesCommand(
    int TestCode,
    string? OutcomeText = null,
    OutcomeClassification? Classification = null,
    int? DisplayOrder = null,
    int? OutcomeId = null,
    bool? Approve = null,
    string? ApprovedBy = null) : IRequest<TestOutcomeVocabularyDto>, IRequirePermission
{
    /// <inheritdoc />
    public Permission Permission => Permission.ManageTestCatalogue;
}

/// <summary>
/// Handles the ManageTestOutcomes use case.
/// </summary>
public sealed class ManageTestOutcomesHandler
    : IRequestHandler<ManageTestOutcomesCommand, TestOutcomeVocabularyDto>
{
    private readonly IAppDbContext _db;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IClock _clock;

    /// <summary>Initialises a new handler.</summary>
    public ManageTestOutcomesHandler(
        IAppDbContext db,
        IUnitOfWork unitOfWork,
        IClock clock)
    {
        _db = db;
        _unitOfWork = unitOfWork;
        _clock = clock;
    }

    /// <inheritdoc />
    public async Task<TestOutcomeVocabularyDto> Handle(
        ManageTestOutcomesCommand request,
        CancellationToken cancellationToken)
    {
        var outcomes = _db.Set<TestOutcome>()
            .Where(outcome => outcome.TestCode == request.TestCode)
            .OrderBy(outcome => outcome.DisplayOrder)
            .ThenBy(outcome => outcome.Id)
            .ToArray();

        var outcome = request.OutcomeId.HasValue
            ? outcomes.FirstOrDefault(candidate => candidate.Id == request.OutcomeId.Value)
            : outcomes.FirstOrDefault(candidate =>
                string.Equals(candidate.OutcomeText, request.OutcomeText, StringComparison.OrdinalIgnoreCase));

        if (outcome is null)
        {
            if (string.IsNullOrWhiteSpace(request.OutcomeText))
            {
                throw new RequestValidationException(new[]
                {
                    "The wording of the outcome is required.",
                });
            }

            var nextId = outcomes.Length == 0
                ? 1
                : outcomes.Max(candidate => candidate.Id) + 1;

            outcome = TestOutcome.Create(
                nextId,
                request.TestCode,
                request.OutcomeText,
                request.Classification ?? OutcomeClassification.Unclassified,
                request.DisplayOrder ?? outcomes.Length + 1);

            _unitOfWork.Add(outcome);
        }
        else
        {
            if (request.Classification.HasValue)
            {
                outcome.SetClassification(request.Classification.Value);
            }

            if (request.DisplayOrder.HasValue)
            {
                outcome.SetDisplayOrder(request.DisplayOrder.Value);
            }

            _unitOfWork.Update(outcome);
        }

        if (request.Approve == true)
        {
            outcome.Approve(
                _clock.UtcNow,
                request.ApprovedBy ?? throw new RequestValidationException(new[]
                {
                    "The name of the person who approves the outcome is required.",
                }));
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var refreshed = _db.Set<TestOutcome>()
            .Where(candidate => candidate.TestCode == request.TestCode)
            .OrderBy(candidate => candidate.DisplayOrder)
            .ThenBy(candidate => candidate.Id)
            .Select(candidate => TestOutcomeDto.FromDomain(candidate))
            .ToArray();

        return new TestOutcomeVocabularyDto(request.TestCode, refreshed);
    }
}
