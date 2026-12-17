using MediatR;
using RefLab.Application.Abstractions;
using RefLab.Application.Behaviors;
using RefLab.Application.Common;
using RefLab.Application.Features.Billing;
using RefLab.Domain.Billing;
using RefLab.Domain.Identity;
using RefLab.Domain.Rules;
using RefLab.Domain.ValueObjects;

namespace RefLab.Application.Features.Parties;

/// <summary>
/// Creates a party on the register, or amends an existing one.
/// </summary>
/// <remarks>
/// <para>
/// The party register is the reference system's screen for the external
/// parties and the laboratories. The use case creates a party, amends its
/// data, its price method, its commission and its special treatment, and it
/// refuses a code that is already on the register.
/// </para>
/// <para>
/// The use case amends the party in place. A party that is amended keeps its
/// identity, so that the orders it referred are not orphaned.
/// </para>
/// </remarks>
public sealed record ManageReferringPartiesCommand(
    int Id,
    string Code,
    string Name,
    string? ContactPersonCode = null,
    string? ContactPersonName = null,
    string? ContactPhone = null,
    string? Address = null,
    string? Phone = null,
    string? Mobile = null,
    string? Fax = null,
    string? Email = null,
    string? Website = null,
    string? City = null,
    bool IsSpecial = false,
    decimal SpecialLimit = 0m,
    decimal? CommissionRate = null,
    string? PriceMethod = null,
    bool PrintOrderNumber = false,
    string? TreatingPhysicianCode = null,
    int? TreatingPhysicianId = null,
    PartyKind Kind = PartyKind.ExternalParty) : IRequest<ReferringPartyDto>, IRequirePermission
{
    /// <inheritdoc />
    public Permission Permission => Permission.ManagePricing;
}

/// <summary>
/// Activates or deactivates a party on the register.
/// </summary>
/// <remarks>
/// A deactivated party stays on the register and keeps its history, but it is
/// no longer offered for selection and it is not used to price a new order.
/// </remarks>
public sealed record SetReferringPartyActivationCommand(int Id, bool IsActive)
    : IRequest<ReferringPartyDto>, IRequirePermission
{
    /// <inheritdoc />
    public Permission Permission => Permission.ManagePricing;
}

/// <summary>
/// Handles the ManageReferringParties use case.
/// </summary>
public sealed class ManageReferringPartiesHandler
    : IRequestHandler<ManageReferringPartiesCommand, ReferringPartyDto>
{
    private readonly IAppDbContext _db;
    private readonly IUnitOfWork _unitOfWork;

    /// <summary>Initialises a new handler.</summary>
    public ManageReferringPartiesHandler(
        IAppDbContext db,
        IUnitOfWork unitOfWork)
    {
        _db = db;
        _unitOfWork = unitOfWork;
    }

    /// <inheritdoc />
    public async Task<ReferringPartyDto> Handle(
        ManageReferringPartiesCommand request,
        CancellationToken cancellationToken)
    {
        var existing = _db.Set<ReferringParty>()
            .FirstOrDefault(candidate => candidate.Id == request.Id);

        // The code of the party must be unique across the register. The code
        // of the party being amended is excluded from the comparison, so
        // that an amendment that keeps the code is not refused by its own
        // code.
        var takenCodes = _db.Set<ReferringParty>()
            .Where(candidate => candidate.Id != request.Id)
            .Select(candidate => candidate.Code)
            .ToArray();

        ReferringPartyCodeRule.EnsureUnique(request.Code, takenCodes);

        var party = existing ?? ReferringParty.Create(request.Id, request.Code, request.Name);

        if (existing is not null)
        {
            party.Rename(request.Code, request.Name);
        }

        party.UpdateContactDetails(
            request.Address,
            request.Phone,
            request.Mobile,
            request.Fax,
            request.Email,
            request.Website,
            request.City);

        party.SetContactPerson(request.ContactPersonCode, request.ContactPersonName, request.ContactPhone);

        party.SetSpecialTreatment(request.IsSpecial, request.SpecialLimit);

        party.SetCommissionRate(request.CommissionRate is null ? null : Percentage.Create(request.CommissionRate.Value));

        party.SetPriceMethod(request.PriceMethod);

        party.SetPrintOrderNumber(request.PrintOrderNumber);

        party.SetTreatingPhysician(request.TreatingPhysicianCode, request.TreatingPhysicianId);

        party.SetKind(request.Kind);

        if (existing is null)
        {
            _unitOfWork.Add(party);
        }
        else
        {
            _unitOfWork.Update(party);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return ReferringPartyDto.FromDomain(party);
    }
}

/// <summary>
/// Handles the SetReferringPartyActivation use case.
/// </summary>
public sealed class SetReferringPartyActivationHandler
    : IRequestHandler<SetReferringPartyActivationCommand, ReferringPartyDto>
{
    private readonly IAppDbContext _db;
    private readonly IUnitOfWork _unitOfWork;

    /// <summary>Initialises a new handler.</summary>
    public SetReferringPartyActivationHandler(
        IAppDbContext db,
        IUnitOfWork unitOfWork)
    {
        _db = db;
        _unitOfWork = unitOfWork;
    }

    /// <inheritdoc />
    public async Task<ReferringPartyDto> Handle(
        SetReferringPartyActivationCommand request,
        CancellationToken cancellationToken)
    {
        var party = _db.Set<ReferringParty>()
            .FirstOrDefault(candidate => candidate.Id == request.Id)
            ?? throw new NotFoundException(nameof(ReferringParty), request.Id);

        if (request.IsActive)
        {
            party.Activate();
        }
        else
        {
            party.Deactivate();
        }

        _unitOfWork.Update(party);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return ReferringPartyDto.FromDomain(party);
    }
}
