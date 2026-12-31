using System.Collections.Immutable;

namespace Synex.Core.Settings.Apply;

/// <summary>Whether a planned file's rendered text differs from what is currently on disk.</summary>
public enum FilePlanStatus
{
    Unchanged,
    Modified,
}

/// <summary>
/// The planned outcome for one file: its original text, the text it
/// would become, which status that implies, and which selected settings
/// actually changed within it (for the diff-preview screen, step E6, and
/// for logging). <see cref="NewText"/> is ready to write as-is — the
/// apply executor (step B8) owns backup/atomic-write/verify, not text
/// generation.
/// </summary>
public sealed class FileChangePlan(
    DocumentKind kind,
    string originalText,
    string newText,
    FilePlanStatus status,
    ImmutableArray<SettingId> changedSettingIds)
{
    public DocumentKind Kind { get; } = kind;

    public string OriginalText { get; } = originalText;

    public string NewText { get; } = newText;

    public FilePlanStatus Status { get; } = status;

    /// <summary>Selected settings in this file whose value actually differs between current and target.</summary>
    public ImmutableArray<SettingId> ChangedSettingIds { get; } = changedSettingIds;
}

/// <summary>The full plan across every file handed to <see cref="ApplyPlanner"/>, one entry per file.</summary>
public sealed class ApplyPlan(ImmutableArray<FileChangePlan> files)
{
    public ImmutableArray<FileChangePlan> Files { get; } = files;

    public bool HasAnyChanges => Files.Any(file => file.Status == FilePlanStatus.Modified);

    public IEnumerable<FileChangePlan> ModifiedFiles => Files.Where(file => file.Status == FilePlanStatus.Modified);
}
