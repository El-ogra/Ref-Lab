using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using RefLab.Application.Features.Billing;
using RefLab.Application.Features.Parties;
using RefLab.Infrastructure.Configuration;
using RefLab.Domain.Billing;
using RefLab.Domain.Rules;
using RefLab.Presentation.Common;

namespace RefLab.Presentation.ViewModels;

/// <summary>
/// The view model of the parties and pricing screen.
/// </summary>
public sealed partial class PartiesPricingViewModel : ViewModelBase
{
    /// <summary>Initialises a new view model.</summary>
    public PartiesPricingViewModel(RequestExecutor executor, WorkstationConfiguration? configuration = null)
        : base(executor)
    {
        // The folder the laboratory prints into is the folder the
        // workstation is configured with; the operator may change it.
        _destinationDirectory = configuration?.OutputFolder ?? string.Empty;
    }

    /// <inheritdoc />
    public override string Title => "Parties and pricing";

    /// <summary>The referring parties.</summary>
    public ObservableCollection<ReferringPartyDto> ReferringParties { get; } = new();

    /// <summary>The treating physicians.</summary>
    public ObservableCollection<TreatingPhysicianDto> TreatingPhysicians { get; } = new();

    /// <summary>The price lists.</summary>
    public ObservableCollection<PriceListDto> PriceLists { get; } = new();

    /// <summary>The referring party being maintained.</summary>
    [ObservableProperty]
    private ReferringPartyDto? _selectedParty;

    /// <summary>The treating physician being maintained.</summary>
    [ObservableProperty]
    private TreatingPhysicianDto? _selectedPhysician;

    /// <summary>The identifier of the referring party being maintained.</summary>
    [ObservableProperty]
    private int _partyId = 1;

    /// <summary>The code of the referring party being maintained.</summary>
    [ObservableProperty]
    private string _partyCode = string.Empty;

    /// <summary>The name of the referring party being maintained.</summary>
    [ObservableProperty]
    private string _partyName = string.Empty;

    /// <summary>The telephone number of the referring party.</summary>
    [ObservableProperty]
    private string? _partyPhone;

    /// <summary>The mobile number of the referring party.</summary>
    [ObservableProperty]
    private string? _partyMobile;

    /// <summary>The name of the price list the party is contracted on.</summary>
    /// <remarks>
    /// The price method of a party is the name of the price list its orders
    /// are priced from, so the field is the price-list name.
    /// </remarks>
    [ObservableProperty]
    private string? _partyPriceMethod;

    /// <summary>The commission rate earned by the party.</summary>
    [ObservableProperty]
    private decimal? _partyCommissionRate;

    /// <summary>The kind of the party on the register.</summary>
    [ObservableProperty]
    private PartyKind _partyKind = PartyKind.ExternalParty;

    /// <summary>Whether the party is active.</summary>
    [ObservableProperty]
    private bool _partyIsActive = true;

    /// <summary>The kinds a party may carry on the register.</summary>
    public IReadOnlyList<PartyKind> PartyKinds { get; } = Enum.GetValues<PartyKind>();

    /// <summary>The identifier of the treating physician being maintained.</summary>
    [ObservableProperty]
    private int _physicianId = 1;

    /// <summary>The code of the treating physician being maintained.</summary>
    [ObservableProperty]
    private string _physicianCode = string.Empty;

    /// <summary>The name of the treating physician being maintained.</summary>
    [ObservableProperty]
    private string _physicianName = string.Empty;

    /// <summary>The telephone number of the treating physician.</summary>
    [ObservableProperty]
    private string? _physicianPhone;

    /// <summary>The identifier of the price list entry being maintained.</summary>
    [ObservableProperty]
    private long _priceListId = 1;

    /// <summary>The name of the price list being maintained.</summary>
    [ObservableProperty]
    private string _priceListName = string.Empty;

    /// <summary>The test the price list entry refers to.</summary>
    [ObservableProperty]
    private string _priceListTestSimpleName = string.Empty;

    /// <summary>The price of the price list entry.</summary>
    [ObservableProperty]
    private decimal _priceListPrice;

    /// <summary>The destination directory of the printed price list.</summary>
    [ObservableProperty]
    private string _destinationDirectory = string.Empty;

    /// <summary>The file the last print produced.</summary>
    [ObservableProperty]
    private string? _lastPrintedPath;

    /// <summary>Reloads the listings.</summary>
    [RelayCommand]
    private async Task LoadAsync()
    {
        await RunAsync(async () =>
        {
            var parties = await _executor.SendAsync(new GetReferringPartiesQuery());

            ReferringParties.Clear();

            foreach (var party in parties)
            {
                ReferringParties.Add(party);
            }

            var physicians = await _executor.SendAsync(new GetTreatingPhysiciansQuery());

            TreatingPhysicians.Clear();

            foreach (var physician in physicians)
            {
                TreatingPhysicians.Add(physician);
            }

            var priceLists = await _executor.SendAsync(new GetPriceListsQuery());

            PriceLists.Clear();

            foreach (var priceList in priceLists)
            {
                PriceLists.Add(priceList);
            }
        }).ConfigureAwait(true);
    }

