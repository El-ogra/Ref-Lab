using RefLab.Domain.Enums;
using RefLab.Domain.Exceptions;

namespace RefLab.Domain.Configuration;

/// <summary>
/// The printer roles the laboratory binds its report output to.
/// </summary>
/// <remarks>
/// Legacy evidence: six printer roles are established — the report printer, an
/// alternate report printer, the barcode printer, the ZARF printer, the
/// work-sheet printer and the identity-card printer. The first four exist in
/// both legacy versions; the last two were added in version 2.
/// </remarks>
public enum PrinterRole
{
    /// <summary>The printer that receives laboratory reports.</summary>
    Report = 1,

    /// <summary>The alternate printer that receives laboratory reports.</summary>
    ReportAlternate = 2,

    /// <summary>The printer that receives barcode labels.</summary>
    Barcode = 3,

    /// <summary>The ZARF printer.</summary>
    Zarf = 4,

    /// <summary>The printer that receives work sheets.</summary>
    WorkSheet = 5,

    /// <summary>The printer that receives identity cards.</summary>
    IdentityCard = 6,
}

/// <summary>
/// The paper size applied to every printed report.
/// </summary>
/// <remarks>
/// Legacy evidence: <c>SETTING.ini [setup] papersize</c> carries the value
/// <c>A4</c>; the vendor guide documents both A4 and A5.
/// </remarks>
public enum PaperSize
{
    /// <summary>ISO A4.</summary>
    A4 = 1,

    /// <summary>ISO A5.</summary>
    A5 = 2,
}

/// <summary>
/// The laboratory-wide configuration: the paper size, the report margins, the
/// header and footer texts, the printer bindings and the accounting defaults.
/// </summary>
/// <remarks>
/// <para>
/// Legacy evidence: the configuration is spread across <c>SETTING.ini</c>
/// (paper size, report sequence origin, barcode auto-create,
/// work-sheet printing, history display mode and the two global header texts),
/// <c>Data\*.ini</c> (the per-profile margins, header and footer texts, the
/// twenty colour keys and the background colour) and <c>IDCARD.INI</c> (the
/// connection receipt).
/// </para>
/// <para>
/// Ref Lab models the settings that carry business meaning as a domain
/// aggregate, so that the presentation layer has a single source for them and
/// Phase 4 has a single table to persist.
/// </para>
/// </remarks>
public sealed class LaboratorySettings
{
    private Dictionary<PrinterRole, string> _printers = new();

    private LaboratorySettings()
    {
    }

    /// <summary>
    /// The identity of the settings record. The laboratory settings are a
    /// singleton, so the identifier is always one.
    /// </summary>
    public int Id { get; private set; }

    /// <summary>The paper size applied to every printed report.</summary>
    public PaperSize PaperSize { get; private set; } = PaperSize.A4;

    /// <summary>The origin of the report sequence numbers.</summary>
    public int ReportSequenceStart { get; private set; } = 1984;

    /// <summary>Whether a barcode is created automatically for every order.</summary>
    public bool IsBarcodeAutoCreated { get; private set; } = true;

    /// <summary>Whether work sheets are printed automatically.</summary>
    public bool IsWorkSheetPrinted { get; private set; } = true;

    /// <summary>The medical-history display mode.</summary>
    /// <remarks>
    /// <para>
    /// The mode is the laboratory's own switch for the history of a patient:
    /// the mode that shows the previous result of a repeated analyte, and any
    /// other mode, which switches it off.
    /// </para>
    /// <para>
    /// The legacy setting <c>SETTING.ini [setup] historytype</c> carried the
    /// same switch, and its meaning was never established. The product
    /// therefore defines it: the default mode shows the history, because the
    /// reference system prints the previous result of a repeated test
    /// automatically, and any other mode switches it off.
    /// </para>
    /// </remarks>
    public int HistoryDisplayMode { get; private set; }

    /// <summary>The history display mode that shows the previous result.</summary>
    public const int HistoryDisplayModeEnabled = 0;

    /// <summary>
    /// Whether the previous result of a repeated analyte is shown on the
    /// printed report.
    /// </summary>
    public bool IsPreviousResultDisplayed => HistoryDisplayMode == HistoryDisplayModeEnabled;

