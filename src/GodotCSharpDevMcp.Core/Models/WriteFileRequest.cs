namespace GodotCSharpDevMcp.Core.Models;

/// <summary>
/// Request model for writing a file.
/// </summary>
public sealed class WriteFileRequest
{
    /// <summary>
    /// Relative path to the file from the workspace root.
    /// </summary>
    public required string Path { get; init; }

    /// <summary>
    /// The UTF-8 text content to write.
    /// </summary>
    public required string Content { get; init; }

    /// <summary>
    /// Whether to create parent directories if they don't exist.
    /// Default is true.
    /// </summary>
    public bool CreateParents { get; init; } = true;
}
