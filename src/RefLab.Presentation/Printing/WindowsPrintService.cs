using System.Diagnostics;
using System.IO;
using Microsoft.Win32;
using RefLab.Application.Abstractions;

namespace RefLab.Presentation.Printing;

/// <summary>
/// Sends a produced document to the printer the laboratory designated for it.
/// </summary>
/// <remarks>
/// <para>
/// The service uses the printing facilities of the operating system itself:
/// the product takes no new dependency for its printing. The printers
/// installed on the workstation are read from the print spooler's own
/// registry, which is the list the spooler itself keeps, and the document is
/// printed through the shell of the workstation, which is the way a PDF is
/// printed on Windows.
/// </para>
/// <para>
/// The file is written before the document is printed and it is kept
/// whatever the outcome: the exported file is the audit artefact of the print.
/// </para>
/// </remarks>
public sealed class WindowsPrintService : IPrintService
{
    /// <summary>
    /// The registry key the print spooler keeps the installed printers in.
    /// </summary>
    private const string PrintersKey = @"SYSTEM\CurrentControlSet\Control\Print\Printers";

    /// <inheritdoc />
    public IReadOnlyList<string> InstalledPrinters()
    {
        try
        {
            using var key = Registry.LocalMachine.OpenSubKey(PrintersKey);

            if (key is null)
            {
                return Array.Empty<string>();
            }

            return key.GetSubKeyNames()
                .Where(name => !string.IsNullOrWhiteSpace(name))
                .OrderBy(name => name, StringComparer.Ordinal)
                .ToArray();
        }
        catch (Exception)
        {
            // The workstation has no print spooler, or the registry refused
            // the request. The laboratory still produces its documents; it
            // simply has no printer to name.
            return Array.Empty<string>();
        }
    }

    /// <inheritdoc />
    public PrintOutcome Print(string filePath, string? printerName)
    {
        if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath))
        {
            return new PrintOutcome(false, printerName, "The document was not written, so it was not printed.");
        }

        if (string.IsNullOrWhiteSpace(printerName))
        {
            return new PrintOutcome(false, null, $"The document was written to {filePath}. No printer is bound for this document.");
        }

        var installed = InstalledPrinters();

        if (installed.Count > 0 &&
            !installed.Any(name => string.Equals(name, printerName, StringComparison.OrdinalIgnoreCase)))
        {
            return new PrintOutcome(
                false,
                printerName,
                $"The document was written to {filePath}. The printer '{printerName}' is not installed on this workstation.");
        }

        var outcome = Send(filePath, printerName);

        return new PrintOutcome(
            outcome,
            printerName,
            outcome
                ? $"The document was sent to '{printerName}'."
                : $"The document was written to {filePath}. The printer '{printerName}' could not be reached.");
    }

    /// <summary>
    /// Hands the file to the shell for printing.
    /// </summary>
    private static bool Send(string filePath, string printerName)
    {
        if (TrySend(filePath, "printto", printerName))
        {
            return true;
        }

        return TrySend(filePath, "print", null);
    }

    /// <summary>
    /// Hands the file to the shell for one printing verb.
    /// </summary>
    private static bool TrySend(string filePath, string verb, string? printerName)
    {
        try
        {
            var startInfo = new ProcessStartInfo
            {
                FileName = filePath,
                UseShellExecute = true,
                Verb = verb,
            };

            if (!string.IsNullOrWhiteSpace(printerName))
            {
                startInfo.ArgumentList.Add(printerName);
            }

            using var process = Process.Start(startInfo);

            return process is not null;
        }
        catch (Exception)
        {
            // The shell refused the verb, or no program is registered for it.
            return false;
        }
    }
}
