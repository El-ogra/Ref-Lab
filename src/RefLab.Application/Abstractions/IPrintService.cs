namespace RefLab.Application.Abstractions;

/// <summary>
/// The outcome of a print operation.
/// </summary>
/// <param name="Printed">Whether the document was sent to the printer.</param>
/// <param name="PrinterName">The printer the document was sent to, when one was bound.</param>
/// <param name="Message">
/// The message the operator is shown. The file is written whether the document
/// was printed or not, so the message never withholds where the document is.
/// </param>
public sealed record PrintOutcome(bool Printed, string? PrinterName, string Message);

/// <summary>
/// Sends a produced document to a printer.
/// </summary>
/// <remarks>
/// <para>
/// The laboratory designates a printer for each document role — the report,
/// the alternate report, the barcode, the receipt, the work sheet and the
/// identity card — and the document is sent to the printer of its role.
/// </para>
/// <para>
/// The file is written before the document is printed, and it is kept: the
/// exported file is the audit artefact of the print, and it is the fallback
/// when no printer is bound or when the printer is absent.
/// </para>
/// </remarks>
public interface IPrintService
{
    /// <summary>
    /// The names of the printers installed on this workstation.
    /// </summary>
    /// <returns>
    /// The installed printers, or an empty list when the workstation has no
    /// print spooler or no printer at all.
    /// </returns>
    IReadOnlyList<string> InstalledPrinters();

    /// <summary>
    /// Sends a produced document to a printer.
    /// </summary>
    /// <param name="filePath">The file to print.</param>
    /// <param name="printerName">
    /// The printer to print on. When it is absent, the document is not
    /// printed and the file is left where it was written.
    /// </param>
    /// <returns>The outcome of the operation.</returns>
    PrintOutcome Print(string filePath, string? printerName);
}
