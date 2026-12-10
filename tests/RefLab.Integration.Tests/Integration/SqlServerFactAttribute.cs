namespace RefLab.Integration.Tests.Integration;

/// <summary>
/// A fact that runs only against the provider the laboratory installs.
/// </summary>
/// <remarks>
/// <para>
/// The integration suite runs against an in-memory SQLite database on the
/// build agent and against SQL Server when the laboratory's own instance is
/// configured. The two providers are not equivalent: SQLite compares no
/// <c>datetimeoffset</c> column and sums no <c>decimal</c> column, so a
/// handler that does either cannot be executed against the in-memory
/// database at all. The column of the laboratory's schema is
/// <c>datetimeoffset</c> and the money is <c>decimal(18,4)</c>, and both are
/// native to SQL Server.
/// </para>
/// <para>
/// A fact marked with this attribute is preserved in full and runs against
/// SQL Server. On the SQLite harness it is reported as skipped, with its
/// reason, rather than as a pass that asserted nothing.
/// </para>
/// </remarks>
public sealed class SqlServerFactAttribute : FactAttribute
{
    /// <summary>The reason the fact is skipped when no SQL Server is configured.</summary>
    public const string Reason =
        "The assertion needs a provider that compares a datetimeoffset column and sums a decimal column. " +
        "The SQLite harness of the build agent does neither; the fact runs against SQL Server.";

    /// <summary>Initialises a new attribute.</summary>
    public SqlServerFactAttribute()
    {
        if (!IntegrationTestEnvironment.UsesSqlServer)
        {
            Skip = Reason;
        }
    }
}
