namespace FacialRecognitionSystem.Core.Models;

/// <summary>
/// A person who has been enrolled in the <see cref="FacialRecognitionSystem.Core.Storage.FaceDatabase"/>,
/// identified by name and represented by a single face embedding vector.
/// </summary>
public sealed class EnrolledFace
{
    /// <summary>The display name of the enrolled person, used as the unique key for lookup and removal.</summary>
    public required string Name { get; set; }

    /// <summary>
    /// The face embedding vector produced by <see cref="FacialRecognitionSystem.Core.Recognition.FaceEmbeddingService.GetEmbedding"/>
    /// at enrollment time. Compared against embeddings of detected faces via cosine similarity to identify this person.
    /// </summary>
    public required float[] Embedding { get; set; }

    /// <summary>The UTC timestamp at which this person was enrolled. Defaults to the moment the instance is created.</summary>
    public DateTimeOffset EnrolledAt { get; set; } = DateTimeOffset.UtcNow;
}
