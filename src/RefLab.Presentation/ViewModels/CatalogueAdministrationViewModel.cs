using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using RefLab.Application.Common;
using RefLab.Application.Features.Catalogue;
using RefLab.Application.Features.Configuration;
using RefLab.Domain.ClinicalKnowledge;
using RefLab.Domain.Enums;
using RefLab.Domain.Rules;
using RefLab.Domain.Microbiology;
using RefLab.Presentation.Common;

namespace RefLab.Presentation.ViewModels;

/// <summary>
/// The view model of the catalogue administration workspace.
/// </summary>
/// <remarks>
/// <para>
/// The workspace carries the editors of the clinical knowledge that the
/// reference product spread over separate windows: the test definitions, the
/// reference ranges, the units and the conversion factors, the abbreviations
/// and the clinical sub-groups.
/// </para>
/// <para>
/// It carries five further editors of the clinical knowledge the laboratory
/// maintains for itself: the outcome vocabulary of its qualitative tests, the
/// coagulation calibration of its own reagents, the way it obtains a
/// haematocrit, the clinical rules the laboratory system knows about and the
/// physiological conditions that qualify its reference ranges.
/// </para>
/// </remarks>
public sealed partial class CatalogueAdministrationViewModel : ViewModelBase
{
    /// <summary>Initialises a new view model.</summary>
    public CatalogueAdministrationViewModel(RequestExecutor executor)
        : base(executor)
    {
    }

    /// <inheritdoc />
    public override string Title => "Catalogue administration";

    /// <summary>The test definitions.</summary>
    public ObservableCollection<TestDefinitionDto> TestDefinitions { get; } = new();

    /// <summary>The reusable comments of the analytes.</summary>
    public ObservableCollection<TestCommentDto> TestComments { get; } = new();

    /// <summary>The correction factors of the analytes.</summary>
    public ObservableCollection<CorrectionFactorDto> CorrectionFactors { get; } = new();

    /// <summary>The identifier of the comment being maintained.</summary>
    [ObservableProperty]
    private int _commentId = 1;

    /// <summary>The analyte the comment being maintained belongs to.</summary>
    [ObservableProperty]
    private int _commentTestCode;

    /// <summary>The text of the comment being maintained.</summary>
    [ObservableProperty]
    private string _commentText = string.Empty;

    /// <summary>The identifier of the correction factor being maintained.</summary>
    [ObservableProperty]
    private int _correctionFactorId = 1;

    /// <summary>The analyte the correction factor being maintained belongs to.</summary>
    [ObservableProperty]
    private int _correctionFactorTestCode;

    /// <summary>The name of the correction factor being maintained.</summary>
    [ObservableProperty]
    private string _correctionFactorName = string.Empty;

    /// <summary>The expression of the correction factor being maintained.</summary>
    [ObservableProperty]
    private string _correctionFactorExpression = string.Empty;

    /// <summary>
    /// The antibiotic attribute the culture report prints.
    /// </summary>
    [ObservableProperty]
    private AntibioticDisplayMode _antibioticDisplayMode = AntibioticDisplayMode.Susceptibility;

    /// <summary>
    /// The template the printed documents follow.
    /// </summary>
    [ObservableProperty]
    private string? _reportTemplateName;

    /// <summary>The reference ranges.</summary>
    public ObservableCollection<ReferenceRangeDto> ReferenceRanges { get; } = new();

    /// <summary>The clinical sub-groups.</summary>
    public ObservableCollection<ClinicalSubGroupDto> SubGroups { get; } = new();

    /// <summary>The abbreviations.</summary>
    public ObservableCollection<AbbreviationDto> Abbreviations { get; } = new();

    /// <summary>The units and the conversion factors.</summary>
    public ObservableCollection<TestUnitDto> Units { get; } = new();

    /// <summary>The conversion factors.</summary>
    public ObservableCollection<ConversionFactorDto> Conversions { get; } = new();

    /// <summary>The test definition being edited.</summary>
    [ObservableProperty]
    private TestDefinitionDto? _selectedTest;

    /// <summary>The sub-group being edited.</summary>
    [ObservableProperty]
    private ClinicalSubGroupDto? _selectedSubGroup;

    /// <summary>The abbreviation being edited.</summary>
    [ObservableProperty]
    private AbbreviationDto? _selectedAbbreviation;

    /// <summary>The code of a new test definition.</summary>
    [ObservableProperty]
    private int _newTestCode;

    /// <summary>The name of a new test definition.</summary>
    [ObservableProperty]
    private string _newTestName = string.Empty;

    /// <summary>The simple name of a new test definition.</summary>
    [ObservableProperty]
    private string _newTestSimpleName = string.Empty;

    /// <summary>The sub-group code of a new test definition.</summary>
    [ObservableProperty]
    private int _newTestSubGroupCode;

    /// <summary>The patient price of a new test definition.</summary>
    [ObservableProperty]
    private decimal _newTestPatientPrice;

    /// <summary>The laboratory price of a new test definition.</summary>
    [ObservableProperty]
    private decimal _newTestLabPrice;

    /// <summary>The external laboratory price of a new test definition.</summary>
    [ObservableProperty]
    private decimal _newTestOtherLabPrice;

    /// <summary>The Arabic name of a new test definition.</summary>
    [ObservableProperty]
    private string? _newTestArabicName;

    /// <summary>The abbreviation of a new test definition.</summary>
    [ObservableProperty]
    private string? _newTestAbbreviation;

    /// <summary>The sample type of a new test definition.</summary>
    [ObservableProperty]
    private string? _newTestSampleType;

    /// <summary>
    /// The measurement unit the laboratory configured for the test.
    /// </summary>
    /// <remarks>
    /// The unit is the unit the report prints. It is entered here, in the
    /// test's own configuration, and it is never overridden by the unit an
    /// operator types when a result is entered.
    /// </remarks>
    [ObservableProperty]
    private string? _newTestUnit;

    /// <summary>The code of a new reference range.</summary>
    [ObservableProperty]
    private int _newRangeTestCode;

    /// <summary>The sex scope of a new reference range.</summary>
    [ObservableProperty]
    private SexScope _newRangeSexScope = SexScope.All;

    /// <summary>The age unit of a new reference range.</summary>
    /// <remarks>
    /// The unit is optional: a band whose unit the laboratory has not
    /// established matches no patient, and the laboratory says what the window
    /// means before the band is used.
    /// </remarks>
    [ObservableProperty]
    private AgeUnit? _newRangeAgeUnit = AgeUnit.Years;

