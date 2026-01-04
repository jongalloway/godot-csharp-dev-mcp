namespace GodotCSharpDevMcp.Core.Models;

/// <summary>
/// Response from creating a scene file.
/// </summary>
public sealed class CreateSceneResponse
{
    /// <summary>
    /// Absolute path to the created scene file.
    /// </summary>
    public required string AbsolutePath { get; init; }

    /// <summary>
    /// Relative path from workspace root.
    /// </summary>
    public required string RelativePath { get; init; }

    /// <summary>
    /// Number of bytes written.
    /// </summary>
    public required long BytesWritten { get; init; }

    /// <summary>
    /// Total number of nodes in the scene (including root).
    /// </summary>
    public required int NodeCount { get; init; }
}
