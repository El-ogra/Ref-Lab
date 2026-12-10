using Microsoft.Extensions.DependencyInjection;
using RefLab.Application.Common;
using RefLab.Application.Features.Catalogue;
using RefLab.Application.Features.Derivation;
using RefLab.Application.Features.Patients;
using RefLab.Application.Features.Results;
using RefLab.Domain.Enums;
using RefLab.Presentation.Common;
using RefLab.Presentation.Tests.Fakes;
using RefLab.Presentation.ViewModels.Panels;

namespace RefLab.Presentation.Tests.ViewModels;

/// <summary>
/// The derivation panel — the panel that derives the clinical values and
/// files a derived value as the result of the row under entry.
/// </summary>
/// <remarks>
/// <para>
/// The panel asks the Application layer for the values it shows and for the
/// value it writes; it never derives anything itself. The tests therefore
/// cover the two requests the panel sends and the guards that keep it from
/// writing into a result that was not chosen.
/// </para>
/// </remarks>
public sealed class DerivationPanelViewModelTests
{
    [Fact]
    public async Task The_write_back_sends_the_order_and_the_codes_of_the_selected_result()
    {
        var test = CreateOrderTest(testCode: 7003);

        var mediator = StubMediator.Immediate(_ => test);

        using var host = new PresentationTestHost(mediator);

        var panel = CreatePanel(host);

        panel.SelectedResult = test;
        panel.NumeratorTestCode = 7001;
        panel.DenominatorTestCode = 7002;

        await panel.WriteDerivedValueCommand.ExecuteAsync(null);

        var request = Assert.IsType<EnterDerivedRatioCommand>(
            Assert.Single(mediator.Sent, item => item is EnterDerivedRatioCommand));

        // The value is filed as the result of the row that is under entry,
        // and it is derived from the two tests the operator named.
        Assert.Equal(test.OrderId, request.OrderId);
        Assert.Equal(7001, request.NumeratorTestCode);
        Assert.Equal(7002, request.DenominatorTestCode);
        Assert.Equal(7003, request.RatioTestCode);

        Assert.Null(panel.ErrorMessage);
    }

    [Fact]
    public async Task The_write_back_refuses_when_no_result_was_selected()
    {
        var mediator = StubMediator.Immediate(_ => null);

        using var host = new PresentationTestHost(mediator);

        var panel = CreatePanel(host);

        panel.NumeratorTestCode = 7001;
        panel.DenominatorTestCode = 7002;

        await panel.WriteDerivedValueCommand.ExecuteAsync(null);

        Assert.Equal("Select the result the derived value is written into.", panel.ErrorMessage);
        Assert.Empty(mediator.Sent);
    }

    [Fact]
    public async Task The_write_back_refuses_when_the_two_codes_are_missing()
    {
        var mediator = StubMediator.Immediate(_ => null);

        using var host = new PresentationTestHost(mediator);

        var panel = CreatePanel(host);

        panel.SelectedResult = CreateOrderTest();

        await panel.WriteDerivedValueCommand.ExecuteAsync(null);

        Assert.Equal("Enter the codes of the two tests the value is derived from.", panel.ErrorMessage);
        Assert.Empty(mediator.Sent);
    }

    [Fact]
    public async Task The_write_back_tells_the_screen_what_it_wrote()
    {
        var test = CreateOrderTest(testCode: 7003);

        var mediator = StubMediator.Immediate(_ => test);

        using var host = new PresentationTestHost(mediator);

        var panel = CreatePanel(host);

        OrderTestDto? written = null;

        panel.DerivedValueWritten += (_, result) => written = result;

        panel.SelectedResult = test;
        panel.NumeratorTestCode = 7001;
        panel.DenominatorTestCode = 7002;

        await panel.WriteDerivedValueCommand.ExecuteAsync(null);

        Assert.NotNull(written);
        Assert.Equal(test.Id, written!.Id);
    }

