using Microsoft.EntityFrameworkCore;
using RefLab.Application.Common;
using RefLab.Application.Features.Identity;
using RefLab.Domain.Identity;
using RefLab.Infrastructure.Provisioning;
using RefLab.Infrastructure.Security;
using RefLab.Integration.Tests.Integration;

namespace RefLab.Integration.Tests.Identity;

/// <summary>
/// The administrator model of the laboratory, exercised through the real
/// pipeline and the real Entity Framework context.
/// </summary>
/// <remarks>
/// The application test suite runs over an in-memory fake, which cannot model
/// the entity-state machine of EF Core. The protected account and the
/// provisioning write are therefore proven here, where the rows are really
/// written and really read back.
/// </remarks>
public sealed class AdministratorModelTests
{
    private const string Credential = "Password2026!";

    [Fact]
    public async Task The_administrator_receives_every_permission_at_sign_in()
    {
        await using var host = await IntegrationTestHost.CreateAsync();

        var @operator = Operator.Create(1, "developer", "hash");
        @operator.SetAdministrator(true);

        host.Context.Set<Operator>().Add(@operator);
        await host.Context.SaveChangesAsync();

        host.EstablishSession(@operator.Id);

        foreach (var permission in Enum.GetValues<Permission>())
        {
            Assert.True(host.Session.HasPermission(permission), $"The administrator did not receive {permission}.");
        }
    }

    [Fact]
    public async Task The_protected_account_refuses_every_operator_mutation()
    {
        await using var host = await IntegrationTestHost.CreateAsync();

        var developer = Operator.Create(1, "developer", "hash");
        developer.SetAdministrator(true);

        var chief = Operator.Create(2, "chief", "hash");
        chief.Grant(Permission.ManageOperators);

        host.Context.Set<Operator>().AddRange(developer, chief);
        await host.Context.SaveChangesAsync();

        host.EstablishSession(chief.Id);

        await Assert.ThrowsAsync<ConflictException>(() =>
            host.Mediator.Send(
                new UpdateOperatorCommand(developer.Id, "renamed", null, true, IsAdministrator: true)));

        await Assert.ThrowsAsync<ConflictException>(() =>
            host.Mediator.Send(
                new UpdateOperatorCommand(developer.Id, "developer", null, false, IsAdministrator: true)));

        await Assert.ThrowsAsync<ConflictException>(() =>
            host.Mediator.Send(
                new AssignOperatorPermissionsCommand(developer.Id, new[] { nameof(Permission.EnterResults) })));

        await Assert.ThrowsAsync<ConflictException>(() =>
            host.Mediator.Send(new ResetOperatorPasswordCommand(developer.Id, "AnotherPassword2026!")));

        // Nothing was written: the account is exactly as it was.
        var stored = host.Context.Set<Operator>().AsNoTracking().Single(candidate => candidate.Id == developer.Id);

        Assert.Equal("developer", stored.Name);
        Assert.True(stored.IsAdministrator);
        Assert.True(stored.IsActive);
        Assert.Empty(stored.Permissions);
    }

    [Fact]
    public async Task The_last_administrator_cannot_be_deactivated_through_the_real_pipeline()
    {
        await using var host = await IntegrationTestHost.CreateAsync();

        var chief = Operator.Create(1, "chief", "hash");
        chief.Grant(Permission.ManageOperators);

        host.Context.Set<Operator>().Add(chief);
        await host.Context.SaveChangesAsync();

        host.EstablishSession(chief.Id);

        await Assert.ThrowsAsync<ConflictException>(() =>
            host.Mediator.Send(
                new UpdateOperatorCommand(chief.Id, "chief", null, false, IsAdministrator: true)));

        var stored = host.Context.Set<Operator>().AsNoTracking().Single(candidate => candidate.Id == chief.Id);

        Assert.True(stored.IsActive);
    }

