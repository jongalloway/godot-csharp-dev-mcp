namespace GodotCSharpDevMcp.Core.Models;

/// <summary>
/// Represents a file or directory entry in the project.
/// </summary>
public sealed class FileSystemEntry
{
    /// <summary>
    /// Relative path from the workspace root.
    /// </summary>
    public required string RelativePath { get; init; }

    /// <summary>
    /// Type of entry (file or directory).
    /// </summary>
    public required FileSystemEntryType Type { get; init; }

    /// <summary>
    /// Size of the file in bytes. Null for directories.
    /// </summary>
    public long? SizeBytes { get; init; }

    /// <summary>
    /// Last modified timestamp (UTC). Optional.
    /// </summary>
    public DateTime? LastModifiedUtc { get; init; }
}

/// <summary>
/// Type of file system entry.
/// </summary>
public enum FileSystemEntryType
{
    File,
    Directory
}
