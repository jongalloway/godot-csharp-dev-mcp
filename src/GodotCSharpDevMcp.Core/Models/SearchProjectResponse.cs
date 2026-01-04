namespace GodotCSharpDevMcp.Core.Models;

/// <summary>
/// Response model for search project operation.
/// </summary>
public sealed class SearchProjectResponse
{
    /// <summary>
    /// List of search matches sorted by path, then line number.
    /// </summary>
    public required SearchMatch[] Matches { get; init; }

    /// <summary>
    /// Total number of matches found (before truncation).
    /// </summary>
    public required int TotalMatches { get; init; }

    /// <summary>
    /// Whether the results were truncated due to MaxResults limit.
    /// </summary>
    public required bool IsTruncated { get; init; }
}
