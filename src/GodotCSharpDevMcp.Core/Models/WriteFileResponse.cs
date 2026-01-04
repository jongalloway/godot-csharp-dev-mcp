namespace GodotCSharpDevMcp.Core.Models;

/// <summary>
/// Response model for writing a file.
/// </summary>
public sealed class WriteFileResponse
{
    /// <summary>
    /// Number of bytes written.
    /// </summary>
    public required long BytesWritten { get; init; }

    /// <summary>
    /// Absolute path to the written file.
    /// </summary>
    public required string AbsolutePath { get; init; }
}
