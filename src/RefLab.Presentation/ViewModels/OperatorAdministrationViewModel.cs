using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using RefLab.Application.Features.Identity;
using RefLab.Domain.Identity;
using RefLab.Presentation.Common;

namespace RefLab.Presentation.ViewModels;

/// <summary>
/// The view model of the operator administration screen.
/// </summary>
/// <remarks>
/// <para>
/// The permission list is the screen's most dangerous control: the submitted
/// set is the operator's <b>complete</b> desired set, so a permission that is
/// missing from it is revoked. Three things therefore hold, and all three
/// are enforced here and in the application layer:
/// </para>
/// <list type="number">
/// <item><description>
/// Selecting an operator loads that operator's permissions into the list, so
/// the screen shows the authority rather than an empty box.
/// </description></item>
/// <item><description>
/// The selection the administrator sees is the exact selection that is sent:
/// the command receives the names of the items that are ticked.
/// </description></item>
/// <item><description>
/// An empty selection is refused rather than applied. Removing every
/// permission is available only through the explicit clear-all operation,
/// and only after it has been confirmed.
/// </description></item>
/// </list>
/// </remarks>
public sealed partial class OperatorAdministrationViewModel : ViewModelBase
{
    private readonly OperatorSession _session;

    /// <summary>Initialises a new view model.</summary>
    public OperatorAdministrationViewModel(RequestExecutor executor, OperatorSession session)
        : base(executor)
    {
        _session = session ?? throw new ArgumentNullException(nameof(session));

        foreach (var name in Enum.GetNames<RefLab.Domain.Identity.Permission>())
        {
            var choice = new PermissionChoice(name);

            choice.PropertyChanged += OnPermissionChoiceChanged;

            PermissionChoices.Add(choice);
        }
    }

    /// <inheritdoc />
    public override string Title => "Operator administration";

    /// <summary>The operators.</summary>
    public ObservableCollection<OperatorDto> Operators { get; } = new();

    /// <summary>
    /// The permissions the laboratory defines, each with its selection state.
    /// </summary>
    public ObservableCollection<PermissionChoice> PermissionChoices { get; } = new();

    /// <summary>
    /// The permissions that are currently ticked. This is exactly what the
    /// assignment command receives.
    /// </summary>
    public IReadOnlyList<string> GrantedPermissions => PermissionChoices
        .Where(choice => choice.IsSelected)
        .Select(choice => choice.Name)
        .OrderBy(name => name, StringComparer.Ordinal)
        .ToArray();

    /// <summary>
    /// Whether an operator is signed in.
    /// </summary>
    /// <remarks>
    /// The screen is an administrative surface. It refuses to act before an
    /// operator has signed in, so that it cannot be driven without a session
    /// even if it is opened directly rather than through the shell.
    /// </remarks>
    public bool IsSessionEstablished => _session.IsAuthenticated;

    /// <summary>
    /// Verifies the internal password of the laboratory.
    /// </summary>
    /// <remarks>
    /// The verification opens the windows the reference system protects with
    /// its internal password. An operator who carries no internal password is
    /// not gated at all.
    /// </remarks>
    [RelayCommand]
    private async Task VerifyInternalAccessAsync()
    {
        await RunAsync(async () =>
        {
            await _executor.SendAsync(new VerifyInternalAccessCommand(InternalPassword ?? string.Empty));

            StatusMessage = UiText.Resolve("Msg.InternalAccessVerified");
        }).ConfigureAwait(true);
    }

    /// <summary>
    /// Sets the internal password of the selected operator.
    /// </summary>
    [RelayCommand]
    private async Task SetSecurityWordAsync()
    {
        if (SelectedOperator is null)
        {
            ErrorMessage = UiText.Resolve("Msg.SelectOperator");
            return;
        }

        if (string.IsNullOrWhiteSpace(SecurityWord))
        {
            ErrorMessage = UiText.Resolve("Msg.InternalPasswordRequired");
            return;
        }

        await RunAsync(async () =>
        {
            await _executor.SendAsync(new SetOperatorSecurityWordCommand(
                SelectedOperator.Id,
                SecurityWord!));

            StatusMessage = UiText.Resolve("Msg.InternalPasswordSaved");
        }).ConfigureAwait(true);
    }

    /// <summary>The operator being maintained.</summary>
    [ObservableProperty]
    private OperatorDto? _selectedOperator;

    /// <summary>The name of the operator being created.</summary>
    [ObservableProperty]
    private string _name = string.Empty;

    /// <summary>The password of the operator being created.</summary>
    [ObservableProperty]
    private string _password = string.Empty;

    /// <summary>The current password of the operator changing their own password.</summary>
    [ObservableProperty]
    private string _currentPassword = string.Empty;

    /// <summary>The new password.</summary>
    [ObservableProperty]
    private string _newPassword = string.Empty;

