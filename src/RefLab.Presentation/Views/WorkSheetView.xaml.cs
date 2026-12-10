using System.Windows.Controls;

namespace RefLab.Presentation.Views;

/// <summary>
/// WorkSheetView.xaml
/// </summary>
/// <remarks>
/// The surface is a tab of the accounting workspace. It receives its view
/// model from the view that hosts it, in the same way the panels of the
/// patient-work screen do.
/// </remarks>
public partial class WorkSheetView : UserControl
{
    /// <summary>Initialises a new instance.</summary>
    public WorkSheetView()
    {
        InitializeComponent();
    }
}
