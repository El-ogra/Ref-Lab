using RefLab.Application.Common;
using RefLab.Application.Features.Catalogue;
using RefLab.Application.Features.Configuration;
using RefLab.Domain.Enums;
using RefLab.Presentation.Common;
using RefLab.Presentation.Tests.Fakes;
using RefLab.Presentation.ViewModels;

namespace RefLab.Presentation.Tests.ViewModels;

/// <summary>
/// The clinical-knowledge panels of the catalogue administration workspace.
/// </summary>
/// <remarks>
/// <para>
/// The panels carry the vocabulary of the qualitative tests, the coagulation
/// and the haematocrit configurations, the clinical rules and the
/// physiological conditions. Each of them is maintained through an operation of
/// the Application layer, and the operator has to see what the operation did:
/// the outcome of a creation, the outcome of an amendment, and the refusal of
/// a request that the Application layer would not carry out.
/// </para>
/// <para>
/// The bindings themselves are declared in <c>CatalogueAdministrationView.xaml</c>
/// and can only be exercised on Windows; the behaviour of the commands behind
/// them is exercised here.
/// </para>
/// </remarks>
public sealed class CatalogueAdministrationViewModelTests
{
    [Fact]
    public async Task The_add_outcome_command_dispatches_the_operation_with_the_wording_and_the_interpretation()
    {
        var mediator = StubMediator.Immediate(_ => new TestOutcomeVocabularyDto(28, Array.Empty<TestOutcomeDto>()));
        var viewModel = new CatalogueAdministrationViewModel(new RequestExecutor(mediator));

        viewModel.OutcomeTestCode = 28;
        viewModel.OutcomeText = "Positive";
        viewModel.OutcomeClassification = OutcomeClassification.Abnormal;
        viewModel.OutcomeDisplayOrder = 1;

        await viewModel.AddOutcomeCommand.ExecuteAsync(null);

        var request = Assert.IsType<ManageTestOutcomesCommand>(Assert.Single(mediator.Sent));

        Assert.Equal(28, request.TestCode);
        Assert.Equal("Positive", request.OutcomeText);
        Assert.Equal(OutcomeClassification.Abnormal, request.Classification);
        Assert.Equal(1, request.DisplayOrder);
    }

