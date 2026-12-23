using System.Windows;

namespace RefLab.Presentation.Common;

/// <summary>
/// The layout direction of the interface.
/// </summary>
/// <remarks>
/// <para>
/// The direction of the interface follows the language the operator has
/// chosen: Arabic is written right to left and English left to right. The
/// service owns that rule and applies it to the root of the application, so
/// that every screen inherits it and no view has to carry a direction of its
/// own.
/// </para>
/// <para>
/// The direction is applied at run time, when the operator changes the
/// language, so the interface reverses without a restart.
/// </para>
/// </remarks>
public interface ILayoutDirectionService
{
    /// <summary>The direction the interface is laid out in for a language.</summary>
    /// <param name="language">The language the interface is shown in.</param>
    /// <returns>The direction of the layout.</returns>
    FlowDirection DirectionOf(UiLanguage language);

    /// <summary>Lays a root element out in the direction of a language.</summary>
    /// <param name="root">The root element of a window.</param>
    /// <param name="language">The language the interface is shown in.</param>
    void Apply(FrameworkElement root, UiLanguage language);
}
