namespace GodotCSharpDevMcp.Core.Models;

/// <summary>
/// Response model for listing project files.
/// </summary>
public sealed class ListProjectFilesResponse
{
    /// <summary>
    /// List of file system entries, stably sorted.
    /// </summary>
    public required FileSystemEntry[] Entries { get; init; }

    /// <summary>
    /// Total number of entries found (may be more than returned if MaxResults was specified).
    /// </summary>
    public required int TotalCount { get; init; }

    /// <summary>
    /// Whether the results were truncated due to MaxResults.
    /// </summary>
    public required bool IsTruncated { get; init; }
}
