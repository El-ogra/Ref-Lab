using System.Collections.ObjectModel;
using System.Reflection;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MediatR;
using RefLab.Application.Common;
using RefLab.Application.Features.Catalogue;
using RefLab.Application.Features.Configuration;
using RefLab.Application.Features.Patients;
using RefLab.Application.Features.Reporting;
using RefLab.Application.Features.Results;
using RefLab.Infrastructure.Configuration;
using RefLab.Domain.Enums;
using RefLab.Presentation.Common;
using RefLab.Presentation.Navigation;
using RefLab.Presentation.ViewModels.Panels;

namespace RefLab.Presentation.ViewModels;

/// <summary>
/// The view model of the patient work screen.
/// </summary>
/// <remarks>
/// <para>
/// The patient work screen is the clinical core of the application. It carries
/// the three surfaces the reference product kept together in one window: the
/// English test-catalogue panel on the left, the Arabic patient panel on the
/// right, and the results of the ordered tests underneath.
/// </para>
/// <para>
/// Every value the screen shows is returned by the Application layer. The
/// screen sends requests through the request executor and copies the responses
/// into its display state; it never computes a clinical value, a total or a
/// classification of its own.
/// </para>
/// <para>
/// The screen carries the binding keyboard shortcuts: F8 reviews the selected
/// result, F9 saves the result that is being entered, and F11 and F12 are the
/// two stages of the print operation.
/// </para>
/// </remarks>
public sealed partial class PatientWorkViewModel : ViewModelBase, INavigationAware
{
    /// <summary>The fixed length of the composite order identifier.</summary>
    private const int OrderIdentifierLength = 13;

    /// <summary>
    /// The full name of the application operation that issues the per-patient report.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The operation belongs to the Application layer and is added there in
    /// this phase. The screen addresses it by its name until the request
    /// contract is available to the presentation layer, so that the screen
    /// keeps one behaviour in every build and the operator is told plainly
    /// when the operation is missing.
    /// </para>
    /// <para>
    /// The operation is expected to take the order, the ordered list of the
    /// test codes and the destination directory.
    /// </para>
    /// </remarks>
    private readonly IErrorPresenter _errorPresenter;
    private readonly IMediator _mediator;

    /// <summary>Initialises a new patient work view model.</summary>
    public PatientWorkViewModel(
        RequestExecutor executor,
        IErrorPresenter errorPresenter,
        MethodSheetPanelViewModel methodSheet,
        DerivationPanelViewModel derivation,
        IMediator mediator,
        WorkstationConfiguration configuration)
        : base(executor)
    {
        _errorPresenter = errorPresenter ?? throw new ArgumentNullException(nameof(errorPresenter));
        _mediator = mediator ?? throw new ArgumentNullException(nameof(mediator));
        MethodSheet = methodSheet ?? throw new ArgumentNullException(nameof(methodSheet));
        Derivation = derivation ?? throw new ArgumentNullException(nameof(derivation));

        // The folder the laboratory prints into is the folder the
        // workstation is configured with; the operator may change it.
        _destinationDirectory = configuration?.OutputFolder ?? string.Empty;

        // The derivation panel writes a derived value into the selected
        // result. The screen owns the result sheet, so the panel tells the
        // screen what it wrote and the screen replaces the row.
        Derivation.DerivedValueWritten += OnDerivedValueWritten;
    }

    /// <inheritdoc />
    public override string Title => "Patient work";

    /// <summary>The Arabic patient panel.</summary>
    public PatientPanelViewModel Patient { get; } = new();

    /// <summary>The English test-catalogue panel.</summary>
    public CataloguePanelViewModel Catalogue { get; } = new();

    /// <summary>The method sheet and critical values panel.</summary>
    public MethodSheetPanelViewModel MethodSheet { get; }

    /// <summary>The derivation panel.</summary>
    public DerivationPanelViewModel Derivation { get; }

    /// <summary>The patients found by the last search.</summary>
    public ObservableCollection<PatientDto> SearchResults { get; } = new();

    /// <summary>The cases returned by the follow-up query.</summary>
    public ObservableCollection<CaseFollowUpDto> Cases { get; } = new();

    /// <summary>The ordered tests of the current order.</summary>
    public ObservableCollection<OrderTestDto> Tests { get; } = new();

    /// <summary>
    /// The tests selected for the per-patient report, in the order the
    /// operator arranged them.
    /// </summary>
    /// <remarks>
    /// The report of one patient carries the tests the operator chose and the
    /// order he chose them in. The list is the document's table of contents:
    /// it is what the report is built from, and it is rebuilt in the order it
    /// is shown here.
    /// </remarks>
    public ObservableCollection<OrderTestDto> PatientReportTests { get; } = new();

    /// <summary>The history sheets recorded for the current patient.</summary>
    public ObservableCollection<PatientHistoryDto> HistorySheets { get; } = new();

    /// <summary>
    /// The currency a new order of this laboratory is billed in.
    /// </summary>
    /// <remarks>
    /// It is read from the settings of the laboratory, so that an installation
    /// that bills in another currency does not have to change the source.
    /// </remarks>
    [ObservableProperty]
    private string _defaultCurrencyCode = LabCurrency.Code;

    /// <summary>The search term.</summary>
    [ObservableProperty]
    private string? _searchTerm;

    /// <summary>
    /// Whether the patient is hidden from the accounting.
    /// </summary>
    /// <remarks>
    /// A patient can be taken out of the accounting — a member of the staff,
    /// an account settled by another arrangement. The clinical record of the
    /// patient is untouched.
    /// </remarks>
    [ObservableProperty]
    private bool _isHiddenFromAccounting;

    /// <summary>The search telephone number.</summary>
    [ObservableProperty]
    private string? _searchPhone;

    /// <summary>The treating physician the search is scoped to.</summary>
    [ObservableProperty]
    private string? _searchPhysicianCode;

    /// <summary>The sex the search is scoped to.</summary>
    [ObservableProperty]
    private Sex? _searchSex;

    /// <summary>The lower bound of the age the search is scoped to.</summary>
    [ObservableProperty]
    private decimal? _searchAgeFrom;

    /// <summary>The upper bound of the age the search is scoped to.</summary>
    [ObservableProperty]
    private decimal? _searchAgeTo;

    /// <summary>The unit of the age the search is scoped to.</summary>
    [ObservableProperty]
    private AgeUnit? _searchAgeUnit;

    /// <summary>The card or accession number the search is scoped to.</summary>
    [ObservableProperty]
    private string? _searchCardNumber;

    /// <summary>The requested test the search is scoped to.</summary>
    [ObservableProperty]
    private int? _searchTestCode;

    /// <summary>The first day of the period the search is scoped to.</summary>
    [ObservableProperty]
    private DateTime? _searchFrom;

    /// <summary>The last day of the period the search is scoped to.</summary>
    [ObservableProperty]
    private DateTime? _searchTo;

    /// <summary>The state of the work the search is scoped to.</summary>
    [ObservableProperty]
    private PatientWorkState? _searchWorkState;

    /// <summary>The work states offered by the search panel.</summary>
    public IReadOnlyList<PatientWorkState> WorkStates { get; } = Enum.GetValues<PatientWorkState>();

