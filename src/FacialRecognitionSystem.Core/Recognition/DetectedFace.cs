using System.Drawing;
using Emgu.CV;

namespace FacialRecognitionSystem.Core.Recognition;

/// <summary>
/// A single face located by <see cref="FaceDetectionService.Detect"/>. Owns a native row of detector
/// output (bounding box, landmarks, and score) that must be disposed once the caller is done with it,
/// since it is needed by <see cref="FaceEmbeddingService.GetEmbedding"/> to align the face crop.
/// </summary>
public sealed class DetectedFace : IDisposable
{
    /// <summary>The pixel rectangle, in frame coordinates, that bounds the detected face.</summary>
    public Rectangle BoundingBox { get; }

    /// <summary>The detector's confidence score for this face, in the range produced by FaceDetectorYN (higher is more confident).</summary>
    public float Score { get; }

    /// <summary>1x15 row (bbox + 5 landmarks + score) from FaceDetectorYN, required by FaceRecognizerSF.AlignCrop.</summary>
    internal Mat RawRow { get; }

    /// <summary>Creates a detected face wrapping the raw detector output row. Use only from <see cref="FaceDetectionService"/>.</summary>
    /// <param name="boundingBox">The pixel rectangle bounding the face in the source frame.</param>
    /// <param name="score">The detector's confidence score for this face.</param>
    /// <param name="rawRow">The 1x15 native detector output row backing this face; ownership transfers to this instance.</param>
    internal DetectedFace(Rectangle boundingBox, float score, Mat rawRow)
    {
        BoundingBox = boundingBox;
        Score = score;
        RawRow = rawRow;
    }

    /// <summary>Releases the native detector output row backing this face.</summary>
    public void Dispose() => RawRow.Dispose();
}
