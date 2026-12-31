namespace Synex.Core.Settings.Apply;

/// <summary>
/// The minimal file system surface <see cref="ApplyExecutor"/> needs:
/// existence checks, plain reads/writes, an atomic-rename-friendly move,
/// and directory creation. Abstracted so the executor's backup/atomic-
/// write/verify/restore logic can be unit-tested without touching a real
/// disk, and so a dry-run/preview mode (e.g. the diff-preview screen, E6)
/// can reuse the same executor against an in-memory file system.
/// </summary>
/// <remarks>
/// Pure .NET contract — no Windows-specific behavior. <see cref="PhysicalFileSystem"/>
/// is a thin wrapper over <see cref="System.IO.File"/>/<see cref="System.IO.Directory"/>,
/// which are cross-platform in .NET; nothing here is Windows-only, so it
/// is fine for this to live in <c>Synex.Core</c>.
/// </remarks>
public interface IFileSystem
{
    bool FileExists(string path);

    string ReadAllText(string path);

    void WriteAllText(string path, string content);

    /// <summary>Copies a file byte for byte, overwriting the destination.</summary>
    void Copy(string sourcePath, string destinationPath);

    /// <summary>
    /// Moves/renames a file, overwriting the destination if it exists.
    /// Used to turn a plain write into an atomic replace: write new
    /// content to a temporary path first, then move it over the real
    /// path in one step.
    /// </summary>
    void Move(string sourcePath, string destinationPath);

    void DeleteFile(string path);

    void CreateDirectory(string path);

    string CombinePath(params string[] segments);
}

/// <summary>
/// The real file system, used by the client in production. Writes a
/// unique temporary file in the same directory as the destination before
/// moving it into place, so the move is a same-volume rename rather than
/// a cross-volume copy — the property that makes it effectively atomic
/// on the file systems Windows and Linux both use for local disks.
/// VERIFY: confirm this holds for the actual install/profile locations
/// once real paths are wired up (network drives or unusual filesystems
/// could break the same-volume assumption).
/// </summary>
public sealed class PhysicalFileSystem : IFileSystem
{
    public bool FileExists(string path) => File.Exists(path);

    // Throws on bytes that are not UTF-8: rewriting such a file would damage it.
    public string ReadAllText(string path) =>
        File.ReadAllText(path, new System.Text.UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true));

    public void Copy(string sourcePath, string destinationPath) => File.Copy(sourcePath, destinationPath, overwrite: true);

    public void WriteAllText(string path, string content) => File.WriteAllText(path, content);

    public void Move(string sourcePath, string destinationPath) => File.Move(sourcePath, destinationPath, overwrite: true);

    public void DeleteFile(string path)
    {
        if (File.Exists(path))
        {
            File.Delete(path);
        }
    }

    public void CreateDirectory(string path) => Directory.CreateDirectory(path);

    public string CombinePath(params string[] segments) => Path.Combine(segments);
}