    /// <summary>The age units offered by the search panel.</summary>
    public IReadOnlyList<AgeUnit> AgeUnits { get; } = Enum.GetValues<AgeUnit>();

    /// <summary>The sexes offered by the search panel.</summary>
    public IReadOnlyList<Sex> Sexes { get; } = Enum.GetValues<Sex>();

    /// <summary>The patient found by the last search.</summary>
    [ObservableProperty]
    private PatientDto? _selectedPatient;

    /// <summary>The order identifier allocated for the current patient.</summary>
    [ObservableProperty]
    private string? _allocatedIdentifier;

    /// <summary>The thirteen characters of the order identifier, as entered by the operator.</summary>
    [ObservableProperty]
    private string? _identifierInput;

    /// <summary>The identifier of the current order.</summary>
    [ObservableProperty]
    private Guid? _orderId;

    /// <summary>The identifier of the current patient.</summary>
    [ObservableProperty]
    private Guid? _patientId;

    /// <summary>The test whose result is being entered.</summary>
    [ObservableProperty]
    private OrderTestDto? _selectedTest;

    /// <summary>
    /// The test of the current order that is selected for the report.
    /// </summary>
    /// <remarks>
    /// The selection is separate from the selection of the row under entry:
    /// the operator picks the test he wants to report without disturbing the
    /// result he is typing.
    /// </remarks>
    [ObservableProperty]
    private OrderTestDto? _selectedReportCandidate;

    /// <summary>The entry of the report list that is selected.</summary>
    [ObservableProperty]
    private OrderTestDto? _selectedReportEntry;

    /// <summary>The previous visit the operator selected by hand.</summary>
    [ObservableProperty]
    private PatientHistoryDto? _selectedHistorySheet;

    /// <summary>The result value being entered.</summary>
    [ObservableProperty]
    private string? _resultValue;

    /// <summary>The unit of the result being entered.</summary>
    [ObservableProperty]
    private string? _resultUnit;

    /// <summary>The comment attached to the result being entered.</summary>
    [ObservableProperty]
    private string? _resultComment;

    /// <summary>The slot of the additional result being entered.</summary>
    [ObservableProperty]
    private int _additionalResultSlot;

    /// <summary>The value of the additional result being entered.</summary>
    [ObservableProperty]
    private string? _additionalResultValue;

    /// <summary>
    /// Whether the specimen of the selected test was taken outside the laboratory.
    /// </summary>
    /// <remarks>
    /// The reference system carries this as the standard comment of a result and
    /// prints it under the analyte on the report.
    /// </remarks>
    [ObservableProperty]
    private bool _sampleTakenOutsideLab;

    /// <summary>The number of copies the print operation produces.</summary>
    [ObservableProperty]
    private int _copyCount = 1;

    /// <summary>The laboratory the sample was referred to.</summary>
    [ObservableProperty]
    private string? _selectedLaboratory;

    /// <summary>The amount settled when the results are handed over.</summary>
    [ObservableProperty]
    private decimal? _handOverAmount;

    /// <summary>The payment type used when the results are handed over.</summary>
    [ObservableProperty]
    private int _paymentType;

    /// <summary>The destination directory of the print operation.</summary>
    [ObservableProperty]
    private string _destinationDirectory = string.Empty;

    /// <summary>The category the printed report is filed under.</summary>
    [ObservableProperty]
    private ReportCategory _reportCategory = ReportCategory.Individual;

    /// <summary>The file the last print produced.</summary>
    [ObservableProperty]
    private string? _lastPrintedPath;

    /// <summary>The path of the patient picture being attached.</summary>
    [ObservableProperty]
    private string? _picturePath;

    /// <summary>
    /// The first day of the period the consolidated report covers.
    /// </summary>
    /// <remarks>
    /// The period is chosen on the screen with a calendar, so it is held as
    /// the day it is and is turned into the moment the period starts when
    /// the report is produced.
    /// </remarks>
    [ObservableProperty]
    private DateTime? _consolidatedFrom;

    /// <summary>The last day of the period the consolidated report covers.</summary>
    [ObservableProperty]
    private DateTime? _consolidatedTo;

    /// <summary>Searches for a patient.</summary>
    [RelayCommand]
    private async Task SearchAsync()
    {
        await RunAsync(async () =>
        {
            var page = PageRequest.First();

            DateTimeOffset? from = SearchFrom.HasValue
                ? new DateTimeOffset(DateOnly.FromDateTime(SearchFrom.Value.Date), TimeOnly.MinValue, TimeSpan.Zero)
                : null;
            DateTimeOffset? to = SearchTo.HasValue
                ? new DateTimeOffset(DateOnly.FromDateTime(SearchTo.Value.Date), TimeOnly.MaxValue, TimeSpan.Zero)
                : null;

            var result = await _executor.SendAsync(new SearchPatientsQuery(
                SearchTerm,
                SearchPhone,
                page,
                PhysicianCode: SearchPhysicianCode,
                SexFilter: SearchSex,
                AgeFrom: SearchAgeFrom,
                AgeTo: SearchAgeTo,
                AgeUnitFilter: SearchAgeUnit,
                CardNumber: SearchCardNumber,
                TestCode: SearchTestCode,
                From: from,
                To: to,
                WorkState: SearchWorkState));

            SearchResults.Clear();

            foreach (var patient in result.Items)
            {
                SearchResults.Add(patient);
            }

            StatusMessage = UiText.Format("Msg.ResultTotalCountPatientSFound", result.TotalCount);
        }).ConfigureAwait(true);
    }

    /// <summary>
    /// Takes the patient out of the accounting, or puts them back in.
    /// </summary>
    /// <remarks>
    /// The patient's clinical record is untouched: the flag governs what the
    /// cash desk and the stock take count.
    /// </remarks>
    [RelayCommand]
    private async Task SetAccountingVisibilityAsync()
    {
        if (PatientId is null)
        {
            ErrorMessage = UiText.Resolve("Msg.RegisterOpenPatient");
            return;
        }

        await RunAsync(async () =>
        {
            await _executor.SendAsync(new SetPatientAccountingVisibilityCommand(
                PatientId.Value,
                IsHiddenFromAccounting));

            StatusMessage = IsHiddenFromAccounting
                ? UiText.Resolve("Msg.PatientHiddenFromAccounting")
                : UiText.Resolve("Msg.PatientCountedInAccounting");
        }).ConfigureAwait(true);
    }

    /// <summary>
    /// The code of the group the operator adds in one action.
    /// </summary>
    [ObservableProperty]
    private int _selectedGroupCode;

    /// <summary>
    /// The reusable comments of the analyte under entry.
    /// </summary>
    /// <remarks>
    /// The comment registered against the analyte is offered in a drop-down
    /// under the result, so that the bench does not retype the same sentence
    /// every day.
    /// </remarks>
    public ObservableCollection<TestCommentDto> TestComments { get; } = new();

    /// <summary>
    /// The comment the operator chose from the drop-down.
    /// </summary>
    [ObservableProperty]
    private TestCommentDto? _selectedTestComment;

    /// <summary>
    /// The treatments the patient is receiving.
    /// </summary>
    public ObservableCollection<PatientTreatmentDto> PatientTreatments { get; } = new();