    /// <summary>The lower bound of the age window of the range.</summary>
    [ObservableProperty]
    private decimal? _newRangeAgeFrom;

    /// <summary>The upper bound of the age window of the range.</summary>
    [ObservableProperty]
    private decimal? _newRangeAgeTo;

    /// <summary>The reference range highlighted in the listing.</summary>
    [ObservableProperty]
    private ReferenceRangeDto? _selectedReferenceRange;

    /// <summary>
    /// The age units an age window may be expressed in.
    /// </summary>
    /// <remarks>
    /// The first entry carries no unit at all: it is the band whose window the
    /// laboratory has not established yet.
    /// </remarks>
    public IReadOnlyList<AgeUnit?> AgeUnits { get; } =
        new AgeUnit?[] { null, AgeUnit.Years, AgeUnit.Months, AgeUnit.Days };

    /// <summary>The lower limit of a new reference range.</summary>
    [ObservableProperty]
    private decimal? _newRangeLowLimit;

    /// <summary>The upper limit of a new reference range.</summary>
    [ObservableProperty]
    private decimal? _newRangeHighLimit;

    /// <summary>The sex scopes a reference range may be scoped to.</summary>
    public IReadOnlyList<SexScope> SexScopes { get; } =
        new[] { SexScope.All, SexScope.Male, SexScope.Female };

    /// <summary>The clinical computation constants of the laboratory.</summary>
    public ObservableCollection<ClinicalConstantGroupDto> ClinicalConstants { get; } = new();

    /// <summary>The group of constants being amended.</summary>
    [ObservableProperty]
    private string _constantGroupName = ClinicalConstant.CbcGroupName;

    /// <summary>The slot of the group being amended.</summary>
    [ObservableProperty]
    private int _constantSlot = ClinicalDerivationPolicy.HctFactorSlot;

    /// <summary>The value written into the slot.</summary>
    [ObservableProperty]
    private string? _constantValue;

    /// <summary>The code of a new clinical sub-group.</summary>
    [ObservableProperty]
    private int _newSubGroupCode;

    /// <summary>The name of a new clinical sub-group.</summary>
    [ObservableProperty]
    private string _newSubGroupName = string.Empty;

    /// <summary>The Arabic name of a new clinical sub-group.</summary>
    [ObservableProperty]
    private string? _newSubGroupArabicName;

    /// <summary>The identifier of the abbreviation being maintained.</summary>
    [ObservableProperty]
    private int _abbreviationId = 1;

    /// <summary>The text of the abbreviation being maintained.</summary>
    [ObservableProperty]
    private string _newAbbreviationText = string.Empty;

    /// <summary>The meaning of a new abbreviation.</summary>
    [ObservableProperty]
    private string _newAbbreviationMeaning = string.Empty;

    /// <summary>The name of a new unit.</summary>
    [ObservableProperty]
    private string? _newUnitName;

    /// <summary>The test the conversion factor belongs to.</summary>
    [ObservableProperty]
    private string? _newConversionTest;

    /// <summary>The unit the conversion starts from.</summary>
    [ObservableProperty]
    private string? _newConversionFromUnit;

    /// <summary>The unit the conversion ends at.</summary>
    [ObservableProperty]
    private string? _newConversionToUnit;

    /// <summary>The name of the test group being composed.</summary>
    [ObservableProperty]
    private string _newTestGroupName = string.Empty;

    /// <summary>The Arabic name of the test group being composed.</summary>
    [ObservableProperty]
    private string? _newTestGroupArabicName;

    /// <summary>The group whose tests the operator is copying.</summary>
    [ObservableProperty]
    private ClinicalSubGroupDto? _selectedSourceGroup;

    /// <summary>The test highlighted in the group being composed.</summary>
    [ObservableProperty]
    private TestDefinitionDto? _selectedGroupTest;

    /// <summary>The tests of the group being composed.</summary>
    public ObservableCollection<TestDefinitionDto> TestGroupTests { get; } = new();

    /// <summary>The factor of the conversion.</summary>
    [ObservableProperty]
    private decimal? _newConversionFactor;

    /// <summary>The number of decimals of the unit the conversion starts from.</summary>
    [ObservableProperty]
    private int _newConversionFromDecimals;

    /// <summary>The number of decimals of the unit the conversion ends at.</summary>
    [ObservableProperty]
    private int _newConversionToDecimals;

    /// <summary>
    /// The outcome vocabulary of the test whose outcomes are being maintained.
    /// </summary>
    public ObservableCollection<TestOutcomeDto> TestOutcomes { get; } = new();

    /// <summary>The outcome highlighted in the vocabulary.</summary>
    [ObservableProperty]
    private TestOutcomeDto? _selectedOutcome;

    /// <summary>The code of the test whose vocabulary is being maintained.</summary>
    [ObservableProperty]
    private int _outcomeTestCode;

    /// <summary>The wording of the outcome being maintained.</summary>
    [ObservableProperty]
    private string _outcomeText = string.Empty;

    /// <summary>The interpretation the laboratory assigns to the outcome.</summary>
    [ObservableProperty]
    private OutcomeClassification _outcomeClassification = OutcomeClassification.Unclassified;

    /// <summary>The order the outcome is offered in.</summary>
    [ObservableProperty]
    private int _outcomeDisplayOrder;

    /// <summary>The name of the person who approves the outcome.</summary>
    [ObservableProperty]
    private string? _outcomeApprovedBy;

    /// <summary>
    /// The interpretations the laboratory can assign to an outcome.
    /// </summary>
    /// <remarks>
    /// The product never decides what a wording means, and it never limits the
    /// laboratory to a fixed set of meanings either: the list is the domain's
    /// own enumeration, and the laboratory chooses from it.
    /// </remarks>
    public IReadOnlyList<OutcomeClassification> OutcomeClassifications { get; } =
        Enum.GetValues<OutcomeClassification>();

    /// <summary>The coagulation configurations of the laboratory.</summary>
    public ObservableCollection<CoagulationProfileDto> CoagulationProfiles { get; } = new();

    /// <summary>The coagulation configuration highlighted in the listing.</summary>
    [ObservableProperty]
    private CoagulationProfileDto? _selectedCoagulationProfile;

    /// <summary>The name of the coagulation configuration being composed.</summary>
    [ObservableProperty]
    private string _coagulationName = string.Empty;

    /// <summary>The manufacturer of the measuring instrument.</summary>
    [ObservableProperty]
    private string? _coagulationInstrumentManufacturer;

