using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using RefLab.Application.Abstractions;
using RefLab.Application.Common;
using RefLab.Application.Features.Patients;
using RefLab.Application.Features.Statistics;
using RefLab.Domain.Identity;
using RefLab.Infrastructure.Security;
using RefLab.Integration.Tests.Integration;

namespace RefLab.Integration.Tests.Identity;

/// <summary>
/// The recording of the authorisation refusals, through the real pipeline.
/// </summary>
/// <remarks>
/// The behaviours run in registration order, and the logging behaviour sits
/// inside the authorisation behaviour, so a refusal thrown by the
/// authorisation behaviour never reaches the logging behaviour. The record is
/// therefore written by the authorisation behaviour itself, and these tests
/// show that it reaches the log of the running application.
/// </remarks>
public sealed class AuthorizationRefusalIntegrationTests : IClassFixture<IntegrationTestHostFixture>
{
    private static readonly DateTimeOffset From = new(2026, 3, 1, 0, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset To = new(2026, 3, 2, 0, 0, 0, TimeSpan.Zero);

    private readonly IntegrationTestHostFixture _fixture;

    /// <summary>Initialises a new test class.</summary>
    /// <param name="fixture">The fixture that stands up the application.</param>
    public AuthorizationRefusalIntegrationTests(IntegrationTestHostFixture fixture)
    {
        _fixture = fixture;
    }

    /// <summary>The host under test.</summary>
    private IntegrationTestHost Host => _fixture.Host;

    [Fact]
    public async Task A_refused_request_is_recorded_with_the_request_type_and_the_permission()
    {
        var logs = CaptureLogs();

        Host.EstablishSession(await SeedOperatorWithoutPermissionsAsync());

        await Assert.ThrowsAsync<ForbiddenException>(() =>
            Host.Mediator.Send(new GetLaboratoryStatisticsQuery(From, To)));

        var statisticsRefusals = logs.Entries
            .Where(candidate => candidate.Message.Contains("GetLaboratoryStatisticsQuery", StringComparison.Ordinal))
            .ToArray();

        var entry = Assert.Single(statisticsRefusals);

        Assert.Contains("was refused", entry.Message, StringComparison.Ordinal);
        Assert.Contains("ViewStatistics", entry.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_recorded_refusal_carries_no_patient_data()
    {
        var logs = CaptureLogs();

        Host.EstablishSession(await SeedOperatorWithoutPermissionsAsync());

        var patientId = Guid.NewGuid();

        await Assert.ThrowsAsync<ForbiddenException>(() =>
            Host.Mediator.Send(new AttachPatientPictureCommand(
                patientId,
                1,
                "/tmp/p6-synthetic-picture.png")));

        var pictureRefusals = logs.Entries
            .Where(candidate => candidate.Message.Contains("AttachPatientPictureCommand", StringComparison.Ordinal))
            .ToArray();

        var entry = Assert.Single(pictureRefusals);

        Assert.Contains("EditPatient", entry.Message, StringComparison.Ordinal);

        // The patient the request was about never reaches the log.
        Assert.DoesNotContain(patientId.ToString(), entry.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_validation_behaviour_still_runs_before_the_authorisation_behaviour()
    {
        Host.EstablishSession(await SeedOperatorWithoutPermissionsAsync());

        // The request is both invalid and unauthorised. The validation
        // behaviour is the outer one, so the caller sees the validation
        // message and not the refusal.
        await Assert.ThrowsAsync<RequestValidationException>(() =>
            Host.Mediator.Send(new AttachPatientPictureCommand(
                Guid.Empty,
                1,
                "/tmp/p6-synthetic-picture.png")));
    }

    private CapturingLoggerProvider CaptureLogs()
    {
        var provider = new CapturingLoggerProvider();

        var factory = Assert.IsType<LoggerFactory>(Host.Services.GetRequiredService<ILoggerFactory>());

        factory.AddProvider(provider);

        return provider;
    }

    private async Task<int> SeedOperatorWithoutPermissionsAsync()
    {
        var id = SyntheticData.NextOperatorId();

        var @operator = Operator.Create(
            id,
            $"p6.restricted.{id}",
            new Pbkdf2PasswordHasher().Hash(SyntheticData.OperatorPassword),
            "Restricted integration operator");

        var unitOfWork = (IUnitOfWork)Host.Context;

        unitOfWork.Add(@operator);

        await unitOfWork.SaveChangesAsync();

        return id;
    }
}