    /// <summary>The role caption of the operator being created.</summary>
    [ObservableProperty]
    private string? _roleCaption;

    /// <summary>Whether the operator being created is an administrator.</summary>
    [ObservableProperty]
    private bool _isAdministrator;

    /// <summary>Whether the operator account is active.</summary>
    [ObservableProperty]
    private bool _isActive = true;

    /// <summary>
    /// The internal password of the laboratory, as the operator types it.
    /// </summary>
    /// <remarks>
    /// The internal password is the second lock on the operator-administration
    /// window and on the stock-take window. It is verified once per session.
    /// </remarks>
    [ObservableProperty]
    private string? _internalPassword;

    /// <summary>
    /// The internal password the administrator sets for an operator.
    /// </summary>
    [ObservableProperty]
    private string? _securityWord;

    /// <summary>
    /// The highest discount the operator may grant on an account.
    /// </summary>
    /// <remarks>
    /// The ceiling is a policy of the laboratory. It is absent when the
    /// laboratory has not set one for the operator, and the operator may
    /// then grant any discount the domain accepts.
    /// </remarks>
    [ObservableProperty]
    private decimal? _maximumDiscountPercent;

    /// <summary>
    /// Whether the administrator has confirmed that every permission is to be
    /// removed. The clear-all operation refuses to run without it.
    /// </summary>
    [ObservableProperty]
    private bool _isClearAllConfirmed;

    /// <summary>
    /// Whether the selected operator is the signed-in operator. It decides
    /// which password operation the screen performs: changing one's own
    /// password, or resetting somebody else's.
    /// </invoke>
    public bool IsChangingOwnPassword =>
        SelectedOperator is not null && _session.CurrentOperatorId == SelectedOperator.Id;

    /// <summary>
    /// Whether the selected operator is a protected account.
    /// </summary>
    /// <remarks>
    /// The laboratory has one protected administrator account. No operator
    /// action may rename it, deactivate it, demote it, replace its
    /// permissions or reset its password, and the screen says so rather than
    /// letting the administrator press a button that will be refused.
    /// </remarks>
    public bool IsSelectedOperatorProtected =>
        SelectedOperator is not null && ProtectedAccountPolicy.IsProtectedName(SelectedOperator.Name);

    /// <summary>
    /// Whether the selected operator carries the administrator flag.
    /// </summary>
    /// <remarks>
    /// An administrator holds every permission through that flag, so the
    /// permission list on this screen is a display of the authority and not
    /// the source of it.
    /// </remarks>
    public bool IsSelectedOperatorAdministrator =>
        SelectedOperator?.IsAdministrator ?? false;

    /// <summary>
    /// Whether the permission list of the selected operator may be changed.
    /// </summary>
    public bool CanAssignPermissions =>
        SelectedOperator is not null &&
        !IsSelectedOperatorProtected &&
        !IsSelectedOperatorAdministrator;

    /// <summary>Reloads the operators.</summary>
    [RelayCommand]
    private async Task LoadAsync()
    {
        if (!EnsureSession())
        {
            return;
        }

        var selectedId = SelectedOperator?.Id;

        await RunAsync(async () =>
        {
            var operators = await _executor.SendAsync(new GetOperatorsQuery());

            Operators.Clear();

            foreach (var @operator in operators)
            {
                Operators.Add(@operator);
            }

            if (selectedId is not null)
            {
                SelectedOperator = Operators.FirstOrDefault(candidate => candidate.Id == selectedId.Value);
            }

            StatusMessage = UiText.Format("Msg.OperatorsCountOperatorS", operators.Count);
        }).ConfigureAwait(true);
    }

    /// <summary>Creates an operator.</summary>
    [RelayCommand]
    private async Task CreateAsync()
    {
        if (!EnsureSession())
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(Name) || string.IsNullOrWhiteSpace(Password))
        {
            ErrorMessage = UiText.Resolve("Msg.NamePasswordRequired");
            return;
        }