    /// <summary>The model of the measuring instrument.</summary>
    [ObservableProperty]
    private string? _coagulationInstrumentModel;

    /// <summary>The manufacturer of the reagent.</summary>
    [ObservableProperty]
    private string? _coagulationReagentManufacturer;

    /// <summary>The product name of the reagent.</summary>
    [ObservableProperty]
    private string? _coagulationReagentProduct;

    /// <summary>The lot number of the reagent.</summary>
    [ObservableProperty]
    private string? _coagulationReagentLotNumber;

    /// <summary>The sensitivity index of the reagent.</summary>
    [ObservableProperty]
    private decimal? _coagulationSensitivityIndex;

    /// <summary>The mean normal prothrombin time.</summary>
    [ObservableProperty]
    private decimal? _coagulationMeanNormalProthrombinTime;

    /// <summary>The unit the mean normal prothrombin time is expressed in.</summary>
    [ObservableProperty]
    private string? _coagulationMeanNormalProthrombinTimeUnit;

    /// <summary>The measurement method the laboratory recorded.</summary>
    [ObservableProperty]
    private string? _coagulationMeasurementMethod;

    /// <summary>The document the parameters were taken from.</summary>
    [ObservableProperty]
    private string? _coagulationSourceDocument;

    /// <summary>The name of the person who approves the configuration.</summary>
    [ObservableProperty]
    private string? _coagulationApprovedBy;

    /// <summary>The haematocrit configurations of the laboratory.</summary>
    public ObservableCollection<HaematocritProfileDto> HaematocritProfiles { get; } = new();

    /// <summary>The haematocrit configuration highlighted in the listing.</summary>
    [ObservableProperty]
    private HaematocritProfileDto? _selectedHaematocritProfile;

    /// <summary>The name of the haematocrit configuration being composed.</summary>
    [ObservableProperty]
    private string _haematocritName = string.Empty;

    /// <summary>The way the laboratory obtains the haematocrit.</summary>
    [ObservableProperty]
    private HaematocritMethodKind _haematocritMethod = HaematocritMethodKind.AnalyserReported;

    /// <summary>The multiplier of the haemoglobin.</summary>
    [ObservableProperty]
    private decimal? _haematocritMultiplier;

    /// <summary>The unit the multiplier is expressed in.</summary>
    [ObservableProperty]
    private string? _haematocritMultiplierUnit;

    /// <summary>The document the configuration was taken from.</summary>
    [ObservableProperty]
    private string? _haematocritSourceDocument;

    /// <summary>The name of the person who approves the configuration.</summary>
    [ObservableProperty]
    private string? _haematocritApprovedBy;

    /// <summary>
    /// The ways the laboratory can obtain a haematocrit.
    /// </summary>
    public IReadOnlyList<HaematocritMethodKind> HaematocritMethods { get; } =
        Enum.GetValues<HaematocritMethodKind>();

    /// <summary>The clinical rules the laboratory system knows about.</summary>
    public ObservableCollection<ClinicalRuleDefinitionDto> ClinicalRuleDefinitions { get; } = new();

    /// <summary>The physiological conditions of the laboratory's catalogue.</summary>
    public ObservableCollection<PhysiologicalConditionDto> PhysiologicalConditions { get; } = new();

    /// <summary>The physiological condition highlighted in the listing.</summary>
    [ObservableProperty]
    private PhysiologicalConditionDto? _selectedPhysiologicalCondition;

    /// <summary>The code of the physiological condition being composed.</summary>
    [ObservableProperty]
    private string _newConditionCode = string.Empty;

    /// <summary>The name of the physiological condition being composed.</summary>
    [ObservableProperty]
    private string _newConditionName = string.Empty;

    /// <summary>Whether the composed condition may still be assigned.</summary>
    [ObservableProperty]
    private bool _newConditionIsActive = true;

    /// <summary>The position of the composed condition in the laboratory's list.</summary>
    [ObservableProperty]
    private int _newConditionSortOrder;

    /// <summary>Reloads every listing of the workspace.</summary>
    [RelayCommand]
    private async Task LoadAsync()
    {
        await RunAsync(async () =>
        {
            var catalogue = await _executor.SendAsync(new GetTestCatalogueQuery(null, null, false, PageRequest.First(200)));

            TestDefinitions.Clear();

            foreach (var test in catalogue.Items)
            {
                TestDefinitions.Add(test);
            }

        }).ConfigureAwait(true);
    }

    /// <summary>Creates a test definition.</summary>
    [RelayCommand]
    private async Task CreateTestAsync()
    {
        if (string.IsNullOrWhiteSpace(NewTestName) || string.IsNullOrWhiteSpace(NewTestSimpleName))
        {
            ErrorMessage = UiText.Resolve("Msg.TestNameSimpleNameRequired");
            return;
        }

        await RunAsync(async () =>
        {
            var created = await _executor.SendAsync(new CreateTestDefinitionCommand(
                NewTestCode,
                NewTestName,
                NewTestSimpleName,
                NewTestSubGroupCode,
                NewTestPatientPrice,
                NewTestLabPrice,
                NewTestOtherLabPrice,
                NewTestSampleType,
                NewTestArabicName,
                NewTestAbbreviation));

            TestDefinitions.Add(created);

            StatusMessage = UiText.Format("Msg.TestCreatedCodeCreated", created.Code);
        }).ConfigureAwait(true);
    }

    /// <summary>Updates the selected test definition.</summary>
    [RelayCommand]
    private async Task UpdateTestAsync()
    {
        if (SelectedTest is null)
        {
            ErrorMessage = UiText.Resolve("Msg.SelectTest");
            return;
        }

        await RunAsync(async () =>
        {
            var updated = await _executor.SendAsync(new UpdateTestDefinitionCommand(
                SelectedTest.Code,
                Name: NewTestName.Length == 0 ? null : NewTestName,
                SimpleName: NewTestSimpleName.Length == 0 ? null : NewTestSimpleName,
                Abbreviation: NewTestAbbreviation,
                ArabicName: NewTestArabicName,
                SampleType: NewTestSampleType,
                Unit: NewTestUnit,
                PatientPrice: NewTestPatientPrice,
                LabPrice: NewTestLabPrice,
                OtherLabPrice: NewTestOtherLabPrice));

            Replace(TestDefinitions, updated, test => test.Code == updated.Code);

            StatusMessage = UiText.Format("Msg.TestUpdatedCodeUpdated", updated.Code);
        }).ConfigureAwait(true);
    }

