using System.Security.Cryptography;
using System.Text;

namespace RefLab.Infrastructure.Deployment.Server;

/// <summary>
/// The credential the laboratory administers the instance of SQL Server with.
/// </summary>
/// <remarks>
/// <para>
/// The credential is generated, shown to the operator once, and never written
/// anywhere: not to a file, not to a log, not to the report of the
/// installation, and not to the command line of a process. The type is a
/// class and not a record for one reason — the generated representation of a
/// record would put the password into every log that quotes the value, and
/// this one must never be quoted.
/// </para>
/// </remarks>
public sealed class SqlServerCredential
{
    /// <summary>Initialises a new credential.</summary>
    /// <param name="loginName">The name of the login.</param>
    /// <param name="password">The password of the login.</param>
    public SqlServerCredential(string loginName, string password)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(loginName);
        ArgumentException.ThrowIfNullOrWhiteSpace(password);

        LoginName = loginName;
        Password = password;
    }

    /// <summary>The name of the login.</summary>
    public string LoginName { get; }

    /// <summary>The password of the login.</summary>
    public string Password { get; }

    /// <summary>
    /// The representation of the credential, which never carries the password.
    /// </summary>
    /// <returns>The name of the login.</returns>
    public override string ToString() =>
        "the login " + LoginName + " (its password is never printed, never logged and never written to a file)";
}

/// <summary>
/// Generates the credential of the SQL administration login.
/// </summary>
public interface ISqlCredentialGenerator
{
    /// <summary>
    /// Generates a credential.
    /// </summary>
    /// <param name="loginName">The name of the login.</param>
    /// <returns>The credential.</returns>
    SqlServerCredential Generate(string loginName);
}

/// <summary>
/// Generates the credential of the SQL administration login with the
/// generator of the cryptography of the framework.
/// </summary>
/// <remarks>
/// <para>
/// The password is drawn from <see cref="RandomNumberGenerator"/>, which is
/// the cryptographically secure generator of the platform: it is seeded from
/// the entropy of the operating system and it is not a deterministic
/// sequence. A password built from <see cref="Random"/> would be guessable
/// from one sample, and a password of a laboratory is a credential that
/// reaches the data of the patients.
/// </para>
/// <para>
/// The password satisfies the password policy of the product as well as the
/// policy of the engine: it is longer than twelve characters and it carries
/// a letter and a digit.
/// </para>
/// </remarks>
public sealed class SqlServerCredentialGenerator : ISqlCredentialGenerator
{
    /// <summary>The number of random bytes the password is drawn from.</summary>
    public const int RandomBytes = 24;

    /// <inheritdoc />
    public SqlServerCredential Generate(string loginName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(loginName);

        var bytes = RandomNumberGenerator.GetBytes(RandomBytes);

        var password = Convert.ToBase64String(bytes)
            .Replace('+', '-')
            .Replace('/', '_')
            .TrimEnd('=');

        password = WithLetterAndDigit(password);

        return new SqlServerCredential(loginName, password);
    }

    /// <summary>
    /// Makes sure that the password carries a letter and a digit.
    /// </summary>
    /// <param name="password">The password that was drawn.</param>
    /// <returns>The password, with a letter and a digit.</returns>
    private static string WithLetterAndDigit(string password)
    {
        var builder = new StringBuilder(password);

        if (!builder.ToString().Any(char.IsLetter))
        {
            builder[0] = 'A';
        }

        if (!builder.ToString().Any(char.IsDigit))
        {
            builder[1] = '7';
        }

        return builder.ToString();
    }
}

/// <summary>
/// Shows the credential of the SQL administration login to the operator.
/// </summary>
/// <remarks>
/// The credential is shown exactly once. The seam is the only place where the
/// password of the login reaches the operator, and the role calls it once
/// and only when it has actually created the login.
/// </remarks>
public interface ISqlCredentialPresenter
{
    /// <summary>
    /// Shows the credential, once.
    /// </summary>
    /// <param name="credential">The credential.</param>
    void Present(SqlServerCredential credential);
}

/// <summary>
/// Shows the credential of the SQL administration login on the console.
/// </summary>
public sealed class ConsoleSqlCredentialPresenter : ISqlCredentialPresenter
{
    /// <inheritdoc />
    public void Present(SqlServerCredential credential)
    {
        ArgumentNullException.ThrowIfNull(credential);

        Console.WriteLine();
        Console.WriteLine("The SQL administration login of the laboratory server is ready.");
        Console.WriteLine("  login    : " + credential.LoginName);
        Console.WriteLine("  password : " + credential.Password);
        Console.WriteLine();
        Console.WriteLine(
            "This password is shown once and it is written nowhere: not to the installation log, "
            + "not to the installation record, and not to the connection profile. Write it down now.");
        Console.WriteLine(
            "SQL Server will require the administrator to change it at the first use of the login.");
        Console.WriteLine();
    }
}