    /// <summary>
    /// The imaging recorded for the patient.
    /// </summary>
    public ObservableCollection<PatientImagingDto> PatientImaging { get; } = new();

    /// <summary>
    /// The name of the treatment the operator records.
    /// </summary>
    [ObservableProperty]
    private string? _treatmentName;

    /// <summary>
    /// The description of the imaging the operator records.
    /// </summary>
    [ObservableProperty]
    private string? _imagingDescription;

    /// <summary>
    /// The day the imaging was performed.
    /// </summary>
    [ObservableProperty]
    private DateTime? _imagingPerformedOn = DateTime.Today;

    /// <summary>
    /// Adds the whole group to the patient in one action.
    /// </summary>
    /// <remarks>
    /// The tests of the group are ordered together and the membership is
    /// recorded, so that a single member of the group can be removed again.
    /// </remarks>
    [RelayCommand]
    private async Task AddGroupAsync()
    {
        if (OrderId is null)
        {
            ErrorMessage = UiText.Resolve("Msg.RegisterOpenPatient");
            return;
        }

        await RunAsync(async () =>
        {
            var group = await _executor.SendAsync(new GetTestGroupQuery(SelectedGroupCode));

            var members = group.Members.Select(member => member.TestCode).ToArray();

            var groupMembers = group.Members.ToDictionary(
                member => member.TestCode,
                member => group.MainTestCode);

            await _executor.SendAsync(new OrderTestsCommand(OrderId.Value, members, groupMembers));

            await LoadOrderAsync().ConfigureAwait(true);

            StatusMessage = UiText.Format("Msg.MembersLengthTestSGroupOrdered", members.Length);
        }).ConfigureAwait(true);
    }

    /// <summary>
    /// Removes the selected test from the order.
    /// </summary>
    /// <remarks>
    /// The removal takes the result and the document of the test with it, so
    /// that no orphan is left behind.
    /// </remarks>
    [RelayCommand]
    private async Task RemoveSelectedTestAsync()
    {
        if (SelectedTest is null)
        {
            ErrorMessage = UiText.Resolve("Msg.SelectTest");
            return;
        }

        await RunAsync(async () =>
        {
            var removed = await _executor.SendAsync(new RemoveOrderTestCommand(SelectedTest.Id));

            await LoadOrderAsync().ConfigureAwait(true);

            StatusMessage = removed.HadResult
                ? UiText.Resolve("Msg.TestAndResultRemovedFromOrder")
                : UiText.Resolve("Msg.TestRemovedFromOrder");
        }).ConfigureAwait(true);
    }

    /// <summary>
    /// Reads the reusable comments of the analyte under entry.
    /// </summary>
    [RelayCommand]
    private async Task LoadTestCommentsAsync()
    {
        if (SelectedTest is null)
        {
            return;
        }

        await RunAsync(async () =>
        {
            var comments = await _executor.SendAsync(new GetTestCommentsQuery(SelectedTest.TestCode));

            TestComments.Clear();

            foreach (var comment in comments)
            {
                TestComments.Add(comment);
            }
        }).ConfigureAwait(true);
    }

    /// <summary>
    /// Inserts the comment the operator chose into the result.
    /// </summary>
    [RelayCommand]
    private void InsertTestComment()
    {
        if (SelectedTestComment is null)
        {
            return;
        }

        ResultComment = string.IsNullOrWhiteSpace(ResultComment)
            ? SelectedTestComment.Text
            : ResultComment + " " + SelectedTestComment.Text;

        StatusMessage = UiText.Resolve("Msg.CommentInserted");
    }

    /// <summary>
    /// Records a treatment the patient is receiving.
    /// </summary>
    [RelayCommand]
    private async Task RecordTreatmentAsync()
    {
        if (PatientId is null)
        {
            ErrorMessage = UiText.Resolve("Msg.RegisterOpenPatient");
            return;
        }

        if (string.IsNullOrWhiteSpace(TreatmentName))
        {
            ErrorMessage = UiText.Resolve("Msg.NameTreatmentRequired");
            return;
        }

        await RunAsync(async () =>
        {
            await _executor.SendAsync(new RecordPatientTreatmentCommand(
                PatientId.Value,
                TreatmentName!.Trim()));

            await LoadMedicalBackgroundAsync().ConfigureAwait(true);

            StatusMessage = UiText.Resolve("Msg.TreatmentRecorded");
        }).ConfigureAwait(true);
    }

    /// <summary>
    /// Records an imaging examination the patient underwent.
    /// </summary>
    [RelayCommand]
    private async Task RecordImagingAsync()
    {
        if (PatientId is null)
        {
            ErrorMessage = UiText.Resolve("Msg.RegisterOpenPatient");
            return;
        }

        if (string.IsNullOrWhiteSpace(ImagingDescription) || !ImagingPerformedOn.HasValue)
        {
            ErrorMessage = UiText.Resolve("Msg.DescriptionDayExaminationRequired");
            return;
        }

        await RunAsync(async () =>
        {
            await _executor.SendAsync(new RecordPatientImagingCommand(
                PatientId.Value,
                ImagingDescription!.Trim(),
                DateOnly.FromDateTime(ImagingPerformedOn!.Value)));

            await LoadMedicalBackgroundAsync().ConfigureAwait(true);

            StatusMessage = UiText.Resolve("Msg.ExaminationRecorded");
        }).ConfigureAwait(true);
    }

    /// <summary>
    /// Reads the medical background of the patient.
    /// </summary>
    [RelayCommand]
    private async Task LoadMedicalBackgroundAsync()
    {
        if (PatientId is null)
        {
            return;
        }

        await RunAsync(async () =>
        {
            var background = await _executor.SendAsync(new GetPatientMedicalBackgroundQuery(PatientId.Value));

            PatientTreatments.Clear();

            foreach (var treatment in background.Treatments)
            {
                PatientTreatments.Add(treatment);
            }

            PatientImaging.Clear();

            foreach (var examination in background.Imaging)
            {
                PatientImaging.Add(examination);
            }
        }).ConfigureAwait(true);
    }

    /// <summary>Registers a patient and opens the order.</summary>
    [RelayCommand]
    private async Task RegisterAsync()
    {
        if (string.IsNullOrWhiteSpace(Patient.Name))
        {
            ErrorMessage = UiText.Resolve("Msg.PatientNameRequired");
            return;
        }

        await RunAsync(async () =>
        {
            // The currency of a new order is the configured currency of the
            // laboratory. It is read from the settings at the moment the
            // order is raised, so that changing the currency changes the
            // orders that follow it.
            var settings = await _executor.SendAsync(new GetLaboratorySettingsQuery());

            DefaultCurrencyCode = settings.DefaultCurrencyCode;

            var order = await _executor.SendAsync(new RegisterPatientCommand(
                Patient.Name,
                Patient.Sex,
                Patient.Age,
                Patient.AgeUnit,
                Patient.BirthDate.HasValue ? DateOnly.FromDateTime(Patient.BirthDate.Value) : null,
                Patient.Address,
                Patient.Phone,
                Patient.Mobile,
                Patient.Fax,
                Patient.Email,
                Patient.ReferringPhysicianCode,
                Patient.ReceptionNote,
                DefaultCurrencyCode,
                CreateOrder: true,
                ReferringPartyCode: Patient.ReferringPartyCode));

            OrderId = order.Id;
            PatientId = order.PatientId;

            Patient.LegacyIdentifier = order.LegacyIdentifier;
            Patient.Barcode = order.Barcode;
            Patient.CurrencyCode = order.CurrencyCode;
            Patient.RecordStatus = order.Status.ToString();

            await LoadOrderAsync().ConfigureAwait(true);

            StatusMessage = UiText.Resolve("Msg.PatientRegistered");
        }).ConfigureAwait(true);
    }

