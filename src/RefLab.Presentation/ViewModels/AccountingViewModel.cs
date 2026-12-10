using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using RefLab.Application.Features.Billing;
using RefLab.Application.Features.Reporting;
using RefLab.Application.Features.Results;
using RefLab.Presentation.Common;

namespace RefLab.Presentation.ViewModels;

/// <summary>
/// The view model of the accounting and cash desk screen.
/// </summary>
/// <remarks>
/// <para>
/// The screen settles the account of a patient order, shows the payments and
/// the referring-party commission, and runs the stock-take for a period. It
/// also produces the two documents of the cash desk: the invoice of the
/// order whose account is settled, and the blank laboratory report form.
/// </para>
/// <para>
/// The work sheet is a second tab of the screen rather than a screen of its
/// own, because it is a document the bench prints from the same desk.
/// </para>
/// </remarks>
public sealed partial class AccountingViewModel : ViewModelBase
{
    /// <summary>Initialises a new view model.</summary>
    public AccountingViewModel(RequestExecutor executor)
        : base(executor)
    {
        // The work sheet is a tab of this workspace and not a screen of its
        // own, so its view model is built here rather than resolved from the
        // container.
        WorkSheet = new WorkSheetViewModel(executor);
    }

    /// <inheritdoc />
    public override string Title => "Accounting";

    /// <summary>The work-sheet surface of the workspace.</summary>
    public WorkSheetViewModel WorkSheet { get; }

    /// <summary>The destination directory of the produced documents.</summary>
    [ObservableProperty]
    private string _destinationDirectory = string.Empty;

    /// <summary>The invoice of the order whose account was settled last.</summary>
    [ObservableProperty]
    private InvoiceDto? _invoice;

    /// <summary>The file the last invoice was written to.</summary>
    [ObservableProperty]
    private string? _lastInvoicePath;

    /// <summary>The file the last empty report was written to.</summary>
    [ObservableProperty]
    private string? _lastEmptyReportPath;

    /// <summary>The title of the empty report, as the operator types it.</summary>
    [ObservableProperty]
    private string _emptyReportTitle = "LABORATORY REPORT";

    /// <summary>
    /// The column headings of the empty report, as the operator types them.
    /// </summary>
    /// <remarks>
    /// The application command takes the headings of the columns. The surface
    /// collects them in one field, separated by commas, because the report is
    /// a blank form and the headings are the ones the laboratory writes on
    /// it.
    /// </remarks>
    [ObservableProperty]
    private string _emptyReportColumnNames = "Test Name, Result, Unit, Normal Range";

    /// <summary>The payments.</summary>
    public ObservableCollection<PaymentDto> Payments { get; } = new();

    /// <summary>The referring parties.</summary>
    public ObservableCollection<ReferringPartyDto> ReferringParties { get; } = new();

    /// <summary>The last stock-take.</summary>
    [ObservableProperty]
    private StockTakeDto? _stockTake;

    /// <summary>The last commission.</summary>
    [ObservableProperty]
    private CommissionDto? _commission;

    /// <summary>The order whose account is settled.</summary>
    [ObservableProperty]
    private Guid? _orderId;

    /// <summary>The amount settled.</summary>
    [ObservableProperty]
    private decimal _amount;

    /// <summary>The payment type.</summary>
    [ObservableProperty]
    private int _paymentType;

    /// <summary>The code of the referring party of the payment.</summary>
    [ObservableProperty]
    private string? _referringPartyCode;

    /// <summary>The code of the treating physician of the payment.</summary>
    [ObservableProperty]
    private string? _treatingPhysicianCode;

    /// <summary>The simple name of the test the payment refers to.</summary>
    [ObservableProperty]
    private string? _testSimpleName;

    /// <summary>The comment of the payment.</summary>
    [ObservableProperty]
    private string? _comment;

    /// <summary>
    /// The default account type of the laboratory.
    /// </summary>
    /// <remarks>
    /// The setting has its own field. It used to be sent from the comment of
    /// the payment, which made the setting unwritable in practice: the
    /// operator cleared the comment and the setting followed it.
    /// </remarks>
    [ObservableProperty]
    private string? _defaultAccountType;

    /// <summary>
    /// The orders the commission is computed over, as the operator types them.
    /// </summary>
    /// <remarks>
    /// The application command takes the identifiers of the orders. The
    /// screen collects them in one field, separated by commas, because the
    /// orders of a period are not listed on this screen.
    /// </remarks>
    [ObservableProperty]
    private string? _commissionOrderIdsInput;