    [Fact]
    public async Task The_provisioning_creates_the_protected_account_and_changes_no_other_account()
    {
        await using var host = await IntegrationTestHost.CreateAsync();

        var developer = Operator.Create(1, "developer", "hash");
        developer.SetAdministrator(true);
        developer.Grant(Permission.EnterResults);

        var chief = Operator.Create(2, "chief", "hash");
        chief.SetAdministrator(true);
        chief.Grant(Permission.ManageOperators);

        var technician = Operator.Create(3, "bench.tech", "hash");
        technician.Grant(Permission.EnterResults);
        technician.Grant(Permission.PrintReports);

        host.Context.Set<Operator>().AddRange(developer, chief, technician);
        await host.Context.SaveChangesAsync();

        var service = new OperatorProvisioningService(host.Context, host.Context, new Pbkdf2PasswordHasher());

        var credentialWasAskedFor = false;

        var report = await service.ApplyAsync(() =>
        {
            credentialWasAskedFor = true;

            return Credential;
        });

        Assert.True(report.Applied);

        // The protected account is not modified in any respect, and its
        // credential is not asked for.
        Assert.False(credentialWasAskedFor);

        var stored = host.Context.Set<Operator>().AsNoTracking().ToArray();

        var protectedAccount = stored.Single(candidate => candidate.Id == developer.Id);
        Assert.True(protectedAccount.IsAdministrator);
        Assert.True(protectedAccount.IsActive);
        Assert.Contains(Permission.EnterResults, protectedAccount.Permissions);
        Assert.Equal("hash", protectedAccount.PasswordHash);

        // Every other account is exactly as it was. Establishing the first
        // administrator is no reason to change the accounts of the laboratory:
        // the administrator flag, the active state and every grant are kept.
        var chiefAccount = stored.Single(candidate => candidate.Id == chief.Id);
        Assert.True(chiefAccount.IsAdministrator);
        Assert.True(chiefAccount.IsActive);
        Assert.Contains(Permission.ManageOperators, chiefAccount.Permissions);

        var technicianAccount = stored.Single(candidate => candidate.Id == technician.Id);
        Assert.False(technicianAccount.IsAdministrator);
        Assert.True(technicianAccount.IsActive);
        Assert.Contains(Permission.EnterResults, technicianAccount.Permissions);
        Assert.Contains(Permission.PrintReports, technicianAccount.Permissions);

        // The report names every account and its before and after, and it
        // never carries the credential.
        var text = report.ToDisplayText();

        Assert.Contains("developer", text, StringComparison.Ordinal);
        Assert.Contains("chief", text, StringComparison.Ordinal);
        Assert.Contains("bench.tech", text, StringComparison.Ordinal);
        Assert.DoesNotContain(Credential, text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_demotion_of_the_other_accounts_is_a_separate_action()
    {
        await using var host = await IntegrationTestHost.CreateAsync();

        var developer = Operator.Create(1, "developer", "hash");
        developer.SetAdministrator(true);

        var chief = Operator.Create(2, "chief", "hash");
        chief.SetAdministrator(true);
        chief.Grant(Permission.ManageOperators);

        var technician = Operator.Create(3, "bench.tech", "hash");
        technician.Grant(Permission.EnterResults);
        technician.Grant(Permission.PrintReports);

        host.Context.Set<Operator>().AddRange(developer, chief, technician);
        await host.Context.SaveChangesAsync();

        var service = new OperatorProvisioningService(host.Context, host.Context, new Pbkdf2PasswordHasher());

        var report = await service.DemoteOthersAsync();

        Assert.True(report.Applied);

        var stored = host.Context.Set<Operator>().AsNoTracking().ToArray();

        // The protected account is not modified in any respect.
        var protectedAccount = stored.Single(candidate => candidate.Id == developer.Id);
        Assert.True(protectedAccount.IsAdministrator);
        Assert.True(protectedAccount.IsActive);
        Assert.Equal("hash", protectedAccount.PasswordHash);

        // Every other account is a normal user, and its functional grants are
        // kept: which grants an account needs is the laboratory's decision.
        var reduced = stored.Single(candidate => candidate.Id == chief.Id);
        Assert.False(reduced.IsAdministrator);
        Assert.DoesNotContain(Permission.ManageOperators, reduced.Permissions);

        var untouched = stored.Single(candidate => candidate.Id == technician.Id);
        Assert.False(untouched.IsAdministrator);
        Assert.Contains(Permission.EnterResults, untouched.Permissions);
        Assert.Contains(Permission.PrintReports, untouched.Permissions);
    }

    [Fact]
    public async Task The_provisioning_creates_the_protected_account_when_the_laboratory_has_none()
    {
        await using var host = await IntegrationTestHost.CreateAsync();

        var technician = Operator.Create(1, "bench.tech", "hash");
        technician.Grant(Permission.EnterResults);

        host.Context.Set<Operator>().Add(technician);
        await host.Context.SaveChangesAsync();

        var service = new OperatorProvisioningService(host.Context, host.Context, new Pbkdf2PasswordHasher());

        Assert.False(await service.ProtectedAccountExistsAsync());

        var report = await service.ApplyAsync(() => Credential);

        Assert.True(report.Applied);

        var stored = host.Context.Set<Operator>().AsNoTracking().ToArray();

        var created = stored.Single(candidate => candidate.Name == "developer");

        Assert.True(created.IsAdministrator);
        Assert.True(created.IsActive);
        Assert.Empty(created.Permissions);
        Assert.NotEqual(Credential, created.PasswordHash);

        Assert.Contains(report.Entries, entry => entry.IsProtectedAccount && entry.Name == "developer");
    }

    [Fact]
    public async Task The_inspection_changes_nothing()
    {
        await using var host = await IntegrationTestHost.CreateAsync();

        var chief = Operator.Create(1, "chief", "hash");
        chief.SetAdministrator(true);
        chief.Grant(Permission.ManageOperators);

        host.Context.Set<Operator>().Add(chief);
        await host.Context.SaveChangesAsync();

        var service = new OperatorProvisioningService(host.Context, host.Context, new Pbkdf2PasswordHasher());

        var report = await service.InspectAsync();

        Assert.False(report.Applied);

        var stored = host.Context.Set<Operator>().AsNoTracking().Single();

        Assert.True(stored.IsAdministrator);
        Assert.Contains(Permission.ManageOperators, stored.Permissions);
    }
}
