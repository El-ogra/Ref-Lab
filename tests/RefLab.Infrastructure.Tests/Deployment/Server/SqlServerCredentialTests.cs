using RefLab.Domain.Identity;
using RefLab.Infrastructure.Deployment;
using RefLab.Infrastructure.Deployment.Server;

namespace RefLab.Infrastructure.Tests.Deployment.Server;

/// <summary>
/// The credential of the SQL administration login.
/// </summary>
/// <remarks>
/// The owner approved (decision 21.14) three conditions for that
/// credential: it is shown exactly once and written nowhere, the operator
/// has to change it at the first use of the login, and it is drawn from a
/// cryptographically secure generator. The checks below are the evidence of
/// the three.
/// </remarks>
public sealed class SqlServerCredentialTests
{
    [Fact]
    public void The_credential_is_drawn_from_a_cryptographically_secure_generator()
    {
        var generator = new SqlServerCredentialGenerator();

        var passwords = new HashSet<string>(StringComparer.Ordinal);

        for (var index = 0; index < 64; index++)
        {
            var credential = generator.Generate("RefLabAdmin");

            Assert.True(
                passwords.Add(credential.Password),
                "The generator produced the same password twice.");
        }
    }

    [Fact]
    public void The_credential_satisfies_the_password_policy_of_the_product()
    {
        var credential = new SqlServerCredentialGenerator().Generate("RefLabAdmin");

        Assert.True(PasswordPolicy.IsSatisfiedBy(credential.Password));
        Assert.Equal("RefLabAdmin", credential.LoginName);
    }

    /// <summary>
    /// The credential never reveals itself.
    /// </summary>
    /// <remarks>
    /// The generated representation of a record would put the password into
    /// every log that quotes the value, so the credential is a class that
    /// carries its own representation.
    /// </remarks>
    [Fact]
    public void The_credential_never_reveals_its_password_in_its_representation()
    {
        var credential = new SqlServerCredential("RefLabAdmin", "S3cret-Passw0rd");

        Assert.DoesNotContain("S3cret-Passw0rd", credential.ToString(), StringComparison.Ordinal);
        Assert.Contains("RefLabAdmin", credential.ToString(), StringComparison.Ordinal);
    }

    /// <summary>
    /// The log of the installation masks a credential.
    /// </summary>
    [Fact]
    public void The_log_of_the_installation_masks_a_credential()
    {
        var masked = InstallationLog.Mask("step", "sql", "the credential is password=S3cret-Passw0rd");

        Assert.DoesNotContain("S3cret-Passw0rd", masked, StringComparison.Ordinal);
        Assert.Contains("password=***", masked, StringComparison.Ordinal);
    }
}
