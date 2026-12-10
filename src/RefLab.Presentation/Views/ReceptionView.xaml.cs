using System.Windows.Controls;
using RefLab.Presentation.ViewModels;

namespace RefLab.Presentation.Views;

/// <summary>
/// The reception desk.
/// </summary>
/// <remarks>
/// The view used to declare only a parameterless constructor and never to
/// assign a <c>DataContext</c>, so it inherited the shell's view model and
/// every one of its bindings resolved against the wrong object: the screen
/// rendered empty and its Refresh button was bound to a null command. The
/// view model itself was complete; only the wiring was missing.
/// </remarks>
public partial class ReceptionView : UserControl
{
    /// <summary>Initialises a new instance.</summary>
    /// <param name="viewModel">The view model.</param>
    public ReceptionView(ReceptionViewModel viewModel)
    {
        ArgumentNullException.ThrowIfNull(viewModel);

        InitializeComponent();

        DataContext = viewModel;
    }
}