    /// <summary>The name the laboratory prints on its own documents.</summary>
    /// <remarks>
    /// <para>
    /// The identity of the laboratory is its own: the reference system printed a
    /// product identity on every document, and every laboratory that installs the
    /// product must print its own name instead.
    /// </para>
    /// </remarks>
    public string? LaboratoryName { get; private set; }

    /// <summary>The strapline printed under the laboratory's name.</summary>
    public string? LaboratoryStrapline { get; private set; }

    /// <summary>The Arabic name of the laboratory.</summary>
    public string? LaboratoryNameArabic { get; private set; }

    /// <summary>The contact line of the laboratory, printed on the documents.</summary>
    public string? LaboratoryContact { get; private set; }

    /// <summary>The colour of the header band of the printed documents.</summary>
    public string? HeaderColour { get; private set; }

    /// <summary>The colour of the footer band of the printed documents.</summary>
    public string? FooterColour { get; private set; }

    /// <summary>How an abnormal result is marked on the printed report.</summary>
    /// <remarks>
    /// <para>
    /// The reference system offered the marker as a letter, as a word or as a
    /// symbol set, and the choice was the laboratory's. The product defines the
    /// three modes; the setting chooses between them.
    /// </para>
    /// </remarks>
    public int FlagRenderingMode { get; private set; }

    /// <summary>The mode that prints the abnormality as a word.</summary>
    public const int FlagRenderingWord = 0;

    /// <summary>The mode that prints the abnormality as a letter.</summary>
    public const int FlagRenderingLetter = 1;

    /// <summary>The mode that prints the abnormality as a symbol.</summary>
    public const int FlagRenderingSymbol = 2;

    /// <summary>The first global report header text.</summary>
    public string? GlobalHeaderText { get; private set; }

    /// <summary>The second global report header text.</summary>
    public string? GlobalHeaderSecondaryText { get; private set; }

    /// <summary>
    /// The footer text printed at the foot of every laboratory report.
    /// </summary>
    /// <remarks>
    /// The report footer is a document element of its own. It was previously
    /// written into <see cref="ConnectionReceiptFooter"/>, which is the footer
    /// of the connection receipt — a different document — so configuring the
    /// report silently destroyed the receipt footer. The two are now separate
    /// settings.
    /// </remarks>
    public string? ReportFooterText { get; private set; }

    /// <summary>
    /// The signature the laboratory prints at the foot of every report.
    /// </summary>
    /// <remarks>
    /// The reference system prints three fixed lines — the doctor's signature,
    /// the doctor's name and a line of thanks — at the foot of the clinical
    /// report. The laboratory that prints them is the one that owns them, so
    /// Ref Lab makes them settings rather than fixed text.
    /// </remarks>
    public string? DoctorSignature { get; private set; }

    /// <summary>The doctor's name, as printed at the foot of every report.</summary>
    public string? DoctorName { get; private set; }

    /// <summary>The line of thanks printed at the foot of every report.</summary>
    public string? ThanksText { get; private set; }

    /// <summary>The path of the laboratory logo printed on a document.</summary>
    public string? LabLogoPath { get; private set; }

    /// <summary>The path of the report heading logo printed on a document.</summary>
    public string? ReportLogoPath { get; private set; }

    /// <summary>The width, in pixels, the laboratory logo is printed at.</summary>
    public int? LogoWidthPx { get; private set; }

    /// <summary>The height, in pixels, the laboratory logo is printed at.</summary>
    public int? LogoHeightPx { get; private set; }

    /// <summary>Which results a printed report carries.</summary>
    public ReportHeadingMode HeadingMode { get; private set; }

    /// <summary>
    /// The layout text that accompanies the report body.
    /// </summary>
    /// <remarks>
    /// The layout text is the text that describes the report layout itself. It
    /// was previously written into <see cref="GlobalHeaderText"/>, which is the
    /// laboratory identity printed above the report titles, so that configuring
    /// the layout silently destroyed the identity header. The two are now
    /// separate settings.
    /// </remarks>
    public string? LayoutText { get; private set; }

