using RefLab.Infrastructure.Deployment.Server;

namespace RefLab.Infrastructure.Tests.Deployment.Server;

/// <summary>
/// The unattended installation of SQL Server Express 2022.
/// </summary>
/// <remarks>
/// The arguments of the unattended installation are the documented
/// parameters of the product, and they are checked here because a wrong
/// argument is a failure of the installation of a laboratory that can only be
/// found on the machine of the laboratory.
/// </remarks>
public sealed class SqlExpressSetupTests
{
    [Fact]
    public void The_installation_is_unattended_and_carries_the_documented_parameters()
    {
        var arguments = SqlExpressSetup.UnattendedArguments(new ServerInstallationOptions());

        Assert.Contains("/Q", arguments, StringComparison.Ordinal);
        Assert.Contains("/ACTION=Install", arguments, StringComparison.Ordinal);
        Assert.Contains("/FEATURES=SQLEngine,RS,Tools", arguments, StringComparison.Ordinal);
        Assert.Contains("/INSTANCENAME=REFLAB", arguments, StringComparison.Ordinal);
        Assert.Contains("/TCPENABLED=1", arguments, StringComparison.Ordinal);
        Assert.Contains("/NPENABLED=1", arguments, StringComparison.Ordinal);
        Assert.Contains("/BROWSERSVCSTARTUPTYPE=Automatic", arguments, StringComparison.Ordinal);
        Assert.Contains("/IACCEPTSQLSERVERLICENSETERMS", arguments, StringComparison.Ordinal);
    }

    /// <summary>
    /// The command line of the installation carries no credential.
    /// </summary>
    /// <remarks>
    /// The owner approved (decision 21.14) that the SQL administration
    /// credential is generated, shown once and written nowhere. An unattended
    /// command line that carried a password would put it where every process
    /// of the machine could read it, and the engine is therefore installed in
    /// Windows authentication mode and switched to mixed mode by the role
    /// afterwards.
    /// </remarks>
    [Fact]
    public void The_command_line_of_the_installation_carries_no_credential()
    {
        var arguments = SqlExpressSetup.UnattendedArguments(new ServerInstallationOptions());

        Assert.DoesNotContain("SAPWD", arguments, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("PWD", arguments, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("SECURITYMODE", arguments, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("password", arguments, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// The installation reaches no outside service.
    /// </summary>
    [Fact]
    public void The_installation_asks_no_outside_service_for_anything()
    {
        var arguments = SqlExpressSetup.UnattendedArguments(new ServerInstallationOptions());

        // The update check of the product is switched off, so that the
        // installation on a machine with no internet connection does not stop
        // and wait for it.
        Assert.Contains("/UPDATEENABLED=False", arguments, StringComparison.Ordinal);
    }

    [Fact]
    public void The_setup_program_is_found_in_the_media()
    {
        var path = SqlExpressSetup.SetupProgramOf("/media/SQLExpress2022");

        Assert.EndsWith("setup.exe", path, StringComparison.OrdinalIgnoreCase);
    }
}