    [Fact]
    public async Task The_ratio_is_computed_from_the_prothrombin_time_of_the_patient()
    {
        var mediator = StubMediator.Immediate(request => request switch
        {
            DeriveInternationalSensitivityIndexQuery =>
                new DerivationResultDto("International sensitivity index", 1.2m, null),
            CalculateInternationalNormalisedRatioQuery =>
                new InternationalNormalisedRatioDto(1.15m, 4, "SYNTHETIC PROFILE", null),
            _ => null,
        });

        using var host = new PresentationTestHost(mediator);

        var panel = CreatePanel(host);

        panel.PatientProthrombinTime = 14.5m;

        await panel.DeriveInternationalSensitivityIndexCommand.ExecuteAsync(null);

        var request = Assert.IsType<CalculateInternationalNormalisedRatioQuery>(
            Assert.Single(mediator.Sent, item => item is CalculateInternationalNormalisedRatioQuery));

        Assert.Equal(14.5m, request.PatientProthrombinTime);

        Assert.Null(panel.RatioProblem);

        // The value is shown in the list of the derived values, under its own
        // name, beside the sensitivity index it was computed with.
        Assert.Equal(2, panel.Results.Count);
        Assert.Equal("INR", panel.Results[1].Name);
        Assert.Equal(1.15m, panel.Results[1].Value);
    }

    [Fact]
    public async Task The_ratio_reports_why_it_could_not_be_computed()
    {
        var mediator = StubMediator.Immediate(request => request switch
        {
            DeriveInternationalSensitivityIndexQuery =>
                new DerivationResultDto("International sensitivity index", 1.2m, null),
            CalculateInternationalNormalisedRatioQuery =>
                new InternationalNormalisedRatioDto(
                    null,
                    null,
                    null,
                    "No approved coagulation configuration of this laboratory applies to the result."),
            _ => null,
        });

        using var host = new PresentationTestHost(mediator);

        var panel = CreatePanel(host);

        panel.PatientProthrombinTime = 14.5m;

        await panel.DeriveInternationalSensitivityIndexCommand.ExecuteAsync(null);

        Assert.Equal(
            "No approved coagulation configuration of this laboratory applies to the result.",
            panel.RatioProblem);

        // Only the sensitivity index is shown: there is no ratio to show.
        Assert.Single(panel.Results);
    }

    [Fact]
    public async Task The_ratio_is_not_computed_when_no_prothrombin_time_was_entered()
    {
        var mediator = StubMediator.Immediate(request => request switch
        {
            DeriveInternationalSensitivityIndexQuery =>
                new DerivationResultDto("International sensitivity index", 1.2m, null),
            _ => null,
        });

        using var host = new PresentationTestHost(mediator);

        var panel = CreatePanel(host);

        await panel.DeriveInternationalSensitivityIndexCommand.ExecuteAsync(null);

        Assert.DoesNotContain(mediator.Sent, item => item is CalculateInternationalNormalisedRatioQuery);
    }

    private static DerivationPanelViewModel CreatePanel(PresentationTestHost host)
    {
        var executor = host.Services.GetRequiredService<RequestExecutor>();

        return new DerivationPanelViewModel(executor);
    }

    private static OrderTestDto CreateOrderTest(int testCode = 7003) =>
        new(
            Guid.NewGuid(),
            Guid.NewGuid(),
            testCode,
            "SYNALB",
            "SYNTHETIC ALBUMIN",
            "u",
            1,
            null,
            0,
            DateTimeOffset.UtcNow,
            "5.0",
            5.0m,
            new string?[4],
            "Normal",
            null,
            LowHighFlag: null,
            NormalRangeText: "Adult 3.5 - 5.2 g/dL",
            CriticalRangeText: null,
            ResultState.Reviewed,
            IsReviewed: true,
            IsPrinted: false,
            IsGiven: false,
            PrintNumber: null,
            PrintedBy: null,
            PrintedAt: null,
            Comment: null,
            SampleTakenOutsideLab: false,
            Price: 150m);
}
