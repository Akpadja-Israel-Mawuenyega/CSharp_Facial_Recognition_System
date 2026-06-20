using System.ComponentModel;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using FacialRecognitionSystem.App.ViewModels;
using FacialRecognitionSystem.Core.Camera;
using FacialRecognitionSystem.Core.Recognition;
using FacialRecognitionSystem.Core.Storage;

namespace FacialRecognitionSystem.App;

/// <summary>
/// The application's main window: owns the camera, detection/embedding services, and face database for
/// their entire lifetime, and hosts the Enroll and Recognize tabs that share them.
/// </summary>
public partial class MainWindow : Window
{
    /// <summary>The shared camera capture session feeding both the Enroll and Recognize tabs.</summary>
    private readonly CameraService _cameraService;

    /// <summary>The shared face detector used by both tabs.</summary>
    private readonly FaceDetectionService _detectionService;

    /// <summary>The shared face embedding extractor used by both tabs.</summary>
    private readonly FaceEmbeddingService _embeddingService;

    /// <summary>The view model backing the Enroll tab.</summary>
    private readonly EnrollViewModel _enrollViewModel;

    /// <summary>The view model backing the Recognize tab.</summary>
    private readonly RecognizeViewModel _recognizeViewModel;

    /// <summary>
    /// Constructs the main window: opens the camera, loads the detection and embedding ONNX models from
    /// the <c>models</c> folder next to the executable, opens the face database, and wires up both tabs.
    /// </summary>
    public MainWindow()
    {
        InitializeComponent();

        var modelsDir = Path.Combine(AppContext.BaseDirectory, "models");

        _cameraService = new CameraService();
        var frameSize = _cameraService.GetActualFrameSize();
        _cameraService.Start();

        _detectionService = new FaceDetectionService(
            Path.Combine(modelsDir, "face_detection_yunet_2023mar.onnx"), frameSize);
        _embeddingService = new FaceEmbeddingService(
            Path.Combine(modelsDir, "face_recognition_sface_2021dec.onnx"));

        var database = new FaceDatabase();
        var matcher = new FaceMatcher(_embeddingService.Compare);

        _enrollViewModel = new EnrollViewModel(_cameraService, _detectionService, _embeddingService, database)
        {
            IsActive = true
        };
        _recognizeViewModel = new RecognizeViewModel(_cameraService, _detectionService, _embeddingService, matcher, database)
        {
            IsActive = false
        };

        EnrollViewControl.DataContext = _enrollViewModel;
        RecognizeViewControl.DataContext = _recognizeViewModel;

        // Explicitly drive the initial selection now that both view models exist, rather than relying on
        // the TabControl's default selection (which would otherwise race the SelectionChanged handler below).
        MainTabControl.SelectedIndex = 0;
    }

    /// <summary>
    /// Keeps exactly one of the two view models "active" in sync with the currently selected tab, so only
    /// the visible view spends CPU processing camera frames.
    /// </summary>
    /// <param name="sender">The tab control whose selection changed.</param>
    /// <param name="e">Event data for the selection change (unused; current selection is read from <see cref="MainTabControl"/>).</param>
    private void MainTabControl_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_enrollViewModel is null || _recognizeViewModel is null) return;

        _enrollViewModel.IsActive = MainTabControl.SelectedIndex == 0;
        _recognizeViewModel.IsActive = MainTabControl.SelectedIndex == 1;
    }

    /// <summary>
    /// Releases the camera and the native detection/embedding models as the window closes, so the
    /// background capture thread is stopped before the process exits.
    /// </summary>
    /// <param name="sender">The closing window.</param>
    /// <param name="e">Event data allowing the close to be cancelled (unused; close is never cancelled).</param>
    private void Window_Closing(object? sender, CancelEventArgs e)
    {
        _cameraService.Dispose();
        _detectionService.Dispose();
        _embeddingService.Dispose();
    }
}
