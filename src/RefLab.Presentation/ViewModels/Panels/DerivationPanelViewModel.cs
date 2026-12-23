using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MediatR;
using RefLab.Application.Features.Catalogue;
using RefLab.Application.Features.Derivation;
using RefLab.Application.Features.Patients;
using RefLab.Application.Features.Results;
using RefLab.Domain.Enums;
using RefLab.Presentation.Common;

namespace RefLab.Presentation.ViewModels.Panels;

/// <summary>
/// The derivation panel.
/// </summary>
/// <remarks>
/// <para>
/// The panel asks the Application layer for the derived clinical values and
/// displays what it returns. It never derives a value itself: the derivation
/// rules belong to the domain, and the values shown are the values the domain
/// computed.
/// </para>
/// <para>
/// The panel is docked inside the patient work screen rather than being a
/// screen of its own.
/// </para>
/// </remarks>
public sealed partial class DerivationPanelViewModel : ViewModelBase
{
    /// <summary>Initialises a new panel.</summary>
    public DerivationPanelViewModel(RequestExecutor executor)
        : base(executor)
    {
    }

    /// <summary>The derived values.</summary>
    public ObservableCollection<DerivationResultDto> Results { get; } = new();

    /// <summary>The haemoglobin value the derivation starts from.</summary>
    [ObservableProperty]
    private decimal _hemoglobin;

    /// <summary>The sex used by the haemoglobin percentage derivation.</summary>
    [ObservableProperty]
    private Sex _sex = Sex.Male;

    /// <summary>The age, in years, used by the haemoglobin percentage derivation.</summary>
    [ObservableProperty]
    private decimal _ageYears;

    /// <summary>The patient prothrombin time.</summary>
    [ObservableProperty]
    private decimal _patientProthrombinTime;

    /// <summary>The control prothrombin time.</summary>
    [ObservableProperty]
    private decimal _controlProthrombinTime;

    /// <summary>The normal prothrombin time.</summary>
    [ObservableProperty]
    private decimal _normalProthrombinTime;

    /// <summary>The control index.</summary>
    [ObservableProperty]
    private decimal _controlIndex;

    /// <summary>The control time the prothrombin interpolation starts from.</summary>
    [ObservableProperty]
    private decimal _controlTime;

    /// <summary>
    /// The result a derived value is written into.
    /// </summary>
    /// <remarks>
    /// The screen tells the panel which result is under entry. The write-back
    /// files the derived value as the result of that row, so that it is
    /// classified, printed and audited like any other result the operator
    /// enters by hand.
    /// </remarks>
    [ObservableProperty]
    private OrderTestDto? _selectedResult;

    /// <summary>
    /// The code of the test the derived value is calculated from.
    /// </summary>
    [ObservableProperty]
    private int _numeratorTestCode;

    /// <summary>
    /// The code of the test the derived value is divided by.
    /// </summary>
    [ObservableProperty]
    private int _denominatorTestCode;

    /// <summary>
    /// The reason the international normalised ratio could not be computed.
    /// </summary>
    [ObservableProperty]
    private string? _ratioProblem;

    /// <summary>
    /// Raised when a derived value has been written into a result.
    /// </summary>
    /// <remarks>
    /// The panel writes into the result sheet of the screen, and the screen
    /// owns the sheet. The panel therefore tells the screen what it wrote, and
    /// the screen replaces the row.
    /// </remarks>
    public event EventHandler<OrderTestDto>? DerivedValueWritten;

    /// <summary>Derives the haematocrit.</summary>
    [RelayCommand]
    private async Task DeriveHematocritAsync() =>
        await DeriveAsync(() => new DeriveHematocritQuery(Hemoglobin)).ConfigureAwait(true);

    /// <summary>Derives the haemoglobin percentage.</summary>
    [RelayCommand]
    private async Task DeriveHemoglobinPercentageAsync() =>
        await DeriveAsync(() => new DeriveHemoglobinPercentageQuery(Hemoglobin, Sex, AgeYears)).ConfigureAwait(true);

