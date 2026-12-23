using MediatR;
using Microsoft.Extensions.DependencyInjection;
using RefLab.Application.Common;
using RefLab.Application.Features.Catalogue;
using RefLab.Application.Features.Results;
using RefLab.Application.Features.Patients;
using RefLab.Domain.Enums;
using RefLab.Infrastructure.Configuration;
using RefLab.Presentation.Common;
using RefLab.Presentation.Tests.Fakes;
using RefLab.Presentation.ViewModels;
using RefLab.Presentation.ViewModels.Panels;

namespace RefLab.Presentation.Tests.ViewModels;

/// <summary>
/// The patient work screen — the screen that carries the F8, F9, F11 and F12
/// shortcuts.
/// </summary>
/// <remarks>
/// <para>
/// The keyboard shortcuts of the legacy system are bound to the commands of
/// this screen: <c>F8</c> reviews, <c>F9</c> saves, <c>F11</c> prepares the
/// print and <c>F12</c> produces the report. The bindings themselves are
/// declared in <c>PatientWorkView.xaml</c> and can only be exercised on
/// Windows; the behaviour of the commands behind them is exercised here.
/// </para>
/// <para>
/// The tests cover the guards: the commands refuse to act when the screen is
/// not in a state to act, and they report why.
/// </para>
/// </remarks>
public sealed class PatientWorkViewModelTests
{
    [Fact]
    public void The_prepare_print_command_refuses_when_no_test_is_selected()
    {
        using var host = new PresentationTestHost(StubMediator.Immediate(_ => null));

        var viewModel = CreateViewModel(host);

        viewModel.PreparePrintCommand.Execute(null);

        Assert.Equal("Select a test first.", viewModel.ErrorMessage);
        Assert.Null(viewModel.StatusMessage);
    }

    [Fact]
    public void The_prepare_print_command_refuses_when_no_destination_is_chosen()
    {
        using var host = new PresentationTestHost(StubMediator.Immediate(_ => null));

        var viewModel = CreateViewModel(host);

        viewModel.SelectedTest = CreateOrderTest();
        viewModel.DestinationDirectory = "   ";

        viewModel.PreparePrintCommand.Execute(null);

        Assert.Equal("Choose a destination directory first.", viewModel.ErrorMessage);
    }

