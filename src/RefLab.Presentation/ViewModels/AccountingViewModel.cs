using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using RefLab.Application.Features.Billing;
using RefLab.Application.Features.Configuration;
using RefLab.Application.Features.Identity;
using RefLab.Application.Features.Reporting;
using RefLab.Application.Features.Results;
using RefLab.Infrastructure.Configuration;
using RefLab.Domain.Enums;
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
    public AccountingViewModel(RequestExecutor executor, WorkstationConfiguration? configuration = null)
        : base(executor)
    {
        // The folder the laboratory prints into is the folder the
        // workstation is configured with; the operator may change it.
        _destinationDirectory = configuration?.OutputFolder ?? string.Empty;
        // The work sheet is a tab of this workspace and not a screen of its
        // own, so its view model is built here rather than resolved from the
        // container.
        WorkSheet = new WorkSheetViewModel(executor, configuration);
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

    /// <summary>The two receipt variants offered by the cash desk.</summary>
    public IReadOnlyList<ReceiptVariant> ReceiptVariants { get; } =
        Enum.GetValues<ReceiptVariant>();

    /// <summary>The variant of the receipt the operator is about to print.</summary>
    [ObservableProperty]
    private ReceiptVariant _receiptVariant = ReceiptVariant.Itemised;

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
    /// The discount granted on the account, as a percentage.
    /// </summary>
    /// <remarks>
    /// The discount is the account-level figure the reference system reports
    /// in the stock take. The highest discount the operator may grant is the
    /// ceiling the laboratory sets for that operator, and the application
    /// layer refuses a discount above it.
    /// </remarks>
    [ObservableProperty]
    private decimal _discountPercent;

    /// <summary>The extra charge added to the account.</summary>
    [ObservableProperty]
    private decimal _extraChargeAmount;

    /// <summary>The comment recorded with the extra charge.</summary>
    [ObservableProperty]
    private string? _extraChargeComment;

    /// <summary>The payment the operator selected on the ledger.</summary>
    [ObservableProperty]
    private PaymentDto? _selectedPayment;

    /// <summary>The operator whose production the stock take covers.</summary>
    [ObservableProperty]
    private string? _stockTakeOperatorName;

    /// <summary>
    /// The internal password of the laboratory, as the operator types it.
    /// </summary>
    /// <remarks>
    /// The stock take is one of the windows the reference system protects with
    /// its internal password. The password is verified once per session.
    /// </remarks>
    [ObservableProperty]
    private string? _internalPassword;

    /// <summary>
    /// The currency the laboratory bills in.
    /// </summary>
    /// <remarks>
    /// It is the configured currency of the laboratory, read from its
    /// settings. The stock take is reported in it, and the account of every
    /// order is held in it.
    /// </remarks>
    [ObservableProperty]
    private string _currencyCode = LabCurrency.Code;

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

            // The currency is the configured currency of the laboratory, so
            // that the stock take and the accounts agree with the settings
            // and not with a constant of the product.
            var settings = await _executor.SendAsync(new GetLaboratorySettingsQuery());

            CurrencyCode = settings.DefaultCurrencyCode;
        }).ConfigureAwait(true);
    }

    /// <summary>
    /// Grants a discount on the account of the order.
    /// </summary>
    [RelayCommand]
    private async Task SetDiscountAsync()
    {
        if (OrderId is null)
        {
            ErrorMessage = UiText.Resolve("Msg.OrderRequired");
            return;
        }

        await RunAsync(async () =>
        {
            var amounts = await _executor.SendAsync(new SetOrderDiscountCommand(
                OrderId.Value,
                DiscountPercent));

            StatusMessage =
                UiText.Format("Msg.DiscountGrantedOrderWorthAmountsAmountDueAmountsCurrencyCode", amounts.AmountDue, amounts.CurrencyCode);
        }).ConfigureAwait(true);
    }

    /// <summary>
    /// Adds an extra charge to the account of the order.
    /// </summary>
    [RelayCommand]
    private async Task AddExtraChargeAsync()
    {
        if (OrderId is null)
        {
            ErrorMessage = UiText.Resolve("Msg.OrderRequired");
            return;
        }

        if (ExtraChargeAmount <= 0m)
        {
            ErrorMessage = UiText.Resolve("Msg.ExtraChargeGreaterZero");
            return;
        }

        await RunAsync(async () =>
        {
            var amounts = await _executor.SendAsync(new AddAdditiveChargeCommand(
                OrderId.Value,
                ExtraChargeAmount,
                ExtraChargeComment));

            StatusMessage =
                UiText.Format("Msg.ExtraChargeAddedOrderWorthAmountsAmountDueAmountsCurrencyCode", amounts.AmountDue, amounts.CurrencyCode);
        }).ConfigureAwait(true);
    }

    /// <summary>
    /// Amends the payment the operator selected on the ledger.
    /// </summary>
    [RelayCommand]
    private async Task AmendPaymentAsync()
    {
        if (SelectedPayment is null)
        {
            ErrorMessage = UiText.Resolve("Msg.SelectPayment");
            return;
        }

        await RunAsync(async () =>
        {
            await _executor.SendAsync(new AmendPaymentCommand(
                SelectedPayment.Id,
                Amount,
                Comment));

            await LoadAsync().ConfigureAwait(true);

            StatusMessage = UiText.Resolve("Msg.PaymentAmended");
        }).ConfigureAwait(true);
    }

    /// <summary>
    /// Deletes the payment the operator selected on the ledger.
    /// </summary>
    [RelayCommand]
    private async Task DeletePaymentAsync()
    {
        if (SelectedPayment is null)
        {
            ErrorMessage = UiText.Resolve("Msg.SelectPayment");
            return;
        }

        await RunAsync(async () =>
        {
            await _executor.SendAsync(new DeletePaymentCommand(SelectedPayment.Id));

            await LoadAsync().ConfigureAwait(true);

            StatusMessage = UiText.Resolve("Msg.PaymentDeleted");
        }).ConfigureAwait(true);
    }

    /// <summary>
    /// Verifies the internal password of the laboratory.
    /// </summary>
    [RelayCommand]
    private async Task VerifyInternalAccessAsync()
    {
        await RunAsync(async () =>
        {
            await _executor.SendAsync(new VerifyInternalAccessCommand(InternalPassword ?? string.Empty));

            StatusMessage = UiText.Resolve("Msg.InternalAccessVerified");
        }).ConfigureAwait(true);
    }

    /// <summary>
    /// Runs the stock take of the production of one operator.
    /// </summary>
    [RelayCommand]
    private async Task RunStockTakeByOperatorAsync()
    {
        if (string.IsNullOrWhiteSpace(StockTakeOperatorName))
        {
            ErrorMessage = UiText.Resolve("Msg.OperatorRequired");
            return;
        }

        await RunAsync(async () =>
        {
            var from = new DateTimeOffset(DateOnly.FromDateTime(StockTakeFrom.Date), TimeOnly.MinValue, TimeSpan.Zero);
            var to = new DateTimeOffset(DateOnly.FromDateTime(StockTakeTo.Date), TimeOnly.MaxValue, TimeSpan.Zero);

            StockTake = await _executor.SendAsync(new RunStockTakeByOperatorQuery(
                from,
                to,
                StockTakeOperatorName.Trim()));

            StatusMessage = UiText.Format("Msg.StockTakeOrderCountOrderSScope", StockTake.OrderCount);
        }).ConfigureAwait(true);
    }

    /// <summary>
    /// Runs the stock take of the samples referred to another laboratory.
    /// </summary>
    [RelayCommand]
    private async Task RunSentOutStockTakeAsync()
    {
        await RunAsync(async () =>
        {
            var from = new DateTimeOffset(DateOnly.FromDateTime(StockTakeFrom.Date), TimeOnly.MinValue, TimeSpan.Zero);
            var to = new DateTimeOffset(DateOnly.FromDateTime(StockTakeTo.Date), TimeOnly.MaxValue, TimeSpan.Zero);

            StockTake = await _executor.SendAsync(new RunStockTakeForSentOutSamplesQuery(from, to));

            StatusMessage = UiText.Format("Msg.StockTakeSendOutCountSentOutSampleSPeriod", StockTake.SendOutCount);
        }).ConfigureAwait(true);
    }

    /// <summary>Records a payment.</summary>
    [RelayCommand]
    private async Task RecordPaymentAsync()
    {
        if (OrderId is null)
        {
            ErrorMessage = UiText.Resolve("Msg.OrderRequired");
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

            StatusMessage = UiText.Resolve("Msg.PaymentRecorded");
        }).ConfigureAwait(true);
    }

    /// <summary>Computes the commission of a referring party.</summary>
    [RelayCommand]
    private async Task ComputeCommissionAsync()
    {
        var orderIds = ParseCommissionOrderIds(CommissionOrderIdsInput);

        if (orderIds.Count == 0)
        {
            ErrorMessage = UiText.Resolve("Msg.EnterLeastOneOrderIdentifier");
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

            StatusMessage = UiText.Format("Msg.CommissionCommissionCommissionAmountCommissionCurrencyCode", Commission.CommissionAmount, Commission.CurrencyCode);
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

            StockTake = await _executor.SendAsync(new RunPeriodStockTakeQuery(from, to));

            StatusMessage = UiText.Format("Msg.StockTakeOrderCountOrderSPeriod", StockTake.OrderCount);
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
                CurrencyCode: null,
                ReferringPartyCode: StockTakeReferringPartyCode,
                TreatingPhysicianCode: StockTakeTreatingPhysicianCode));

            StatusMessage = UiText.Format("Msg.StockTakeOrderCountOrderSScope", StockTake.OrderCount);
        }).ConfigureAwait(true);
    }

    /// <summary>Sets the default account type of the laboratory.</summary>
    [RelayCommand]
    private async Task SetDefaultAccountTypeAsync()
    {
        if (string.IsNullOrWhiteSpace(DefaultAccountType))
        {
            ErrorMessage = UiText.Resolve("Msg.DefaultAccountTypeRequired");
            return;
        }

        await RunAsync(async () =>
        {
            // The account type is sent from its own field. The comment of
            // the payment is a different thing and is never sent here.
            await _executor.SendAsync(new SetDefaultAccountTypeCommand(DefaultAccountType.Trim()));

            StatusMessage = UiText.Resolve("Msg.DefaultAccountTypeSaved");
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
            ErrorMessage = UiText.Resolve("Msg.OrderRequired");
            return;
        }

        if (string.IsNullOrWhiteSpace(DestinationDirectory))
        {
            ErrorMessage = UiText.Resolve("Msg.ChooseDestinationDirectory");
            return;
        }

        await RunAsync(async () =>
        {
            var invoice = await _executor.SendAsync(new PrintPatientInvoiceCommand(
                OrderId.Value,
                DestinationDirectory,
                ReceiptVariant));

            Invoice = invoice;
            LastInvoicePath = invoice.Document?.FullPath;

            StatusMessage = LastInvoicePath is null
                ? UiText.Format("Msg.InvoiceProducedAmountDueCurrencyCode", invoice.AmountDue, invoice.CurrencyCode)
                : UiText.Format(
                    "Msg.InvoiceWrittenToPathAmountDueCurrencyCode",
                    LastInvoicePath,
                    invoice.AmountDue,
                    invoice.CurrencyCode);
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
            ErrorMessage = UiText.Resolve("Msg.ReportTitleRequired");
            return;
        }

        var columnNames = ParseColumnNames(EmptyReportColumnNames);

        if (columnNames.Count == 0)
        {
            ErrorMessage = UiText.Resolve("Msg.LeastOneColumnNameRequired");
            return;
        }

        if (string.IsNullOrWhiteSpace(DestinationDirectory))
        {
            ErrorMessage = UiText.Resolve("Msg.ChooseDestinationDirectory");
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
                ? UiText.Resolve("Msg.EmptyReportProduced")
                : UiText.Format("Msg.EmptyReportWrittenToPath", LastEmptyReportPath);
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
