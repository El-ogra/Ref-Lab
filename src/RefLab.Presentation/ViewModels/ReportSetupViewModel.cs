using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using RefLab.Application.Features.Configuration;
using RefLab.Application.Features.Reporting;
using RefLab.Domain.Configuration;
using RefLab.Domain.Enums;
using RefLab.Presentation.Common;

namespace RefLab.Presentation.ViewModels;

/// <summary>
/// The view model of the report setup screen.
/// </summary>
/// <remarks>
/// The screen binds the six printer roles, the paper size, the report margins
/// and the global header and footer texts. It is the screen the reference
/// product reached through the report setup window.
/// </remarks>
public sealed partial class ReportSetupViewModel : ViewModelBase
{
    /// <summary>Initialises a new view model.</summary>
    public ReportSetupViewModel(RequestExecutor executor)
        : base(executor)
    {
    }

    /// <inheritdoc />
    public override string Title => "Report setup";

    /// <summary>The printer bindings.</summary>
    public ObservableCollection<PrinterBinding> Printers { get; } = new();

    /// <summary>
    /// The printers installed on this workstation.
    /// </summary>
    /// <remarks>
    /// The laboratory binds a role to a printer that exists, and the list is
    /// read from the workstation itself.
    /// </remarks>
    public ObservableCollection<string> InstalledPrinters { get; } = new();

    /// <summary>The printer roles.</summary>
    public IReadOnlyList<PrinterRole> PrinterRoles { get; } = Enum.GetValues<PrinterRole>();

    /// <summary>The paper sizes.</summary>
    public IReadOnlyList<PaperSize> PaperSizes { get; } = Enum.GetValues<PaperSize>();

    /// <summary>The role whose printer is being bound.</summary>
    [ObservableProperty]
    private PrinterRole _selectedRole = PrinterRole.Report;

    /// <summary>The name of the printer bound to the selected role.</summary>
    [ObservableProperty]
    private string? _printerName;

    /// <summary>The paper size applied to every printed report.</summary>
    [ObservableProperty]
    private PaperSize _paperSize = PaperSize.A4;

    /// <summary>The first global header text.</summary>
    [ObservableProperty]
    private string? _globalHeaderText;

    /// <summary>The second global header text.</summary>
    [ObservableProperty]
    private string? _globalHeaderSecondaryText;

    /// <summary>The footer text.</summary>
    [ObservableProperty]
    private string? _footerText;

    /// <summary>The left report margin.</summary>
    [ObservableProperty]
    private decimal _leftMargin;

    /// <summary>The right report margin.</summary>
    [ObservableProperty]
    private decimal _rightMargin;

    /// <summary>The top report margin.</summary>
    [ObservableProperty]
    private decimal _topMargin;

    /// <summary>The bottom report margin.</summary>
    [ObservableProperty]
    private decimal _bottomMargin;

    /// <summary>The background colour of the report.</summary>
    [ObservableProperty]
    private string? _backgroundColour;

    /// <summary>The layout text of the report.</summary>
    [ObservableProperty]
    private string? _layoutText;

    /// <summary>The signature printed at the foot of every report.</summary>
    [ObservableProperty]
    private string? _doctorSignature;

    /// <summary>The doctor's name printed at the foot of every report.</summary>
    [ObservableProperty]
    private string? _doctorName;

    /// <summary>The line of thanks printed at the foot of every report.</summary>
    [ObservableProperty]
    private string? _thanksText;

    /// <summary>The path of the laboratory logo.</summary>
    [ObservableProperty]
    private string? _labLogoPath;

    /// <summary>The path of the report heading logo.</summary>
    [ObservableProperty]
    private string? _reportLogoPath;

    /// <summary>The width, in pixels, the laboratory logo is printed at.</summary>
    [ObservableProperty]
    private int? _logoWidthPx;

    /// <summary>The height, in pixels, the laboratory logo is printed at.</summary>
    [ObservableProperty]
    private int? _logoHeightPx;

    /// <summary>Which results a printed report carries.</summary>
    [ObservableProperty]
    private ReportHeadingMode _headingMode = ReportHeadingMode.All;

