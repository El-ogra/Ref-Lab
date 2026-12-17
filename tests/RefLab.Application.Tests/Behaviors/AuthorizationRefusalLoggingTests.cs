using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using RefLab.Application.Behaviors;
using RefLab.Application.Common;
using RefLab.Application.Features.Identity;
using RefLab.Application.Features.Patients;
using RefLab.Application.Tests.Fakes;
using RefLab.Domain.Identity;

namespace RefLab.Application.Tests.Behaviors;

/// <summary>
/// The recording of the authorisation refusals.
/// </summary>
/// <remarks>
/// <para>
/// A refused operation must leave a record: it is the event a support
/// engineer and an auditor most want to see. The record is written by the
/// authorisation behaviour itself, because the behaviours run in
/// registration order and a refusal thrown by the authorisation behaviour
/// never reaches the logging behaviour that sits inside it.
/// </para>
/// <para>
/// The record names the request, the operator and the required permission.
/// It never names the payload, because a payload can carry a patient
/// identifier.
/// </para>
/// </remarks>
public class AuthorizationRefusalLoggingTests
{
    private sealed record PatientRequest(Guid PatientId) : IRequest<string>, IRequirePermission
    {
        public Permission Permission => Permission.EnterResults;
    }

    private sealed record AuthenticatedRequest : IRequest<string>, IRequireAuthentication
    {
    }

    [Fact]
    public async Task A_refused_request_is_recorded_with_the_request_type_and_the_permission()
    {
        var provider = new CapturingLoggerProvider();

        using var factory = LoggerFactory.Create(builder => builder.AddProvider(provider));

        var behavior = new AuthorizationBehavior<PatientRequest, string>(
            new FakeCurrentUser { OperatorId = 7, OperatorName = "lab.tech" },
            factory.CreateLogger<AuthorizationBehavior<PatientRequest, string>>());

        await Assert.ThrowsAsync<ForbiddenException>(() =>
            behavior.Handle(
                new PatientRequest(Guid.NewGuid()),
                _ => Task.FromResult("ok"),
                CancellationToken.None));

        var entry = Assert.Single(provider.Entries);

        Assert.Contains("PatientRequest", entry.Message, StringComparison.Ordinal);
        Assert.Contains("EnterResults", entry.Message, StringComparison.Ordinal);
        Assert.Contains("lab.tech", entry.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_recorded_refusal_carries_no_patient_data()
    {
        var provider = new CapturingLoggerProvider();

        using var factory = LoggerFactory.Create(builder => builder.AddProvider(provider));

        var behavior = new AuthorizationBehavior<PatientRequest, string>(
            new FakeCurrentUser { OperatorId = 7, OperatorName = "lab.tech" },
            factory.CreateLogger<AuthorizationBehavior<PatientRequest, string>>());

        var patientId = Guid.NewGuid();

        await Assert.ThrowsAsync<ForbiddenException>(() =>
            behavior.Handle(
                new PatientRequest(patientId),
                _ => Task.FromResult("ok"),
                CancellationToken.None));

        var entry = Assert.Single(provider.Entries);

        // The payload of the request is never written to the log.
        Assert.DoesNotContain(patientId.ToString(), entry.Message, StringComparison.Ordinal);
        Assert.DoesNotContain(nameof(PatientRequest.PatientId), entry.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_request_that_requires_authentication_is_refused_and_recorded()
    {
        var provider = new CapturingLoggerProvider();

        using var factory = LoggerFactory.Create(builder => builder.AddProvider(provider));

        var behavior = new AuthorizationBehavior<AuthenticatedRequest, string>(
            new FakeCurrentUser { OperatorId = null },
            factory.CreateLogger<AuthorizationBehavior<AuthenticatedRequest, string>>());

        await Assert.ThrowsAsync<ForbiddenException>(() =>
            behavior.Handle(
                new AuthenticatedRequest(),
                _ => Task.FromResult("ok"),
                CancellationToken.None));

        var entry = Assert.Single(provider.Entries);

        Assert.Contains("AuthenticatedRequest", entry.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void The_behaviour_order_keeps_the_validation_behaviour_outside_the_authorisation_behaviour()
    {
        using var host = new ApplicationTestHost();

        var behaviours = host.Services
            .GetServices<IPipelineBehavior<CreateOperatorCommand, OperatorDto>>()
            .ToArray();

        Assert.Equal(5, behaviours.Length);

        Assert.IsType<ValidationBehavior<CreateOperatorCommand, OperatorDto>>(behaviours[0]);
        Assert.IsType<AuthorizationBehavior<CreateOperatorCommand, OperatorDto>>(behaviours[1]);
        Assert.IsType<InternalAccessBehavior<CreateOperatorCommand, OperatorDto>>(behaviours[2]);
        Assert.IsType<LoggingBehavior<CreateOperatorCommand, OperatorDto>>(behaviours[3]);
        Assert.IsType<DomainExceptionBehavior<CreateOperatorCommand, OperatorDto>>(behaviours[4]);
    }

    [Fact]
    public async Task The_validation_behaviour_still_runs_before_the_authorisation_behaviour()
    {
        using var host = new ApplicationTestHost(grantAllPermissions: false);

        // The request is both invalid and unauthorised. The validation
        // behaviour is the outer one, so what the caller sees is the
        // validation message and not the refusal of the authorisation
        // behaviour: an unauthorised caller cannot tell the two apart.
        await Assert.ThrowsAsync<RequestValidationException>(() =>
            host.Sender.Send(
                new CreateOperatorCommand("new.tech", "weak", null, false, Array.Empty<string>()),
                CancellationToken.None));
    }
}