    /// <summary>
    /// Creates a reference range.
    /// </summary>
    /// <remarks>
    /// The range belongs to the test whose code is composed, and it carries
    /// the name and the clinical sub-group of that test. The command used to
    /// be sent with an empty name and the sub-group zero, which every
    /// validation refused, so a range could never be created from the
    /// screen.
    /// </remarks>
    [RelayCommand]
    private async Task CreateReferenceRangeAsync()
    {
        var test = TestDefinitions.FirstOrDefault(candidate => candidate.Code == NewRangeTestCode);

        if (test is null)
        {
            ErrorMessage = UiText.Resolve("Msg.SelectTest");
            return;
        }

        await RunAsync(async () =>
        {
            var created = await _executor.SendAsync(new CreateReferenceRangeCommand(
                NewRangeTestCode,
                test.Name,
                test.SubGroupCode,
                NewRangeSexScope,
                NewRangeAgeUnit,
                NewRangeAgeFrom,
                NewRangeAgeTo,
                NewRangeLowLimit,
                NewRangeHighLimit));

            ReferenceRanges.Add(created);

            StatusMessage = UiText.Resolve("Msg.ReferenceRangeCreated");
        }).ConfigureAwait(true);
    }

    /// <summary>
    /// Loads the reference ranges of the test whose code is composed.
    /// </summary>
    /// <remarks>
    /// The laboratory edits the ranges of one test at a time, so the listing
    /// is the ranges of the test whose code is composed. Without the listing,
    /// the ranges of the catalogue are not reachable from the screen.
    /// </remarks>
    [RelayCommand]
    private async Task LoadReferenceRangesAsync()
    {
        await RunAsync(async () =>
        {
            var profile = await _executor.SendAsync(new GetTestProfileQuery(NewRangeTestCode));

            ReferenceRanges.Clear();

            foreach (var range in profile.ReferenceRanges)
            {
                ReferenceRanges.Add(range);
            }

            StatusMessage = UiText.Format("Msg.ReferenceRangesLoaded", ReferenceRanges.Count);
        }).ConfigureAwait(true);
    }

    /// <summary>Updates the selected reference range.</summary>
    [RelayCommand]
    private async Task UpdateReferenceRangeAsync()
    {
        var selected = SelectedReferenceRange ?? ReferenceRanges.FirstOrDefault();

        if (selected is null)
        {
            ErrorMessage = UiText.Resolve("Msg.SelectReferenceRange");
            return;
        }

        await RunAsync(async () =>
        {
            var updated = await _executor.SendAsync(new UpdateReferenceRangeCommand(
                selected.Id,
                NewRangeLowLimit,
                NewRangeHighLimit,
                SexScope: NewRangeSexScope,
                AgeBand: new AgeBandUpdate(NewRangeAgeFrom, NewRangeAgeTo, NewRangeAgeUnit)));

            Replace(ReferenceRanges, updated, range => range.Id == updated.Id);

            StatusMessage = UiText.Resolve("Msg.ReferenceRangeUpdated");
        }).ConfigureAwait(true);
    }

    /// <summary>
    /// Loads the clinical computation constants of the laboratory.
    /// </summary>
    /// <remarks>
    /// The factors of the clinical derivations are held as data, so that the
    /// laboratory can correct one without a software change. The listing shows
    /// the groups and the values their slots hold.
    /// </remarks>
    [RelayCommand]
    private async Task LoadClinicalConstantsAsync()
    {
        await RunAsync(async () =>
        {
            var constants = await _executor.SendAsync(new ManageClinicalConstantsCommand());

            ClinicalConstants.Clear();

            foreach (var group in constants.Groups)
            {
                ClinicalConstants.Add(group);
            }
        }).ConfigureAwait(true);
    }

    /// <summary>
    /// Writes the value of one slot of one group of clinical constants.
    /// </summary>
    /// <remarks>
    /// The factor of the haemoglobin-to-haematocrit derivation is the one the
    /// laboratory configures for itself: the derived haematocrit is withheld
    /// until the factor is configured, and the factor is read from the slot
    /// from then on.
    /// </remarks>
    [RelayCommand]
    private async Task SaveClinicalConstantAsync()
    {
        await RunAsync(async () =>
        {
            var constants = await _executor.SendAsync(new ManageClinicalConstantsCommand(
                ConstantGroupName,
                ConstantSlot,
                ConstantValue));

            ClinicalConstants.Clear();

            foreach (var group in constants.Groups)
            {
                ClinicalConstants.Add(group);
            }

            StatusMessage = UiText.Resolve("Msg.ClinicalConstantSaved");
        }).ConfigureAwait(true);
    }

    /// <summary>
    /// Fills the fields of the range with the values of the range that was
    /// highlighted in the listing.
    /// </summary>
    partial void OnSelectedReferenceRangeChanged(ReferenceRangeDto? value)
    {
        if (value is null)
        {
            return;
        }

        NewRangeSexScope = value.SexScope;
        NewRangeAgeUnit = value.AgeUnit;
        NewRangeAgeFrom = value.AgeFrom;
        NewRangeAgeTo = value.AgeTo;
        NewRangeLowLimit = value.LowLimit;
        NewRangeHighLimit = value.HighLimit;
    }

    /// <summary>Creates a clinical sub-group.</summary>
    [RelayCommand]
    private async Task CreateSubGroupAsync()
    {
        if (string.IsNullOrWhiteSpace(NewSubGroupName))
        {
            ErrorMessage = UiText.Resolve("Msg.SubGroupNameRequired");
            return;
        }

        await RunAsync(async () =>
        {
            var created = await _executor.SendAsync(new ManageClinicalSubGroupsCommand(
                NewSubGroupCode,
                NewSubGroupName,
                NewSubGroupArabicName));

            SubGroups.Add(created);

            StatusMessage = UiText.Format("Msg.SubGroupCreatedCodeCreated", created.Code);
        }).ConfigureAwait(true);
    }

    /// <summary>
    /// Copies the tests of the selected group into the group being composed.
    /// </summary>
    /// <remarks>
    /// The reference system's custom test-group editor offers
    /// <c>Add all tests in group</c>, which copies the membership of the
    /// selected group into the group that is being composed.
    /// </remarks>
    [RelayCommand]
    private void AddAllTestsInGroup()
    {
        if (SelectedSourceGroup is null)
        {
            ErrorMessage = UiText.Resolve("Msg.SelectGroup");
            return;
        }

        foreach (var test in TestDefinitions.Where(test => test.SubGroupCode == SelectedSourceGroup.Code))
        {
            if (!TestGroupTests.Any(member => member.Code == test.Code))
            {
                TestGroupTests.Add(test);
            }
        }

        StatusMessage = UiText.Format("Msg.TestGroupTestsCountTestSSelected", TestGroupTests.Count);
    }

