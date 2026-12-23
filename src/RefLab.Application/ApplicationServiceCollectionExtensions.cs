using System.Reflection;
using FluentValidation;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using RefLab.Application.Abstractions;
using RefLab.Application.Common;
using RefLab.Application.Behaviors;
using RefLab.Application.Features.Reporting;
using RefLab.Application.Security;
using RefLab.Domain.Auditing;

namespace RefLab.Application;

/// <summary>
/// Registers the Application layer with the dependency-injection container.
/// </summary>
public static class ApplicationServiceCollectionExtensions
{
    /// <summary>
    /// Registers every MediatR handler and validator in the Application layer,
    /// together with the request pipeline behaviours.
    /// </summary>
    public static IServiceCollection AddApplicationLayer(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        var assembly = typeof(ApplicationServiceCollectionExtensions).GetTypeInfo().Assembly;

        services.AddMediatR(configuration =>
        {
            configuration.RegisterServicesFromAssembly(assembly);
            configuration.AddOpenBehavior(typeof(ValidationBehavior<,>));
            configuration.AddOpenBehavior(typeof(AuthorizationBehavior<,>));
            configuration.AddOpenBehavior(typeof(InternalAccessBehavior<,>));
            configuration.AddOpenBehavior(typeof(LoggingBehavior<,>));
            configuration.AddOpenBehavior(typeof(DomainExceptionBehavior<,>));
        });

        services.AddValidatorsFromAssembly(assembly, includeInternalTypes: true);

        // The internal-access gate is held in the process. The
        // Infrastructure layer replaces this implementation with the session
        // of the signed-in operator, so that the verification is cleared
        // when the session ends.
        services.TryAddSingleton<IInternalAccessGate, InMemoryInternalAccessGate>();

        // The print service of an installation that has no printer of its
        // own. The presentation layer replaces it with the implementation of
        // the Windows Desktop framework.
        services.TryAddSingleton<IPrintService, FileOnlyPrintService>();

        // The culture of an installation that has not chosen one. The
        // presentation layer replaces it with the culture of the language the
        // operator has chosen.
        services.TryAddSingleton<ICultureProvider, InvariantCultureProvider>();

        // The writer of the print audit. It is scoped with the unit of work
        // it writes through.
        services.AddScoped<PrintAuditWriter>();

        // The parameters of the attendance derivation. The rule holds no
        // numbers of its own: an installation replaces this instance to set
        // its own working day, grace and standard day (P7-03).
        services.TryAddSingleton(AttendancePolicy.Default);

        // The sign-in throttle is held in the process: the laboratory is a
        // single-workstation desktop application, and a persisted counter
        // would belong to the Phase 3 schema set.
        services.AddSingleton<ISignInThrottle>(provider => new InMemorySignInThrottle(
            provider.GetRequiredService<IClock>(),
            InMemorySignInThrottle.DefaultMaxFailedAttempts,
            InMemorySignInThrottle.DefaultLockoutInterval,
            Environment.MachineName));

        return services;
    }
}
