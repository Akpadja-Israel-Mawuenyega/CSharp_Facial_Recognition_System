using System.Text.Json;
using FacialRecognitionSystem.Core.Models;

namespace FacialRecognitionSystem.Core.Storage;

/// <summary>
/// Persists enrolled faces to a JSON file on disk and provides in-memory access to them.
/// </summary>
public sealed class FaceDatabase
{
    /// <summary>The absolute path to the JSON file backing this database.</summary>
    private readonly string _filePath;

    /// <summary>The in-memory cache of enrolled faces, kept in sync with the file on disk.</summary>
    private readonly List<EnrolledFace> _faces = new();

    /// <summary>
    /// Creates a face database backed by the given file, loading any existing entries immediately.
    /// </summary>
    /// <param name="filePath">
    /// Path to the JSON file to read from and write to. If <see langword="null"/>, defaults to
    /// <c>%AppData%/FacialRecognitionSystem/faces.json</c>.
    /// </param>
    public FaceDatabase(string? filePath = null)
    {
        _filePath = filePath ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "FacialRecognitionSystem", "faces.json");
        Load();
    }

    /// <summary>Returns all currently enrolled faces.</summary>
    /// <returns>A read-only view of the enrolled faces currently held in memory.</returns>
    public IReadOnlyList<EnrolledFace> GetAll() => _faces;

    /// <summary>
    /// Adds a newly enrolled face and persists the database to disk.
    /// </summary>
    /// <param name="face">The face to enroll.</param>
    public void Add(EnrolledFace face)
    {
        _faces.Add(face);
        Save();
    }

    /// <summary>
    /// Removes all enrolled faces with the given name and persists the database to disk if any were removed.
    /// </summary>
    /// <param name="name">The name of the enrolled person to remove.</param>
    /// <returns><see langword="true"/> if at least one matching face was removed; otherwise <see langword="false"/>.</returns>
    public bool Remove(string name)
    {
        var removed = _faces.RemoveAll(f => f.Name == name) > 0;
        if (removed) Save();
        return removed;
    }

    /// <summary>
    /// Reloads the in-memory cache from disk, discarding any unsaved in-memory state. If the backing file
    /// does not exist, the database is left empty.
    /// </summary>
    public void Load()
    {
        _faces.Clear();
        if (!File.Exists(_filePath)) return;

        var json = File.ReadAllText(_filePath);
        var loaded = JsonSerializer.Deserialize<List<EnrolledFace>>(json);
        if (loaded != null) _faces.AddRange(loaded);
    }

    /// <summary>
    /// Writes the current in-memory cache to disk as indented JSON, creating the containing directory if needed.
    /// </summary>
    public void Save()
    {
        var dir = Path.GetDirectoryName(_filePath);
        if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);

        var json = JsonSerializer.Serialize(_faces, new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(_filePath, json);
    }
}
