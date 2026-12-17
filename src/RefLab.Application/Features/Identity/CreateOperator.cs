using MediatR;
using RefLab.Application.Abstractions;
using RefLab.Application.Behaviors;
using RefLab.Application.Common;
using RefLab.Application.Features.Identity;
using RefLab.Domain.Exceptions;
using RefLab.Domain.Identity;

namespace RefLab.Application.Features.Identity;

/// <summary>
/// Creates an operator account.
/// </summary>
public sealed record CreateOperatorCommand(
    string Name,
    string Password,
    string? RoleCaption,
    bool IsAdministrator,
    IReadOnlyList<string> Permissions) : IRequest<OperatorDto>, IRequirePermission, IRequireInternalAccess
{
    /// <inheritdoc />
    public Permission Permission => Permission.ManageOperators;
}

/// <summary>
/// Handles the creation of an operator account.
/// </summary>
public sealed class CreateOperatorHandler : IRequestHandler<CreateOperatorCommand, OperatorDto>
{
    private readonly IAppDbContext _db;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IPasswordHasher _passwordHasher;

    /// <summary>Initialises a new handler.</summary>
    public CreateOperatorHandler(IAppDbContext db, IUnitOfWork unitOfWork, IPasswordHasher passwordHasher)
    {
        _db = db;
        _unitOfWork = unitOfWork;
        _passwordHasher = passwordHasher;
    }

    /// <inheritdoc />
    public async Task<OperatorDto> Handle(CreateOperatorCommand request, CancellationToken cancellationToken)
    {
        try
        {
            PasswordPolicy.Validate(request.Password);
        }
        catch (WeakPasswordException exception)
        {
            throw new RequestValidationException(new[] { exception.Message });
        }

        var normalizedName = request.Name.Trim();

        // See SignIn.cs: the upper-cased comparison is the form EF Core can
        // translate, and it keeps the matching case-insensitive.
        var comparisonName = normalizedName.ToUpper();

        var duplicate = _db.Set<Operator>()
            .Any(candidate => candidate.Name.ToUpper() == comparisonName);

        if (duplicate)
        {
            throw new ConflictException($"An operator named '{normalizedName}' already exists.");
        }

        // The protected administrator account of the laboratory is created by
        // the owner-run provisioning path and not from the screen, so that
        // its credential is never typed into a form that another operator
        // could observe. An ordinary account may not take its name.
        if (ProtectedAccountPolicy.IsProtectedName(normalizedName))
        {
            throw new ConflictException(
                $"The operator name '{normalizedName}' is reserved for the protected administrator account of the laboratory.");
        }

        // The allocation is expressed in a form every provider can
        // translate: the maximum of a nullable projection is null for an
        // empty table, and the default-if-empty form of LINQ is not
        // translatable by Entity Framework Core.
        var nextId = (_db.Set<Operator>()
            .Select(candidate => (int?)candidate.Id)
            .Max() ?? 0) + 1;

        var @operator = Operator.Create(nextId, normalizedName, _passwordHasher.Hash(request.Password), request.RoleCaption);

        @operator.SetAdministrator(request.IsAdministrator);

        foreach (var permission in request.Permissions)
        {
            if (!Enum.TryParse<Permission>(permission, ignoreCase: true, out var parsed))
            {
                throw new RequestValidationException(new[] { $"'{permission}' is not a known permission." });
            }

            @operator.Grant(parsed);
        }

        _unitOfWork.Add(@operator);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return OperatorDto.FromDomain(@operator);
    }
}
