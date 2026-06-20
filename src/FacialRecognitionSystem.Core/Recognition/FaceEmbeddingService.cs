using System.Runtime.InteropServices;
using Emgu.CV;
using Emgu.CV.CvEnum;
using Emgu.CV.Dnn;

namespace FacialRecognitionSystem.Core.Recognition;

/// <summary>
/// Converts a detected face into a fixed-length embedding vector using OpenCV's FaceRecognizerSF (SFace) ONNX
/// model, and compares embeddings to determine how likely two faces belong to the same person.
/// </summary>
public sealed class FaceEmbeddingService : IDisposable
{
    /// <summary>The underlying OpenCV SFace recognizer used for face alignment, feature extraction, and matching.</summary>
    private readonly FaceRecognizerSF _recognizer;

    /// <summary>
    /// Creates an embedding service backed by the given SFace ONNX model, running on CPU.
    /// </summary>
    /// <param name="modelPath">Path to the face_recognition_sface ONNX model file.</param>
    public FaceEmbeddingService(string modelPath)
    {
        _recognizer = new FaceRecognizerSF(modelPath, string.Empty, Emgu.CV.Dnn.Backend.Default, Emgu.CV.Dnn.Target.Cpu);
    }

    /// <summary>
    /// Aligns and crops a detected face from its source frame, then extracts its embedding vector.
    /// </summary>
    /// <param name="frame">The source frame the face was detected in.</param>
    /// <param name="face">The detected face to embed; its raw detector row is used to align the crop.</param>
    /// <returns>The face's embedding vector, suitable for comparison via <see cref="Compare"/>.</returns>
    public float[] GetEmbedding(Mat frame, DetectedFace face)
    {
        using var aligned = new Mat();
        _recognizer.AlignCrop(frame, face.RawRow, aligned);

        using var feature = new Mat();
        _recognizer.Feature(aligned, feature);

        var embedding = new float[feature.Cols];
        Marshal.Copy(feature.DataPointer, embedding, 0, embedding.Length);
        return embedding;
    }

    /// <summary>
    /// Compares two embedding vectors and returns their similarity.
    /// </summary>
    /// <param name="embeddingA">The first embedding vector.</param>
    /// <param name="embeddingB">The second embedding vector.</param>
    /// <returns>A cosine similarity score; higher values indicate the embeddings likely belong to the same person.</returns>
    public float Compare(float[] embeddingA, float[] embeddingB)
    {
        using var matA = ToRowMat(embeddingA);
        using var matB = ToRowMat(embeddingB);
        return (float)_recognizer.Match(matA, matB, FaceRecognizerSF.DisType.Cosine);
    }

    /// <summary>Copies a managed embedding vector into a single-row native <see cref="Mat"/> for use with the recognizer.</summary>
    /// <param name="data">The embedding vector to wrap.</param>
    /// <returns>A 1xN, 32-bit float <see cref="Mat"/> containing a copy of <paramref name="data"/>.</returns>
    private static Mat ToRowMat(float[] data)
    {
        var mat = new Mat(1, data.Length, DepthType.Cv32F, 1);
        Marshal.Copy(data, 0, mat.DataPointer, data.Length);
        return mat;
    }

    /// <summary>Releases the underlying native recognizer.</summary>
    public void Dispose() => _recognizer.Dispose();
}