    /// <summary>Validates and allocates the order identifier of the current patient.</summary>
    /// <remarks>
    /// <para>
    /// The identifier is allocated through the query of the Application layer
    /// and attached to the order through the command. The thirteen characters
    /// the operator typed are read in the published positional layout:
    /// positions 1-2 are the leading segment, 3-4 the person key, 5-9 the
    /// middle segment, 10-12 the display code and 13 the trailing character.
    /// </para>
    /// <para>
    /// The segments are addressed by name, so that the screen cannot
    /// transpose them: the layout is the most consequential data contract of
    /// the product, and a named argument binds to the segment it names
    /// whatever the order the request declares them in.
    /// </para>
    /// </remarks>
    [RelayCommand]
    private async Task AllocateIdentifierAsync()
    {
        var value = (IdentifierInput ?? string.Empty).Trim();

        if (value.Length != OrderIdentifierLength)
        {
            ErrorMessage = UiText.Format("Msg.OrderIdentifierExactlyOrderIdentifierLengthCharactersLong", OrderIdentifierLength);
            return;
        }

        if (OrderId is null)
        {
            ErrorMessage = UiText.Resolve("Msg.RegisterPatientAllocatingOrderIdentifier");
            return;
        }

        await RunAsync(async () =>
        {
            var leading = value.Substring(0, 2);
            var personKey = value.Substring(2, 2);
            var middle = value.Substring(4, 5);
            var displayCode = value.Substring(9, 3);
            var trailing = value[12];

            var allocated = await _executor.SendAsync(new AllocateOrderIdentifierQuery(
                LeadingSegment: leading,
                PersonKey: personKey,
                MiddleSegment: middle,
                DisplayCode: displayCode,
                TrailingCharacter: trailing)).ConfigureAwait(true);

            // The identifier the domain assembled must be the identifier the
            // operator typed. The check is the screen's own guard against the
            // transposition the layout invites: if the two differ, the
            // identifier is refused rather than attached.
            if (!string.Equals(allocated.Value, value, StringComparison.Ordinal))
            {
                throw new ConflictException(
                    "The allocated identifier does not match the identifier that was typed.");
            }

            var attached = await _executor.SendAsync(new AttachOrderIdentifierCommand(
                OrderId!.Value,
                leading,
                personKey,
                middle,
                displayCode,
                trailing)).ConfigureAwait(true);

            AllocatedIdentifier = attached.Value;
            Patient.LegacyIdentifier = attached.Value;
            IdentifierInput = attached.Value;

            StatusMessage = UiText.Resolve("Msg.OrderIdentifierAllocated");
        }).ConfigureAwait(true);
    }

    /// <summary>Opens the order of the selected patient.</summary>
    [RelayCommand]
    private async Task OpenSelectedPatientAsync()
    {
        if (SelectedPatient is null)
        {
            ErrorMessage = UiText.Resolve("Msg.SelectPatient");
            return;
        }

        await RunAsync(async () =>
        {
            var orders = await _executor.SendAsync(new SearchPatientsQuery(SelectedPatient.Name, null, PageRequest.First()));

            var patient = orders.Items.FirstOrDefault(candidate => candidate.Id == SelectedPatient.Id) ?? SelectedPatient;

            PatientId = patient.Id;
            Patient.Name = patient.Name;
            Patient.Sex = patient.Sex;
            Patient.Age = patient.Age;
            // The unit of the age is preserved exactly as it was recorded.
            // A patient whose age was recorded without a unit is shown without
            // one; it is never shown as years, because the panel would then
            // state a unit the laboratory never entered.
            Patient.AgeUnit = patient.AgeUnit;
            Patient.BirthDate = patient.BirthDate.HasValue ? patient.BirthDate.Value.ToDateTime(TimeOnly.MinValue) : null;
            Patient.Address = patient.Address;
            Patient.Phone = patient.Phone;
            Patient.Mobile = patient.Mobile;
            Patient.Fax = patient.Fax;
            Patient.Email = patient.Email;
            Patient.ReferringPhysicianCode = patient.ReferringPhysicianCode;
            Patient.ReceptionNote = patient.ReceptionNote;

            StatusMessage = UiText.Resolve("Msg.PatientOpen");
        }).ConfigureAwait(true);
    }

    /// <summary>Reloads the ordered tests of the current order.</summary>
    [RelayCommand]
    private async Task LoadOrderAsync()
    {
        if (OrderId is null)
        {
            return;
        }

        await RunAsync(async () =>
        {
            var order = await _executor.SendAsync(new GetPatientOrderQuery(OrderId.Value));

            OrderId = order.Id;
            PatientId = order.PatientId;

            Patient.LegacyIdentifier = order.LegacyIdentifier;
            Patient.Barcode = order.Barcode;
            Patient.CurrencyCode = order.CurrencyCode;
            Patient.RecordStatus = order.Status.ToString();

            Tests.Clear();

            foreach (var test in order.Tests)
            {
                Tests.Add(test);
            }
        }).ConfigureAwait(true);
    }

    /// <summary>Orders the selected catalogue tests for the current order.</summary>
    [RelayCommand]
    private async Task OrderTestsAsync()
    {
        if (OrderId is null)
        {
            ErrorMessage = UiText.Resolve("Msg.RegisterOpenPatient");
            return;
        }

        var codes = Catalogue.SelectedTests.Select(test => test.Code).Distinct().ToArray();

        if (codes.Length == 0)
        {
            ErrorMessage = UiText.Resolve("Msg.SelectLeastOneTest");
            return;
        }

        await RunAsync(async () =>
        {
            var ordered = await _executor.SendAsync(new OrderTestsCommand(OrderId.Value, codes));

            Tests.Clear();

            foreach (var test in ordered)
            {
                Tests.Add(test);
            }

            Catalogue.ClearSelection();

            StatusMessage = UiText.Format("Msg.OrderedCountTestSOrdered", ordered.Count);
        }).ConfigureAwait(true);
    }

    /// <summary>
    /// Loads the selected row into the entry fields.
    /// </summary>
    /// <remarks>
    /// The result sheet of the reference system edits one row at a time: the
    /// row that is highlighted carries its own value, its own unit and its own
    /// comment into the entry area.
    /// </remarks>
    partial void OnSelectedTestChanged(OrderTestDto? value)
    {
        if (value is null)
        {
            return;
        }

        ResultValue = value.ResultText;
        ResultUnit = value.TestUnit;
        ResultComment = value.Comment;
        SampleTakenOutsideLab = value.SampleTakenOutsideLab;

        // The derivation panel writes a derived value into the result that is
        // under entry, so the panel is told which result that is.
        Derivation.SelectedResult = value;

        // The method sheet and the critical values of the analyte under entry
        // are loaded with the selection. The panel's own command runs the
        // load and owns the busy flag and the error message, so the call is
        // not wrapped in this view model's RunAsync: that helper refuses to
        // run while another operation holds the flag.
        _ = LoadMethodSheetAsync(value);
    }

