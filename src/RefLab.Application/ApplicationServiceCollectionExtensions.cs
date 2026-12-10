using System.Reflection;
using FluentValidation;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using RefLab.Application.Abstractions;
using RefLab.Application.Behaviors;
using RefLab.Application.Security;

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
            configuration.AddOpenBehavior(typeof(LoggingBehavior<,>));
            configuration.AddOpenBehavior(typeof(DomainExceptionBehavior<,>));
        });

        services.AddValidatorsFromAssembly(assembly, includeInternalTypes: true);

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