    /// <summary>The left report margin.</summary>
    public decimal LeftMargin { get; private set; }

    /// <summary>The right report margin.</summary>
    public decimal RightMargin { get; private set; }

    /// <summary>The top report margin.</summary>
    public decimal TopMargin { get; private set; }

    /// <summary>The bottom report margin.</summary>
    public decimal BottomMargin { get; private set; }

    /// <summary>The report background colour, as a hexadecimal value.</summary>
    public string? BackgroundColour { get; private set; }

    /// <summary>The default account type applied to new orders.</summary>
    public string? DefaultAccountType { get; private set; }

    /// <summary>
    /// The attribute of an antibiotic that the culture report prints.
    /// </summary>
    /// <remarks>
    /// The reference system lets the laboratory choose which attribute of the
    /// antibiotic the report of the culture carries: the susceptibility, the
    /// reference name or the commercial name.
    /// </remarks>
    public Microbiology.AntibioticDisplayMode AntibioticDisplayMode { get; private set; } =
        Microbiology.AntibioticDisplayMode.Susceptibility;

    /// <summary>
    /// The template the printed documents of the laboratory follow.
    /// </summary>
    /// <remarks>
    /// The template is the name of one of the templates the product knows. A
    /// name the product does not know falls back to the general layout.
    /// </remarks>
    public string? ReportTemplateName { get; private set; }

    /// <summary>
    /// Whether a result may be printed before its account is settled.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The reference system can refuse to print a result whose account is not
    /// yet settled. Ref Lab implements the gate as a setting that is
    /// <em>off</em> by default, because a gate enabled by mistake stops the
    /// laboratory printing.
    /// </para>
    /// </remarks>
    public bool IsSettlementRequiredForPrinting { get; private set; }

    /// <summary>The header text of the connection receipt.</summary>
    public string? ConnectionReceiptHeader { get; private set; }

    /// <summary>The footer text of the connection receipt.</summary>
    public string? ConnectionReceiptFooter { get; private set; }

    /// <summary>The printers bound to each role.</summary>
    /// <remarks>
    /// The map is replaced — never mutated in place — whenever a printer is
    /// bound or unbound, so that the persistence layer can detect the change
    /// by comparing the stored value with the current one.
    /// </remarks>
    public IReadOnlyDictionary<PrinterRole, string> Printers
    {
        get => _printers;
        private set => _printers = value is null
            ? new Dictionary<PrinterRole, string>()
            : new Dictionary<PrinterRole, string>(value);
    }

    /// <summary>The identifier of the singleton settings record.</summary>
    public const int SingletonId = 1;

    /// <summary>
    /// The margin, in centimetres, that a fresh installation prints with.
    /// </summary>
    public const decimal DefaultMargin = 2m;

    /// <summary>
    /// The currency an installation falls back to when it has not chosen one.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The reference catalogue is priced in Egyptian pounds, and an
    /// installation that carries that catalogue without configuring a currency
    /// of its own has to keep the currency its existing orders are in. The
    /// fallback is therefore that currency, and it is only a fallback: the
    /// currency of the laboratory is a setting the laboratory chooses.
    /// </para>
    /// </remarks>
    public const string FallbackCurrencyCode = "EGP";

    /// <summary>
    /// The currency the laboratory bills in.
    /// </summary>
    /// <remarks>
    /// <para>
    /// It is a setting of the laboratory and not of the product. A new order
    /// takes the currency of this setting, and the operator can still change
    /// the currency of an individual order.
    /// </para>
    /// </remarks>
    public string DefaultCurrencyCode { get; private set; } = FallbackCurrencyCode;

    /// <summary>Creates the laboratory settings.</summary>
    /// <exception cref="InvalidPatientOrderException">A margin is negative.</exception>
    /// <remarks>
    /// The margins of a fresh installation are two centimetres on every side,
    /// which is the margin the printed documents of the product have always
    /// carried. The margin is therefore a value the laboratory sees and can
    /// change, rather than a value the paper engine is given behind its back.
    /// </remarks>
    public static LaboratorySettings Create()
    {
        var settings = new LaboratorySettings { Id = SingletonId };

        settings.SetMargins(DefaultMargin, DefaultMargin, DefaultMargin, DefaultMargin);

        return settings;
    }