    /// <summary>
    /// Removes the highlighted test from the group being composed.
    /// </summary>
    [RelayCommand]
    private void RemoveGroupTest()
    {
        if (SelectedGroupTest is null)
        {
            ErrorMessage = UiText.Resolve("Msg.SelectTest");
            return;
        }

        TestGroupTests.Remove(SelectedGroupTest);
        SelectedGroupTest = null;
    }

    /// <summary>
    /// Adds every test of the catalogue to the group being composed.
    /// </summary>
    [RelayCommand]
    private void AddEveryTestToGroup()
    {
        foreach (var test in TestDefinitions)
        {
            if (!TestGroupTests.Any(member => member.Code == test.Code))
            {
                TestGroupTests.Add(test);
            }
        }

        StatusMessage = UiText.Format("Msg.TestGroupTestsCountTestSSelected", TestGroupTests.Count);
    }

    /// <summary>
    /// Creates the test group from the tests that have been selected.
    /// </summary>
    [RelayCommand]
    private async Task CreateTestGroupAsync()
    {
        if (string.IsNullOrWhiteSpace(NewTestGroupName))
        {
            ErrorMessage = UiText.Resolve("Msg.TestGroupNameRequired");
            return;
        }

        if (TestGroupTests.Count == 0)
        {
            ErrorMessage = UiText.Resolve("Msg.SelectLeastOneTestGroup");
            return;
        }

        await RunAsync(async () =>
        {
            var created = await _executor.SendAsync(new CreateTestGroupCommand(
                NewTestGroupName,
                TestGroupTests.Select(test => test.Code).ToArray(),
                NewTestGroupArabicName));

            SubGroups.Add(created);

            TestGroupTests.Clear();
            NewTestGroupName = string.Empty;

            StatusMessage = UiText.Format("Msg.TestGroupCreatedCodeCreated", created.Code);
        }).ConfigureAwait(true);
    }

    /// <summary>Creates an abbreviation.</summary>
    [RelayCommand]
    private async Task CreateAbbreviationAsync()
    {
        if (string.IsNullOrWhiteSpace(NewAbbreviationText) || string.IsNullOrWhiteSpace(NewAbbreviationMeaning))
        {
            ErrorMessage = UiText.Resolve("Msg.AbbreviationMeaningRequired");
            return;
        }

        await RunAsync(async () =>
        {
            var created = await _executor.SendAsync(new ManageAbbreviationsCommand(
                AbbreviationId,
                NewAbbreviationText,
                NewAbbreviationMeaning));

            Abbreviations.Add(created);

            StatusMessage = UiText.Resolve("Msg.AbbreviationCreated");
        }).ConfigureAwait(true);
    }

    /// <summary>Maintains the units and the conversion factors.</summary>
    /// <remarks>
    /// The Application layer exposes a single use case for the units and the
    /// conversion factors, and it refuses a request that supplies neither a
    /// unit name nor a conversion factor. The listing is therefore refreshed
    /// from the response of that use case rather than by a separate query.
    /// </remarks>
    [RelayCommand]
    private async Task SaveUnitsAndConversionsAsync()
    {
        var suppliesUnit = !string.IsNullOrWhiteSpace(NewUnitName);
        var suppliesConversion = !string.IsNullOrWhiteSpace(NewConversionTest) &&
                                  !string.IsNullOrWhiteSpace(NewConversionFromUnit) &&
                                  !string.IsNullOrWhiteSpace(NewConversionToUnit) &&
                                  NewConversionFactor.HasValue;

        if (!suppliesUnit && !suppliesConversion)
        {
            ErrorMessage = UiText.Resolve("Msg.UnitNameConversionFactorSupplied");
            return;
        }

        await RunAsync(async () =>
        {
            var units = await _executor.SendAsync(new ManageUnitsAndConversionsCommand(
                NewUnitName,
                NewConversionTest,
                NewConversionFromUnit,
                NewConversionToUnit,
                NewConversionFactor,
                NewConversionFromDecimals,
                NewConversionToDecimals));

            Units.Clear();

            foreach (var unit in units.Units)
            {
                Units.Add(unit);
            }

            Conversions.Clear();

            foreach (var conversion in units.Conversions)
            {
                Conversions.Add(conversion);
            }

            StatusMessage = UiText.Resolve("Msg.UnitsSaved");
        }).ConfigureAwait(true);
    }

    /// <summary>
    /// Adds an outcome to the vocabulary of the test.
    /// </summary>
    /// <remarks>
    /// The operation adds the outcome the laboratory configured, and it amends
    /// the outcome when the laboratory already uses that wording for that test:
    /// the vocabulary of a test is keyed by its wording. The wording itself
    /// never decides anything; the laboratory assigns the interpretation.
    /// </remarks>
    [RelayCommand]
    private async Task AddOutcomeAsync()
    {
        if (OutcomeTestCode <= 0)
        {
            ErrorMessage = UiText.Resolve("Msg.TestCodeRequired");
            return;
        }

        if (string.IsNullOrWhiteSpace(OutcomeText))
        {
            ErrorMessage = UiText.Resolve("Msg.WordingOutcomeRequired");
            return;
        }

        await RunAsync(async () =>
        {
            var vocabulary = await _executor.SendAsync(new ManageTestOutcomesCommand(
                OutcomeTestCode,
                OutcomeText,
                OutcomeClassification,
                OutcomeDisplayOrder));

            ApplyOutcomeVocabulary(vocabulary);

            StatusMessage = UiText.Format("Msg.OutcomeOutcomeTextSavedTestOutcomeTestCode", OutcomeText, OutcomeTestCode);
        }).ConfigureAwait(true);
    }