    /// <summary>
    /// Derives the international sensitivity index and the international
    /// normalised ratio.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The two are read from the same coagulation values the operator enters:
    /// the sensitivity index compares the control with the normal
    /// prothrombin time, and the international normalised ratio compares the
    /// patient's prothrombin time with the mean normal prothrombin time of
    /// the laboratory's own approved coagulation configuration.
    /// </para>
    /// <para>
    /// The ratio is asked for here, where the coagulation values are entered.
    /// When the laboratory has not approved a configuration that carries the
    /// sensitivity index and the mean normal prothrombin time, no ratio is
    /// produced and the reason is reported instead.
    /// </para>
    /// </remarks>
    [RelayCommand]
    private async Task DeriveInternationalSensitivityIndexAsync()
    {
        await RunAsync(async () =>
        {
            var sensitivity = await _executor.SendAsync(new DeriveInternationalSensitivityIndexQuery(
                PatientProthrombinTime,
                ControlProthrombinTime,
                NormalProthrombinTime,
                ControlIndex)).ConfigureAwait(true);

            Results.Clear();
            Results.Add(sensitivity with { Problem = DerivationProblemText.Localize(sensitivity.Problem) });

            RatioProblem = null;

            if (PatientProthrombinTime <= 0)
            {
                return;
            }

            var ratio = await _executor.SendAsync(new CalculateInternationalNormalisedRatioQuery(
                PatientProthrombinTime,
                DateTimeOffset.UtcNow)).ConfigureAwait(true);

            if (ratio.Value.HasValue)
            {
                Results.Add(new DerivationResultDto("INR", ratio.Value.Value, null));

                StatusMessage = UiText.Format("Msg.InternationalNormalisedRatioRatioValueValue", ratio.Value.Value);
            }
            else
            {
                RatioProblem = DerivationProblemText.Localize(ratio.Problem);

                StatusMessage = RatioProblem;
            }
        }).ConfigureAwait(true);
    }

    /// <summary>Interpolates the prothrombin control.</summary>
    [RelayCommand]
    private async Task InterpolateProthrombinControlAsync() =>
        await DeriveAsync(() => new InterpolateProthrombinControlQuery(ControlTime)).ConfigureAwait(true);

    /// <summary>
    /// Writes the derived value into the selected result.
    /// </summary>
    /// <remarks>
    /// The derived value is filed as the result of the selected row, so that
    /// it is classified against the frozen reference range of that row and
    /// audited like a result the operator entered by hand. A result that has
    /// already been released refuses the write, as the domain requires.
    /// </remarks>
    [RelayCommand]
    private async Task WriteDerivedValueAsync()
    {
        if (SelectedResult is null)
        {
            ErrorMessage = UiText.Resolve("Msg.SelectResultDerivedValueWritten");
            return;
        }

        if (NumeratorTestCode == 0 || DenominatorTestCode == 0)
        {
            ErrorMessage = UiText.Resolve("Msg.EnterCodesTwoTestsValueDerived");
            return;
        }

        await RunAsync(async () =>
        {
            var written = await _executor.SendAsync(new EnterDerivedRatioCommand(
                SelectedResult.OrderId,
                NumeratorTestCode,
                DenominatorTestCode,
                SelectedResult.TestCode)).ConfigureAwait(true);

            DerivedValueWritten?.Invoke(this, written);

            StatusMessage = UiText.Resolve("Msg.DerivedValueWrittenResult");
        }).ConfigureAwait(true);
    }

    private async Task DeriveAsync(Func<IRequest<DerivationResultDto>> factory)
    {
        await RunAsync(async () =>
        {
            var result = await _executor.SendAsync(factory());

            Results.Clear();
            Results.Add(result with { Problem = DerivationProblemText.Localize(result.Problem) });
        }).ConfigureAwait(true);
    }
}
