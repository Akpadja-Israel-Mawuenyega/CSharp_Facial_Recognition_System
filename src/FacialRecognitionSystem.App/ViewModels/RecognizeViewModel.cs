using System.Windows;
using System.Windows.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using Emgu.CV;
using Emgu.CV.CvEnum;
using Emgu.CV.Structure;
using FacialRecognitionSystem.App.Imaging;
using FacialRecognitionSystem.Core.Camera;
using FacialRecognitionSystem.Core.Recognition;
using FacialRecognitionSystem.Core.Storage;

namespace FacialRecognitionSystem.App.ViewModels;

/// <summary>
/// Drives the "Recognize" tab: for each live camera frame, detects all faces, matches each one against
/// the enrolled face database, and overlays a bounding box and label showing the matched name and score.
/// </summary>
public partial class RecognizeViewModel : ObservableObject
{
    /// <summary>Supplies live frames from the camera; shared with <see cref="EnrollViewModel"/>.</summary>
    private readonly CameraService _cameraService;

    /// <summary>Locates faces within each live frame.</summary>
    private readonly FaceDetectionService _detectionService;

    /// <summary>Extracts the embedding vector for each detected face.</summary>
    private readonly FaceEmbeddingService _embeddingService;

    /// <summary>Matches a detected face's embedding against the enrolled faces to find its identity.</summary>
    private readonly FaceMatcher _matcher;

    /// <summary>The persisted store of enrolled faces to match detected faces against.</summary>
    private readonly FaceDatabase _database;

    /// <summary>The bitmap currently bound to the live camera preview image, with detection overlays drawn on it.</summary>
    [ObservableProperty]
    private BitmapSource? previewImage;

    /// <summary>
    /// Whether this view is the currently selected tab. While <see langword="false"/>, incoming camera
    /// frames are ignored so no detection/recognition work is done on an invisible view.
    /// </summary>
    public bool IsActive { get; set; }

    /// <summary>
    /// Creates the recognize view model and subscribes to camera frames.
    /// </summary>
    /// <param name="cameraService">Source of live camera frames.</param>
    /// <param name="detectionService">Face detector used on each live frame.</param>
    /// <param name="embeddingService">Embedding extractor used on each detected face.</param>
    /// <param name="matcher">Matcher used to identify each detected face against the enrolled database.</param>
    /// <param name="database">The face database to match detected faces against.</param>
    public RecognizeViewModel(
        CameraService cameraService,
        FaceDetectionService detectionService,
        FaceEmbeddingService embeddingService,
        FaceMatcher matcher,
        FaceDatabase database)
    {
        _cameraService = cameraService;
        _detectionService = detectionService;
        _embeddingService = embeddingService;
        _matcher = matcher;
        _database = database;

        _cameraService.FrameCaptured += OnFrameCaptured;
    }

    /// <summary>
    /// Handles a frame from <see cref="CameraService.FrameCaptured"/>: while active, detects and identifies
    /// every face in the frame, draws a bounding box and name/score label for each directly onto the frame,
    /// then refreshes the live preview on the UI thread.
    /// </summary>
    /// <param name="sender">The <see cref="CameraService"/> that raised the event.</param>
    /// <param name="frame">
    /// The captured frame; owned by the camera service. Mutated in place to draw detection overlays before
    /// being converted to a bitmap, since it is not retained beyond this handler call.
    /// </param>
    private void OnFrameCaptured(object? sender, Mat frame)
    {
        if (!IsActive) return;

        var faces = _detectionService.Detect(frame);
        try
        {
            var enrolled = _database.GetAll();
            foreach (var face in faces)
            {
                var embedding = _embeddingService.GetEmbedding(frame, face);
                var (name, score) = _matcher.FindBestMatch(embedding, enrolled);
                var label = name ?? "Unknown";

                CvInvoke.Rectangle(frame, face.BoundingBox, new MCvScalar(0, 200, 0), 2);
                CvInvoke.PutText(frame, $"{label} ({score:F2})",
                    new System.Drawing.Point(face.BoundingBox.X, Math.Max(0, face.BoundingBox.Y - 8)),
                    FontFace.HersheySimplex, 0.6, new MCvScalar(0, 200, 0), 2);
            }

            var bitmap = MatImageConverter.ToBitmapSource(frame);
            Application.Current.Dispatcher.BeginInvoke(() => PreviewImage = bitmap);
        }
        finally
        {
            foreach (var face in faces) face.Dispose();
        }
    }
}