    [Fact]
    public async Task The_add_outcome_command_shows_the_vocabulary_the_operation_returned()
    {
        var mediator = StubMediator.Immediate(_ => new TestOutcomeVocabularyDto(
            28,
            new[]
            {
                new TestOutcomeDto(
                    1,
                    "Negative",
                    OutcomeClassification.Normal,
                    0,
                    true,
                    CatalogueReviewState.Approved,
                    CatalogueDataOrigin.Imported),
                new TestOutcomeDto(
                    2,
                    "Positive",
                    OutcomeClassification.Abnormal,
                    1,
                    true,
                    CatalogueReviewState.Approved,
                    CatalogueDataOrigin.Imported),
            }));

        var viewModel = new CatalogueAdministrationViewModel(new RequestExecutor(mediator));

        viewModel.OutcomeTestCode = 28;
        viewModel.OutcomeText = "Positive";

        await viewModel.AddOutcomeCommand.ExecuteAsync(null);

        Assert.Equal(2, viewModel.TestOutcomes.Count);
        Assert.Equal("Positive", viewModel.TestOutcomes[1].OutcomeText);
        Assert.Contains("was saved", viewModel.StatusMessage, StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_amend_outcome_command_dispatches_the_operation_with_the_identifier_of_the_selected_outcome()
    {
        var mediator = StubMediator.Immediate(_ => new TestOutcomeVocabularyDto(28, Array.Empty<TestOutcomeDto>()));
        var viewModel = new CatalogueAdministrationViewModel(new RequestExecutor(mediator));

        viewModel.OutcomeTestCode = 28;
        viewModel.OutcomeText = "Positive";
        viewModel.OutcomeClassification = OutcomeClassification.Abnormal;
        viewModel.SelectedOutcome = new TestOutcomeDto(
            2,
            "Positive",
            OutcomeClassification.Normal,
            1,
            true,
            CatalogueReviewState.Unreviewed,
            CatalogueDataOrigin.Imported);

        await viewModel.AmendOutcomeCommand.ExecuteAsync(null);

        var request = Assert.IsType<ManageTestOutcomesCommand>(Assert.Single(mediator.Sent));

        Assert.Equal(2, request.OutcomeId);
        Assert.Equal(OutcomeClassification.Abnormal, request.Classification);
    }

    [Fact]
    public async Task The_amend_outcome_command_asks_for_a_selection_first()
    {
        var mediator = StubMediator.Immediate(_ => new TestOutcomeVocabularyDto(28, Array.Empty<TestOutcomeDto>()));
        var viewModel = new CatalogueAdministrationViewModel(new RequestExecutor(mediator));

        viewModel.OutcomeTestCode = 28;
        viewModel.OutcomeText = "Positive";

        await viewModel.AmendOutcomeCommand.ExecuteAsync(null);

        Assert.Empty(mediator.Sent);
        Assert.NotNull(viewModel.ErrorMessage);
    }

    [Fact]
    public async Task The_approve_outcome_command_dispatches_the_approval_with_the_name_of_the_approver()
    {
        var mediator = StubMediator.Immediate(_ => new TestOutcomeVocabularyDto(28, Array.Empty<TestOutcomeDto>()));
        var viewModel = new CatalogueAdministrationViewModel(new RequestExecutor(mediator));

        viewModel.OutcomeTestCode = 28;
        viewModel.OutcomeApprovedBy = "The laboratory";
        viewModel.SelectedOutcome = new TestOutcomeDto(
            2,
            "Positive",
            OutcomeClassification.Abnormal,
            1,
            true,
            CatalogueReviewState.Unreviewed,
            CatalogueDataOrigin.Imported);

        await viewModel.ApproveOutcomeCommand.ExecuteAsync(null);

        var request = Assert.IsType<ManageTestOutcomesCommand>(Assert.Single(mediator.Sent));

        Assert.Equal(2, request.OutcomeId);
        Assert.True(request.Approve);
        Assert.Equal("The laboratory", request.ApprovedBy);
    }

    [Fact]
    public async Task A_refusal_of_the_application_layer_is_shown_to_the_operator()
    {
        var mediator = new StubMediator(_ => Task.FromException<object?>(
            new RequestValidationException(new[] { "The wording of the outcome is required." })));

        var viewModel = new CatalogueAdministrationViewModel(new RequestExecutor(mediator));

        viewModel.OutcomeTestCode = 28;
        viewModel.OutcomeText = "Positive";

        await viewModel.AddOutcomeCommand.ExecuteAsync(null);

        Assert.Contains("The wording of the outcome is required.", viewModel.ErrorMessage, StringComparison.Ordinal);
        Assert.Null(viewModel.StatusMessage);
    }

    [Fact]
    public async Task The_refresh_command_re_reads_the_vocabulary_of_the_test()
    {
        var mediator = StubMediator.Immediate(_ => new TestOutcomeVocabularyDto(28, Array.Empty<TestOutcomeDto>()));
        var viewModel = new CatalogueAdministrationViewModel(new RequestExecutor(mediator));

        viewModel.OutcomeTestCode = 28;
        viewModel.SelectedOutcome = new TestOutcomeDto(
            2,
            "Positive",
            OutcomeClassification.Abnormal,
            1,
            true,
            CatalogueReviewState.Approved,
            CatalogueDataOrigin.Imported);

        await viewModel.RefreshOutcomesCommand.ExecuteAsync(null);

        var request = Assert.IsType<ManageTestOutcomesCommand>(Assert.Single(mediator.Sent));

        Assert.Equal(2, request.OutcomeId);
        Assert.Null(request.OutcomeText);
        Assert.Null(request.Classification);
        Assert.Null(request.DisplayOrder);
    }

    [Fact]
    public async Task The_refresh_command_asks_for_a_selection_first()
    {
        var mediator = StubMediator.Immediate(_ => new TestOutcomeVocabularyDto(28, Array.Empty<TestOutcomeDto>()));
        var viewModel = new CatalogueAdministrationViewModel(new RequestExecutor(mediator));

        viewModel.OutcomeTestCode = 28;

        await viewModel.RefreshOutcomesCommand.ExecuteAsync(null);

        Assert.Empty(mediator.Sent);
        Assert.NotNull(viewModel.ErrorMessage);
    }

    [Fact]
    public async Task The_add_coagulation_profile_command_dispatches_the_operation_with_the_configuration()
    {
        var mediator = StubMediator.Immediate(_ => new CoagulationProfileListDto(Array.Empty<CoagulationProfileDto>()));
        var viewModel = new CatalogueAdministrationViewModel(new RequestExecutor(mediator));

        viewModel.CoagulationName = "Thrombinoplastin, lot 4";
        viewModel.CoagulationReagentLotNumber = "LOT-4";
        viewModel.CoagulationSensitivityIndex = 1.33m;
        viewModel.CoagulationMeanNormalProthrombinTime = 12m;
        viewModel.CoagulationMeanNormalProthrombinTimeUnit = "s";

        await viewModel.AddCoagulationProfileCommand.ExecuteAsync(null);

        var request = Assert.IsType<ManageCoagulationProfilesCommand>(Assert.Single(mediator.Sent));

        Assert.Equal("Thrombinoplastin, lot 4", request.Name);
        Assert.Equal("LOT-4", request.ReagentLotNumber);
        Assert.Equal(1.33m, request.InternationalSensitivityIndex);
        Assert.Equal(12m, request.MeanNormalProthrombinTime);
        Assert.Equal("s", request.MeanNormalProthrombinTimeUnit);
    }

    [Fact]
    public async Task The_approve_coagulation_profile_command_dispatches_the_approval_of_the_selected_configuration()
    {
        var mediator = StubMediator.Immediate(_ => new CoagulationProfileListDto(Array.Empty<CoagulationProfileDto>()));
        var viewModel = new CatalogueAdministrationViewModel(new RequestExecutor(mediator));

        viewModel.CoagulationApprovedBy = "The laboratory";
        viewModel.SelectedCoagulationProfile = new CoagulationProfileDto(
            3,
            "Thrombinoplastin, lot 4",
            null,
            null,
            null,
            null,
            "LOT-4",
            1.33m,
            12m,
            "s",
            null,
            null,
            CatalogueReviewState.Unreviewed);

        await viewModel.ApproveCoagulationProfileCommand.ExecuteAsync(null);

        var request = Assert.IsType<ManageCoagulationProfilesCommand>(Assert.Single(mediator.Sent));

        Assert.Equal(3, request.ProfileId);
        Assert.True(request.Approve);
        Assert.Equal("The laboratory", request.ApprovedBy);
    }

    [Fact]
    public async Task The_add_haematocrit_profile_command_dispatches_the_operation_with_the_configuration()
    {
        var mediator = StubMediator.Immediate(_ => new HaematocritProfileListDto(Array.Empty<HaematocritProfileDto>()));
        var viewModel = new CatalogueAdministrationViewModel(new RequestExecutor(mediator));

        viewModel.HaematocritName = "Haematocrit from the haemoglobin";
        viewModel.HaematocritMethod = HaematocritMethodKind.DerivedFromHaemoglobin;
        viewModel.HaematocritMultiplier = 3.3m;

        await viewModel.AddHaematocritProfileCommand.ExecuteAsync(null);

        var request = Assert.IsType<ManageHaematocritProfilesCommand>(Assert.Single(mediator.Sent));

        Assert.Equal("Haematocrit from the haemoglobin", request.Name);
        Assert.Equal(HaematocritMethodKind.DerivedFromHaemoglobin, request.Method);
        Assert.Equal(3.3m, request.HaemoglobinMultiplier);
    }

    [Fact]
    public async Task The_clinical_rule_definitions_command_dispatches_the_listing_and_fills_the_listing()
    {
        var mediator = StubMediator.Immediate(_ => (IReadOnlyList<ClinicalRuleDefinitionDto>)new[]
        {
            new ClinicalRuleDefinitionDto(
                "2CVJW",
                "Westgard 2 CV rejection rule for coagulation control values",
                "Defined",
                false,
                "PTCONS",
                4,
                "V1-BR-040",
                "The reference system stores the rule identifier in slot 4."),
        });

        var viewModel = new CatalogueAdministrationViewModel(new RequestExecutor(mediator));

        await viewModel.LoadClinicalRuleDefinitionsCommand.ExecuteAsync(null);

        Assert.IsType<GetClinicalRuleDefinitionsQuery>(Assert.Single(mediator.Sent));
        Assert.Single(viewModel.ClinicalRuleDefinitions);
        Assert.Equal("2CVJW", viewModel.ClinicalRuleDefinitions[0].Identifier);
    }

    [Fact]
    public async Task The_create_physiological_condition_command_dispatches_the_creation()
    {
        var mediator = StubMediator.Immediate(request => request switch
        {
            CreatePhysiologicalConditionCommand => (object)new PhysiologicalConditionDto(1, "P", "Pregnancy", true, 0),
            GetPhysiologicalConditionsQuery => (object)(IReadOnlyList<PhysiologicalConditionDto>)new[]
            {
                new PhysiologicalConditionDto(1, "P", "Pregnancy", true, 0),
            },
            _ => null,
        });

        var viewModel = new CatalogueAdministrationViewModel(new RequestExecutor(mediator));

        viewModel.NewConditionCode = "P";
        viewModel.NewConditionName = "Pregnancy";

        await viewModel.CreatePhysiologicalConditionCommand.ExecuteAsync(null);

        var request = Assert.IsType<CreatePhysiologicalConditionCommand>(mediator.Sent[0]);

        Assert.Equal("P", request.Code);
        Assert.Equal("Pregnancy", request.DisplayName);

        Assert.Single(viewModel.PhysiologicalConditions);
        Assert.Equal("Pregnancy", viewModel.PhysiologicalConditions[0].DisplayName);
    }

    [Fact]
    public async Task The_update_physiological_condition_command_dispatches_the_amendment_of_the_selected_condition()
    {
        var mediator = StubMediator.Immediate(request => request switch
        {
            UpdatePhysiologicalConditionCommand => (object)new PhysiologicalConditionDto(1, "P", "Pregnancy", false, 2),
            GetPhysiologicalConditionsQuery => (object)(IReadOnlyList<PhysiologicalConditionDto>)new[]
            {
                new PhysiologicalConditionDto(1, "P", "Pregnancy", false, 2),
            },
            _ => null,
        });

        var viewModel = new CatalogueAdministrationViewModel(new RequestExecutor(mediator));

        viewModel.SelectedPhysiologicalCondition = new PhysiologicalConditionDto(1, "P", "Pregnancy", true, 0);
        viewModel.NewConditionName = "Pregnancy";
        viewModel.NewConditionIsActive = false;
        viewModel.NewConditionSortOrder = 2;

        await viewModel.UpdatePhysiologicalConditionCommand.ExecuteAsync(null);

        var request = Assert.IsType<UpdatePhysiologicalConditionCommand>(mediator.Sent[0]);

        Assert.Equal(1, request.Id);
        Assert.Equal("Pregnancy", request.DisplayName);
        Assert.False(request.IsActive);
        Assert.Equal(2, request.SortOrder);
    }

    [Fact]
    public async Task The_listing_of_the_physiological_conditions_asks_for_the_retired_ones_as_well()
    {
        var mediator = StubMediator.Immediate(_ => (IReadOnlyList<PhysiologicalConditionDto>)Array.Empty<PhysiologicalConditionDto>());
        var viewModel = new CatalogueAdministrationViewModel(new RequestExecutor(mediator));

        await viewModel.LoadPhysiologicalConditionsCommand.ExecuteAsync(null);

        var request = Assert.IsType<GetPhysiologicalConditionsQuery>(Assert.Single(mediator.Sent));

        Assert.True(request.IncludeRetired);
    }

    [Fact]
    public async Task The_vocabulary_is_cleared_when_the_operator_points_the_panel_at_another_test()
    {
        var mediator = StubMediator.Immediate(_ => new TestOutcomeVocabularyDto(
            28,
            new[]
            {
                new TestOutcomeDto(
                    1,
                    "Negative",
                    OutcomeClassification.Normal,
                    0,
                    true,
                    CatalogueReviewState.Approved,
                    CatalogueDataOrigin.Imported),
            }));

        var viewModel = new CatalogueAdministrationViewModel(new RequestExecutor(mediator));

        viewModel.OutcomeTestCode = 28;
        viewModel.OutcomeText = "Negative";

        await viewModel.AddOutcomeCommand.ExecuteAsync(null);

        Assert.Single(viewModel.TestOutcomes);

        viewModel.OutcomeTestCode = 69;

        Assert.Empty(viewModel.TestOutcomes);
    }
}
