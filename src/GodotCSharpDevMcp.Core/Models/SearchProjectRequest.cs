namespace GodotCSharpDevMcp.Core.Models;

/// <summary>
/// Request model for searching project files.
/// </summary>
public sealed class SearchProjectRequest
{
    /// <summary>
    /// Query string to search for.
    /// </summary>
    public required string Query { get; init; }

    /// <summary>
    /// Whether to use regex mode (default: false for literal search).
    /// </summary>
    public bool UseRegex { get; init; }

    /// <summary>
    /// Case-insensitive search (default: false).
    /// </summary>
    public bool IgnoreCase { get; init; }

    /// <summary>
    /// Include glob patterns (e.g., "*.cs", "**/*.tscn").
    /// If empty, all files are searched.
    /// </summary>
    public string[]? IncludePatterns { get; init; }

    /// <summary>
    /// Exclude glob patterns (e.g., "bin/**", "obj/**").
    /// </summary>
    public string[]? ExcludePatterns { get; init; }

    /// <summary>
    /// Maximum number of results to return. Null means unlimited.
    /// </summary>
    public int? MaxResults { get; init; }

    /// <summary>
    /// Number of context lines before and after each match (default: 0).
    /// </summary>
    public int ContextLines { get; init; }
}
