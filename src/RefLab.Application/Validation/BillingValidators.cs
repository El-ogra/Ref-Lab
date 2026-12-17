using FluentValidation;
using RefLab.Application.Features.Billing;

namespace RefLab.Application.Validation;

/// <summary>
/// Validates the referring-party listing request.
/// </summary>
public sealed class GetReferringPartiesValidator : AbstractValidator<GetReferringPartiesQuery>
{
    /// <summary>Initialises a new validator.</summary>
    public GetReferringPartiesValidator()
    {
        RuleFor(request => request.Name)
            .MaximumLength(40)
            .When(request => request.Name is not null)
            .WithMessage("The referring-party name filter cannot be longer than 40 characters.");
    }
}

/// <summary>
/// Validates the payment query.
/// </summary>
public sealed class GetPaymentsValidator : AbstractValidator<GetPaymentsQuery>
{
    /// <summary>Initialises a new validator.</summary>
    public GetPaymentsValidator()
    {
        RuleFor(request => request)
            .Must(request => !request.From.HasValue || !request.To.HasValue || request.From <= request.To)
            .WithMessage("The start of the period cannot be after its end.");
    }
}

/// <summary>
/// Validates the period stock-take request.
/// </summary>
public sealed class RunPeriodStockTakeValidator : AbstractValidator<RunPeriodStockTakeQuery>
{
    /// <summary>Initialises a new validator.</summary>
    public RunPeriodStockTakeValidator()
    {
        RuleFor(request => request)
            .Must(request => request.From <= request.To)
            .WithMessage("The start of the period cannot be after its end.");

        RuleFor(request => request.CurrencyCode)
            .Must(code => code is null || code.Length == 3)
            .WithMessage("The currency code must be three letters.");
    }
}

/// <summary>
/// Validates the stock-take by physician or referring party.
/// </summary>
public sealed class RunStockTakeByPhysicianOrPartyValidator
    : AbstractValidator<RunStockTakeByPhysicianOrPartyQuery>
{
    /// <summary>Initialises a new validator.</summary>
    public RunStockTakeByPhysicianOrPartyValidator()
    {
        RuleFor(request => request)
            .Must(request => request.From <= request.To)
            .WithMessage("The start of the period cannot be after its end.");

        RuleFor(request => request)
            .Must(request => request.ReferringPartyCode is not null || request.TreatingPhysicianCode is not null)
            .WithMessage("A referring party or a treating physician must be supplied.");

        RuleFor(request => request.CurrencyCode)
            .Must(code => code is null || code.Length == 3)
            .WithMessage("The currency code must be three letters.");
    }
}

/// <summary>
/// Validates the default account-type request.
/// </summary>
public sealed class SetDefaultAccountTypeValidator : AbstractValidator<SetDefaultAccountTypeCommand>
{
    /// <summary>Initialises a new validator.</summary>
    public SetDefaultAccountTypeValidator()
    {
        RuleFor(request => request.AccountType)
            .NotEmpty()
            .WithMessage("The account type is required.");
    }
}

/// <summary>
/// Validates the payment-recording request.
/// </summary>
public sealed class RecordPaymentValidator : AbstractValidator<RecordPaymentCommand>
{
    /// <summary>Initialises a new validator.</summary>
    public RecordPaymentValidator()
    {
        RuleFor(request => request.OrderId)
            .NotEmpty()
            .WithMessage("The order identifier is required.");

        RuleFor(request => request.Amount)
            .GreaterThan(0m)
            .WithMessage("The settled amount must be greater than zero.");
    }
}

/// <summary>
/// Validates the commission-computation request.
/// </summary>
public sealed class ComputeCommissionValidator : AbstractValidator<ComputeCommissionQuery>
{
    /// <summary>Initialises a new validator.</summary>
    public ComputeCommissionValidator()
    {
        RuleFor(request => request.ReferringPartyId)
            .GreaterThan(0)
            .WithMessage("The referring party identifier must be positive.");

        RuleFor(request => request.OrderIds)
            .NotEmpty()
            .WithMessage("At least one order must be supplied.");
    }
}

/// <summary>
/// Validates the stock-take of one operator.
/// </summary>
public sealed class RunStockTakeByOperatorValidator : AbstractValidator<RunStockTakeByOperatorQuery>
{
    /// <summary>Initialises a new validator.</summary>
    public RunStockTakeByOperatorValidator()
    {
        RuleFor(request => request)
            .Must(request => request.From <= request.To)
            .WithMessage("The start of the period cannot be after its end.");

        RuleFor(request => request)
            .Must(request => request.OperatorName is not null || request.OperatorId.HasValue)
            .WithMessage("An operator must be supplied.");

        RuleFor(request => request.CurrencyCode)
            .Must(code => code is null || code.Length == 3)
            .WithMessage("The currency code must be three letters.");
    }
}

/// <summary>
/// Validates the stock-take of the sent-out samples.
/// </summary>
public sealed class RunStockTakeForSentOutSamplesValidator
    : AbstractValidator<RunStockTakeForSentOutSamplesQuery>
{
    /// <summary>Initialises a new validator.</summary>
    public RunStockTakeForSentOutSamplesValidator()
    {
        RuleFor(request => request)
            .Must(request => request.From <= request.To)
            .WithMessage("The start of the period cannot be after its end.");

        RuleFor(request => request.CurrencyCode)
            .Must(code => code is null || code.Length == 3)
            .WithMessage("The currency code must be three letters.");
    }
}

/// <summary>
/// Validates the discount request.
/// </summary>
public sealed class SetOrderDiscountValidator : AbstractValidator<SetOrderDiscountCommand>
{
    /// <summary>Initialises a new validator.</summary>
    public SetOrderDiscountValidator()
    {
        RuleFor(request => request.OrderId)
            .NotEmpty()
            .WithMessage("The order identifier is required.");

        RuleFor(request => request.DiscountPercent)
            .InclusiveBetween(0m, 100m)
            .WithMessage("A discount must be between zero and one hundred per cent.");
    }
}

/// <summary>
/// Validates the extra-charge request.
/// </summary>
public sealed class AddAdditiveChargeValidator : AbstractValidator<AddAdditiveChargeCommand>
{
    /// <summary>Initialises a new validator.</summary>
    public AddAdditiveChargeValidator()
    {
        RuleFor(request => request.OrderId)
            .NotEmpty()
            .WithMessage("The order identifier is required.");

        RuleFor(request => request.Amount)
            .GreaterThan(0m)
            .WithMessage("An extra charge must be greater than zero.");
    }
}

/// <summary>
/// Validates the payment-amendment request.
/// </summary>
public sealed class AmendPaymentValidator : AbstractValidator<AmendPaymentCommand>
{
    /// <summary>Initialises a new validator.</summary>
    public AmendPaymentValidator()
    {
        RuleFor(request => request.PaymentId)
            .NotEmpty()
            .WithMessage("The payment identifier is required.");

        RuleFor(request => request.Amount)
            .GreaterThanOrEqualTo(0m)
            .WithMessage("A payment cannot be negative.");
    }
}

/// <summary>
/// Validates the payment-deletion request.
/// </summary>
public sealed class DeletePaymentValidator : AbstractValidator<DeletePaymentCommand>
{
    /// <summary>Initialises a new validator.</summary>
    public DeletePaymentValidator()
    {
        RuleFor(request => request.PaymentId)
            .NotEmpty()
            .WithMessage("The payment identifier is required.");
    }
}

