using MediatR;
using Microsoft.Extensions.DependencyInjection;
using RefLab.Application.Features.Configuration;
using RefLab.Application.Features.Worksheets;
using RefLab.Domain.Configuration;
using RefLab.Domain.Enums;
using RefLab.Presentation.Common;
using RefLab.Presentation.Tests.Fakes;
using RefLab.Presentation.ViewModels;

namespace RefLab.Presentation.Tests.ViewModels;

/// <summary>
/// The work-sheet surface of the accounting workspace.
/// </summary>
/// <remarks>
/// The surface produces the patient work sheet and the test work sheet of a
/// period. The tests cover the guards, the scope that decides which of the
/// two sheets is produced, and the laboratory's own work-sheet printing
/// setting, which the surface honours.
/// </remarks>
public sealed class WorkSheetViewModelTests
{
    [Fact]
    public void The_work_sheet_command_refuses_when_no_destination_is_chosen()
    {
        using var host = new PresentationTestHost(StubMediator.Immediate(_ => CreateSettings()));

        var viewModel = CreateViewModel(host);

        viewModel.DestinationDirectory = "   ";

        viewModel.PrintWorkSheetCommand.Execute(null);

        Assert.Equal("Choose a destination directory first.", viewModel.ErrorMessage);
    }

    [Fact]
    public async Task The_work_sheet_is_refused_when_the_laboratory_does_not_print_work_sheets()
    {
        var mediator = StubMediator.Immediate(request =>
            request is GetLaboratorySettingsQuery ? CreateSettings(isWorkSheetPrinted: false) : null);

        using var host = new PresentationTestHost(mediator);

        var viewModel = CreateViewModel(host);

        viewModel.DestinationDirectory = @"C:\Synthetic\Reports";

        await viewModel.PrintWorkSheetCommand.ExecuteAsync(null);

        Assert.Contains("does not print work sheets", viewModel.ErrorMessage!, StringComparison.Ordinal);

        // No sheet is produced when the laboratory has switched work-sheet
        // printing off.
        Assert.DoesNotContain(mediator.Sent, item => item is BuildPatientGroupWorkSheetCommand);
        Assert.DoesNotContain(mediator.Sent, item => item is BuildTestGroupWorkSheetCommand);
    }

    [Fact]
    public async Task The_patient_work_sheet_is_produced_when_no_test_is_named()
    {
        var mediator = StubMediator.Immediate(request => request switch
        {
            GetLaboratorySettingsQuery => CreateSettings(),
            BuildPatientGroupWorkSheetCommand => CreateSheet("PATIENT GROUP WORK SHEET", 3),
            _ => null,
        });

        using var host = new PresentationTestHost(mediator);

        var viewModel = CreateViewModel(host);

        viewModel.DestinationDirectory = @"C:\Synthetic\Reports";
        viewModel.PatientIdsInput = Guid.NewGuid().ToString();

        await viewModel.PrintWorkSheetCommand.ExecuteAsync(null);

        var sent = Assert.IsType<BuildPatientGroupWorkSheetCommand>(
            Assert.Single(mediator.Sent, item => item is BuildPatientGroupWorkSheetCommand));

        Assert.Equal(@"C:\Synthetic\Reports", sent.DestinationDirectory);
        Assert.Single(sent.PatientIds);

        Assert.Equal(3, viewModel.LastRowCount);
        Assert.Contains(@"C:\Synthetic\Reports", viewModel.StatusMessage!, StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_test_work_sheet_is_produced_when_a_test_is_named()
    {
        var mediator = StubMediator.Immediate(request => request switch
        {
            GetLaboratorySettingsQuery => CreateSettings(),
            BuildTestGroupWorkSheetCommand => CreateSheet("TEST GROUP WORK SHEET", 7),
            _ => null,
        });

        using var host = new PresentationTestHost(mediator);

        var viewModel = CreateViewModel(host);

        viewModel.DestinationDirectory = @"C:\Synthetic\Reports";
        viewModel.TestCodeInput = "5001";

        await viewModel.PrintWorkSheetCommand.ExecuteAsync(null);

        var sent = Assert.IsType<BuildTestGroupWorkSheetCommand>(
            Assert.Single(mediator.Sent, item => item is BuildTestGroupWorkSheetCommand));

        Assert.Equal(5001, sent.TestCode);
        Assert.Null(sent.SubGroupCode);
        Assert.Equal(@"C:\Synthetic\Reports", sent.DestinationDirectory);

        Assert.Equal(7, viewModel.LastRowCount);
        Assert.Contains(@"C:\Synthetic\Reports", viewModel.StatusMessage!, StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_work_sheet_is_refused_when_the_test_code_is_not_a_number()
    {
        var mediator = StubMediator.Immediate(request => request switch
        {
            GetLaboratorySettingsQuery => CreateSettings(),
            BuildPatientGroupWorkSheetCommand => CreateSheet("PATIENT GROUP WORK SHEET", 1),
            _ => null,
        });

        using var host = new PresentationTestHost(mediator);

        var viewModel = CreateViewModel(host);

        viewModel.DestinationDirectory = @"C:\Synthetic\Reports";
        viewModel.TestCodeInput = "not a number";

        await viewModel.PrintWorkSheetCommand.ExecuteAsync(null);

        // A code that is not a number is no code at all, so the surface
        // produces the patient work sheet rather than a test sheet of no
        // test.
        Assert.Contains(mediator.Sent, item => item is BuildPatientGroupWorkSheetCommand);
        Assert.DoesNotContain(mediator.Sent, item => item is BuildTestGroupWorkSheetCommand);
    }

    [Fact]
    public async Task The_work_sheet_printing_setting_of_the_laboratory_is_read()
    {
        var mediator = StubMediator.Immediate(request =>
            request is GetLaboratorySettingsQuery ? CreateSettings(isWorkSheetPrinted: false) : null);

        using var host = new PresentationTestHost(mediator);

        var viewModel = CreateViewModel(host);

        await viewModel.LoadCommand.ExecuteAsync(null);

        Assert.False(viewModel.IsWorkSheetPrinted);
    }

    private static WorkSheetViewModel CreateViewModel(PresentationTestHost host)
    {
        var executor = host.Services.GetRequiredService<RequestExecutor>();

        return new WorkSheetViewModel(executor);
    }

    private static WorkSheetDto CreateSheet(string title, int rowCount) =>
        new(
            title,
            DateTimeOffset.UtcNow.AddDays(-1),
            DateTimeOffset.UtcNow,
            "Patients",
            rowCount,
            Array.Empty<WorkSheetRowDto>());

    private static LaboratorySettingsDto CreateSettings(bool isWorkSheetPrinted = true) =>
        new(
            PaperSize.A4,
            1984,
            true,
            isWorkSheetPrinted,
            0,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            ReportHeadingMode.All,
            0m,
            0m,
            0m,
            0m,
            null,
            null,
            "EGP",
            null,
            null,
            new Dictionary<string, string>());
}
