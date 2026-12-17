using RefLab.Application.Abstractions;

namespace RefLab.Application.Security;

/// <summary>
/// The print service of an installation that has no printer of its own.
/// </summary>
/// <remarks>
/// The service writes nothing and prints nothing: it reports that the
/// document was produced and left where it was written. The Windows
/// implementation of the presentation layer replaces it in a real
/// installation.
/// </remarks>
public sealed class FileOnlyPrintService : IPrintService
{
    /// <inheritdoc />
    public IReadOnlyList<string> InstalledPrinters() => Array.Empty<string>();

    /// <inheritdoc />
    public PrintOutcome Print(string filePath, string? printerName) =>
        new(
            false,
            printerName,
            string.IsNullOrWhiteSpace(printerName)
                ? $"The document was written to {filePath}. No printer is bound for this document."
                : $"The document was written to {filePath}. The printer '{printerName}' was not reached.");
}