    /// <summary>
    /// Loads the method sheet and the critical values of the selected test.
    /// </summary>
    /// <param name="test">The selected test.</param>
    private async Task LoadMethodSheetAsync(OrderTestDto test)
    {
        await MethodSheet.LoadAsync(test.TestCode).ConfigureAwait(true);
    }

    /// <summary>Saves the result that is being entered.</summary>
    [RelayCommand]
    private async Task SaveResultAsync()
    {
        if (SelectedTest is null)
        {
            ErrorMessage = UiText.Resolve("Msg.SelectTest");
            return;
        }

        if (string.IsNullOrWhiteSpace(ResultValue))
        {
            ErrorMessage = UiText.Resolve("Msg.ResultValueRequired");
            return;
        }

        await RunAsync(async () =>
        {
            var updated = await _executor.SendAsync(new EnterResultCommand(
                SelectedTest.Id,
                ResultValue ?? string.Empty,
                ResultUnit,
                ResultComment,
                SampleTakenOutsideLab)).ConfigureAwait(true);

            ReplaceTest(updated);

            // The entry keeps the row it just saved, so that the operator can
            // see what is on the sheet without selecting the row again.
            ResultValue = updated.ResultText;
            ResultUnit = updated.TestUnit;
            ResultComment = updated.Comment;
            SampleTakenOutsideLab = updated.SampleTakenOutsideLab;

            StatusMessage = UiText.Resolve("Msg.ResultSaved");
        }).ConfigureAwait(true);
    }

    /// <summary>
    /// Enters the result that is being entered and issues its report, as one action.
    /// </summary>
    /// <remarks>
    /// The operation enters the result, confirms it as reviewed, produces the
    /// report that carries it and records the print, in one transaction. The
    /// separate print path stays on the screen: the two are labelled apart,
    /// because one enters a result and the other prints one that is already
    /// on the sheet.
    /// </remarks>
    [RelayCommand]
    private async Task EnterResultAndIssueReportAsync()
    {
        if (SelectedTest is null)
        {
            ErrorMessage = UiText.Resolve("Msg.SelectTest");
            return;
        }

        if (string.IsNullOrWhiteSpace(ResultValue))
        {
            ErrorMessage = UiText.Resolve("Msg.ResultValueRequired");
            return;
        }

        if (string.IsNullOrWhiteSpace(DestinationDirectory))
        {
            ErrorMessage = UiText.Resolve("Msg.ChooseDestinationDirectory");
            return;
        }

        await RunAsync(async () =>
        {
            var issued = await _executor.SendAsync(new EnterResultAndIssueReportCommand(
                SelectedTest.Id,
                ResultValue ?? string.Empty,
                ResultUnit,
                ResultComment,
                SampleTakenOutsideLab,
                ReportCategory,
                DestinationDirectory)).ConfigureAwait(true);

            LastPrintedPath = issued.FullPath;

            await LoadOrderAsync().ConfigureAwait(true);

            StatusMessage = UiText.Format("Msg.ReportWrittenLastPrintedPath", LastPrintedPath);
        }).ConfigureAwait(true);
    }

    /// <summary>Saves an additional result of the selected test.</summary>
    [RelayCommand]
    private async Task SaveAdditionalResultAsync()
    {
        if (SelectedTest is null)
        {
            ErrorMessage = UiText.Resolve("Msg.SelectTest");
            return;
        }

        await RunAsync(async () =>
        {
            var updated = await _executor.SendAsync(new EnterAdditionalResultCommand(
                SelectedTest.Id,
                AdditionalResultSlot,
                AdditionalResultValue));

            ReplaceTest(updated);

            AdditionalResultValue = string.Empty;

            StatusMessage = UiText.Resolve("Msg.AdditionalResultSaved");
        }).ConfigureAwait(true);
    }

    /// <summary>Reviews the selected result.</summary>
    [RelayCommand]
    private async Task ReviewAsync()
    {
        if (SelectedTest is null)
        {
            ErrorMessage = UiText.Resolve("Msg.SelectTest");
            return;
        }

        await RunAsync(async () =>
        {
            var updated = await _executor.SendAsync(new ReviewResultCommand(SelectedTest.Id));

            ReplaceTest(updated);

            StatusMessage = UiText.Resolve("Msg.ResultReviewed");
        }).ConfigureAwait(true);
    }

    /// <summary>Refreshes the reference range frozen onto the selected test.</summary>
    /// <remarks>
    /// The range that was in force when the test was ordered is frozen onto
    /// the order row. When the laboratory amends its ranges, the frozen copy
    /// of a test that has not been released yet may be refreshed through the
    /// sanctioned path of the Application layer; the release guard of the
    /// domain still refuses a result that has already been reviewed, printed
    /// or handed over.
    /// </remarks>
    [RelayCommand]
    private async Task RefreshReferenceRangeAsync()
    {
        if (SelectedTest is null)
        {
            ErrorMessage = UiText.Resolve("Msg.SelectTest");
            return;
        }

        if (PatientId is null)
        {
            ErrorMessage = UiText.Resolve("Msg.RegisterOpenPatient");
            return;
        }

        await RunAsync(async () =>
        {
            var range = await _executor.SendAsync(new GetReferenceRangeForPatientQuery(
                PatientId.Value,
                SelectedTest.TestCode,
                SelectedTest.Id)).ConfigureAwait(true);

            await LoadOrderAsync().ConfigureAwait(true);

            StatusMessage = string.IsNullOrWhiteSpace(range.RangeText)
                ? UiText.Resolve("Msg.ReferenceRangeRefreshed")
                : UiText.Format("Msg.ReferenceRangeIsNowRange", range.RangeText);
        }).ConfigureAwait(true);
    }

    /// <summary>Hands the results of the current order over.</summary>
    [RelayCommand]
    private async Task HandOverAsync()
    {
        if (OrderId is null)
        {
            ErrorMessage = UiText.Resolve("Msg.RegisterOpenPatient");
            return;
        }

        await RunAsync(async () =>
        {
            var handed = await _executor.SendAsync(new HandOverResultsCommand(OrderId.Value, HandOverAmount, PaymentType));

            foreach (var test in handed)
            {
                ReplaceTest(test);
            }

            StatusMessage = UiText.Resolve("Msg.ResultsHanded");
        }).ConfigureAwait(true);
    }

    /// <summary>Generates the barcode of the current order.</summary>
    [RelayCommand]
    private async Task GenerateBarcodeAsync()
    {
        if (OrderId is null)
        {
            ErrorMessage = UiText.Resolve("Msg.RegisterOpenPatient");
            return;
        }

        await RunAsync(async () =>
        {
            var barcode = await _executor.SendAsync(new GeneratePatientBarcodeCommand(OrderId.Value));

            Patient.Barcode = barcode.Barcode;

            StatusMessage = UiText.Resolve("Msg.BarcodeGenerated");
        }).ConfigureAwait(true);
    }

