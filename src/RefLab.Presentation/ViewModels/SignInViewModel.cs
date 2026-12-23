using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using RefLab.Application.Common;
using RefLab.Presentation.Common;
using RefLab.Presentation.Navigation;

// The generated sign-in command of this view model is itself named
// SignInCommand, so the request type is reached through an alias.
using SignInRequest = RefLab.Application.Features.Identity.SignInCommand;

namespace RefLab.Presentation.ViewModels;

/// <summary>
/// The view model of the start-up and sign-in screen.
/// </summary>
/// <remarks>
/// The screen carries the operator name and the password, sends the sign-in
/// use case and, on success, establishes the session before moving on to the
/// patient work screen.
/// </remarks>
public sealed partial class SignInViewModel : ViewModelBase
{
    private readonly OperatorSession _session;
    private readonly INavigationService _navigation;
    private readonly ShellViewModel _shell;

    /// <summary>Initialises a new sign-in view model.</summary>
    public SignInViewModel(
        RequestExecutor executor,
        OperatorSession session,
        INavigationService navigation,
        ShellViewModel shell)
        : base(executor)
    {
        _session = session ?? throw new ArgumentNullException(nameof(session));
        _navigation = navigation ?? throw new ArgumentNullException(nameof(navigation));
        _shell = shell ?? throw new ArgumentNullException(nameof(shell));
    }

    /// <inheritdoc />
    public override string Title => "Sign-in";

    /// <summary>The operator name.</summary>
    [ObservableProperty]
    private string _operatorName = string.Empty;

    /// <summary>The password.</summary>
    [ObservableProperty]
    private string _password = string.Empty;

    /// <summary>Whether the password is currently revealed.</summary>
    [ObservableProperty]
    private bool _isPasswordVisible;

    /// <summary>The glyph shown on the password visibility toggle.</summary>
    public string PasswordVisibilityGlyph => IsPasswordVisible ? "🙈" : "👁";

    partial void OnIsPasswordVisibleChanged(bool value)
    {
        OnPropertyChanged(nameof(PasswordVisibilityGlyph));
    }

    /// <summary>Toggles password visibility.</summary>
    [RelayCommand]
    private void TogglePasswordVisibility()
    {
        IsPasswordVisible = !IsPasswordVisible;
    }

    /// <summary>Signs the operator in.</summary>
    /// <remarks>
    /// The screen shows one message for every refused sign-in. An unknown
    /// operator, a wrong password, an inactive account and an attempt that the
    /// throttle has refused are all reported with the same text, so that the
    /// screen cannot be used to discover which operator names exist. The
    /// reason for the refusal is recorded in the application log instead.
    /// </remarks>
    [RelayCommand]
    private async Task SignInAsync()
    {
        if (string.IsNullOrWhiteSpace(OperatorName))
        {
            ErrorMessage = UiText.Resolve("Msg.OperatorNameRequired");
            return;
        }

        var refused = false;

        var succeeded = await RunAsync(async () =>
        {
            try
            {
                var result = await _executor.SendAsync(new SignInRequest(OperatorName, Password));

                _session.Establish(result.Operator, result.SignedInAt);

                _shell.OnSessionEstablished();

                _navigation.NavigateTo(ScreenKeys.PatientWork);
            }
            catch (ForbiddenException)
            {
                refused = true;

                throw;
            }
        }).ConfigureAwait(true);

        if (succeeded)
        {
            Password = string.Empty;
            StatusMessage = UiText.Resolve("Msg.Signed");
            return;
        }

        if (refused)
        {
            // The refusal replaces the generic description of the exception,
            // so that the screen shows the same text for every cause.
            ErrorMessage = UiText.Resolve("Msg.SignInFailed");
        }
    }
}