    /// <summary>Reloads the settings.</summary>
    /// <remarks>
    /// The Application layer exposes no read-only settings query among the
    /// seventy use cases. The configure use case changes nothing when it is
    /// sent without an argument and returns the current settings, so it is
    /// used as the read path of this screen.
    /// </remarks>
    [RelayCommand]
    private async Task LoadAsync()
    {
        await RunAsync(async () =>
        {
            var settings = await _executor.SendAsync(new ConfigureLaboratorySettingsCommand());

            Apply(settings);
        }).ConfigureAwait(true);
    }

    /// <summary>
    /// Reads the printers installed on this workstation.
    /// </summary>
    [RelayCommand]
    private async Task LoadPrintersAsync()
    {
        await RunAsync(async () =>
        {
            var printers = await _executor.SendAsync(new GetInstalledPrintersQuery());

            InstalledPrinters.Clear();

            foreach (var printer in printers)
            {
                InstalledPrinters.Add(printer);
            }

            StatusMessage = UiText.Format("Msg.InstalledPrintersCountPrinterSInstalledWorkstation", InstalledPrinters.Count);
        }).ConfigureAwait(true);
    }

    /// <summary>Binds a printer to the selected role.</summary>
    [RelayCommand]
    private async Task BindPrinterAsync()
    {
        await RunAsync(async () =>
        {
            var settings = await _executor.SendAsync(new ConfigurePrintersCommand(SelectedRole, PrinterName));

            Apply(settings);

            StatusMessage = UiText.Format("Msg.SelectedRolePrinterBound", SelectedRole);
        }).ConfigureAwait(true);
    }

    /// <summary>Saves the paper size and the global header and footer texts.</summary>
    [RelayCommand]
    private async Task SaveHeaderFooterAsync()
    {
        await RunAsync(async () =>
        {
            var settings = await _executor.SendAsync(new ConfigureReportHeaderFooterCommand(
                PaperSize,
                GlobalHeaderText,
                GlobalHeaderSecondaryText,
                FooterText));

            Apply(settings);

            StatusMessage = UiText.Resolve("Msg.HeaderFooterSaved");
        }).ConfigureAwait(true);
    }

    /// <summary>Saves the margins, the background colour and the layout text.</summary>
    [RelayCommand]
    private async Task SaveLayoutAsync()
    {
        await RunAsync(async () =>
        {
            var settings = await _executor.SendAsync(new CustomiseReportLayoutCommand(
                LeftMargin,
                RightMargin,
                TopMargin,
                BottomMargin,
                BackgroundColour,
                LayoutText,
                DoctorSignature,
                DoctorName,
                ThanksText,
                LabLogoPath,
                ReportLogoPath,
                LogoWidthPx,
                LogoHeightPx,
                HeadingMode));

            Apply(settings);

            StatusMessage = UiText.Resolve("Msg.ReportLayoutSaved");
        }).ConfigureAwait(true);
    }

    private void Apply(LaboratorySettingsDto settings)
    {
        PaperSize = settings.PaperSize;
        GlobalHeaderText = settings.GlobalHeaderText;
        GlobalHeaderSecondaryText = settings.GlobalHeaderSecondaryText;
        // The report footer is its own setting. Reading the connection-receipt
        // footer into it would show one document's footer on another.
        FooterText = settings.ReportFooterText;
        LeftMargin = settings.LeftMargin;
        RightMargin = settings.RightMargin;
        TopMargin = settings.TopMargin;
        BottomMargin = settings.BottomMargin;
        BackgroundColour = settings.BackgroundColour;
        DoctorSignature = settings.DoctorSignature;
        DoctorName = settings.DoctorName;
        ThanksText = settings.ThanksText;
        LabLogoPath = settings.LabLogoPath;
        ReportLogoPath = settings.ReportLogoPath;
        LogoWidthPx = settings.LogoWidthPx;
        LogoHeightPx = settings.LogoHeightPx;
        HeadingMode = settings.HeadingMode;

        Printers.Clear();

        foreach (var role in PrinterRoles)
        {
            settings.Printers.TryGetValue(role.ToString(), out var printer);

            Printers.Add(new PrinterBinding(role, printer));
        }
    }

    /// <summary>One printer binding.</summary>
    /// <param name="Role">The printer role.</param>
    /// <param name="PrinterName">The name of the bound printer.</param>
    public sealed record PrinterBinding(PrinterRole Role, string? PrinterName);
}
