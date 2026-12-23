using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using RefLab.Application.Features.Configuration;
using RefLab.Application.Features.Worksheets;
using RefLab.Infrastructure.Configuration;
using RefLab.Presentation.Common;

namespace RefLab.Presentation.ViewModels;

/// <summary>
/// The view model of the work-sheet surface.
/// </summary>
/// <remarks>
/// <para>
/// The surface is a tab of the accounting workspace rather than a screen of
/// its own: the work sheet is a document the laboratory produces at the cash
/// desk, next to the invoice and the empty report.
/// </para>
/// <para>
/// It produces the two work sheets of the reference system: the work sheet
/// over a group of patients in a period, and the work sheet over a test or a
/// test group in a period. The scope of the sheet is the selection the
/// operator makes — the patients to include, or the test to list — and the
/// period is the one the operator names.
/// </para>
/// <para>
/// The surface honours the laboratory's own work-sheet printing setting. The
/// setting is read for every request, so that a setting the administrator
/// changed after the surface was opened is the one that applies.
/// </para>
/// </remarks>
public sealed partial class WorkSheetViewModel : ViewModelBase
{
    /// <summary>Initialises a new view model.</summary>
    /// <param name="executor">The request executor.</param>
    public WorkSheetViewModel(RequestExecutor executor, WorkstationConfiguration? configuration = null)
        : base(executor)
    {
        // The folder the laboratory prints into is the folder the
        // workstation is configured with; the operator may change it.
        _destinationDirectory = configuration?.OutputFolder ?? string.Empty;
    }

    /// <inheritdoc />
    public override string Title => "Work sheets";

    /// <summary>The start of the period the sheet covers.</summary>
    [ObservableProperty]
    private DateTime _from = DateTime.Today.AddMonths(-1);

    /// <summary>The end of the period the sheet covers.</summary>
    [ObservableProperty]
    private DateTime _to = DateTime.Today;

    /// <summary>
    /// The patients the sheet is narrowed to, as the operator types them.
    /// </summary>
    /// <remarks>
    /// The application command takes the identifiers of the patients. The
    /// surface collects them in one field, separated by commas, because the
    /// patients of a period are not listed on this surface.
    /// </remarks>
    [ObservableProperty]
    private string? _patientIdsInput;

    /// <summary>The code of the test the sheet lists, as the operator types it.</summary>
    [ObservableProperty]
    private string? _testCodeInput;

    /// <summary>The code of the clinical sub-group the sheet lists, as the operator types it.</summary>
    [ObservableProperty]
    private string? _subGroupCodeInput;

    /// <summary>The destination directory of the produced work sheet.</summary>
    [ObservableProperty]
    private string _destinationDirectory = string.Empty;

    /// <summary>
    /// Whether the laboratory prints work sheets.
    /// </summary>
    /// <remarks>
    /// The setting belongs to the laboratory and the surface only reads it.
    /// It is shown so that an operator who is refused a work sheet can see
    /// why.
    /// </remarks>
    [ObservableProperty]
    private bool _isWorkSheetPrinted = true;

    /// <summary>The number of rows of the sheet that was produced last.</summary>
    [ObservableProperty]
    private int _lastRowCount;

    /// <summary>Reloads the laboratory's work-sheet printing setting.</summary>
    [RelayCommand]
    private async Task LoadAsync()
    {
        await RunAsync(async () =>
        {
            var settings = await _executor.SendAsync(new GetLaboratorySettingsQuery());

            if (settings is null)
            {
                return;
            }

            IsWorkSheetPrinted = settings.IsWorkSheetPrinted;
        }).ConfigureAwait(true);
    }

    /// <summary>
    /// Produces the period census: how many times each test was performed.
    /// </summary>
    /// <remarks>
    /// The census is the third product of the surface. Its counts are
    /// aggregated by the database, so the cost of the census grows with the
    /// number of tests and not with the number of results.
    /// </remarks>
    [RelayCommand]
    private async Task PrintPeriodCensusAsync()
    {
        if (string.IsNullOrWhiteSpace(DestinationDirectory))
        {
            ErrorMessage = UiText.Resolve("Msg.ChooseDestinationDirectory");
            return;
        }

        await RunAsync(async () =>
        {
            var from = new DateTimeOffset(
                DateOnly.FromDateTime(From.Date),
                TimeOnly.MinValue,
                TimeSpan.Zero);

            var to = new DateTimeOffset(
                DateOnly.FromDateTime(To.Date),
                TimeOnly.MaxValue,
                TimeSpan.Zero);

            var census = await _executor.SendAsync(new BuildPeriodCensusCommand(
                from,
                to,
                DestinationDirectory));

            LastRowCount = census.Rows.Count;

            StatusMessage =
                UiText.Format("Msg.CensusTestCountTestSCensusTotalExecutionsExecutionSPeriod", census.TestCount, census.TotalExecutions);
        }).ConfigureAwait(true);
    }