    /// <summary>
    /// Fills the party form from the party the operator selected.
    /// </summary>
    partial void OnSelectedPartyChanged(ReferringPartyDto? value)
    {
        if (value is null)
        {
            return;
        }

        PartyId = value.Id;
        PartyCode = value.Code;
        PartyName = value.Name;
        PartyPhone = value.Phone;
        PartyMobile = value.Mobile;
        PartyPriceMethod = value.PriceMethod;
        PartyCommissionRate = value.CommissionRate;
        PartyKind = value.Kind;
        PartyIsActive = value.IsActive;
    }

    /// <summary>
    /// Generates the next free code of the register.
    /// </summary>
    /// <remarks>
    /// The code of a party has to be unique and short enough to be typed at
    /// the cash desk. The rule that generates it lives in the domain; the
    /// screen offers it so that the operator does not have to invent a code.
    /// </remarks>
    [RelayCommand]
    private void GeneratePartyCode()
    {
        PartyCode = ReferringPartyCodeRule.NextCode(ReferringParties.Select(party => party.Code));
    }

    /// <summary>Creates or amends the party being maintained.</summary>
    [RelayCommand]
    private async Task SavePartyAsync()
    {
        if (string.IsNullOrWhiteSpace(PartyCode) || string.IsNullOrWhiteSpace(PartyName))
        {
            ErrorMessage = UiText.Resolve("Msg.PartyCodePartyNameRequired");
            return;
        }

        await RunAsync(async () =>
        {
            await _executor.SendAsync(new ManageReferringPartiesCommand(
                PartyId,
                PartyCode.Trim(),
                PartyName.Trim(),
                Phone: PartyPhone,
                Mobile: PartyMobile,
                CommissionRate: PartyCommissionRate,
                PriceMethod: PartyPriceMethod,
                Kind: PartyKind));

            await LoadAsync().ConfigureAwait(true);

            StatusMessage = UiText.Resolve("Msg.ReferringPartySaved");
        }).ConfigureAwait(true);
    }

    /// <summary>Deactivates the party being maintained.</summary>
    [RelayCommand]
    private async Task DeactivatePartyAsync()
    {
        await SetActivationAsync(false).ConfigureAwait(true);
    }

    /// <summary>Activates the party being maintained.</summary>
    [RelayCommand]
    private async Task ActivatePartyAsync()
    {
        await SetActivationAsync(true).ConfigureAwait(true);
    }

    /// <summary>Maintains a treating physician.</summary>
    [RelayCommand]
    private async Task SavePhysicianAsync()
    {
        if (string.IsNullOrWhiteSpace(PhysicianName))
        {
            ErrorMessage = UiText.Resolve("Msg.PhysicianNameRequired");
            return;
        }

        await RunAsync(async () =>
        {
            await _executor.SendAsync(new ManageTreatingPhysiciansCommand(
                PhysicianId,
                PhysicianCode,
                PhysicianName,
                PhysicianPhone));

            StatusMessage = UiText.Resolve("Msg.TreatingPhysicianSaved");
        }).ConfigureAwait(true);
    }

    /// <summary>Maintains a price list entry.</summary>
    [RelayCommand]
    private async Task SavePriceListAsync()
    {
        if (string.IsNullOrWhiteSpace(PriceListName) || string.IsNullOrWhiteSpace(PriceListTestSimpleName))
        {
            ErrorMessage = UiText.Resolve("Msg.PriceListNameTestRequired");
            return;
        }

        await RunAsync(async () =>
        {
            await _executor.SendAsync(new ManagePriceListsCommand(
                PriceListId,
                PriceListName,
                PriceListTestSimpleName,
                PriceListPrice));

            StatusMessage = UiText.Resolve("Msg.PriceListEntrySaved");
        }).ConfigureAwait(true);
    }

    /// <summary>Prints a price list.</summary>
    [RelayCommand]
    private async Task PrintPriceListAsync()
    {
        if (string.IsNullOrWhiteSpace(PriceListName))
        {
            ErrorMessage = UiText.Resolve("Msg.PriceListNameRequired");
            return;
        }

        if (string.IsNullOrWhiteSpace(DestinationDirectory))
        {
            ErrorMessage = UiText.Resolve("Msg.ChooseDestinationDirectory");
            return;
        }

        await RunAsync(async () =>
        {
            var printed = await _executor.SendAsync(new PrintPriceListCommand(PriceListName, DestinationDirectory));

            LastPrintedPath = printed.FullPath;

            StatusMessage = UiText.Format("Msg.PriceListWrittenLastPrintedPath", LastPrintedPath);
        }).ConfigureAwait(true);
    }

    private async Task SetActivationAsync(bool isActive)
    {
        await RunAsync(async () =>
        {
            await _executor.SendAsync(new SetReferringPartyActivationCommand(PartyId, isActive));

            await LoadAsync().ConfigureAwait(true);

            StatusMessage = isActive
                ? UiText.Resolve("Msg.ReferringPartyActivated")
                : UiText.Resolve("Msg.ReferringPartyDeactivated");
        }).ConfigureAwait(true);
    }
}
