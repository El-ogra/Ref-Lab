using MediatR;
using RefLab.Application.Abstractions;
using RefLab.Application.Common;
using RefLab.Application.Behaviors;
using RefLab.Domain.Identity;
using RefLab.Domain.ClinicalKnowledge;
using RefLab.Domain.Rules;
using System.Globalization;

namespace RefLab.Application.Features.Catalogue;

/// <summary>
/// A group of clinical computation constants, as presented to the application layer.
/// </summary>
/// <param name="GroupName">The name of the group, for example <c>CBCCONS</c>.</param>
/// <param name="Values">The values of the slots, indexed from one.</param>
public sealed record ClinicalConstantGroupDto(string GroupName, IReadOnlyList<string?> Values)
{
    /// <summary>The values of the slots, as one line for the listing.</summary>
    public string Display =>
        string.Join(" | ", Values.Select((value, index) => $"{index + 1}: {value ?? "(empty)"}"));
}

/// <summary>The clinical computation constants of the laboratory.</summary>
public sealed record ClinicalConstantsDto(IReadOnlyList<ClinicalConstantGroupDto> Groups);

/// <summary>
/// Reads the clinical computation constants and amends the factor a laboratory
/// has to configure for itself.
/// </summary>
/// <remarks>
/// <para>
/// The factors of the clinical derivations are held as data, so that a
/// laboratory can correct one without a software change. The factor the
/// laboratory corrects most often is the haemoglobin-to-haematocrit factor of
/// the blood-count group, and it is the one the derivation waits for: while
/// the slot is empty, the derived haematocrit is withheld and the reason
/// says so.
/// </para>
/// <para>
/// A request that names no slot only reads the constants. A request that
/// names a slot writes it, and a value that is empty empties the slot.
/// </para>
/// </remarks>
public sealed record ManageClinicalConstantsCommand(
    string GroupName = ClinicalConstant.CbcGroupName,
    int? Slot = null,
    string? Value = null) : IRequest<ClinicalConstantsDto>, IRequirePermission

{
    /// <inheritdoc />
    public Permission Permission => Permission.ManageTestCatalogue;
}

/// <summary>
/// Handles the ManageClinicalConstants use case.
/// </summary>
public sealed class ManageClinicalConstantsHandler
    : IRequestHandler<ManageClinicalConstantsCommand, ClinicalConstantsDto>
{
    private readonly IAppDbContext _db;
    private readonly IUnitOfWork _unitOfWork;

    /// <summary>Initialises a new handler.</summary>
    public ManageClinicalConstantsHandler(
        IAppDbContext db,
        IUnitOfWork unitOfWork)
    {
        _db = db;
        _unitOfWork = unitOfWork;
    }

    /// <inheritdoc />
    public async Task<ClinicalConstantsDto> Handle(
        ManageClinicalConstantsCommand request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (request.Slot.HasValue)
        {
            await WriteAsync(request, cancellationToken).ConfigureAwait(false);
        }

        var groups = _db.Set<ClinicalConstant>()
            .OrderBy(constant => constant.GroupName)
            .Select(constant => new ClinicalConstantGroupDto(constant.GroupName, constant.Values))
            .ToArray();

        return new ClinicalConstantsDto(groups);
    }

    /// <summary>Writes the value of one slot of one group.</summary>
    private async Task WriteAsync(ManageClinicalConstantsCommand request, CancellationToken cancellationToken)
    {
        var groupName = request.GroupName?.Trim();

        if (string.IsNullOrWhiteSpace(groupName))
        {
            throw new LocalizedRefusalException("Msg.ClinicalConstantGroupRequired");
        }

        var slot = request.Slot!.Value;

        if (slot < 1 || slot > ClinicalConstant.SlotCount)
        {
            throw new LocalizedRefusalException("Msg.ClinicalConstantSlotOutOfRange", ClinicalConstant.SlotCount);
        }

        var group = _db.Set<ClinicalConstant>()
            .FirstOrDefault(candidate =>
                string.Equals(candidate.GroupName, groupName, StringComparison.OrdinalIgnoreCase))
            ?? throw new NotFoundException(nameof(ClinicalConstant), groupName);

        // The factor of the haematocrit derivation multiplies the haemoglobin
        // of every report of the discipline, so a factor that is not a
        // positive number is refused rather than written. An empty value is
        // accepted: an empty slot withholds the derived value, which is the
        // state the laboratory may prefer until it has approved a factor.
        if (IsTheHaematocritFactor(groupName, slot) && !IsEmpty(request.Value) && !HoldsAPositiveNumber(request.Value))
        {
            throw new LocalizedRefusalException("Msg.ClinicalConstantHaematocritFactorMustBePositive");
        }

        group.SetValue(slot, request.Value);

        _unitOfWork.Update(group);

        await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Whether the slot holds the haemoglobin-to-haematocrit factor.</summary>
    private static bool IsTheHaematocritFactor(string groupName, int slot) =>
        string.Equals(groupName, ClinicalConstant.CbcGroupName, StringComparison.OrdinalIgnoreCase) &&
        slot == ClinicalDerivationPolicy.HctFactorSlot;

    /// <summary>Whether the value is empty.</summary>
    private static bool IsEmpty(string? value) => string.IsNullOrWhiteSpace(value);

    /// <summary>
    /// Whether the value is a number greater than zero.
    /// </summary>
    /// <remarks>
    /// The value is read with the styles of the domain, which carry no group
    /// separator: "3,3" is not thirty-three, and it is not a positive
    /// factor either — it is a value the laboratory has to write with a
    /// decimal point.
    /// </remarks>
    private static bool HoldsAPositiveNumber(string? value) =>
        decimal.TryParse(value, ClinicalConstant.NumericStyles, CultureInfo.InvariantCulture, out var number) &&
        number > 0m;
}
