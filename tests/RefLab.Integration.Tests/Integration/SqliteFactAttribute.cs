namespace RefLab.Integration.Tests.Integration;

/// <summary>
/// A fact that runs only against the harness of the build agent.
/// </summary>
/// <remarks>
/// <para>
/// Some questions are asked of the harness rather than of the laboratory: the
/// harness stores a decimal as text and has no scale to round to, so it can
/// be used to observe the harness and not to answer a question about the
/// laboratory's database. Such a fact is marked with this attribute, so that
/// it is reported as skipped against SQL Server, where the answer is the one
/// that counts, and runs against the harness where the observation belongs.
/// </para>
/// </remarks>
public sealed class SqliteFactAttribute : FactAttribute
{
    /// <summary>The reason the fact is skipped when SQL Server is configured.</summary>
    public const string Reason =
        "The observation is made against the SQLite harness of the build agent, because the provider " +
        "has no decimal type and no scale to round to. Against SQL Server the answer is established by " +
        "the commands in the rounding evidence note.";

    /// <summary>Initialises a new attribute.</summary>
    public SqliteFactAttribute()
    {
        if (IntegrationTestEnvironment.UsesSqlServer)
        {
            Skip = Reason;
        }
    }
}