    /// <summary>Sets the paper size.</summary>
    public void SetPaperSize(PaperSize paperSize) => PaperSize = paperSize;

    /// <summary>Sets the origin of the report sequence numbers.</summary>
    public void SetReportSequenceStart(int start)
    {
        if (start <= 0)
        {
            throw new InvalidPatientOrderException("The report sequence origin must be a positive integer.");
        }

        ReportSequenceStart = start;
    }

    /// <summary>Sets whether a barcode is created automatically for every order.</summary>
    public void SetBarcodeAutoCreated(bool isBarcodeAutoCreated) => IsBarcodeAutoCreated = isBarcodeAutoCreated;

    /// <summary>Sets whether work sheets are printed automatically.</summary>
    public void SetWorkSheetPrinted(bool isWorkSheetPrinted) => IsWorkSheetPrinted = isWorkSheetPrinted;

    /// <summary>Sets the medical-history display mode.</summary>
    public void SetHistoryDisplayMode(int mode) => HistoryDisplayMode = mode;

    /// <summary>Sets the two global report header texts.</summary>
    public void SetGlobalHeaderTexts(string? header, string? secondaryHeader)
    {
        GlobalHeaderText = Normalize(header);
        GlobalHeaderSecondaryText = Normalize(secondaryHeader);
    }

    /// <summary>Sets the footer text printed at the foot of every laboratory report.</summary>
    public void SetReportFooterText(string? reportFooterText) =>
        ReportFooterText = Normalize(reportFooterText);

    /// <summary>Sets the identity the laboratory prints on its documents.</summary>
    /// <param name="name">The name of the laboratory.</param>
    /// <param name="strapline">The strapline under the name.</param>
    /// <param name="nameArabic">The Arabic name of the laboratory.</param>
    /// <param name="contact">The contact line.</param>
    public void SetLaboratoryIdentity(
        string? name,
        string? strapline,
        string? nameArabic,
        string? contact)
    {
        LaboratoryName = Normalize(name);
        LaboratoryStrapline = Normalize(strapline);
        LaboratoryNameArabic = Normalize(nameArabic);
        LaboratoryContact = Normalize(contact);
    }

    /// <summary>Sets the colour of the header band of the printed documents.</summary>
    public void SetHeaderColour(string? colour) => HeaderColour = Normalize(colour);

    /// <summary>Sets the colour of the footer band of the printed documents.</summary>
    public void SetFooterColour(string? colour) => FooterColour = Normalize(colour);

    /// <summary>Sets how an abnormal result is marked on the printed report.</summary>
    /// <param name="mode">The rendering mode.</param>
    public void SetFlagRenderingMode(int mode)
    {
        if (mode < FlagRenderingWord || mode > FlagRenderingSymbol)
        {
            throw new InvalidPatientOrderException("The flag rendering mode is not one the product knows.");
        }

        FlagRenderingMode = mode;
    }

    /// <summary>Sets the layout text that accompanies the report body.</summary>
    public void SetLayoutText(string? layoutText) =>
        LayoutText = Normalize(layoutText);

    /// <summary>Sets the signature, the doctor's name and the line of thanks.</summary>
    /// <exception cref="InvalidPatientOrderException">
    /// A logo dimension is not positive.
    /// </exception>
    public void SetBranding(
        string? doctorSignature,
        string? doctorName,
        string? thanksText,
        string? labLogoPath,
        string? reportLogoPath,
        int? logoWidthPx,
        int? logoHeightPx,
        ReportHeadingMode? headingMode)
    {
        if (logoWidthPx is <= 0)
        {
            throw new InvalidPatientOrderException("The logo width must be a positive number of pixels.");
        }

        if (logoHeightPx is <= 0)
        {
            throw new InvalidPatientOrderException("The logo height must be a positive number of pixels.");
        }

        DoctorSignature = Normalize(doctorSignature);
        DoctorName = Normalize(doctorName);
        ThanksText = Normalize(thanksText);
        LabLogoPath = Normalize(labLogoPath);
        ReportLogoPath = Normalize(reportLogoPath);
        LogoWidthPx = logoWidthPx;
        LogoHeightPx = logoHeightPx;

        if (headingMode.HasValue)
        {
            HeadingMode = headingMode.Value;
        }
    }

