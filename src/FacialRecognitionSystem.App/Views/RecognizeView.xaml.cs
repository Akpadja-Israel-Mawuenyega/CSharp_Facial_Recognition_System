using System.Windows.Controls;

namespace FacialRecognitionSystem.App.Views;

/// <summary>
/// The "Recognize" tab's view: a live camera preview annotated with bounding boxes and matched names for
/// every detected face. Its <c>DataContext</c> is a <see cref="ViewModels.RecognizeViewModel"/>.
/// </summary>
public partial class RecognizeView : UserControl
{
    /// <summary>Initializes the view's components. Logic lives in the bound <see cref="ViewModels.RecognizeViewModel"/>.</summary>
    public RecognizeView()
    {
        InitializeComponent();
    }
}
