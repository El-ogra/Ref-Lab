using FluentValidation;
using RefLab.Application.Features.Parties;

namespace RefLab.Application.Validation;

/// <summary>
/// Validates the treating-physician request.
/// </summary>
public sealed class ManageTreatingPhysiciansValidator : AbstractValidator<ManageTreatingPhysiciansCommand>
{
    /// <summary>Initialises a new validator.</summary>
    public ManageTreatingPhysiciansValidator()
    {
        RuleFor(request => request.Id)
            .GreaterThan(0)
            .WithMessage("The physician identifier must be a positive integer.");

        RuleFor(request => request.Code)
            .NotEmpty()
            .WithMessage("The physician code is required.");

        RuleFor(request => request.Name)
            .NotEmpty()
            .WithMessage("The physician name is required.");
    }
}

/// <summary>
/// Validates the referring-party request.
/// </summary>
public sealed class ManageReferringPartiesValidator : AbstractValidator<ManageReferringPartiesCommand>
{
    /// <summary>Initialises a new validator.</summary>
    public ManageReferringPartiesValidator()
    {
        RuleFor(request => request.Id)
            .GreaterThan(0)
            .WithMessage("The party identifier must be a positive integer.");

        RuleFor(request => request.Code)
            .NotEmpty()
            .WithMessage("The party code is required.");

        RuleFor(request => request.Name)
            .NotEmpty()
            .WithMessage("The party name is required.");

        RuleFor(request => request.CommissionRate)
            .InclusiveBetween(0m, 100m)
            .When(request => request.CommissionRate.HasValue)
            .WithMessage("The commission rate must be between zero and one hundred per cent.");

        RuleFor(request => request.SpecialLimit)
            .GreaterThanOrEqualTo(0m)
            .WithMessage("A special limit cannot be negative.");
    }
}

/// <summary>
/// Validates the activation request of a referring party.
/// </summary>
public sealed class SetReferringPartyActivationValidator
    : AbstractValidator<SetReferringPartyActivationCommand>
{
    /// <summary>Initialises a new validator.</summary>
    public SetReferringPartyActivationValidator()
    {
        RuleFor(request => request.Id)
            .GreaterThan(0)
            .WithMessage("The party identifier must be a positive integer.");
    }
}

/// <summary>
/// Validates the treating-physician listing request.
/// </summary>
public sealed class GetTreatingPhysiciansValidator : AbstractValidator<GetTreatingPhysiciansQuery>
{
    /// <summary>Initialises a new validator.</summary>
    public GetTreatingPhysiciansValidator()
    {
        RuleFor(request => request.Name)
            .MaximumLength(40)
            .When(request => request.Name is not null)
            .WithMessage("The physician name filter cannot be longer than 40 characters.");
    }
}

/// <summary>
/// Validates the price-list listing request.
/// </summary>
public sealed class GetPriceListsValidator : AbstractValidator<GetPriceListsQuery>
{
    /// <summary>Initialises a new validator.</summary>
    public GetPriceListsValidator()
    {
        RuleFor(request => request.PriceListName)
            .MaximumLength(40)
            .When(request => request.PriceListName is not null)
            .WithMessage("The price-list name filter cannot be longer than 40 characters.");
    }
}

/// <summary>
/// Validates the price-list request.
/// </summary>
public sealed class ManagePriceListsValidator : AbstractValidator<ManagePriceListsCommand>
{
    /// <summary>Initialises a new validator.</summary>
    public ManagePriceListsValidator()
    {
        RuleFor(request => request.Id)
            .GreaterThan(0)
            .WithMessage("The price-list identifier must be a positive integer.");

        RuleFor(request => request.PriceListName)
            .NotEmpty()
            .WithMessage("The price-list name is required.");

        RuleFor(request => request.TestSimpleName)
            .NotEmpty()
            .WithMessage("The analyte name is required.");

        RuleFor(request => request.Price)
            .GreaterThanOrEqualTo(0m)
            .WithMessage("A price cannot be negative.");
    }
}

/// <summary>
/// Validates the price-list printing request.
/// </summary>
public sealed class PrintPriceListValidator : AbstractValidator<PrintPriceListCommand>
{
    /// <summary>Initialises a new validator.</summary>
    public PrintPriceListValidator()
    {
        RuleFor(request => request.PriceListName)
            .NotEmpty()
            .WithMessage("The price-list name is required.");

        RuleFor(request => request.DestinationDirectory)
            .NotEmpty()
            .WithMessage("The destination directory is required.");
    }
}