    /// <summary>Produces the work sheet of the selected scope.</summary>
    /// <remarks>
    /// <para>
    /// The scope decides which of the two work sheets is produced: a test or
    /// a test group makes the test work sheet, and anything else makes the
    /// patient work sheet, narrowed to the patients the operator named. The
    /// patient work sheet with no patient named covers every order of the
    /// period, which is what the application command means by an empty list.
    /// </para>
    /// <para>
    /// The period census of the tests performed is the third product of the
    /// surface. Its operation belongs to the application layer and is added
    /// there; the surface gains its own control for it when that operation
    /// exists.
    /// </para>
    /// </remarks>
    [RelayCommand]
    private async Task PrintWorkSheetAsync()
    {
        if (string.IsNullOrWhiteSpace(DestinationDirectory))
        {
            ErrorMessage = UiText.Resolve("Msg.ChooseDestinationDirectory");
            return;
        }

        await RunAsync(async () =>
        {
            // The laboratory's own setting decides whether a work sheet is
            // printed at all. It is read for every request, so that a
            // setting the administrator changed after the surface was opened
            // is the one that applies.
            var settings = await _executor.SendAsync(new GetLaboratorySettingsQuery());

            if (settings is null)
            {
                ErrorMessage = UiText.Resolve("Msg.LaboratorySettingsCouldRead");
                return;
            }

            IsWorkSheetPrinted = settings.IsWorkSheetPrinted;

            if (!IsWorkSheetPrinted)
            {
                ErrorMessage =
                    UiText.Resolve("Msg.LaboratoryDoesPrintWorkSheetsSwitchSettingLaboratorySettings");
                return;
            }

            var from = new DateTimeOffset(DateOnly.FromDateTime(From.Date), TimeOnly.MinValue, TimeSpan.Zero);
            var to = new DateTimeOffset(DateOnly.FromDateTime(To.Date), TimeOnly.MaxValue, TimeSpan.Zero);

            var testCode = ParseCode(TestCodeInput);
            var subGroupCode = ParseCode(SubGroupCodeInput);

            if (testCode is not null || subGroupCode is not null)
            {
                var testSheet = await _executor.SendAsync(new BuildTestGroupWorkSheetCommand(
                    from,
                    to,
                    DestinationDirectory,
                    testCode,
                    subGroupCode));

                LastRowCount = testSheet.RowCount;

                StatusMessage =
                    UiText.Format("Msg.TestWorkSheetWrittenDestinationDirectoryTestSheetRowCountRowS", DestinationDirectory, testSheet.RowCount);

                return;
            }

            var patientSheet = await _executor.SendAsync(new BuildPatientGroupWorkSheetCommand(
                from,
                to,
                ParsePatientIds(PatientIdsInput),
                DestinationDirectory));

            LastRowCount = patientSheet.RowCount;

            StatusMessage =
                UiText.Format("Msg.PatientWorkSheetWrittenDestinationDirectoryPatientSheetRowCountRowS", DestinationDirectory, patientSheet.RowCount);
        }).ConfigureAwait(true);
    }

    /// <summary>
    /// Reads the patient identifiers the operator typed.
    /// </summary>
    /// <param name="input">The identifiers, separated by commas.</param>
    private static IReadOnlyList<Guid> ParsePatientIds(string? input)
    {
        if (string.IsNullOrWhiteSpace(input))
        {
            return Array.Empty<Guid>();
        }

        var patientIds = new List<Guid>();

        foreach (var part in input.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (Guid.TryParse(part, out var patientId))
            {
                patientIds.Add(patientId);
            }
        }

        return patientIds;
    }

    /// <summary>
    /// Reads the code the operator typed.
    /// </summary>
    /// <param name="input">The code.</param>
    /// <returns>The code, or <see langword="null"/> when the field is empty or not a number.</returns>
    private static int? ParseCode(string? input) =>
        int.TryParse(input, NumberStyles.Integer, CultureInfo.InvariantCulture, out var code) ? code : null;
}
