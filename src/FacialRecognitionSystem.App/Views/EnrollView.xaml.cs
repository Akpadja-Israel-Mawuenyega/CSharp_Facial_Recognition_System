using System.Windows.Controls;

namespace FacialRecognitionSystem.App.Views;

/// <summary>
/// The "Enroll" tab's view: a live camera preview alongside controls for naming and capturing a new
/// enrollment, and a list of currently enrolled people. Its <c>DataContext</c> is an <see cref="ViewModels.EnrollViewModel"/>.
/// </summary>
public partial class EnrollView : UserControl
{
    /// <summary>Initializes the view's components. Logic lives in the bound <see cref="ViewModels.EnrollViewModel"/>.</summary>
    public EnrollView()
    {
        InitializeComponent();
    }
}