    /// <summary>Attaches a patient picture to the current patient.</summary>
    [RelayCommand]
    private async Task AttachPictureAsync()
    {
        if (PatientId is null)
        {
            ErrorMessage = UiText.Resolve("Msg.RegisterOpenPatient");
            return;
        }

        if (string.IsNullOrWhiteSpace(PicturePath))
        {
            ErrorMessage = UiText.Resolve("Msg.ChoosePictureFile");
            return;
        }

        await RunAsync(async () =>
        {
            var picture = await _executor.SendAsync(new AttachPatientPictureCommand(
                PatientId.Value,
                1,
                PicturePath,
                null,
                OrderId));

            Patient.Pictures.Add(picture);

            PicturePath = string.Empty;

            StatusMessage = UiText.Resolve("Msg.PictureAttached");
        }).ConfigureAwait(true);
    }

    /// <summary>Prints the identity card of the current patient.</summary>
    /// <remarks>
    /// The identity card is printed from the patient record and carries the
    /// barcode that identifies the patient. The document is produced into the
    /// destination directory of the screen, and the path it was written to is
    /// shown to the operator.
    /// </remarks>
    [RelayCommand]
    private async Task PrintPatientIdCardAsync()
    {
        if (PatientId is null)
        {
            ErrorMessage = UiText.Resolve("Msg.RegisterOpenPatient");
            return;
        }

        if (string.IsNullOrWhiteSpace(DestinationDirectory))
        {
            ErrorMessage = UiText.Resolve("Msg.ChooseDestinationDirectory");
            return;
        }

        await RunAsync(async () =>
        {
            var card = await _executor.SendAsync(new PrintPatientIdCardCommand(
                PatientId.Value,
                DestinationDirectory)).ConfigureAwait(true);

            LastPrintedPath = card.Document?.FullPath;

            StatusMessage = LastPrintedPath is null
                ? UiText.Resolve("Msg.IdentityCardProduced")
                : UiText.Format("Msg.IdentityCardWrittenToPath", LastPrintedPath);
        }).ConfigureAwait(true);
    }

    /// <summary>Loads the case list for the follow-up view.</summary>
    [RelayCommand]
    private async Task LoadCasesAsync()
    {
        await RunAsync(async () =>
        {
            var cases = await _executor.SendAsync(new FollowUpCaseQuery(null, null, true));

            Cases.Clear();

            foreach (var item in cases)
            {
                Cases.Add(item);
            }

            StatusMessage = UiText.Format("Msg.CasesCountOpenCaseS", cases.Count);
        }).ConfigureAwait(true);
    }

    /// <summary>
    /// Loads the previous visits of the current patient.
    /// </summary>
    /// <remarks>
    /// The history sheets are the visits the patient has made before. The
    /// operator reads them here and chooses by hand the one he wants carried
    /// into the current report.
    /// </remarks>
    [RelayCommand]
    private async Task LoadPatientHistoryAsync()
    {
        if (PatientId is null)
        {
            ErrorMessage = UiText.Resolve("Msg.RegisterOpenPatient");
            return;
        }

        await RunAsync(async () =>
        {
            var sheets = await _executor.SendAsync(new GetPatientHistoryQuery(PatientId.Value)).ConfigureAwait(true);

            HistorySheets.Clear();

            foreach (var sheet in sheets)
            {
                HistorySheets.Add(sheet);
            }

            StatusMessage = UiText.Format("Msg.HistorySheetsCountPreviousVisitSPatient", HistorySheets.Count);
        }).ConfigureAwait(true);
    }

    /// <summary>
    /// Transfers the selected test of the order into the patient report.
    /// </summary>
    /// <remarks>
    /// The transfer is the gesture that builds the report: the test is taken
    /// from the order and placed in the report, where it can be rearranged
    /// before the document is issued.
    /// </remarks>
    [RelayCommand]
    private void AddToPatientReport()
    {
        var candidate = SelectedReportCandidate;

        if (candidate is null)
        {
            ErrorMessage = UiText.Resolve("Msg.SelectTest");
            return;
        }

        if (PatientReportTests.Contains(candidate))
        {
            ErrorMessage = UiText.Resolve("Msg.TestAlreadyReport");
            return;
        }

        PatientReportTests.Add(candidate);

        StatusMessage = UiText.Format("Msg.PatientReportTestsCountTestSReport", PatientReportTests.Count);
    }

    /// <summary>Moves the selected entry of the report one place up.</summary>
    [RelayCommand]
    private void MovePatientReportTestUp()
    {
        MovePatientReportTest(-1);
    }

    /// <summary>Moves the selected entry of the report one place down.</summary>
    [RelayCommand]
    private void MovePatientReportTestDown()
    {
        MovePatientReportTest(1);
    }

    /// <summary>
    /// Issues the report of the selected tests of the current order.
    /// </summary>
    /// <remarks>
    /// The document carries exactly the tests of the report list and exactly
    /// in the order of that list.
    /// </remarks>
    [RelayCommand]
    private async Task IssuePatientReportAsync()
    {
        if (OrderId is null)
        {
            ErrorMessage = UiText.Resolve("Msg.RegisterOpenPatient");
            return;
        }

        if (PatientReportTests.Count == 0)
        {
            ErrorMessage = UiText.Resolve("Msg.TransferLeastOneTestReport");
            return;
        }

        if (string.IsNullOrWhiteSpace(DestinationDirectory))
        {
            ErrorMessage = UiText.Resolve("Msg.ChooseDestinationDirectory");
            return;
        }

        var codes = PatientReportTests.Select(test => test.TestCode).ToArray();

        var request = CreatePatientReportRequest(OrderId.Value, codes, DestinationDirectory);

        if (request is null)
        {
            ErrorMessage = UiText.Resolve("Msg.ReportPatientAvailableBuild");
            return;
        }

        await RunAsync(async () =>
        {
            var response = await _mediator.Send(request).ConfigureAwait(true);

            LastPrintedPath = ProducedDocumentPath(response);

            StatusMessage = LastPrintedPath is null
                ? UiText.Resolve("Msg.PatientReportProduced")
                : UiText.Format("Msg.PatientReportWrittenToPath", LastPrintedPath);
        }).ConfigureAwait(true);
    }

    /// <summary>Prints the report of the patient's results.</summary>
    /// <remarks>
    /// The document carries the results of the whole order of the patient,
    /// not only the selected test.
    /// </remarks>
    [RelayCommand]
    private async Task PrintPatientReportAsync()
    {
        if (OrderId is null)
        {
            ErrorMessage = UiText.Resolve("Msg.OpenOrderPatient");
            return;
        }

        if (string.IsNullOrWhiteSpace(DestinationDirectory))
        {
            ErrorMessage = UiText.Resolve("Msg.ChooseDestinationDirectory");
            return;
        }

        await RunAsync(async () =>
        {
            var response = await _executor.SendAsync(new PrintPatientResultReportCommand(
                OrderId.Value,
                ReportCategory.Individual,
                DestinationDirectory)).ConfigureAwait(true);

            LastPrintedPath = ProducedDocumentPath(response);

            StatusMessage = LastPrintedPath is null
                ? UiText.Resolve("Msg.PatientReportDocumentProduced")
                : UiText.Format("Msg.PatientReportDocumentWrittenToPath", LastPrintedPath);
        }).ConfigureAwait(true);
    }