    /// <summary>
    /// Amends the highlighted outcome of the vocabulary.
    /// </summary>
    [RelayCommand]
    private async Task AmendOutcomeAsync()
    {
        if (SelectedOutcome is null)
        {
            ErrorMessage = UiText.Resolve("Msg.SelectOutcome");
            return;
        }

        await RunAsync(async () =>
        {
            var vocabulary = await _executor.SendAsync(new ManageTestOutcomesCommand(
                OutcomeTestCode,
                OutcomeText,
                OutcomeClassification,
                OutcomeDisplayOrder,
                SelectedOutcome.Id));

            ApplyOutcomeVocabulary(vocabulary);

            StatusMessage = UiText.Format("Msg.OutcomeOutcomeTextAmended", OutcomeText);
        }).ConfigureAwait(true);
    }

    /// <summary>
    /// Records the laboratory's approval of the highlighted outcome.
    /// </summary>
    /// <remarks>
    /// An outcome that the laboratory has not approved is an outcome the
    /// laboratory has not yet accepted, and the approval is what the laboratory
    /// records when it accepts it. The name of the person who approves is the
    /// laboratory's own.
    /// </remarks>
    [RelayCommand]
    private async Task ApproveOutcomeAsync()
    {
        if (SelectedOutcome is null)
        {
            ErrorMessage = UiText.Resolve("Msg.SelectOutcome");
            return;
        }

        if (string.IsNullOrWhiteSpace(OutcomeApprovedBy))
        {
            ErrorMessage = UiText.Resolve("Msg.NamePersonWhoApprovesOutcomeRequired");
            return;
        }

        await RunAsync(async () =>
        {
            var vocabulary = await _executor.SendAsync(new ManageTestOutcomesCommand(
                OutcomeTestCode,
                null,
                null,
                null,
                SelectedOutcome.Id,
                true,
                OutcomeApprovedBy));

            ApplyOutcomeVocabulary(vocabulary);

            StatusMessage = UiText.Format("Msg.OutcomeSelectedOutcomeOutcomeTextApproved", SelectedOutcome.OutcomeText);
        }).ConfigureAwait(true);
    }

    /// <summary>
    /// Re-reads the outcome vocabulary of the test.
    /// </summary>
    /// <remarks>
    /// The operation that maintains the vocabulary answers with the whole
    /// vocabulary of the test, so the panel re-reads it through the operation
    /// itself, addressed to the outcome the operator has highlighted.
    /// </remarks>
    [RelayCommand]
    private async Task RefreshOutcomesAsync()
    {
        if (SelectedOutcome is null)
        {
            ErrorMessage = UiText.Resolve("Msg.SelectOutcome");
            return;
        }

        await RunAsync(async () =>
        {
            var vocabulary = await _executor.SendAsync(new ManageTestOutcomesCommand(
                OutcomeTestCode,
                null,
                null,
                null,
                SelectedOutcome.Id));

            ApplyOutcomeVocabulary(vocabulary);

            StatusMessage = UiText.Format("Msg.OutcomeVocabularyTestOutcomeTestCodeRead", OutcomeTestCode);
        }).ConfigureAwait(true);
    }

    /// <summary>
    /// Creates the coagulation configuration the laboratory composed.
    /// </summary>
    [RelayCommand]
    private async Task AddCoagulationProfileAsync()
    {
        if (string.IsNullOrWhiteSpace(CoagulationName))
        {
            ErrorMessage = UiText.Resolve("Msg.NameCoagulationConfigurationRequired");
            return;
        }

        await RunAsync(async () =>
        {
            var profiles = await _executor.SendAsync(new ManageCoagulationProfilesCommand(
                CoagulationName,
                CoagulationInstrumentManufacturer,
                CoagulationInstrumentModel,
                CoagulationReagentManufacturer,
                CoagulationReagentProduct,
                CoagulationReagentLotNumber,
                CoagulationSensitivityIndex,
                CoagulationMeanNormalProthrombinTime,
                CoagulationMeanNormalProthrombinTimeUnit,
                CoagulationMeasurementMethod,
                CoagulationSourceDocument));

            ApplyCoagulationProfiles(profiles.Profiles);

            StatusMessage = UiText.Format("Msg.CoagulationConfigurationCoagulationNameCreated", CoagulationName);
        }).ConfigureAwait(true);
    }

    /// <summary>
    /// Records the laboratory's approval of the highlighted coagulation
    /// configuration.
    /// </summary>
    [RelayCommand]
    private async Task ApproveCoagulationProfileAsync()
    {
        if (SelectedCoagulationProfile is null)
        {
            ErrorMessage = UiText.Resolve("Msg.SelectCoagulationConfiguration");
            return;
        }

        if (string.IsNullOrWhiteSpace(CoagulationApprovedBy))
        {
            ErrorMessage = UiText.Resolve("Msg.NamePersonWhoApprovesConfigurationRequired");
            return;
        }

        await RunAsync(async () =>
        {
            var profiles = await _executor.SendAsync(new ManageCoagulationProfilesCommand(
                ProfileId: SelectedCoagulationProfile.Id,
                Approve: true,
                ApprovedBy: CoagulationApprovedBy));

            ApplyCoagulationProfiles(profiles.Profiles);

            StatusMessage = UiText.Format("Msg.CoagulationConfigurationSelectedCoagulationProfileNameApproved", SelectedCoagulationProfile.Name);
        }).ConfigureAwait(true);
    }

    /// <summary>
    /// Re-reads the coagulation configurations of the laboratory.
    /// </summary>
    [RelayCommand]
    private async Task RefreshCoagulationProfilesAsync()
    {
        if (SelectedCoagulationProfile is null)
        {
            ErrorMessage = UiText.Resolve("Msg.SelectCoagulationConfiguration");
            return;
        }

        await RunAsync(async () =>
        {
            var profiles = await _executor.SendAsync(new ManageCoagulationProfilesCommand(
                ProfileId: SelectedCoagulationProfile.Id));

            ApplyCoagulationProfiles(profiles.Profiles);

            StatusMessage = UiText.Format("Msg.ProfilesProfilesCountCoagulationConfigurationS", profiles.Profiles.Count);
        }).ConfigureAwait(true);
    }

    /// <summary>
    /// Creates the haematocrit configuration the laboratory composed.
    /// </summary>
    [RelayCommand]
    private async Task AddHaematocritProfileAsync()
    {
        if (string.IsNullOrWhiteSpace(HaematocritName))
        {
            ErrorMessage = UiText.Resolve("Msg.NameHaematocritConfigurationRequired");
            return;
        }

        await RunAsync(async () =>
        {
            var profiles = await _executor.SendAsync(new ManageHaematocritProfilesCommand(
                HaematocritName,
                HaematocritMethod,
                HaematocritMultiplier,
                HaematocritMultiplierUnit,
                HaematocritSourceDocument));

            ApplyHaematocritProfiles(profiles.Profiles);

            StatusMessage = UiText.Format("Msg.HaematocritConfigurationHaematocritNameCreated", HaematocritName);
        }).ConfigureAwait(true);
    }

