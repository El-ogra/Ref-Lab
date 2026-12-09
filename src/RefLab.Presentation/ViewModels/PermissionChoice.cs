using CommunityToolkit.Mvvm.ComponentModel;

namespace RefLab.Presentation.ViewModels;

/// <summary>
/// One permission in the administrator's list, with its selection state.
/// </summary>
/// <remarks>
/// <para>
/// The permission list has to show which permissions an operator holds and
/// send back exactly what the administrator selected. The selection state
/// therefore belongs to the item, not to the list, so that it can be bound
/// in both directions without any code-behind.
/// </para>
/// <para>
/// The selection that is sent to the application is computed from these
/// items, so what the administrator sees is what the command receives.
/// </para>
/// </remarks>
public sealed partial class PermissionChoice : ObservableObject
{
    /// <summary>Initialises a new choice.</summary>
    /// <param name="name">The name of the permission.</param>
    public PermissionChoice(string name)
    {
        Name = name ?? throw new ArgumentNullException(nameof(name));
    }

    /// <summary>The name of the permission.</summary>
    public string Name { get; }

    /// <summary>
    /// The name of the property that carries the selection state.
    /// </summary>
    /// <remarks>
    /// The property is generated from the field below, and the name of the
    /// notification it raises is the name of that property. The constant lets
    /// the owner of the list react to a change of the selection without
    /// repeating the name of a generated member.
    /// </remarks>
    public const string SelectedStateName = "IsSelected";

    /// <summary>Whether the permission is granted.</summary>
    [ObservableProperty]
    private bool _isSelected;
}
