namespace RefLab.Domain.Enums;

/// <summary>
/// Where a piece of clinical configuration came from.
/// </summary>
/// <remarks>
/// <para>
/// The catalogue of the reference laboratory is imported content. It is not
/// the catalogue of the laboratory that installs the product, and it is not
/// approved by that laboratory until somebody approves it. The origin says
/// which of the two a row is, so that no imported row is ever presented as
/// the laboratory's own approved configuration.
/// </para>
/// </remarks>
public enum CatalogueDataOrigin
{
    /// <summary>The laboratory configured the row itself.</summary>
    Configured = 1,

    /// <summary>The row was imported from the catalogue of the reference laboratory.</summary>
    Imported = 2,
}
