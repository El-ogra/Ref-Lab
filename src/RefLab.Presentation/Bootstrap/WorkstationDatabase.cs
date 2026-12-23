namespace RefLab.Presentation.Bootstrap;

/// <summary>
/// The laboratory database the workstation is attached to.
/// </summary>
/// <remarks>
/// <para>
/// The status strip of the laboratory names the database the work is going
/// into, so that the operator always sees which laboratory the workstation
/// is attached to. The name is read from the connection string, and it is
/// shown even when the database cannot be reached: the operator has to be
/// able to tell a wrong configuration from a wrong result.
/// </para>
/// </remarks>
public sealed class WorkstationDatabase
{
    /// <summary>Initialises a new instance.</summary>
    /// <param name="name">The name of the laboratory database.</param>
    /// <param name="server">The server the laboratory database is held on.</param>
    public WorkstationDatabase(string name, string server)
    {
        Name = name;
        Server = server;
    }

    /// <summary>The name of the laboratory database.</summary>
    public string Name { get; }

    /// <summary>The server the laboratory database is held on.</summary>
    public string Server { get; }
}