    /// <summary>The start of the stock-take period.</summary>
    [ObservableProperty]
    private DateTime _stockTakeFrom = DateTime.Today.AddMonths(-1);

    /// <summary>The end of the stock-take period.</summary>
    [ObservableProperty]
    private DateTime _stockTakeTo = DateTime.Today;

    /// <summary>The referring party the stock-take is scoped to.</summary>
    [ObservableProperty]
    private string? _stockTakeReferringPartyCode;

    /// <summary>The treating physician the stock-take is scoped to.</summary>
    [ObservableProperty]
    private string? _stockTakeTreatingPhysicianCode;

    /// <summary>The referring party the commission is computed for.</summary>
    [ObservableProperty]
    private int _commissionReferringPartyId;

    /// <summary>The orders the commission is computed over.</summary>
    public ObservableCollection<Guid> CommissionOrderIds { get; } = new();

    /// <summary>Reloads the payments and the referring parties.</summary>
    [RelayCommand]
    private async Task LoadAsync()
    {
        await RunAsync(async () =>
        {
            var payments = await _executor.SendAsync(new GetPaymentsQuery());

            Payments.Clear();

            foreach (var payment in payments)
            {
                Payments.Add(payment);
            }

            var parties = await _executor.SendAsync(new GetReferringPartiesQuery());

            ReferringParties.Clear();

            foreach (var party in parties)
            {
                ReferringParties.Add(party);
            }
        }).ConfigureAwait(true);
    }

    /// <summary>Records a payment.</summary>
    [RelayCommand]
    private async Task RecordPaymentAsync()
    {
        if (OrderId is null)
        {
            ErrorMessage = "An order is required.";
            return;
        }

        await RunAsync(async () =>
        {
            await _executor.SendAsync(new RecordPaymentCommand(
                OrderId.Value,
                Amount,
                PaymentType,
                ReferringPartyCode,
                TestSimpleName,
                TreatingPhysicianCode,
                Comment));

            await LoadAsync().ConfigureAwait(true);

            StatusMessage = "The payment was recorded.";
        }).ConfigureAwait(true);
    }

    /// <summary>Computes the commission of a referring party.</summary>
    [RelayCommand]
    private async Task ComputeCommissionAsync()
    {
        var orderIds = ParseCommissionOrderIds(CommissionOrderIdsInput);

        if (orderIds.Count == 0)
        {
            ErrorMessage = "Enter at least one order identifier.";
            return;
        }

        CommissionOrderIds.Clear();

        foreach (var orderId in orderIds)
        {
            CommissionOrderIds.Add(orderId);
        }

        await RunAsync(async () =>
        {
            Commission = await _executor.SendAsync(new ComputeCommissionQuery(
                CommissionReferringPartyId,
                CommissionOrderIds.ToArray()));

            StatusMessage = $"Commission: {Commission.CommissionAmount} {Commission.CurrencyCode}.";
        }).ConfigureAwait(true);
    }

    /// <summary>Runs the stock-take for a period.</summary>
    [RelayCommand]
    private async Task RunStockTakeAsync()
    {
        await RunAsync(async () =>
        {
            var from = new DateTimeOffset(DateOnly.FromDateTime(StockTakeFrom.Date), TimeOnly.MinValue, TimeSpan.Zero);
            var to = new DateTimeOffset(DateOnly.FromDateTime(StockTakeTo.Date), TimeOnly.MaxValue, TimeSpan.Zero);

            StockTake = await _executor.SendAsync(new RunPeriodStockTakeQuery(from, to, LabCurrency.Code));

            StatusMessage = $"{StockTake.OrderCount} order(s) in the period.";
        }).ConfigureAwait(true);
    }

    /// <summary>Runs the stock-take for a physician or a referring party.</summary>
    [RelayCommand]
    private async Task RunScopedStockTakeAsync()
    {
        await RunAsync(async () =>
        {
            var from = new DateTimeOffset(DateOnly.FromDateTime(StockTakeFrom.Date), TimeOnly.MinValue, TimeSpan.Zero);
            var to = new DateTimeOffset(DateOnly.FromDateTime(StockTakeTo.Date), TimeOnly.MaxValue, TimeSpan.Zero);

            StockTake = await _executor.SendAsync(new RunStockTakeByPhysicianOrPartyQuery(
                from,
                to,
                LabCurrency.Code,
                StockTakeReferringPartyCode,
                StockTakeTreatingPhysicianCode));

            StatusMessage = $"{StockTake.OrderCount} order(s) in the scope.";
        }).ConfigureAwait(true);
    }

