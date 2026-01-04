namespace GodotCSharpDevMcp.Core.Models;

/// <summary>
/// Request model for reading a file.
/// </summary>
public sealed class ReadFileRequest
{
    /// <summary>
    /// Relative path to the file from the workspace root.
    /// </summary>
    public required string Path { get; init; }

    /// <summary>
    /// Optional starting byte offset for partial reads.
    /// If specified with Length, reads a byte range.
    /// Cannot be used with StartLine/EndLine.
    /// </summary>
    public long? Offset { get; init; }

    /// <summary>
    /// Optional number of bytes to read from Offset.
    /// Requires Offset to be specified.
    /// </summary>
    public long? Length { get; init; }

    /// <summary>
    /// Optional starting line number (1-based) for line-based reads.
    /// If specified with EndLine, reads a line range.
    /// Cannot be used with Offset/Length.
    /// </summary>
    public int? StartLine { get; init; }

    /// <summary>
    /// Optional ending line number (1-based, inclusive) for line-based reads.
    /// Requires StartLine to be specified.
    /// </summary>
    public int? EndLine { get; init; }

    /// <summary>
    /// Maximum number of bytes to read. Defaults to server configuration limit.
    /// </summary>
    public long? MaxBytes { get; init; }
}
