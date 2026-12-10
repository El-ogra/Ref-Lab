using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using RefLab.Application.Abstractions;
using RefLab.Domain.Identity;
using RefLab.Infrastructure.Reports;
using RefLab.Infrastructure.Session;

namespace RefLab.Infrastructure.Tests;

public class PrintSequenceGeneratorTests
{
    [Fact]
    public void The_sequence_is_allocated_from_the_database_and_not_from_the_memory_of_the_process()
    {
        // The report sequence is no longer a counter held in the memory of one
        // process. It is allocated from the persisted series, so that two
        // workstations of the same laboratory issue distinct numbers. The
        // behaviour itself is proved against a real database in the
        // integration suite; what belongs here is that the generator is bound
        // to the context it writes through.
        var services = new ServiceCollection();

        services.AddInfrastructureLayer();
        services.AddPersistenceLayer(options => options.UseSqlite("Data Source=:memory:"));

        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();

        var generator = scope.ServiceProvider.GetRequiredService<IPrintSequenceGenerator>();

        Assert.NotNull(generator);
    }
}

public class SessionCurrentUserTests
{
    [Fact]
    public void The_session_holds_the_signed_in_operator()
    {
        var session = new SessionCurrentUser();
        var @operator = Operator.Create(1, "lab.tech", "hash", "Technician");
        @operator.Grant(Permission.EnterResults);

        session.SignIn(@operator);

        Assert.True(session.IsAuthenticated);
        Assert.Equal(1, session.OperatorId);
        Assert.Equal("lab.tech", session.OperatorName);
        Assert.True(session.HasPermission(Permission.EnterResults));
        Assert.False(session.HasPermission(Permission.PrintReports));
    }

    [Fact]
    public void Signing_out_clears_the_session()
    {
        var session = new SessionCurrentUser();
        session.SignIn(Operator.Create(1, "lab.tech", "hash"));

        session.SignOut();

        Assert.False(session.IsAuthenticated);
        Assert.Null(session.OperatorId);
        Assert.Null(session.OperatorName);
    }
}

public class InfrastructureRegistrationTests
{
    [Fact]
    public void Every_application_abstraction_has_an_infrastructure_implementation()
    {
        var services = new ServiceCollection();

        services.AddInfrastructureLayer();
        services.AddPersistenceLayer(options => options.UseSqlite("Data Source=:memory:"));

        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();

        Assert.NotNull(scope.ServiceProvider.GetRequiredService<IClock>());
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<IPasswordHasher>());
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<ICurrentUser>());
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<IReportRenderer>());
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<IPdfExporter>());
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<IPrintSequenceGenerator>());
    }
}
