namespace Synex.Core.Settings.Apply;

/// <summary>
/// An in-memory <see cref="IFileSystem"/>: no real disk access, so tests
/// can exercise <see cref="ApplyExecutor"/>'s backup/atomic-write/verify/
/// restore flow deterministically, including failure cases, without
/// writing real files. Paths are plain dictionary keys (compared
/// ordinally) rather than parsed as real OS paths.
/// </summary>
public sealed class InMemoryFileSystem : IFileSystem
{
    private readonly Dictionary<string, string> _files = new(StringComparer.Ordinal);
    private readonly HashSet<string> _directories = new(StringComparer.Ordinal);

    /// <summary>
    /// When set, <see cref="Move"/> throws this exception instead of
    /// moving, for any destination path this predicate matches — lets a
    /// test force a write failure partway through a multi-file apply and
    /// assert the rest of the run still behaves correctly.
    /// </summary>
    public Func<string, bool>? FailMoveToDestination { get; set; }

    /// <summary>
    /// When set, called right after a successful <see cref="Move"/> to
    /// optionally replace the destination's content — simulates
    /// something external corrupting the file between the write and
    /// <see cref="ApplyExecutor"/>'s verify step, to test that the
    /// verify/auto-restore path actually catches a mismatch.
    /// </summary>
    public Func<string, string, string>? TamperAfterMove { get; set; }

    /// <summary>Reading this path throws, to simulate a locked or unreadable file.</summary>
    public string? FailReadOf { get; set; }

    public void Seed(string path, string content) => _files[path] = content;

    public bool FileExists(string path) => _files.ContainsKey(path);

    public string ReadAllText(string path) =>
        path == FailReadOf ? throw new IOException("Simulated read failure.") :
        _files.TryGetValue(path, out var content) ? content : throw new FileNotFoundException($"No such file: '{path}'.", path);

    public void WriteAllText(string path, string content) => _files[path] = content;

    public void Copy(string sourcePath, string destinationPath) => _files[destinationPath] = ReadAllText(sourcePath);

    public void Move(string sourcePath, string destinationPath)
    {
        if (FailMoveToDestination?.Invoke(destinationPath) == true)
        {
            throw new IOException($"Simulated move failure for '{destinationPath}'.");
        }

        if (!_files.TryGetValue(sourcePath, out var content))
        {
            throw new FileNotFoundException($"No such file: '{sourcePath}'.", sourcePath);
        }

        _files.Remove(sourcePath);

        if (TamperAfterMove is not null)
        {
            content = TamperAfterMove(destinationPath, content);
        }

        _files[destinationPath] = content;
    }

    public void DeleteFile(string path) => _files.Remove(path);

    public void CreateDirectory(string path) => _directories.Add(path);

    public string CombinePath(params string[] segments) => string.Join('/', segments);
}
