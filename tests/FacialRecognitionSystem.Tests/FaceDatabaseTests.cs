using FacialRecognitionSystem.Core.Models;
using FacialRecognitionSystem.Core.Storage;
using Xunit;

namespace FacialRecognitionSystem.Tests;

/// <summary>Tests for <see cref="FaceDatabase"/>'s persistence and lookup behavior.</summary>
public class FaceDatabaseTests
{
    /// <summary>Generates a unique temp file path for a test's database, so tests can't collide with each other.</summary>
    /// <returns>A unique path under the OS temp directory ending in <c>.json</c>.</returns>
    private static string TempFilePath() => Path.Combine(Path.GetTempPath(), $"faces_{Guid.NewGuid():N}.json");

    /// <summary>Verifies an added face is still present, with its embedding intact, after reloading the database from disk.</summary>
    [Fact]
    public void Add_PersistsAcrossReload()
    {
        var path = TempFilePath();
        try
        {
            var db = new FaceDatabase(path);
            db.Add(new EnrolledFace { Name = "Alice", Embedding = [0.1f, 0.2f, 0.3f] });

            var reloaded = new FaceDatabase(path);

            Assert.Single(reloaded.GetAll());
            Assert.Equal("Alice", reloaded.GetAll()[0].Name);
            Assert.Equal(new float[] { 0.1f, 0.2f, 0.3f }, reloaded.GetAll()[0].Embedding);
        }
        finally
        {
            File.Delete(path);
        }
    }

    /// <summary>Verifies removing a face by name deletes only that entry and the change survives a reload.</summary>
    [Fact]
    public void Remove_DeletesMatchingNameAndPersists()
    {
        var path = TempFilePath();
        try
        {
            var db = new FaceDatabase(path);
            db.Add(new EnrolledFace { Name = "Alice", Embedding = [0.1f] });
            db.Add(new EnrolledFace { Name = "Bob", Embedding = [0.2f] });

            var removed = db.Remove("Alice");

            Assert.True(removed);
            var reloaded = new FaceDatabase(path);
            Assert.Single(reloaded.GetAll());
            Assert.Equal("Bob", reloaded.GetAll()[0].Name);
        }
        finally
        {
            File.Delete(path);
        }
    }

    /// <summary>Verifies removing a name that was never enrolled reports failure rather than throwing.</summary>
    [Fact]
    public void Remove_ReturnsFalseWhenNameNotFound()
    {
        var path = TempFilePath();
        try
        {
            var db = new FaceDatabase(path);
            Assert.False(db.Remove("Nobody"));
        }
        finally
        {
            File.Delete(path);
        }
    }

    /// <summary>Verifies opening a database whose backing file does not yet exist starts empty instead of throwing.</summary>
    [Fact]
    public void Load_OfMissingFile_StartsEmpty()
    {
        var db = new FaceDatabase(TempFilePath());
        Assert.Empty(db.GetAll());
    }
}