    /// <summary>Prints the recorded history of the patient.</summary>
    /// <remarks>
    /// The document lists the visits the laboratory has recorded for the
    /// patient, with their dates and their results.
    /// </remarks>
    [RelayCommand]
    private async Task PrintPatientHistoryAsync()
    {
        if (PatientId is null)
        {
            ErrorMessage = UiText.Resolve("Msg.OpenPatient");
            return;
        }

        if (string.IsNullOrWhiteSpace(DestinationDirectory))
        {
            ErrorMessage = UiText.Resolve("Msg.ChooseDestinationDirectory");
            return;
        }

        await RunAsync(async () =>
        {
            // The document covers every visit the laboratory holds for the
            // patient, so the period runs from the beginning of the record to
            // the present moment.
            var response = await _executor.SendAsync(new ProducePatientHistoryReportCommand(
                new DateTimeOffset(1900, 1, 1, 0, 0, 0, TimeSpan.Zero),
                DateTimeOffset.UtcNow,
                new[] { PatientId.Value },
                DestinationDirectory)).ConfigureAwait(true);

            LastPrintedPath = ProducedDocumentPath(response);

            StatusMessage = LastPrintedPath is null
                ? UiText.Resolve("Msg.PatientHistoryProduced")
                : UiText.Format("Msg.PatientHistoryWrittenToPath", LastPrintedPath);
        }).ConfigureAwait(true);
    }

    /// <summary>
    /// Issues the consolidated report of the period.
    /// </summary>
    /// <remarks>
    /// The consolidated report of the period is the listing of every result
    /// the laboratory produced in that period. It is a product of its own and
    /// it keeps its own name: the report of one patient, which is built from
    /// the tests the operator selected, is a different document.
    /// </remarks>
    [RelayCommand]
    private async Task IssueConsolidatedReportAsync()
    {
        if (ConsolidatedFrom is null || ConsolidatedTo is null)
        {
            ErrorMessage = UiText.Resolve("Msg.ChoosePeriodReport");
            return;
        }

        if (string.IsNullOrWhiteSpace(DestinationDirectory))
        {
            ErrorMessage = UiText.Resolve("Msg.ChooseDestinationDirectory");
            return;
        }

        await RunAsync(async () =>
        {
            var report = await _executor.SendAsync(new ProduceConsolidatedReportCommand(
                new DateTimeOffset(ConsolidatedFrom.Value),
                new DateTimeOffset(ConsolidatedTo.Value),
                DestinationDirectory)).ConfigureAwait(true);

            LastPrintedPath = report.Document?.FullPath;

            StatusMessage = LastPrintedPath is null
                ? UiText.Format("Msg.ConsolidatedReportProducedForCountOrders", report.OrderCount)
                : UiText.Format("Msg.ConsolidatedReportWrittenToPath", LastPrintedPath);
        }).ConfigureAwait(true);
    }

    /// <summary>Prepares the print operation and shows the destination.</summary>
    /// <remarks>This is the F11 stage: the destination and the category are chosen and confirmed.</remarks>
    [RelayCommand]
    private void PreparePrint()
    {
        if (SelectedTest is null)
        {
            ErrorMessage = UiText.Resolve("Msg.SelectTest");
            return;
        }

        if (string.IsNullOrWhiteSpace(DestinationDirectory))
        {
            ErrorMessage = UiText.Resolve("Msg.ChooseDestinationDirectory");
            return;
        }

        StatusMessage = UiText.Format("Msg.ReadyPrintDestinationDirectory", DestinationDirectory);
    }

    /// <summary>Prints the selected result.</summary>
    /// <remarks>This is the F12 stage: the report is produced.</remarks>
    [RelayCommand]
    private async Task PrintAsync()
    {
        if (SelectedTest is null)
        {
            ErrorMessage = UiText.Resolve("Msg.SelectTest");
            return;
        }

        if (string.IsNullOrWhiteSpace(DestinationDirectory))
        {
            ErrorMessage = UiText.Resolve("Msg.ChooseDestinationDirectory");
            return;
        }

        await RunAsync(async () =>
        {
            var printed = await _executor.SendAsync(new PrintResultReportCommand(
                SelectedTest.Id,
                ReportCategory,
                DestinationDirectory));

            LastPrintedPath = printed.FullPath;

            await LoadOrderAsync().ConfigureAwait(true);

            StatusMessage = UiText.Format("Msg.ReportWrittenLastPrintedPath", LastPrintedPath);
        }).ConfigureAwait(true);
    }

    /// <summary>Reloads the catalogue listing.</summary>
    [RelayCommand]
    private async Task LoadCatalogueAsync()
    {
        await RunAsync(async () =>
        {
            var page = PageRequest.First(200);

            var result = await _executor.SendAsync(new GetTestCatalogueQuery(Catalogue.Filter, null, true, page));

            Catalogue.Tests.Clear();

            foreach (var test in result.Items)
            {
                if (Catalogue.SendOutOnly && !test.IsSendOut)
                {
                    continue;
                }

                Catalogue.Tests.Add(test);
            }

            StatusMessage = UiText.Format("Msg.ResultTotalCountTestSCatalogue", result.TotalCount);
        }).ConfigureAwait(true);
    }


    /// <summary>Clears the patient panel and the results.</summary>
    [RelayCommand]
    private void ClearPatient()
    {
        Patient.Name = string.Empty;
        Patient.Age = null;
        Patient.Address = null;
        Patient.Phone = null;
        Patient.Mobile = null;
        Patient.Fax = null;
        Patient.Email = null;
        Patient.ReferringPhysicianCode = null;
        Patient.ReceptionNote = null;
        Patient.LegacyIdentifier = null;
        Patient.Barcode = null;
        Patient.RecordStatus = null;
        Patient.Pictures.Clear();

        Tests.Clear();
        Cases.Clear();
        PatientReportTests.Clear();
        HistorySheets.Clear();

        OrderId = null;
        PatientId = null;
        SelectedPatient = null;
        SelectedTest = null;
        SelectedReportCandidate = null;
        SelectedReportEntry = null;
        SelectedHistorySheet = null;
        AllocatedIdentifier = null;

        StatusMessage = UiText.Resolve("Msg.PanelCleared");
    }

    /// <inheritdoc />
    public void OnNavigatedTo(object? parameter)
    {
        if (parameter is Guid orderId)
        {
            OrderId = orderId;

            _ = LoadOrderAsync();
        }
        else if (parameter is Guid patientId)
        {
            PatientId = patientId;
        }

        _ = LoadLaboratoryCurrencyAsync();
    }

    /// <summary>
    /// Reads the currency the laboratory bills in.
    /// </summary>
    /// <remarks>
    /// A new order takes the currency of the laboratory. The constant of the
    /// presentation layer is only the fallback for an installation that has not
    /// configured a currency yet.
    /// </remarks>
    private async Task LoadLaboratoryCurrencyAsync()
    {
        await RunAsync(async () =>
        {
            var settings = await _executor.SendAsync(
                new RefLab.Application.Features.Configuration.GetLaboratorySettingsQuery());

            DefaultCurrencyCode = settings.DefaultCurrencyCode;

            Patient.CurrencyCode = settings.DefaultCurrencyCode;
        }).ConfigureAwait(true);
    }

