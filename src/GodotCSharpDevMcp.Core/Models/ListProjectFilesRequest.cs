namespace GodotCSharpDevMcp.Core.Models;

/// <summary>
/// Request model for listing project files.
/// </summary>
public sealed class ListProjectFilesRequest
{
    /// <summary>
    /// Optional relative path root (default: workspace root).
    /// </summary>
    public string? RelativeRoot { get; init; }

    /// <summary>
    /// Include glob patterns (e.g., "*.cs", "**/*.tscn").
    /// If empty, all files are included.
    /// </summary>
    public string[]? IncludePatterns { get; init; }

    /// <summary>
    /// Exclude glob patterns (e.g., "bin/**", "obj/**").
    /// </summary>
    public string[]? ExcludePatterns { get; init; }

    /// <summary>
    /// Maximum directory depth to traverse. Null means unlimited.
    /// </summary>
    public int? MaxDepth { get; init; }

    /// <summary>
    /// Maximum number of results to return. Null means unlimited.
    /// </summary>
    public int? MaxResults { get; init; }

    /// <summary>
    /// Include last modified timestamp in results.
    /// </summary>
    public bool IncludeModifiedTime { get; init; }
}
