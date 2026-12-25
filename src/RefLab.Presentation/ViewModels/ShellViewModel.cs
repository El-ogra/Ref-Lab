using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using RefLab.Application.Abstractions;
using RefLab.Presentation.Bootstrap;
using RefLab.Presentation.Common;
using RefLab.Presentation.Navigation;
using RefLab.Infrastructure.Session;

namespace RefLab.Presentation.ViewModels;

/// <summary>
/// The view model of the application shell.
/// </summary>
/// <remarks>
/// <para>
/// The shell owns the module toolbar, the operator identity strip and the
/// navigation region. It holds no business logic: it forwards navigation
/// requests to the navigation service and reports the state of the signed-in
/// operator.
/// </para>
/// <para>
/// The session is cleared through <see cref="SessionCurrentUser"/>, the
/// concrete singleton that implements <see cref="ICurrentUser"/>. The
/// Application layer's abstraction exposes no sign-out operation, and the
/// Application layer is a completed layer that Phase 5 does not modify, so
/// the concrete type is used for exactly this one call.
/// </para>
/// </remarks>
public sealed partial class ShellViewModel : ViewModelBase
{
    private readonly INavigationService _navigation;
    private readonly OperatorSession _session;
    private readonly ICurrentUser _currentUser;
    private readonly IUiLanguageService _language;
    private readonly ICultureProvider _culture;
    private readonly WorkstationDatabase _database;

    /// <summary>Initialises a new shell view model.</summary>
    public ShellViewModel(
        RequestExecutor executor,
        INavigationService navigation,
        OperatorSession session,
        ICurrentUser currentUser,
        IUiLanguageService language,
        ICultureProvider culture,
        WorkstationDatabase database)
        : base(executor)
    {
        _navigation = navigation ?? throw new ArgumentNullException(nameof(navigation));
        _session = session ?? throw new ArgumentNullException(nameof(session));
        _currentUser = currentUser ?? throw new ArgumentNullException(nameof(currentUser));
        _language = language ?? throw new ArgumentNullException(nameof(language));
        _culture = culture ?? throw new ArgumentNullException(nameof(culture));
        _database = database ?? throw new ArgumentNullException(nameof(database));

        _languageValue = language.Current;

        _navigation.PropertyChanged += OnNavigationChanged;
    }

    /// <summary>The languages the interface can be shown in.</summary>
    public IReadOnlyList<UiLanguage> LanguageValues { get; } = Enum.GetValues<UiLanguage>();

    /// <summary>The language the interface is shown in.</summary>
    [ObservableProperty]
    private UiLanguage _languageValue;

    /// <summary>
    /// Called when the operator chooses the language of the interface.
    /// </summary>
    /// <remarks>
    /// The change is handed to the language service, which swaps the language
    /// dictionary of the application. The shell itself holds no text of its
    /// own, so nothing else has to be refreshed.
    /// </remarks>
    /// <remarks>
    /// The refusal of a screen is read again here, because the refusal is a
    /// message of the interface and the interface has just changed its
    /// language.
    /// </remarks>
    partial void OnLanguageValueChanged(UiLanguage value)
    {
        _language.SetLanguage(value);

        ApplyRefusal();
    }

    /// <inheritdoc />
    public override string Title => "Ref Lab";

    /// <summary>The view of the current screen.</summary>
    public object? CurrentView => _navigation.CurrentView;

    /// <summary>The name of the signed-in operator, when there is one.</summary>
    public string OperatorName => _currentUser.OperatorName ?? string.Empty;

    /// <summary>Whether an operator is signed in.</summary>
    public bool IsAuthenticated => _currentUser.IsAuthenticated;

    /// <summary>
    /// The moment the operator signed in, as it is shown in the status strip.
    /// </summary>
    public string LastSignInText => _session.SignedInAt is null
        ? string.Empty
        : _session.SignedInAt.Value.ToLocalTime().ToString("ddd, dd MMM yyyy HH:mm", _culture.Current);

    /// <summary>
    /// The workstation's current date, as it is shown in the status strip.
    /// </summary>
    /// <remarks>
    /// This is the date on the operator's own workstation, which is what the
    /// laboratory's status strip shows. It is a display value rather than a
    /// recorded fact, so it is read from the workstation clock rather than
    /// from the laboratory's own clock.
    /// </remarks>
    public string TodayText => DateTime.Now.ToString("ddd, dd-MMM-yyyy HH:mm", _culture.Current);

    /// <summary>The key of the current screen.</summary>
    public string? CurrentScreenKey => _navigation.CurrentScreenKey;

    /// <summary>
    /// The name of the laboratory database the workstation is attached to.
    /// </summary>
    /// <remarks>
    /// The strip of the shell names the database the work is going into, so
    /// that the operator always sees which laboratory the workstation is
    /// attached to.
    /// </remarks>
    public string DatabaseText => _database.Name;

    /// <summary>
    /// The server the laboratory database is held on.
    /// </summary>
    /// <remarks>
    /// The strip of the shell names the server as well as the database, so
    /// that the operator always sees which laboratory the workstation has
    /// found and works against.
    /// </remarks>
    public string ServerText => _database.Server;

    /// <summary>
    /// The version of the build that is installed.
    /// </summary>
    public string VersionText => SupportInformation.VersionOf();

    /// <summary>Navigates to a screen.</summary>
    /// <param name="screenKey">The key of the target screen.</param>
    [RelayCommand]
    private void Navigate(string? screenKey)
    {
        if (string.IsNullOrWhiteSpace(screenKey))
        {
            return;
        }

        _navigation.NavigateTo(screenKey);
    }

    /// <summary>Returns to the previously visited screen.</summary>
    [RelayCommand]
    private void Back() => _navigation.GoBack();

    /// <summary>Ends the session and returns to the sign-in screen.</summary>
    /// <remarks>
    /// The history of the visited screens belongs to the session. It is
    /// forgotten when the session ends, so that the operator who signs in
    /// next cannot walk back into the screens of the operator who signed out.
    /// </remarks>
    [RelayCommand]
    private void SignOut()
    {
        _session.Clear();

        _navigation.ClearHistory();

        _navigation.NavigateTo(ScreenKeys.SignIn);

        OnPropertyChanged(nameof(OperatorName));
        OnPropertyChanged(nameof(IsAuthenticated));
    }

    /// <summary>Called by the sign-in screen once the session has been established.</summary>
    public void OnSessionEstablished()
    {
        OnPropertyChanged(nameof(OperatorName));
        OnPropertyChanged(nameof(IsAuthenticated));
    }

    private void OnNavigationChanged(object? sender, PropertyChangedEventArgs e)
    {
        OnPropertyChanged(nameof(CurrentView));
        OnPropertyChanged(nameof(CurrentScreenKey));

        if (string.Equals(e.PropertyName, nameof(INavigationService.LastRefusal), StringComparison.Ordinal))
        {
            ApplyRefusal();
        }
    }

    /// <summary>
    /// Shows the refusal of the last navigation in the status strip.
    /// </summary>
    /// <remarks>
    /// A screen an operator may not use is not opened, and the refusal names
    /// the permission that is missing. The refusal is shown in the strip of
    /// the shell rather than in a dialogue, so that it does not interrupt the
    /// work the operator was doing, and it is cleared as soon as a navigation
    /// succeeds.
    /// </remarks>
    private void ApplyRefusal() => ErrorMessage = _navigation.LastRefusal;
}