        await RunAsync(async () =>
        {
            var created = await _executor.SendAsync(new CreateOperatorCommand(
                Name,
                Password,
                RoleCaption,
                IsAdministrator,
                GrantedPermissions.ToArray()));

            Operators.Add(created);

            StatusMessage = UiText.Format("Msg.OperatorCreatedNameCreated", created.Name);
        }).ConfigureAwait(true);
    }

    /// <summary>Updates the selected operator.</summary>
    [RelayCommand]
    private async Task UpdateAsync()
    {
        if (!EnsureSession())
        {
            return;
        }

        if (SelectedOperator is null)
        {
            ErrorMessage = UiText.Resolve("Msg.SelectOperator");
            return;
        }

        if (IsSelectedOperatorProtected)
        {
            ErrorMessage =
                UiText.Format("Msg.AccountSelectedOperatorNameProtectedCannotModified", SelectedOperator.Name);
            return;
        }

        var operatorId = SelectedOperator.Id;

        await RunAsync(async () =>
        {
            var updated = await _executor.SendAsync(new UpdateOperatorCommand(
                operatorId,
                Name.Length == 0 ? SelectedOperator.Name : Name,
                RoleCaption,
                IsActive,
                IsAdministrator,
                MaximumDiscountPercent));

            Replace(updated);

            StatusMessage = UiText.Format("Msg.OperatorUpdatedNameUpdated", updated.Name);
        }).ConfigureAwait(true);
    }

    /// <summary>Assigns the selected permissions to the selected operator.</summary>
    [RelayCommand]
    private async Task AssignPermissionsAsync()
    {
        if (!EnsureSession())
        {
            return;
        }

        if (SelectedOperator is null)
        {
            ErrorMessage = UiText.Resolve("Msg.SelectOperator");
            return;
        }

        // The selection and the operator are read before the request is sent.
        // The set that is sent is the set that is on the screen, and it is sent
        // to the operator that was selected when the administrator pressed the
        // button, whatever the screen shows afterwards.
        var granted = GrantedPermissions;

        if (granted.Count == 0)
        {
            ErrorMessage =
                UiText.Resolve("Msg.PermissionSelectedUseClearAllOperationRemoveEveryPermission");
            return;
        }

        if (IsSelectedOperatorProtected)
        {
            ErrorMessage =
                UiText.Format("Msg.AccountSelectedOperatorNameProtectedCannotModified", SelectedOperator.Name);
            return;
        }

        if (IsSelectedOperatorAdministrator)
        {
            ErrorMessage =
                UiText.Resolve("Msg.AdministratorHoldsEveryPermissionThroughAdministratorFlagClearFlagInsteadAssigningPermissions");
            return;
        }

        var operatorId = SelectedOperator.Id;
        var operatorName = SelectedOperator.Name;

        await RunAsync(async () =>
        {
            await _executor.SendAsync(new AssignOperatorPermissionsCommand(
                operatorId,
                granted));

            await ReloadSelectedOperatorAsync(operatorId).ConfigureAwait(true);

            StatusMessage = UiText.Format("Msg.PermissionsOperatorNameAssigned", operatorName);
        }).ConfigureAwait(true);
    }

    /// <summary>
    /// Removes every permission from the selected operator. This is the only
    /// way an empty permission set reaches the application, and it requires the
    /// administrator to confirm it first.
    /// </summary>
    [RelayCommand]
    private async Task ClearAllPermissionsAsync()
    {
        if (!EnsureSession())
        {
            return;
        }

        if (SelectedOperator is null)
        {
            ErrorMessage = UiText.Resolve("Msg.SelectOperator");
            return;
        }

        if (!IsClearAllConfirmed)
        {
            ErrorMessage = UiText.Resolve("Msg.ConfirmRemovalEveryPermission");
            return;
        }

        if (IsSelectedOperatorProtected)
        {
            ErrorMessage =
                UiText.Format("Msg.AccountSelectedOperatorNameProtectedCannotModified", SelectedOperator.Name);
            return;
        }

        if (IsSelectedOperatorAdministrator)
        {
            ErrorMessage =
                UiText.Resolve("Msg.AdministratorHoldsEveryPermissionThroughAdministratorFlagClearFlagInsteadRemovingPermissions");
            return;
        }

        var operatorId = SelectedOperator.Id;
        var operatorName = SelectedOperator.Name;

        await RunAsync(async () =>
        {
            await _executor.SendAsync(new AssignOperatorPermissionsCommand(
                operatorId,
                Array.Empty<string>(),
                ConfirmClearAll: true));

            await ReloadSelectedOperatorAsync(operatorId).ConfigureAwait(true);

            IsClearAllConfirmed = false;

            StatusMessage = UiText.Format("Msg.EveryPermissionOperatorNameRemoved", operatorName);
        }).ConfigureAwait(true);
    }

    /// <summary>
    /// Changes the password of the signed-in operator, or resets the password
    /// of another operator when the signed-in operator administers the
    /// laboratory.
    /// </summary>
    [RelayCommand]
    private async Task ChangePasswordAsync()
    {
        if (!EnsureSession())
        {
            return;
        }

        if (SelectedOperator is null)
        {
            ErrorMessage = UiText.Resolve("Msg.SelectOperator");
            return;
        }

        if (string.IsNullOrWhiteSpace(NewPassword))
        {
            ErrorMessage = UiText.Resolve("Msg.NewPasswordRequired");
            return;
        }

        if (IsSelectedOperatorProtected)
        {
            ErrorMessage =
                UiText.Format("Msg.AccountSelectedOperatorNameProtectedCannotModified", SelectedOperator.Name);
            return;
        }

        var changingOwn = IsChangingOwnPassword;

        if (changingOwn && string.IsNullOrWhiteSpace(CurrentPassword))
        {
            ErrorMessage = UiText.Resolve("Msg.CurrentPasswordRequired");
            return;
        }

        var operatorId = SelectedOperator.Id;
        var operatorName = SelectedOperator.Name;

        await RunAsync(async () =>
        {
            if (changingOwn)
            {
                // The self-service command names no operator: it changes the
                // password of the signed-in operator and of nobody else.
                await _executor.SendAsync(new ChangeOwnPasswordCommand(
                    CurrentPassword,
                    NewPassword));
            }
            else
            {
                // The administrative reset names the operator whose password is
                // reset, and the application layer refuses a reset that aims at
                // the signed-in operator.
                await _executor.SendAsync(new ResetOperatorPasswordCommand(
                    operatorId,
                    NewPassword));
            }

            CurrentPassword = string.Empty;
            NewPassword = string.Empty;

            StatusMessage = changingOwn
                ? UiText.Resolve("Msg.YourPasswordChanged")
                : UiText.Format("Msg.PasswordOfOperatorNameReset", operatorName);
        }).ConfigureAwait(true);
    }

    /// <summary>
    /// Loads the permissions of the selected operator. Selecting an operator
    /// shows the permissions that operator actually holds.
    /// </summary>
    partial void OnSelectedOperatorChanged(OperatorDto? value)
    {
        LoadPermissionsFrom(value);

        // The form shows the selected account, so that the administrator sees
        // the state the laboratory actually holds and edits that state.
        // The name of the account is loaded as well: pressing "add" with the
        // name of an existing account is refused by the application layer,
        // which reports that the name is taken.
        Name = value?.Name ?? string.Empty;
        RoleCaption = value?.RoleCaption;
        IsActive = value?.IsActive ?? true;
        IsAdministrator = value?.IsAdministrator ?? false;

        CurrentPassword = string.Empty;
        NewPassword = string.Empty;
        IsClearAllConfirmed = false;

        OnPropertyChanged(nameof(IsChangingOwnPassword));
        OnPropertyChanged(nameof(IsSelectedOperatorProtected));
        OnPropertyChanged(nameof(IsSelectedOperatorAdministrator));
        OnPropertyChanged(nameof(CanAssignPermissions));
    }

    private void LoadPermissionsFrom(OperatorDto? @operator)
    {
        // The screen shows the authority the product enforces, not only the
        // grants the account carries explicitly: an administrator holds every
        // permission through the administrator flag.
        var granted = new HashSet<string>(
            @operator?.EffectivePermissions ?? Array.Empty<string>(),
            StringComparer.Ordinal);

        foreach (var choice in PermissionChoices)
        {
            choice.IsSelected = granted.Contains(choice.Name);
        }
    }

    /// <summary>
    /// Reloads the selected operator from the database, so that the permissions
    /// shown after a save are the authoritative ones and not the ones the
    /// screen happened to hold.
    /// </summary>
    private async Task ReloadSelectedOperatorAsync(int operatorId)
    {
        var operators = await _executor.SendAsync(new GetOperatorsQuery());

        var refreshed = operators.FirstOrDefault(candidate => candidate.Id == operatorId);

        Operators.Clear();

        foreach (var @operator in operators)
        {
            Operators.Add(@operator);
        }

        SelectedOperator = refreshed;

        LoadPermissionsFrom(refreshed);
    }

    /// <summary>
    /// Reports whether the screen may act, and says why it may not.
    /// </summary>
    /// <remarks>
    /// The operator administration screen is an administrative surface. It
    /// refuses to act before an operator has signed in, so that it cannot be
    /// driven without a session even when it is opened directly rather than
    /// through the shell.
    /// </remarks>
    /// <returns><see langword="true"/> when the screen may act.</returns>
    private bool EnsureSession()
    {
        if (_session.IsAuthenticated)
        {
            return true;
        }

        ErrorMessage = UiText.Resolve("Msg.SignAdministeringOperatorsLaboratory");

        return false;
    }

    /// <summary>
    /// Called when the selection state of one of the permissions changes.
    /// </summary>
    /// <remarks>
    /// The set of permissions that is submitted is read from these items, so
    /// the screen has to say that the set has changed whenever one of them is
    /// ticked or unticked.
    /// </remarks>
    private void OnPermissionChoiceChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == PermissionChoice.SelectedStateName)
        {
            OnPropertyChanged(nameof(GrantedPermissions));
        }
    }

    private void Replace(OperatorDto updated)
    {
        for (var index = 0; index < Operators.Count; index++)
        {
            if (Operators[index].Id == updated.Id)
            {
                Operators[index] = updated;
                return;
            }
        }
    }
}