    /// <inheritdoc />
    public void OnNavigatedFrom()
    {
    }

    private void ReplaceTest(OrderTestDto updated)
    {
        var index = -1;

        for (var position = 0; position < Tests.Count; position++)
        {
            if (Tests[position].Id == updated.Id)
            {
                index = position;
                break;
            }
        }

        if (index >= 0)
        {
            Tests[index] = updated;
        }
        else
        {
            Tests.Add(updated);
        }

        if (SelectedTest is not null && SelectedTest.Id == updated.Id)
        {
            SelectedTest = updated;
        }
    }

    /// <summary>
    /// Reports the previous visit the operator selected by hand.
    /// </summary>
    /// <remarks>
    /// The selection is made in the history list. The sheet that is selected
    /// is the one the operator wants carried into the current report, and the
    /// screen says which visit that is.
    /// </remarks>
    /// <param name="value">The selected history sheet.</param>
    partial void OnSelectedHistorySheetChanged(PatientHistoryDto? value)
    {
        if (value is null)
        {
            return;
        }

        StatusMessage = UiText.Format("Msg.PreviousVisitValueRequestDateYyyyMMDdSelected", value.RequestDate);
    }

    /// <summary>
    /// Moves the selected entry of the report list by the given number of places.
    /// </summary>
    /// <param name="offset">The number of places the entry moves.</param>
    private void MovePatientReportTest(int offset)
    {
        var entry = SelectedReportEntry;

        if (entry is null)
        {
            ErrorMessage = UiText.Resolve("Msg.SelectTestReport");
            return;
        }

        var index = PatientReportTests.IndexOf(entry);
        var target = index + offset;

        if (index < 0 || target < 0 || target >= PatientReportTests.Count)
        {
            ErrorMessage = offset < 0
                ? UiText.Resolve("Msg.TestAlreadyFirstInReport")
                : UiText.Resolve("Msg.TestAlreadyLastInReport");
            return;
        }

        PatientReportTests.Move(index, target);

        SelectedReportEntry = PatientReportTests[target];
    }

    /// <summary>
    /// Replaces the row of the result sheet after the derivation panel wrote a
    /// derived value into it.
    /// </summary>
    /// <param name="sender">The derivation panel.</param>
    /// <param name="written">The result as it was written.</param>
    private void OnDerivedValueWritten(object? sender, OrderTestDto written)
    {
        ReplaceTest(written);

        if (SelectedTest is not null && SelectedTest.Id == written.Id)
        {
            ResultValue = written.ResultText;
            ResultUnit = written.TestUnit;
            ResultComment = written.Comment;
        }
    }

    /// <summary>
    /// Builds the request of the operation that issues the per-patient report.
    /// </summary>
    /// <remarks>
    /// The operation belongs to the Application layer. It is addressed here by
    /// its name and by the shape it is expected to have — the order, the
    /// ordered list of the test codes and the destination directory — so that
    /// the screen keeps one behaviour while the request contract of the
    /// Application layer is still being settled.
    /// </remarks>
    /// <param name="orderId">The order the report belongs to.</param>
    /// <param name="testCodes">The test codes of the report, in their order.</param>
    /// <param name="destinationDirectory">The directory the document is written to.</param>
    /// <returns>
    /// The request that is sent to the Application layer, or
    /// <see langword="null"/> when the operation is not available.
    /// </returns>
    private static object CreatePatientReportRequest(
        Guid orderId,
        IReadOnlyList<int> testCodes,
        string destinationDirectory) =>
        new ProducePatientReportCommand(
            orderId,
            testCodes,
            ReportCategory.Individual,
            destinationDirectory);

    /// <summary>
    /// Resolves the arguments of a constructor of the report operation.
    /// </summary>
    /// <param name="parameters">The parameters of the constructor.</param>
    /// <param name="orderId">The order the report belongs to.</param>
    /// <param name="testCodes">The test codes of the report, in their order.</param>
    /// <param name="destinationDirectory">The directory the document is written to.</param>
    /// <returns>The arguments, or <see langword="null"/> when the constructor cannot be satisfied.</returns>
    private static object?[]? ResolveArguments(
        ParameterInfo[] parameters,
        Guid orderId,
        IReadOnlyList<int> testCodes,
        string destinationDirectory)
    {
        var arguments = new object?[parameters.Length];

        for (var index = 0; index < parameters.Length; index++)
        {
            var parameter = parameters[index];

            if (TryResolveArgument(parameter.Name, orderId, testCodes, destinationDirectory, out var value))
            {
                arguments[index] = value;
                continue;
            }

            if (!parameter.HasDefaultValue)
            {
                return null;
            }

            arguments[index] = parameter.DefaultValue;
        }

        return arguments;
    }

    /// <summary>
    /// Resolves the value of one parameter of the report operation.
    /// </summary>
    /// <param name="name">The name of the parameter.</param>
    /// <param name="orderId">The order the report belongs to.</param>
    /// <param name="testCodes">The test codes of the report, in their order.</param>
    /// <param name="destinationDirectory">The directory the document is written to.</param>
    /// <param name="value">The value of the parameter.</param>
    /// <returns><see langword="true"/> when the parameter is one of the three the screen supplies.</returns>
    private static bool TryResolveArgument(
        string? name,
        Guid orderId,
        IReadOnlyList<int> testCodes,
        string destinationDirectory,
        out object? value)
    {
        switch (name)
        {
            case "OrderId":
            case "Order":
            case "PatientOrderId":
                value = orderId;
                return true;

            case "TestCodes":
            case "Codes":
            case "Tests":
            case "SelectedTestCodes":
                value = testCodes;
                return true;

            case "DestinationDirectory":
            case "Destination":
            case "Directory":
                value = destinationDirectory;
                return true;

            default:
                value = null;
                return false;
        }
    }

    /// <summary>
    /// Reads the path of the document a produced report carries.
    /// </summary>
    /// <param name="response">The response of the report operation.</param>
    /// <returns>The path of the document, when the response carries one.</returns>
    private static string? ProducedDocumentPath(object? response)
    {
        if (response is null)
        {
            return null;
        }

        var path = DocumentPath(response);

        if (path is not null)
        {
            return path;
        }

        // The response may carry the rendered document in a property of its
        // own rather than in the response itself.
        foreach (var property in response.GetType().GetProperties())
        {
            if (!property.CanRead)
            {
                continue;
            }

            var value = property.GetValue(response);

            if (value is null)
            {
                continue;
            }

            path = DocumentPath(value);

            if (path is not null)
            {
                return path;
            }
        }

        return null;
    }

    /// <summary>
    /// Reads the path of a rendered document.
    /// </summary>
    /// <param name="document">The rendered document.</param>
    /// <returns>The path of the document, when it carries one.</returns>
    private static string? DocumentPath(object document)
    {
        var property = document.GetType().GetProperty("FullPath");

        if (property is null || !property.CanRead)
        {
            return null;
        }

        return property.GetValue(document) as string;
    }
}
