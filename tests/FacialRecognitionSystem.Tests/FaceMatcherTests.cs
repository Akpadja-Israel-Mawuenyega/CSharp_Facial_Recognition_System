using FacialRecognitionSystem.Core.Models;
using FacialRecognitionSystem.Core.Recognition;
using Xunit;

namespace FacialRecognitionSystem.Tests;

/// <summary>Tests for <see cref="FaceMatcher"/>'s best-match selection and threshold behavior.</summary>
public class FaceMatcherTests
{
    /// <summary>
    /// Plain cosine similarity, standing in for FaceRecognizerSF.Match in tests.
    /// </summary>
    /// <param name="a">The first embedding vector.</param>
    /// <param name="b">The second embedding vector.</param>
    /// <returns>The cosine similarity between <paramref name="a"/> and <paramref name="b"/>.</returns>
    private static float CosineSimilarity(float[] a, float[] b)
    {
        float dot = 0, normA = 0, normB = 0;
        for (var i = 0; i < a.Length; i++)
        {
            dot += a[i] * b[i];
            normA += a[i] * a[i];
            normB += b[i] * b[i];
        }
        return dot / (MathF.Sqrt(normA) * MathF.Sqrt(normB));
    }

    /// <summary>Verifies the matcher returns the enrolled face with the highest similarity score, when it clears the threshold.</summary>
    [Fact]
    public void FindBestMatch_ReturnsClosestEnrolledFaceAboveThreshold()
    {
        var matcher = new FaceMatcher(CosineSimilarity, threshold: 0.9f);
        var enrolled = new[]
        {
            new EnrolledFace { Name = "Alice", Embedding = [1f, 0f, 0f] },
            new EnrolledFace { Name = "Bob", Embedding = [0f, 1f, 0f] },
        };

        var (name, score) = matcher.FindBestMatch([1f, 0f, 0f], enrolled);

        Assert.Equal("Alice", name);
        Assert.Equal(1f, score, precision: 5);
    }

    /// <summary>Verifies the matcher reports no match (null name) when the best candidate's score falls below the threshold.</summary>
    [Fact]
    public void FindBestMatch_ReturnsNullWhenBelowThreshold()
    {
        var matcher = new FaceMatcher(CosineSimilarity, threshold: 0.9f);
        var enrolled = new[]
        {
            new EnrolledFace { Name = "Alice", Embedding = [1f, 0f, 0f] },
        };

        var (name, _) = matcher.FindBestMatch([0f, 1f, 0f], enrolled);

        Assert.Null(name);
    }

    /// <summary>Verifies matching against an empty enrolled set reports no match instead of throwing.</summary>
    [Fact]
    public void FindBestMatch_ReturnsNullWhenNoEnrolledFaces()
    {
        var matcher = new FaceMatcher(CosineSimilarity);

        var (name, _) = matcher.FindBestMatch([1f, 0f, 0f], []);

        Assert.Null(name);
    }
}