    /// <summary>Sets the report margins.</summary>
    /// <exception cref="InvalidPatientOrderException">A margin is negative.</exception>
    public void SetMargins(decimal left, decimal right, decimal top, decimal bottom)
    {
        if (left < 0m || right < 0m || top < 0m || bottom < 0m)
        {
            throw new InvalidPatientOrderException("A report margin cannot be negative.");
        }

        LeftMargin = left;
        RightMargin = right;
        TopMargin = top;
        BottomMargin = bottom;
    }

    /// <summary>Sets the report background colour.</summary>
    public void SetBackgroundColour(string? colour) => BackgroundColour = Normalize(colour);

    /// <summary>Sets the default account type applied to new orders.</summary>
    public void SetDefaultAccountType(string? accountType) => DefaultAccountType = Normalize(accountType);

    /// <summary>
    /// Sets whether a result may be printed before its account is settled.
    /// </summary>
    public void SetSettlementRequiredForPrinting(bool isRequired) =>
        IsSettlementRequiredForPrinting = isRequired;

    /// <summary>
    /// Sets the attribute of an antibiotic that the culture report prints.
    /// </summary>
    /// <exception cref="InvalidPatientOrderException">
    /// The mode is not one the product knows.
    /// </exception>
    public void SetAntibioticDisplayMode(Microbiology.AntibioticDisplayMode mode)
    {
        Microbiology.AntibioticDisplayRule.EnsureKnown(mode);

        AntibioticDisplayMode = mode;
    }

    /// <summary>
    /// Sets the template the printed documents follow.
    /// </summary>
    public void SetReportTemplateName(string? reportTemplateName) =>
        ReportTemplateName = string.IsNullOrWhiteSpace(reportTemplateName)
            ? null
            : reportTemplateName.Trim();

    /// <summary>
    /// Sets the currency the laboratory bills in.
    /// </summary>
    /// <param name="currencyCode">The currency code, three letters.</param>
    /// <exception cref="InvalidPatientOrderException">
    /// The currency code is empty or is not three letters.
    /// </exception>
    public void SetDefaultCurrencyCode(string currencyCode)
    {
        if (string.IsNullOrWhiteSpace(currencyCode))
        {
            throw new InvalidPatientOrderException("The currency of the laboratory is required.");
        }

        var code = currencyCode.Trim().ToUpperInvariant();

        if (code.Length != 3 || !code.All(char.IsLetter))
        {
            throw new InvalidPatientOrderException("The currency of the laboratory must be three letters.");
        }

        DefaultCurrencyCode = code;
    }

    /// <summary>Sets the header and footer of the connection receipt.</summary>
    public void SetConnectionReceipt(string? header, string? footer)
    {
        ConnectionReceiptHeader = Normalize(header);
        ConnectionReceiptFooter = Normalize(footer);
    }

    /// <summary>Binds a printer to a role.</summary>
    public void BindPrinter(PrinterRole role, string printerName)
    {
        if (string.IsNullOrWhiteSpace(printerName))
        {
            throw new InvalidPatientOrderException("A printer name cannot be empty.");
        }

        var printers = new Dictionary<PrinterRole, string>(_printers)
        {
            [role] = printerName.Trim(),
        };

        _printers = printers;
    }

    /// <summary>Removes the printer bound to a role.</summary>
    public void UnbindPrinter(PrinterRole role)
    {
        if (!_printers.ContainsKey(role))
        {
            return;
        }

        var printers = new Dictionary<PrinterRole, string>(_printers);

        printers.Remove(role);

        _printers = printers;
    }

    /// <summary>Returns the printer bound to a role, when one is bound.</summary>
    public string? GetPrinter(PrinterRole role) =>
        _printers.TryGetValue(role, out var printer) ? printer : null;

    private static string? Normalize(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
