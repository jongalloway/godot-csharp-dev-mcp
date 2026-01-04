namespace GodotCSharpDevMcp.Core.Models;

/// <summary>
/// Represents a single search match.
/// </summary>
public sealed class SearchMatch
{
    /// <summary>
    /// Relative path from workspace root.
    /// </summary>
    public required string RelativePath { get; init; }

    /// <summary>
    /// Line number (1-based) where the match was found.
    /// </summary>
    public required int LineNumber { get; init; }

    /// <summary>
    /// Column number (1-based) where the match starts.
    /// </summary>
    public required int ColumnNumber { get; init; }

    /// <summary>
    /// The matched line content.
    /// </summary>
    public required string Line { get; init; }

    /// <summary>
    /// Optional context lines before the match.
    /// </summary>
    public string[]? ContextBefore { get; init; }

    /// <summary>
    /// Optional context lines after the match.
    /// </summary>
    public string[]? ContextAfter { get; init; }
}