    /// <summary>Sets the default account type of the laboratory.</summary>
    [RelayCommand]
    private async Task SetDefaultAccountTypeAsync()
    {
        if (string.IsNullOrWhiteSpace(DefaultAccountType))
        {
            ErrorMessage = "The default account type is required.";
            return;
        }

        await RunAsync(async () =>
        {
            // The account type is sent from its own field. The comment of
            // the payment is a different thing and is never sent here.
            await _executor.SendAsync(new SetDefaultAccountTypeCommand(DefaultAccountType.Trim()));

            StatusMessage = "The default account type was saved.";
        }).ConfigureAwait(true);
    }

    /// <summary>Prints the invoice of the order whose account is settled.</summary>
    /// <remarks>
    /// The invoice belongs to the patient's account: it shows the priced
    /// tests of the order, the total and the discounted total, and it is
    /// produced at the cash desk like every other document of the laboratory.
    /// </remarks>
    [RelayCommand]
    private async Task PrintInvoiceAsync()
    {
        if (OrderId is null)
        {
            ErrorMessage = "An order is required.";
            return;
        }

        if (string.IsNullOrWhiteSpace(DestinationDirectory))
        {
            ErrorMessage = "Choose a destination directory first.";
            return;
        }

        await RunAsync(async () =>
        {
            var invoice = await _executor.SendAsync(new PrintPatientInvoiceCommand(
                OrderId.Value,
                DestinationDirectory));

            Invoice = invoice;
            LastInvoicePath = invoice.Document?.FullPath;

            StatusMessage = LastInvoicePath is null
                ? $"The invoice was produced. Amount due: {invoice.AmountDue} {invoice.CurrencyCode}."
                : $"The invoice was written to {LastInvoicePath}. " +
                  $"Amount due: {invoice.AmountDue} {invoice.CurrencyCode}.";
        }).ConfigureAwait(true);
    }

    /// <summary>Produces the empty report of the laboratory.</summary>
    /// <remarks>
    /// The empty report is the blank laboratory report form: the headings the
    /// laboratory writes on it, and nothing else. It is produced at the cash
    /// desk beside the invoice.
    /// </remarks>
    [RelayCommand]
    private async Task ProduceEmptyReportAsync()
    {
        if (string.IsNullOrWhiteSpace(EmptyReportTitle))
        {
            ErrorMessage = "A report title is required.";
            return;
        }

        var columnNames = ParseColumnNames(EmptyReportColumnNames);

        if (columnNames.Count == 0)
        {
            ErrorMessage = "At least one column name is required.";
            return;
        }

        if (string.IsNullOrWhiteSpace(DestinationDirectory))
        {
            ErrorMessage = "Choose a destination directory first.";
            return;
        }

        await RunAsync(async () =>
        {
            var report = await _executor.SendAsync(new ProduceEmptyReportCommand(
                EmptyReportTitle.Trim(),
                columnNames,
                DestinationDirectory));

            LastEmptyReportPath = report.Document?.FullPath;

            StatusMessage = LastEmptyReportPath is null
                ? "The empty report was produced."
                : $"The empty report was written to {LastEmptyReportPath}.";
        }).ConfigureAwait(true);
    }

    /// <summary>
    /// Reads the order identifiers the operator typed for the commission.
    /// </summary>
    /// <param name="input">The identifiers, separated by commas.</param>
    private static IReadOnlyList<Guid> ParseCommissionOrderIds(string? input)
    {
        if (string.IsNullOrWhiteSpace(input))
        {
            return Array.Empty<Guid>();
        }

        var orderIds = new List<Guid>();

        foreach (var part in input.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (Guid.TryParse(part, out var orderId))
            {
                orderIds.Add(orderId);
            }
        }

        return orderIds;
    }

    /// <summary>
    /// Reads the column headings the operator typed for the empty report.
    /// </summary>
    /// <param name="input">The headings, separated by commas.</param>
    private static IReadOnlyList<string> ParseColumnNames(string? input)
    {
        if (string.IsNullOrWhiteSpace(input))
        {
            return Array.Empty<string>();
        }

        return input
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .ToArray();
    }
}
