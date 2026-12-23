using System.Windows;

namespace RefLab.Presentation.Common;

/// <summary>
/// The layout direction of the interface, driven by the language.
/// </summary>
/// <remarks>
/// <para>
/// The service is the rule that binds the layout to the language. The window
/// that carries the direction asks the service for the direction of the
/// language the operator has chosen and applies it to itself; every screen
/// inherits it from there.
/// </para>
/// <para>
/// The patient-record panel is the one surface that keeps a direction of its
/// own: it is the Arabic patient-facing surface of the reference product,
/// and it is laid out right to left whatever the language of the chrome
/// around it is. That boundary is carried by the panel itself and is not
/// changed here.
/// </para>
/// </remarks>
public sealed class LayoutDirectionService : ILayoutDirectionService
{
    /// <inheritdoc />
    public FlowDirection DirectionOf(UiLanguage language) => language switch
    {
        UiLanguage.Arabic => FlowDirection.RightToLeft,
        _ => FlowDirection.LeftToRight,
    };

    /// <inheritdoc />
    public void Apply(FrameworkElement root, UiLanguage language)
    {
        ArgumentNullException.ThrowIfNull(root);

        root.FlowDirection = DirectionOf(language);
    }
}
