using FacialRecognitionSystem.Core.Models;

namespace FacialRecognitionSystem.Core.Recognition;

/// <summary>
/// Matches a face embedding against a set of enrolled faces to find the most likely identity.
/// </summary>
public sealed class FaceMatcher
{
    /// <summary>
    /// The default minimum cosine similarity score for a match to be accepted, calibrated for
    /// FaceRecognizerSF (SFace) embeddings. Matches scoring below this are reported as unknown.
    /// </summary>
    public const float DefaultCosineThreshold = 0.363f;

    /// <summary>The similarity function used to score a pair of embeddings, e.g. <see cref="FaceEmbeddingService.Compare"/>.</summary>
    private readonly Func<float[], float[], float> _similarity;

    /// <summary>The minimum similarity score required for a candidate match to be accepted rather than reported as unknown.</summary>
    private readonly float _threshold;

    /// <summary>
    /// Creates a matcher using the given similarity function and acceptance threshold.
    /// </summary>
    /// <param name="similarity">A function that scores how similar two embeddings are; higher means more similar.</param>
    /// <param name="threshold">The minimum score for a match to be accepted. Defaults to <see cref="DefaultCosineThreshold"/>.</param>
    public FaceMatcher(Func<float[], float[], float> similarity, float threshold = DefaultCosineThreshold)
    {
        _similarity = similarity;
        _threshold = threshold;
    }

    /// <summary>
    /// Finds the enrolled face whose embedding is most similar to the given embedding.
    /// </summary>
    /// <param name="embedding">The embedding vector to identify, typically from a just-detected face.</param>
    /// <param name="enrolledFaces">The candidate enrolled faces to compare against.</param>
    /// <returns>
    /// The name and score of the best-scoring enrolled face if its score meets the threshold; otherwise
    /// a <see langword="null"/> name paired with the best score found (which may be <see cref="float.MinValue"/>
    /// if <paramref name="enrolledFaces"/> is empty).
    /// </returns>
    public (string? Name, float Score) FindBestMatch(float[] embedding, IEnumerable<EnrolledFace> enrolledFaces)
    {
        string? bestName = null;
        var bestScore = float.MinValue;

        foreach (var face in enrolledFaces)
        {
            var score = _similarity(embedding, face.Embedding);
            if (score > bestScore)
            {
                bestScore = score;
                bestName = face.Name;
            }
        }

        return bestScore >= _threshold ? (bestName, bestScore) : (null, bestScore);
    }
}
