using RefLab.Domain.Patients;

namespace RefLab.Integration.Tests.Integration;

/// <summary>
/// The capabilities of the persistence provider the tests run against.
/// </summary>
/// <remarks>
/// <para>
/// The Linux build agent runs the suite against the in-memory SQLite
/// database, and the owner runs it against SQL Server. The two providers do
/// not express the same thing: SQLite has no native date-and-time type with
/// an offset, and the Entity Framework Core provider for SQLite therefore
/// refuses to translate <b>any</b> expression on a
/// <see cref="DateTimeOffset"/> — a comparison, an ordering or a member
/// access alike.
/// </para>
/// <para>
/// The operations that select a period filter their rows that way, because
/// the period is the property of the laboratory's calendar and belongs in the
/// query. A test that exercises such an operation therefore asks this class
/// whether the provider it runs against can express the comparison, and
/// reports the limitation instead of failing on it.
/// </para>
/// </remarks>
public static class ProviderCapabilities
{
    /// <summary>
    /// Whether the provider can express a comparison on a
    /// <see cref="DateTimeOffset"/>.
    /// </summary>
    /// <param name="host">The host the tests run against.</param>
    /// <returns>
    /// <see langword="true"/> when the provider translates the comparison,
    /// and <see langword="false"/> when it does not.
    /// </returns>
    public static bool SupportsDateTimeOffsetComparisons(IntegrationTestHost host)
    {
        ArgumentNullException.ThrowIfNull(host);

        try
        {
            _ = host.Context.Set<PatientOrder>()
                .Where(order => order.RequestDate >= DateTimeOffset.UnixEpoch)
                .ToArray();

            return true;
        }
        catch (InvalidOperationException)
        {
            // The expression could not be translated.
            return false;
        }
        catch (NotSupportedException)
        {
            // The provider does not support the type in that position.
            return false;
        }
    }
}