    /// <summary>
    /// Records the laboratory's approval of the highlighted haematocrit
    /// configuration.
    /// </summary>
    [RelayCommand]
    private async Task ApproveHaematocritProfileAsync()
    {
        if (SelectedHaematocritProfile is null)
        {
            ErrorMessage = UiText.Resolve("Msg.SelectHaematocritConfiguration");
            return;
        }

        if (string.IsNullOrWhiteSpace(HaematocritApprovedBy))
        {
            ErrorMessage = UiText.Resolve("Msg.NamePersonWhoApprovesConfigurationRequired");
            return;
        }

        await RunAsync(async () =>
        {
            var profiles = await _executor.SendAsync(new ManageHaematocritProfilesCommand(
                ProfileId: SelectedHaematocritProfile.Id,
                Approve: true,
                ApprovedBy: HaematocritApprovedBy));

            ApplyHaematocritProfiles(profiles.Profiles);

            StatusMessage = UiText.Format("Msg.HaematocritConfigurationSelectedHaematocritProfileNameApproved", SelectedHaematocritProfile.Name);
        }).ConfigureAwait(true);
    }

    /// <summary>
    /// Re-reads the haematocrit configurations of the laboratory.
    /// </summary>
    [RelayCommand]
    private async Task RefreshHaematocritProfilesAsync()
    {
        if (SelectedHaematocritProfile is null)
        {
            ErrorMessage = UiText.Resolve("Msg.SelectHaematocritConfiguration");
            return;
        }

        await RunAsync(async () =>
        {
            var profiles = await _executor.SendAsync(new ManageHaematocritProfilesCommand(
                ProfileId: SelectedHaematocritProfile.Id));

            ApplyHaematocritProfiles(profiles.Profiles);

            StatusMessage = UiText.Format("Msg.ProfilesProfilesCountHaematocritConfigurationS", profiles.Profiles.Count);
        }).ConfigureAwait(true);
    }

    /// <summary>
    /// Lists the clinical rules the laboratory system knows about.
    /// </summary>
    /// <remarks>
    /// The catalogue of the clinical rules is a read-only registry: it states
    /// which rules are defined and which the system applies, and it evaluates
    /// nothing.
    /// </remarks>
    [RelayCommand]
    private async Task LoadClinicalRuleDefinitionsAsync()
    {
        await RunAsync(async () =>
        {
            var definitions = await _executor.SendAsync(new GetClinicalRuleDefinitionsQuery());

            ClinicalRuleDefinitions.Clear();

            foreach (var definition in definitions)
            {
                ClinicalRuleDefinitions.Add(definition);
            }

            StatusMessage = UiText.Format("Msg.DefinitionsCountClinicalRuleS", definitions.Count);
        }).ConfigureAwait(true);
    }

    /// <summary>
    /// Lists the physiological conditions of the laboratory's catalogue.
    /// </summary>
    [RelayCommand]
    private async Task LoadPhysiologicalConditionsAsync()
    {
        await RunAsync(async () =>
        {
            var conditions = await _executor.SendAsync(new GetPhysiologicalConditionsQuery(true));

            ApplyPhysiologicalConditions(conditions);

            StatusMessage = UiText.Format("Msg.ConditionsCountPhysiologicalConditionS", conditions.Count);
        }).ConfigureAwait(true);
    }

    /// <summary>
    /// Adds a physiological condition to the laboratory's catalogue.
    /// </summary>
    [RelayCommand]
    private async Task CreatePhysiologicalConditionAsync()
    {
        if (string.IsNullOrWhiteSpace(NewConditionCode))
        {
            ErrorMessage = UiText.Resolve("Msg.CodePhysiologicalConditionRequired");
            return;
        }

        if (string.IsNullOrWhiteSpace(NewConditionName))
        {
            ErrorMessage = UiText.Resolve("Msg.NamePhysiologicalConditionRequired");
            return;
        }

        var code = NewConditionCode;

        await RunAsync(async () =>
        {
            await _executor.SendAsync(new CreatePhysiologicalConditionCommand(
                code,
                NewConditionName,
                NewConditionIsActive,
                NewConditionSortOrder));

            var conditions = await _executor.SendAsync(new GetPhysiologicalConditionsQuery(true));

            ApplyPhysiologicalConditions(conditions);

            NewConditionCode = string.Empty;
            NewConditionName = string.Empty;
            NewConditionSortOrder = 0;

            StatusMessage = UiText.Format("Msg.PhysiologicalConditionCodeCreated", code);
        }).ConfigureAwait(true);
    }

    /// <summary>
    /// Amends the highlighted physiological condition.
    /// </summary>
    /// <remarks>
    /// The code of a condition is not amendable: reference ranges and patients
    /// refer to a condition by its code, so changing the code would silently
    /// detach them from it. A condition is retired by clearing its active flag.
    /// </remarks>
    [RelayCommand]
    private async Task UpdatePhysiologicalConditionAsync()
    {
        if (SelectedPhysiologicalCondition is null)
        {
            ErrorMessage = UiText.Resolve("Msg.SelectPhysiologicalCondition");
            return;
        }

        if (string.IsNullOrWhiteSpace(NewConditionName))
        {
            ErrorMessage = UiText.Resolve("Msg.NamePhysiologicalConditionRequired");
            return;
        }

        var code = SelectedPhysiologicalCondition.Code;

        await RunAsync(async () =>
        {
            await _executor.SendAsync(new UpdatePhysiologicalConditionCommand(
                SelectedPhysiologicalCondition.Id,
                NewConditionName,
                NewConditionIsActive,
                NewConditionSortOrder));

            var conditions = await _executor.SendAsync(new GetPhysiologicalConditionsQuery(true));

            ApplyPhysiologicalConditions(conditions);

            StatusMessage = UiText.Format("Msg.PhysiologicalConditionCodeAmended", code);
        }).ConfigureAwait(true);
    }

    /// <summary>Reads the comments and the correction factors of an analyte.</summary>
    [RelayCommand]
    private async Task LoadClinicalContentAsync()
    {
        await RunAsync(async () =>
        {
            var comments = await _executor.SendAsync(new GetTestCommentsQuery(CommentTestCode));

            TestComments.Clear();

            foreach (var comment in comments)
            {
                TestComments.Add(comment);
            }

            var factors = await _executor.SendAsync(new GetCorrectionFactorsQuery(CorrectionFactorTestCode));

            CorrectionFactors.Clear();

            foreach (var factor in factors)
            {
                CorrectionFactors.Add(factor);
            }
        }).ConfigureAwait(true);
    }

