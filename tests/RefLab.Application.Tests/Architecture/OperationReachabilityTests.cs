using System.Reflection;
using MediatR;

namespace RefLab.Application.Tests.Architecture;

/// <summary>
/// Every application operation is reachable from the presentation layer.
/// </summary>
/// <remarks>
/// <para>
/// The application layer of the baseline implements eighty-five commands and
/// queries. Twenty of them were referenced by no file of the presentation
/// layer, so the capability existed, was tested, and could not be invoked by
/// an operator.
/// </para>
/// <para>
/// The guard names the operations that are not yet reachable. The list is
/// explicit and reviewed: every entry names the phase that makes the
/// operation reachable, and Phase 2 removes the entries one by one until the
/// list is empty.
/// </para>
/// </remarks>
public class OperationReachabilityTests
{
    /// <summary>
    /// The operations that the presentation layer does not reach yet.
    /// </summary>
    /// <remarks>
    /// Every entry names the Phase 2 task that exposes it. Phase 2 acceptance
    /// criterion (c) requires this list to be empty when the phase is
    /// delivered.
    /// </remarks>
    private static readonly string[] ReviewedInternalHelpers =
    {
        // The list is empty: every application operation is reachable from the
        // presentation layer. Phase 2 exposed the twenty operations of F-06,
        // and every operation this phase added is reached by a screen.
    };

    [Fact]
    public void Every_application_operation_is_referenced_by_the_presentation_layer()
    {
        var operations = RequestTypes();

        Assert.True(operations.Count >= 85, $"Only {operations.Count} application operations were found.");

        var presentation = RepositorySource.AllText(
            Path.Combine("src", "RefLab.Presentation"),
            ".cs");

        var unreachable = operations
            .Where(operation => !presentation.Contains(operation, StringComparison.Ordinal))
            .Where(operation => !ReviewedInternalHelpers.Contains(operation, StringComparer.Ordinal))
            .OrderBy(operation => operation, StringComparer.Ordinal)
            .ToArray();

        Assert.True(
            unreachable.Length == 0,
            "These application operations are not reachable from the presentation layer: " +
            string.Join(", ", unreachable));
    }

    [Fact]
    public void The_reviewed_internal_helper_list_is_still_needed()
    {
        var operations = RequestTypes();

        var stale = ReviewedInternalHelpers
            .Where(operation => !operations.Contains(operation, StringComparer.Ordinal))
            .OrderBy(operation => operation, StringComparer.Ordinal)
            .ToArray();

        Assert.True(
            stale.Length == 0,
            "These entries of the reviewed internal-helper list no longer exist: " + string.Join(", ", stale));
    }

    private static IReadOnlyList<string> RequestTypes()
    {
        var assembly = typeof(RefLab.Application.ApplicationServiceCollectionExtensions).Assembly;

        return assembly.GetTypes()
            .Where(type => type.IsClass || type.IsValueType)
            .Where(type => type.GetInterfaces().Any(@interface =>
                @interface.IsGenericType &&
                @interface.GetGenericTypeDefinition() == typeof(IRequest<>)))
            .Select(type => type.Name)
            .Distinct(StringComparer.Ordinal)
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToArray();
    }
}
