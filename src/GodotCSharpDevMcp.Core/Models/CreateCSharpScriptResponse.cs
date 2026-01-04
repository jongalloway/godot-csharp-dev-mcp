namespace GodotCSharpDevMcp.Core.Models;

/// <summary>
/// Response model for creating a C# script.
/// </summary>
public sealed class CreateCsharpScriptResponse
{
    /// <summary>
    /// Absolute path to the created script file.
    /// </summary>
    public required string AbsolutePath { get; init; }

    /// <summary>
    /// Number of bytes written.
    /// </summary>
    public required long BytesWritten { get; init; }

    /// <summary>
    /// The class name of the generated script.
    /// </summary>
    public required string ClassName { get; init; }

    /// <summary>
    /// The base type the class inherits from.
    /// </summary>
    public required string BaseType { get; init; }

    /// <summary>
    /// Informational message about the created script.
    /// </summary>
    public required string Message { get; init; }
}
