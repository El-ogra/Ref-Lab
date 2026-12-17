using RefLab.Application.Abstractions;
using RefLab.Domain.Configuration;

namespace RefLab.Application.Features.Reporting;

/// <summary>
/// Sends a produced document to the printer of its role.
/// </summary>
/// <remarks>
/// <para>
/// The document is written first and printed second, and the operator sees the
/// outcome either way. The printer of a role is the one the laboratory bound
/// to that role; a role that carries no printer leaves the document where it
/// was written.
/// </para>
/// <para>
/// The roles are bound to the documents as follows: the clinical report, the
/// consolidated report, the empty report, the history report and the price
/// list go to the <see cref="PrinterRole.Report"/> printer; the consolidated
/// report goes to the alternate report printer; the invoice goes to the
/// receipt printer; the identity card goes to the identity-card printer; and
/// the work sheets go to the work-sheet printer.
/// </para>
/// </remarks>
public static class DocumentPrinter
{
    /// <summary>
    /// Prints a produced document on the printer of its role.
    /// </summary>
    /// <param name="printService">The print service of the installation.</param>
    /// <param name="settings">The laboratory settings, when they exist.</param>
    /// <param name="role">The role of the document.</param>
    /// <param name="filePath">The file the document was written to.</param>
    /// <returns>The outcome of the print.</returns>
    public static PrintOutcome Print(
        IPrintService printService,
        LaboratorySettings? settings,
        PrinterRole role,
        string filePath)
    {
        ArgumentNullException.ThrowIfNull(printService);

        var printerName = settings?.GetPrinter(role);

        return printService.Print(filePath, printerName);
    }
}