    /// <summary>Registers a comment, or amends the text of one.</summary>
    [RelayCommand]
    private async Task SaveCommentAsync()
    {
        if (string.IsNullOrWhiteSpace(CommentText))
        {
            ErrorMessage = UiText.Resolve("Msg.TextCommentRequired");
            return;
        }

        await RunAsync(async () =>
        {
            await _executor.SendAsync(new ManageTestCommentsCommand(
                CommentId,
                CommentTestCode,
                CommentText));

            await LoadClinicalContentAsync().ConfigureAwait(true);

            StatusMessage = UiText.Resolve("Msg.CommentSaved");
        }).ConfigureAwait(true);
    }

    /// <summary>Removes a comment from the register.</summary>
    [RelayCommand]
    private async Task DeleteCommentAsync()
    {
        await RunAsync(async () =>
        {
            await _executor.SendAsync(new DeleteTestCommentCommand(CommentId));

            await LoadClinicalContentAsync().ConfigureAwait(true);

            StatusMessage = UiText.Resolve("Msg.CommentDeleted");
        }).ConfigureAwait(true);
    }

    /// <summary>Registers a correction factor, or amends its expression.</summary>
    [RelayCommand]
    private async Task SaveCorrectionFactorAsync()
    {
        if (string.IsNullOrWhiteSpace(CorrectionFactorName) ||
            string.IsNullOrWhiteSpace(CorrectionFactorExpression))
        {
            ErrorMessage = UiText.Resolve("Msg.NameExpressionCorrectionFactorRequired");
            return;
        }

        await RunAsync(async () =>
        {
            await _executor.SendAsync(new ManageCorrectionFactorsCommand(
                CorrectionFactorId,
                CorrectionFactorTestCode,
                CorrectionFactorName,
                CorrectionFactorExpression));

            await LoadClinicalContentAsync().ConfigureAwait(true);

            StatusMessage = UiText.Resolve("Msg.CorrectionFactorSaved");
        }).ConfigureAwait(true);
    }

    /// <summary>
    /// Saves the appearance of the laboratory: the antibiotic attribute the
    /// culture report prints and the template of the documents.
    /// </summary>
    [RelayCommand]
    private async Task SaveAppearanceAsync()
    {
        await RunAsync(async () =>
        {
            await _executor.SendAsync(new ConfigureLaboratoryAppearanceCommand(
                AntibioticDisplayMode,
                ReportTemplateName));

            StatusMessage = UiText.Resolve("Msg.AppearanceLaboratorySaved");
        }).ConfigureAwait(true);
    }

    /// <summary>
    /// Replaces the listing of the outcome vocabulary with what the operation
    /// returned.
    /// </summary>
    /// <param name="vocabulary">The vocabulary of the test.</param>
    private void ApplyOutcomeVocabulary(TestOutcomeVocabularyDto vocabulary)
    {
        var selectedId = SelectedOutcome?.Id;

        TestOutcomes.Clear();

        foreach (var outcome in vocabulary.Outcomes)
        {
            TestOutcomes.Add(outcome);
        }

        // The outcome the operator had highlighted stays highlighted, so that a
        // second amendment is made to the outcome the operator chose and not
        // to the row that happens to take its place.
        SelectedOutcome = selectedId.HasValue
            ? TestOutcomes.FirstOrDefault(outcome => outcome.Id == selectedId.Value)
            : null;
    }

    /// <summary>
    /// Replaces the listing of the coagulation configurations.
    /// </summary>
    /// <param name="profiles">The configurations of the laboratory.</param>
    private void ApplyCoagulationProfiles(IReadOnlyList<CoagulationProfileDto> profiles)
    {
        var selectedId = SelectedCoagulationProfile?.Id;

        CoagulationProfiles.Clear();

        foreach (var profile in profiles)
        {
            CoagulationProfiles.Add(profile);
        }

        SelectedCoagulationProfile = selectedId.HasValue
            ? CoagulationProfiles.FirstOrDefault(profile => profile.Id == selectedId.Value)
            : null;
    }

    /// <summary>
    /// Replaces the listing of the haematocrit configurations.
    /// </summary>
    /// <param name="profiles">The configurations of the laboratory.</param>
    private void ApplyHaematocritProfiles(IReadOnlyList<HaematocritProfileDto> profiles)
    {
        var selectedId = SelectedHaematocritProfile?.Id;

        HaematocritProfiles.Clear();

        foreach (var profile in profiles)
        {
            HaematocritProfiles.Add(profile);
        }

        SelectedHaematocritProfile = selectedId.HasValue
            ? HaematocritProfiles.FirstOrDefault(profile => profile.Id == selectedId.Value)
            : null;
    }

    /// <summary>
    /// Replaces the listing of the physiological conditions.
    /// </summary>
    /// <param name="conditions">The conditions of the laboratory's catalogue.</param>
    private void ApplyPhysiologicalConditions(IReadOnlyList<PhysiologicalConditionDto> conditions)
    {
        PhysiologicalConditions.Clear();

        foreach (var condition in conditions)
        {
            PhysiologicalConditions.Add(condition);
        }
    }

    /// <summary>
    /// Carries the highlighted condition into the editor when the operator
    /// chooses it.
    /// </summary>
    /// <param name="value">The highlighted condition.</param>
    partial void OnSelectedPhysiologicalConditionChanged(PhysiologicalConditionDto? value)
    {
        if (value is null)
        {
            return;
        }

        NewConditionName = value.DisplayName;
        NewConditionIsActive = value.IsActive;
        NewConditionSortOrder = value.SortOrder;
    }

    /// <summary>
    /// Clears the vocabulary when the operator points the panel at another
    /// test.
    /// </summary>
    /// <param name="value">The code of the test.</param>
    partial void OnOutcomeTestCodeChanged(int value)
    {
        TestOutcomes.Clear();
        SelectedOutcome = null;
    }

    private static void Replace<T>(ObservableCollection<T> collection, T value, Func<T, bool> predicate)
    {
        for (var index = 0; index < collection.Count; index++)
        {
            if (predicate(collection[index]))
            {
                collection[index] = value;
                return;
            }
        }
    }
}
