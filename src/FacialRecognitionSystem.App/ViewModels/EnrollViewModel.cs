using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Emgu.CV;
using FacialRecognitionSystem.App.Imaging;
using FacialRecognitionSystem.Core.Camera;
using FacialRecognitionSystem.Core.Models;
using FacialRecognitionSystem.Core.Recognition;
using FacialRecognitionSystem.Core.Storage;

namespace FacialRecognitionSystem.App.ViewModels;

/// <summary>
/// Drives the "Enroll" tab: shows a live camera preview, captures a snapshot on demand, detects the single
/// face in it, and saves its embedding under a chosen name in the <see cref="FaceDatabase"/>.
/// </summary>
public partial class EnrollViewModel : ObservableObject
{
    /// <summary>Supplies live frames from the camera; shared with <see cref="RecognizeViewModel"/>.</summary>
    private readonly CameraService _cameraService;

    /// <summary>Locates faces within a captured frame.</summary>
    private readonly FaceDetectionService _detectionService;

    /// <summary>Extracts the embedding vector for a detected face.</summary>
    private readonly FaceEmbeddingService _embeddingService;

    /// <summary>The persisted store of previously enrolled faces.</summary>
    private readonly FaceDatabase _database;

    /// <summary>Guards access to <see cref="_latestFrame"/>, which is written from the camera thread and read from the UI thread.</summary>
    private readonly object _frameLock = new();

    /// <summary>The most recently captured camera frame, cloned for use by <see cref="CaptureAndEnroll"/>; owned by this instance.</summary>
    private Mat? _latestFrame;

    /// <summary>The bitmap currently bound to the live camera preview image.</summary>
    [ObservableProperty]
    private BitmapSource? previewImage;

    /// <summary>The name typed into the enrollment text box, bound two-way to the UI.</summary>
    [ObservableProperty]
    private string personName = string.Empty;

    /// <summary>A short, user-facing status message describing the result of the last enroll/delete action.</summary>
    [ObservableProperty]
    private string statusMessage = string.Empty;

    /// <summary>The names of all currently enrolled people, shown in the enrollment list and kept in sync with <see cref="_database"/>.</summary>
    public ObservableCollection<string> EnrolledPeople { get; } = new();

    /// <summary>
    /// Whether this view is the currently selected tab. While <see langword="false"/>, incoming camera
    /// frames are ignored so the preview does not update and no CPU is spent on an invisible view.
    /// </summary>
    public bool IsActive { get; set; }

    /// <summary>
    /// Creates the enroll view model, loading the existing enrolled people and subscribing to camera frames.
    /// </summary>
    /// <param name="cameraService">Source of live camera frames.</param>
    /// <param name="detectionService">Face detector used when capturing a snapshot to enroll.</param>
    /// <param name="embeddingService">Embedding extractor used when capturing a snapshot to enroll.</param>
    /// <param name="database">The face database to read existing enrollments from and add new ones to.</param>
    public EnrollViewModel(
        CameraService cameraService,
        FaceDetectionService detectionService,
        FaceEmbeddingService embeddingService,
        FaceDatabase database)
    {
        _cameraService = cameraService;
        _detectionService = detectionService;
        _embeddingService = embeddingService;
        _database = database;

        foreach (var face in _database.GetAll())
            EnrolledPeople.Add(face.Name);

        _cameraService.FrameCaptured += OnFrameCaptured;
    }

    /// <summary>
    /// Handles a frame from <see cref="CameraService.FrameCaptured"/>: while active, caches a clone of the
    /// frame for later enrollment and refreshes the live preview on the UI thread.
    /// </summary>
    /// <param name="sender">The <see cref="CameraService"/> that raised the event.</param>
    /// <param name="frame">The captured frame; owned by the camera service and not safe to retain without cloning.</param>
    private void OnFrameCaptured(object? sender, Mat frame)
    {
        if (!IsActive) return;

        lock (_frameLock)
        {
            _latestFrame?.Dispose();
            _latestFrame = frame.Clone();
        }

        var bitmap = MatImageConverter.ToBitmapSource(frame);

        Application.Current.Dispatcher.BeginInvoke(() => PreviewImage = bitmap);
    }

    /// <summary>
    /// Detects the face in the most recently captured frame and enrolls it under <see cref="PersonName"/>.
    /// Fails with a <see cref="StatusMessage"/> if no name is entered, no frame is available yet, or the
    /// frame contains zero or more than one face.
    /// </summary>
    [RelayCommand]
    private void CaptureAndEnroll()
    {
        if (string.IsNullOrWhiteSpace(PersonName))
        {
            StatusMessage = "Enter a name before enrolling.";
            return;
        }

        Mat? snapshot;
        lock (_frameLock)
        {
            snapshot = _latestFrame?.Clone();
        }

        if (snapshot is null)
        {
            StatusMessage = "No camera frame available yet.";
            return;
        }

        using (snapshot)
        {
            var faces = _detectionService.Detect(snapshot);
            try
            {
                if (faces.Count == 0)
                {
                    StatusMessage = "No face detected. Try again.";
                    return;
                }

                if (faces.Count > 1)
                {
                    StatusMessage = "Multiple faces detected. Only one person can be enrolled at a time.";
                    return;
                }

                var embedding = _embeddingService.GetEmbedding(snapshot, faces[0]);
                var name = PersonName.Trim();
                _database.Add(new EnrolledFace { Name = name, Embedding = embedding });
                EnrolledPeople.Add(name);
                StatusMessage = $"Enrolled \"{name}\".";
                PersonName = string.Empty;
            }
            finally
            {
                foreach (var face in faces) face.Dispose();
            }
        }
    }

    /// <summary>
    /// Removes a previously enrolled person from the database and the displayed list.
    /// </summary>
    /// <param name="name">The name of the enrolled person to remove, as shown in <see cref="EnrolledPeople"/>.</param>
    [RelayCommand]
    private void DeletePerson(string name)
    {
        if (_database.Remove(name))
        {
            EnrolledPeople.Remove(name);
            StatusMessage = $"Removed \"{name}\".";
        }
    }
}