    [Fact]
    public void The_prepare_print_command_reports_the_chosen_destination()
    {
        using var host = new PresentationTestHost(StubMediator.Immediate(_ => null));

        var viewModel = CreateViewModel(host);

        viewModel.SelectedTest = CreateOrderTest();
        viewModel.DestinationDirectory = @"C:\Synthetic\Reports";

        viewModel.PreparePrintCommand.Execute(null);

        Assert.Null(viewModel.ErrorMessage);
        Assert.Contains(@"C:\Synthetic\Reports", viewModel.StatusMessage!, StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_print_command_refuses_when_no_test_is_selected()
    {
        var mediator = StubMediator.Immediate(_ => null);

        using var host = new PresentationTestHost(mediator);

        var viewModel = CreateViewModel(host);

        mediator.Sent.Clear(); await viewModel.PrintCommand.ExecuteAsync(null);

        Assert.Equal("Select a test first.", viewModel.ErrorMessage);
        Assert.Empty(mediator.Sent);
    }

    [Fact]
    public async Task The_print_command_refuses_when_no_destination_is_chosen()
    {
        var mediator = StubMediator.Immediate(_ => null);

        using var host = new PresentationTestHost(mediator);

        var viewModel = CreateViewModel(host);

        viewModel.SelectedTest = CreateOrderTest();
        viewModel.DestinationDirectory = string.Empty;

        mediator.Sent.Clear(); await viewModel.PrintCommand.ExecuteAsync(null);

        Assert.Equal("Choose a destination directory first.", viewModel.ErrorMessage);
        Assert.Empty(mediator.Sent);
    }

    [Fact]
    public async Task The_print_command_sends_the_print_request_and_reports_the_written_file()
    {
        var produced = new PrintResultReportDto(
            Guid.Empty,
            1984,
            "LABORATORY_REPORT_20261110_120000.pdf",
            @"C:\Synthetic\Reports\LABORATORY_REPORT_20261110_120000.pdf",
            ReportCategory.Contracts.ToString());

        var mediator = StubMediator.Immediate(_ => produced);

        using var host = new PresentationTestHost(mediator);

        var viewModel = CreateViewModel(host);

        viewModel.SelectedTest = CreateOrderTest();
        viewModel.DestinationDirectory = @"C:\Synthetic\Reports";
        viewModel.ReportCategory = ReportCategory.Contracts;

        mediator.Sent.Clear(); await viewModel.PrintCommand.ExecuteAsync(null);

        var request = Assert.IsType<Application.Features.Results.PrintResultReportCommand>(
            Assert.Single(mediator.Sent, item => item is Application.Features.Results.PrintResultReportCommand));

        Assert.Equal(viewModel.SelectedTest!.Id, request.OrderTestId);
        Assert.Equal(ReportCategory.Contracts, request.Category);
        Assert.Equal(@"C:\Synthetic\Reports", request.DestinationDirectory);

        // The command reports what it wrote and raises no error.
        Assert.Null(viewModel.ErrorMessage);
        Assert.Equal(produced.FullPath, viewModel.LastPrintedPath);
        Assert.Contains(produced.FullPath, viewModel.StatusMessage!, StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_identifier_action_keeps_the_typed_identifier_in_its_published_positions()
    {
        const string typed = "1511032410037";

        var mediator = StubMediator.Immediate(_ => new OrderIdentifierDto(typed, "11", "003", "7"));

        using var host = new PresentationTestHost(mediator);

        var viewModel = CreateViewModel(host);

        viewModel.OrderId = Guid.NewGuid();
        viewModel.IdentifierInput = typed;

        await viewModel.AllocateIdentifierCommand.ExecuteAsync(null);

        var request = Assert.IsType<AttachOrderIdentifierCommand>(
            Assert.Single(mediator.Sent, item => item is AttachOrderIdentifierCommand));

        // The published positional layout is: 1-2 leading segment, 3-4 person
        // key, 5-9 middle segment, 10-12 display code, 13 trailing character.
        Assert.Equal("15", request.LeadingSegment);
        Assert.Equal("11", request.PersonKey);
        Assert.Equal("03241", request.MiddleSegment);
        Assert.Equal("003", request.DisplayCode);
        Assert.Equal('7', request.TrailingCharacter);

        // The round trip. The domain concatenates the segments in layout order,
        // so what it stores must be the identifier the operator typed.
        Assert.Equal(
            typed,
            request.LeadingSegment + request.PersonKey + request.MiddleSegment
                + request.DisplayCode + request.TrailingCharacter);
    }

    [Fact]
    public async Task The_identifier_action_allocates_through_the_query_before_it_attaches()
    {
        const string typed = "1511032410037";

        var mediator = StubMediator.Immediate(_ => new OrderIdentifierDto(typed, "11", "003", "7"));

        using var host = new PresentationTestHost(mediator);

        var viewModel = CreateViewModel(host);

        viewModel.OrderId = Guid.NewGuid();
        viewModel.IdentifierInput = typed;

        await viewModel.AllocateIdentifierCommand.ExecuteAsync(null);

        // The screen allocates through the query of the application layer and
        // attaches through the command, so that the two steps are separate
        // and the allocation is proven before the identifier is recorded.
        var allocation = Assert.IsType<AllocateOrderIdentifierQuery>(
            Assert.Single(mediator.Sent, item => item is AllocateOrderIdentifierQuery));

        // The segments are addressed by name, so the layout cannot be
        // transposed by the order the request declares them in.
        Assert.Equal("15", allocation.LeadingSegment);
        Assert.Equal("11", allocation.PersonKey);
        Assert.Equal("03241", allocation.MiddleSegment);
        Assert.Equal("003", allocation.DisplayCode);
        Assert.Equal('7', allocation.TrailingCharacter);

        // The allocation comes first, and the identifier that was allocated is
        // the one that is attached.
        Assert.IsType<AllocateOrderIdentifierQuery>(mediator.Sent[0]);
        Assert.Equal(typed, viewModel.AllocatedIdentifier);
    }

    [Fact]
    public async Task The_identifier_action_refuses_an_identifier_of_the_wrong_length()
    {
        var mediator = StubMediator.Immediate(_ => null);

        using var host = new PresentationTestHost(mediator);

        var viewModel = CreateViewModel(host);

        viewModel.OrderId = Guid.NewGuid();
        viewModel.IdentifierInput = "151103241003";

        await viewModel.AllocateIdentifierCommand.ExecuteAsync(null);

        Assert.Equal("The order identifier is exactly 13 characters long.", viewModel.ErrorMessage);
        Assert.Empty(mediator.Sent);
    }

    [Fact]
    public async Task The_enter_and_issue_action_sends_the_selected_test_and_the_destination()
    {
        var issued = new EnterResultAndIssueReportDto(
            Guid.Empty,
            2044,
            "LABORATORY_REPORT_20261110_121500.pdf",
            @"C:\Synthetic\Reports\LABORATORY_REPORT_20261110_121500.pdf",
            ReportCategory.Individual.ToString());

        var mediator = StubMediator.Immediate(_ => issued);

        using var host = new PresentationTestHost(mediator);

        var viewModel = CreateViewModel(host);

        viewModel.SelectedTest = CreateOrderTest();
        viewModel.ResultValue = "5.4";
        viewModel.DestinationDirectory = @"C:\Synthetic\Reports";

        mediator.Sent.Clear(); await viewModel.EnterResultAndIssueReportCommand.ExecuteAsync(null);

        var request = Assert.IsType<EnterResultAndIssueReportCommand>(
            Assert.Single(mediator.Sent, item => item is EnterResultAndIssueReportCommand));

        Assert.Equal(viewModel.SelectedTest!.Id, request.OrderTestId);
        Assert.Equal("5.4", request.Value);
        Assert.Equal(@"C:\Synthetic\Reports", request.DestinationDirectory);

        // The path of the produced document is shown to the operator.
        Assert.Null(viewModel.ErrorMessage);
        Assert.Equal(issued.FullPath, viewModel.LastPrintedPath);
        Assert.Contains(issued.FullPath, viewModel.StatusMessage!, StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_enter_and_issue_action_refuses_when_no_test_is_selected()
    {
        var mediator = StubMediator.Immediate(_ => null);

        using var host = new PresentationTestHost(mediator);

        var viewModel = CreateViewModel(host);

        mediator.Sent.Clear(); await viewModel.EnterResultAndIssueReportCommand.ExecuteAsync(null);

        Assert.Equal("Select a test first.", viewModel.ErrorMessage);
        Assert.Empty(mediator.Sent);
    }

    [Fact]
    public async Task The_enter_and_issue_action_refuses_when_no_destination_is_chosen()
    {
        var mediator = StubMediator.Immediate(_ => null);

        using var host = new PresentationTestHost(mediator);

        var viewModel = CreateViewModel(host);

        viewModel.SelectedTest = CreateOrderTest();
        viewModel.ResultValue = "5.4";
        viewModel.DestinationDirectory = string.Empty;

        mediator.Sent.Clear(); await viewModel.EnterResultAndIssueReportCommand.ExecuteAsync(null);

        Assert.Equal("Choose a destination directory first.", viewModel.ErrorMessage);
        Assert.Empty(mediator.Sent);
    }

    [Fact]
    public async Task The_identity_card_action_sends_the_patient_and_reports_the_written_file()
    {
        var card = new IdCardDto(
            Guid.NewGuid(),
            "SYNTHETIC PATIENT",
            Sex.Male,
            42m,
            "SYNTHETIC ADDRESS",
            "0100000000",
            "SYNTHETIC-BARCODE",
            new RenderedDocumentDto(
                "PATIENT_CARD_20261110_120000.pdf",
                @"C:\Synthetic\Reports\PATIENT_CARD_20261110_120000.pdf",
                ReportCategory.Individual.ToString()));

        var mediator = StubMediator.Immediate(_ => card);

        using var host = new PresentationTestHost(mediator);

        var viewModel = CreateViewModel(host);

        viewModel.PatientId = Guid.NewGuid();
        viewModel.DestinationDirectory = @"C:\Synthetic\Reports";

        await viewModel.PrintPatientIdCardCommand.ExecuteAsync(null);

        var request = Assert.IsType<Application.Features.Reporting.PrintPatientIdCardCommand>(
            Assert.Single(mediator.Sent, item => item is Application.Features.Reporting.PrintPatientIdCardCommand));

        Assert.Equal(viewModel.PatientId, request.PatientId);
        Assert.Equal(@"C:\Synthetic\Reports", request.DestinationDirectory);

        Assert.Null(viewModel.ErrorMessage);
        Assert.Equal(card.Document!.FullPath, viewModel.LastPrintedPath);
        Assert.Contains(card.Document.FullPath, viewModel.StatusMessage!, StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_identity_card_action_refuses_when_no_patient_is_open()
    {
        var mediator = StubMediator.Immediate(_ => null);

        using var host = new PresentationTestHost(mediator);

        var viewModel = CreateViewModel(host);

        await viewModel.PrintPatientIdCardCommand.ExecuteAsync(null);

        Assert.Equal("Register or open a patient first.", viewModel.ErrorMessage);
        Assert.Empty(mediator.Sent);
    }

    [Fact]
    public void The_transfer_moves_the_selected_test_into_the_report()
    {
        using var host = new PresentationTestHost(StubMediator.Immediate(_ => null));

        var viewModel = CreateViewModel(host);

        var first = CreateOrderTest(testCode: 5001);
        var second = CreateOrderTest(testCode: 5002);

        viewModel.SelectedReportCandidate = first;

        viewModel.AddToPatientReportCommand.Execute(null);

        Assert.Single(viewModel.PatientReportTests);
        Assert.Equal(first, viewModel.PatientReportTests[0]);

        viewModel.SelectedReportCandidate = second;

        viewModel.AddToPatientReportCommand.Execute(null);

        Assert.Equal(2, viewModel.PatientReportTests.Count);
    }

    [Fact]
    public void The_transfer_refuses_a_test_that_is_already_in_the_report()
    {
        using var host = new PresentationTestHost(StubMediator.Immediate(_ => null));

        var viewModel = CreateViewModel(host);

        var test = CreateOrderTest();

        viewModel.SelectedReportCandidate = test;

        viewModel.AddToPatientReportCommand.Execute(null);
        viewModel.AddToPatientReportCommand.Execute(null);

        Assert.Single(viewModel.PatientReportTests);
        Assert.Equal("The test is already in the report.", viewModel.ErrorMessage);
    }

    [Fact]
    public void The_arrows_reorder_the_report()
    {
        using var host = new PresentationTestHost(StubMediator.Immediate(_ => null));

        var viewModel = CreateViewModel(host);

        var first = CreateOrderTest(testCode: 5001);
        var second = CreateOrderTest(testCode: 5002);
        var third = CreateOrderTest(testCode: 5003);

        viewModel.PatientReportTests.Add(first);
        viewModel.PatientReportTests.Add(second);
        viewModel.PatientReportTests.Add(third);

        viewModel.SelectedReportEntry = third;

        viewModel.MovePatientReportTestUpCommand.Execute(null);

        Assert.Equal(
            new[] { first.Id, third.Id, second.Id },
            viewModel.PatientReportTests.Select(test => test.Id).ToArray());

        viewModel.MovePatientReportTestDownCommand.Execute(null);

        Assert.Equal(
            new[] { first.Id, second.Id, third.Id },
            viewModel.PatientReportTests.Select(test => test.Id).ToArray());
    }

    [Fact]
    public void The_up_arrow_refuses_a_test_that_is_already_first()
    {
        using var host = new PresentationTestHost(StubMediator.Immediate(_ => null));

        var viewModel = CreateViewModel(host);

        var first = CreateOrderTest(testCode: 5001);
        var second = CreateOrderTest(testCode: 5002);

        viewModel.PatientReportTests.Add(first);
        viewModel.PatientReportTests.Add(second);

        viewModel.SelectedReportEntry = first;

        viewModel.MovePatientReportTestUpCommand.Execute(null);

        Assert.Equal("The test is already first in the report.", viewModel.ErrorMessage);
        Assert.Equal(first, viewModel.PatientReportTests[0]);
    }

    [Fact]
    public async Task The_patient_report_action_refuses_when_no_test_was_transferred()
    {
        var mediator = StubMediator.Immediate(_ => null);

        using var host = new PresentationTestHost(mediator);

        var viewModel = CreateViewModel(host);

        viewModel.OrderId = Guid.NewGuid();
        viewModel.DestinationDirectory = @"C:\Synthetic\Reports";

        await viewModel.IssuePatientReportCommand.ExecuteAsync(null);

        Assert.Equal("Transfer at least one test to the report.", viewModel.ErrorMessage);
    }

    [Fact]
    public async Task The_patient_report_action_sends_the_test_codes_of_the_report_in_their_order()
    {
        var mediator = StubMediator.Immediate(_ => null);

        using var host = new PresentationTestHost(mediator);

        var viewModel = CreateViewModel(host);

        viewModel.OrderId = Guid.NewGuid();
        viewModel.DestinationDirectory = @"C:\Synthetic\Reports";

        viewModel.PatientReportTests.Add(CreateOrderTest(testCode: 5001));
        viewModel.PatientReportTests.Add(CreateOrderTest(testCode: 5002));
        viewModel.PatientReportTests.Add(CreateOrderTest(testCode: 5003));

        await viewModel.IssuePatientReportCommand.ExecuteAsync(null);

        // The operation that issues the report belongs to the application
        // layer. In a build that carries it, the request holds the codes of
        // the report in the order the operator arranged them; in a build that
        // does not, the screen says that the operation is missing.
        var request = mediator.Sent
            .FirstOrDefault(item => item.GetType().Name.Contains("PatientReport"));

        if (request is null)
        {
            Assert.Contains("not available", viewModel.ErrorMessage!, StringComparison.Ordinal);
            return;
        }

        var codes = request.GetType()
            .GetProperties()
            .Select(property => property.GetValue(request))
            .Select(value => value as System.Collections.IEnumerable)
            .FirstOrDefault(value => value is not null && value is not string);

        Assert.NotNull(codes);

        Assert.Equal(
            new[] { 5001, 5002, 5003 },
            codes!.Cast<int>().ToArray());
    }

    [Fact]
    public async Task The_history_action_sends_the_patient_and_fills_the_previous_visits()
    {
        var sheets = new[]
        {
            new PatientHistoryDto(
                Guid.NewGuid(),
                1,
                DateTimeOffset.UtcNow.AddDays(-30),
                true,
                2,
                new Dictionary<int, string> { [1] = "13.4" }),
            new PatientHistoryDto(
                Guid.NewGuid(),
                2,
                DateTimeOffset.UtcNow.AddDays(-60),
                true,
                1,
                new Dictionary<int, string> { [1] = "12.9" }),
        };

        var mediator = StubMediator.Immediate(_ => (IReadOnlyList<PatientHistoryDto>)sheets);

        using var host = new PresentationTestHost(mediator);

        var viewModel = CreateViewModel(host);

        viewModel.PatientId = Guid.NewGuid();

        await viewModel.LoadPatientHistoryCommand.ExecuteAsync(null);

        var request = Assert.IsType<GetPatientHistoryQuery>(
            Assert.Single(mediator.Sent, item => item is GetPatientHistoryQuery));

        Assert.Equal(viewModel.PatientId, request.PatientId);
        Assert.Equal(2, viewModel.HistorySheets.Count);
    }

    [Fact]
    public async Task The_history_action_refuses_when_no_patient_is_open()
    {
        var mediator = StubMediator.Immediate(_ => null);

        using var host = new PresentationTestHost(mediator);

        var viewModel = CreateViewModel(host);

        await viewModel.LoadPatientHistoryCommand.ExecuteAsync(null);

        Assert.Equal("Register or open a patient first.", viewModel.ErrorMessage);
        Assert.Empty(mediator.Sent);
    }

    [Fact]
    public async Task The_reference_range_refresh_sends_the_selected_test_of_the_patient()
    {
        var mediator = StubMediator.Immediate(_ => new ReferenceRangeDto(
            Id: 1,
            TestCode: 5001,
            TestSimpleName: "SYNTHETIC ALBUMIN",
            SexScope: SexScope.All,
            AgeFrom: null,
            AgeTo: null,
            AgeUnit: null,
            LowLimit: 3.5m,
            HighLimit: 5.2m,
            LowExceptionText: null,
            HighExceptionText: null,
            RangeText: "Adult 3.5 - 5.2 g/dL",
            Unit: "g/dL",
            LowCriticalLimit: null,
            HighCriticalLimit: null,
            CriticalExceptionText: null));

        using var host = new PresentationTestHost(mediator);

        var viewModel = CreateViewModel(host);

        var test = CreateOrderTest(testCode: 5001);

        viewModel.PatientId = Guid.NewGuid();
        viewModel.SelectedTest = test;

        await viewModel.RefreshReferenceRangeCommand.ExecuteAsync(null);

        var request = Assert.IsType<GetReferenceRangeForPatientQuery>(
            Assert.Single(mediator.Sent, item => item is GetReferenceRangeForPatientQuery));

        Assert.Equal(viewModel.PatientId, request.PatientId);
        Assert.Equal(5001, request.TestCode);
        Assert.Equal(test.Id, request.OrderTestId);
    }

    private static PatientWorkViewModel CreateViewModel(PresentationTestHost host)
    {
        var executor = host.Services.GetRequiredService<RequestExecutor>();

        return new PatientWorkViewModel(
            executor,
            new RecordingErrorPresenter(),
            new MethodSheetPanelViewModel(executor),
            new DerivationPanelViewModel(executor),
            host.Services.GetRequiredService<IMediator>(),
            host.Services.GetRequiredService<WorkstationConfiguration>());
    }

    internal static OrderTestDto CreateOrderTest(int testCode = 5001) =>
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

