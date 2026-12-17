using MediatR;
using RefLab.Application.Abstractions;
using RefLab.Application.Common;

namespace RefLab.Application.Features.Reporting;

/// <summary>
/// Returns the printers installed on this workstation.
/// </summary>
/// <remarks>
/// The settings screen offers the installed printers, so that the laboratory
/// binds a role to a printer that exists rather than to a name it types.
/// </remarks>
public sealed record GetInstalledPrintersQuery : IRequest<IReadOnlyList<string>>;

/// <summary>
/// Handles the installed-printer listing.
/// </summary>
public sealed class GetInstalledPrintersHandler : IRequestHandler<GetInstalledPrintersQuery, IReadOnlyList<string>>
{
    private readonly IPrintService _printService;

    /// <summary>Initialises a new handler.</summary>
    public GetInstalledPrintersHandler(IPrintService printService)
    {
        _printService = printService;
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<string>> Handle(
        GetInstalledPrintersQuery request,
        CancellationToken cancellationToken) =>
        Task.FromResult(_printService.InstalledPrinters());
}
