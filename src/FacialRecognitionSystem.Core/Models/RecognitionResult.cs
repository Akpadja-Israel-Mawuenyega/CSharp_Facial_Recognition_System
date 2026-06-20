using System.Drawing;

namespace FacialRecognitionSystem.Core.Models;

/// <summary>
/// The outcome of matching a single detected face against the enrolled face database:
/// where the face is in the frame, who it was matched to (if anyone), and how confident the match is.
/// </summary>
public sealed class RecognitionResult
{
    /// <summary>The pixel rectangle, in frame coordinates, that bounds the detected face.</summary>
    public required Rectangle BoundingBox { get; init; }

    /// <summary>
    /// The name of the enrolled person this face was matched to, or <see langword="null"/> if no
    /// enrolled face scored above the matching threshold (an "Unknown" face).
    /// </summary>
    public string? Name { get; init; }

    /// <summary>The cosine similarity score of the best match, regardless of whether it cleared the threshold.</summary>
    public float Score { get; init; }
}
