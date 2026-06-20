using System.Drawing;
using System.Runtime.InteropServices;
using Emgu.CV;

namespace FacialRecognitionSystem.Core.Recognition;

/// <summary>
/// Locates faces within a video frame using OpenCV's FaceDetectorYN (YuNet) ONNX model.
/// </summary>
public sealed class FaceDetectionService : IDisposable
{
    /// <summary>Number of floats per detector output row: 4 (bbox: x, y, w, h) + 10 (5 landmarks x,y) + 1 (score).</summary>
    private const int RowLength = 15; // x, y, w, h, 5x(landmark x,y), score

    /// <summary>The underlying OpenCV YuNet face detector, sized for a fixed input resolution.</summary>
    private readonly FaceDetectorYN _detector;

    /// <summary>
    /// Creates a face detector backed by the given YuNet ONNX model.
    /// </summary>
    /// <param name="modelPath">Path to the face_detection_yunet ONNX model file.</param>
    /// <param name="inputSize">
    /// The frame resolution the detector should expect. Must match the actual size of frames passed to
    /// <see cref="Detect"/>; use <see cref="Camera.CameraService.GetActualFrameSize"/> rather than the
    /// camera's reported property to avoid silently detecting nothing.
    /// </param>
    /// <param name="scoreThreshold">Minimum confidence score for a detection to be kept.</param>
    /// <param name="nmsThreshold">Non-maximum-suppression IoU threshold used to merge overlapping detections.</param>
    public FaceDetectionService(string modelPath, Size inputSize, float scoreThreshold = 0.6f, float nmsThreshold = 0.3f)
    {
        _detector = new FaceDetectorYN(modelPath, string.Empty, inputSize, scoreThreshold, nmsThreshold);
    }

    /// <summary>
    /// Runs face detection on a single frame.
    /// </summary>
    /// <param name="frame">The BGR frame to search for faces, sized to match the <c>inputSize</c> the detector was constructed with.</param>
    /// <returns>
    /// One <see cref="DetectedFace"/> per face found, ordered as returned by the detector. The caller owns the
    /// returned faces and must dispose each one (they hold native rows used later for embedding alignment).
    /// </returns>
    public List<DetectedFace> Detect(Mat frame)
    {
        using var faces = new Mat();
        _detector.Detect(frame, faces);

        var results = new List<DetectedFace>();
        if (faces.Rows == 0) return results;

        // Copy the detector's native output (one RowLength-float row per face) into managed memory for parsing.
        var data = new float[faces.Rows * faces.Cols];
        Marshal.Copy(faces.DataPointer, data, 0, data.Length);

        for (var i = 0; i < faces.Rows; i++)
        {
            var offset = i * RowLength;
            var rect = new Rectangle(
                (int)data[offset + 0], (int)data[offset + 1],
                (int)data[offset + 2], (int)data[offset + 3]);
            var score = data[offset + 14];

            // Clone the row so each DetectedFace owns its own native buffer, independent of the shared `faces` Mat.
            var row = faces.Row(i).Clone();
            results.Add(new DetectedFace(rect, score, row));
        }

        return results;
    }

    /// <summary>Releases the underlying native detector.</summary>
    public void Dispose() => _detector.Dispose();
}
