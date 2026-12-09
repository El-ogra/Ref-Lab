using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using RefLab.Application.Features.Patients;
using RefLab.Domain.Enums;
// The alias keeps the unit type distinguishable from the property of the same
// name, so that the caption can read the property without shadowing the type.
using AgeUnitKind = RefLab.Domain.Enums.AgeUnit;

namespace RefLab.Presentation.ViewModels;

/// <summary>
/// The display state of the Arabic patient panel.
/// </summary>
/// <remarks>
/// <para>
/// The panel holds display state only. It contains no command and no business
/// logic: every value it shows is copied from the DTOs returned by the
/// Application layer, or entered by the operator and handed to the parent
/// view model.
/// </para>
/// <para>
/// The panel is the Arabic surface of the application and is laid out
/// right to left. The identifiers and the amounts inside it keep a left to
/// right direction of their own so that the thirteen-character order
/// identifier and the decimal amounts read unambiguously.
/// </para>
/// </remarks>
public sealed partial class PatientPanelViewModel : ObservableObject
{
    /// <summary>The name of the patient.</summary>
    [ObservableProperty]
    private string _name = string.Empty;

    /// <summary>The sex of the patient.</summary>
    [ObservableProperty]
    private Sex _sex = Sex.Male;

    /// <summary>The age of the patient.</summary>
    [ObservableProperty]
    private decimal? _age;

    /// <summary>
    /// The unit the age is expressed in.
    /// </summary>
    /// <remarks>
    /// The unit is nullable, and it stays null when the laboratory has not
    /// recorded one. An age without a unit cannot be compared with a reference
    /// range, and no conversion between days, months and years has been
    /// approved, so the unit is never read as years behind the operator's back.
    /// </remarks>
    [ObservableProperty]
    private AgeUnitKind? _ageUnit = AgeUnitKind.Years;

    /// <summary>
    /// The unit the age is expressed in, as it is shown beside the age.
    /// </summary>
    /// <remarks>
    /// The unit of an age is clinical data, not interface text, so it is
    /// written in English whatever language the interface is in. It is empty
    /// when no unit is recorded, because a panel that showed "years" for a
    /// patient whose age was recorded in days would state something that was
    /// never recorded.
    /// </remarks>
    public string AgeUnitCaption => AgeUnit?.ToString() ?? string.Empty;

    /// <summary>
    /// Whether the recorded age is expressed in years.
    /// </summary>
    /// <remarks>
    /// The Arabic patient panel writes "years" in Arabic, because that word
    /// was transcribed from the reference system and is authorised by
    /// <c>Docs/ui-labels-verified.md</c>. The unit is shown only when it is
    /// years, because the Arabic wording says exactly that and nothing more.
    /// </remarks>
    public bool IsAgeInYears => AgeUnit == AgeUnitKind.Years;

    /// <summary>
    /// Called when the unit of the age changes.
    /// </summary>
    partial void OnAgeUnitChanged(AgeUnitKind? value)
    {
        OnPropertyChanged(nameof(AgeUnitCaption));
        OnPropertyChanged(nameof(IsAgeInYears));
    }

    /// <summary>The date of birth of the patient.</summary>
    [ObservableProperty]
    private DateTime? _birthDate;

    /// <summary>The address of the patient.</summary>
    [ObservableProperty]
    private string? _address;

    /// <summary>The telephone number of the patient.</summary>
    [ObservableProperty]
    private string? _phone;

    /// <summary>The mobile number of the patient.</summary>
    [ObservableProperty]
    private string? _mobile;

    /// <summary>The fax number of the patient.</summary>
    [ObservableProperty]
    private string? _fax;

    /// <summary>The electronic mail address of the patient.</summary>
    [ObservableProperty]
    private string? _email;

    /// <summary>The code of the treating physician.</summary>
    [ObservableProperty]
    private string? _referringPhysicianCode;

    /// <summary>
    /// The code of the referring party the order was received from.
    /// </summary>
    /// <remarks>
    /// The referring party is the counterparty the laboratory received the
    /// order from — a clinic, a practice or another laboratory. The commission
    /// the laboratory pays on the order is computed on the base amount of the
    /// orders it received from that party, so the code is recorded with the
    /// order when the order is created.
    /// </remarks>
    [ObservableProperty]
    private string? _referringPartyCode;

    /// <summary>The reception note of the patient.</summary>
    [ObservableProperty]
    private string? _receptionNote;

    /// <summary>The thirteen-character order identifier.</summary>
    [ObservableProperty]
    private string? _legacyIdentifier;

    /// <summary>The barcode of the order.</summary>
    [ObservableProperty]
    private string? _barcode;

    /// <summary>The status of the order record.</summary>
    [ObservableProperty]
    private string? _recordStatus;

    /// <summary>The currency of the order.</summary>
    [ObservableProperty]
    private string _currencyCode = Common.LabCurrency.Code;

    /// <summary>Whether the patient is a special case.</summary>
    [ObservableProperty]
    private bool _isVip;

    /// <summary>The patient pictures attached to this patient.</summary>
    public ObservableCollection<PatientPictureDto> Pictures { get; } = new();
}
