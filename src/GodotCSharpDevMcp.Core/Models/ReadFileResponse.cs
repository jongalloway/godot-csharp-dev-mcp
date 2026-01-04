namespace GodotCSharpDevMcp.Core.Models;

/// <summary>
/// Response model for reading a file.
/// </summary>
public sealed class ReadFileResponse
{
    /// <summary>
    /// The file content as UTF-8 text.
    /// </summary>
    public required string Content { get; init; }

    /// <summary>
    /// Number of bytes read.
    /// </summary>
    public required long BytesRead { get; init; }

    /// <summary>
    /// Total size of the file in bytes.
    /// </summary>
    public required long TotalFileSize { get; init; }

    /// <summary>
    /// Whether the content was truncated due to size limits.
    /// </summary>
    public bool IsTruncated { get; init; }
}
