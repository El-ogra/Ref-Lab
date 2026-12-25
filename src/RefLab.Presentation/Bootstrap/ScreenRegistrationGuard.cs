using RefLab.Presentation.Navigation;

namespace RefLab.Presentation.Bootstrap;

/// <summary>
/// The guard that refuses a screen view which cannot receive its view model.
/// </summary>
/// <remarks>
/// <para>
/// The reception desk rendered empty for its whole life because its view
/// declared only a parameterless constructor and never assigned a
/// <c>DataContext</c>. Nothing failed: the application started, the screen
/// opened, and the bindings resolved silently against the wrong object.
/// </para>
/// <para>
/// The guard runs when the presentation layer is registered, so that a screen
/// view that cannot receive its view model stops the application at start-up
/// rather than rendering an empty screen at the bench. It reads the shape of
/// the view types themselves, so it cannot be satisfied by a registration
/// line that merely mentions the view model.
/// </para>
/// </remarks>
internal static class ScreenRegistrationGuard
{
    /// <summary>The namespace the view models of the screens live in.</summary>
    private const string ViewModelNamespace = "RefLab.Presentation.ViewModels";

    /// <summary>
    /// Refuses to complete the registration when a screen view does not
    /// receive its view model.
    /// </summary>
    /// <param name="screens">
    /// The screens to check. The registry of the application is used when it
    /// is not given.
    /// </param>
    /// <exception cref="InvalidOperationException">
    /// A registered screen view has no constructor that takes its view model.
    /// </exception>
    public static void EnsureScreenViewsReceiveTheirViewModels(IReadOnlyDictionary<string, Type>? screens = null)
    {
        foreach (var (key, viewType) in screens ?? ScreenRegistry.ViewTypes)
        {
            var expectedName = (viewType.Name.EndsWith("View", StringComparison.Ordinal) ? viewType.Name.Substring(0, viewType.Name.Length - 4) : viewType.Name) + "ViewModel";

            var expectedType = viewType.Assembly.GetType(ViewModelNamespace + "." + expectedName);

            if (expectedType is null)
            {
                throw new InvalidOperationException(
                    $"The screen '{key}' is registered with the view {viewType.Name}, but the view model " +
                    $"{expectedName} does not exist.");
            }

            var constructor = Array.Find(
                viewType.GetConstructors(),
                candidate =>
                {
                    var parameters = candidate.GetParameters();

                    return parameters.Length > 0 && parameters[0].ParameterType == expectedType;
                });

            if (constructor is null)
            {
                throw new InvalidOperationException(
                    $"The screen '{key}' is registered with the view {viewType.Name}, but that view does not " +
                    $"declare a constructor that takes its {expectedName}. A screen view that cannot receive " +
                    "its view model renders empty and must not be registered.");
            }
        }
    }
}
