namespace GodotCSharpDevMcp.Core.Models;

/// <summary>
/// Request model for creating a Godot C# script.
/// </summary>
public sealed class CreateCsharpScriptRequest
{
    /// <summary>
    /// Relative path to the script file from the workspace root (must end with .cs).
    /// </summary>
    public required string Path { get; init; }

    /// <summary>
    /// The class name for the script.
    /// </summary>
    public required string ClassName { get; init; }

    /// <summary>
    /// The base type the class inherits from (e.g., "Node", "Node2D", "CharacterBody2D").
    /// </summary>
    public required string BaseType { get; init; }

    /// <summary>
    /// Optional namespace for the script. If not provided, no namespace will be used.
    /// </summary>
    public string? Namespace { get; init; }

    /// <summary>
    /// Whether to generate a _Ready method stub.
    /// Default is false.
    /// </summary>
    public bool GenerateReady { get; init; } = false;

    /// <summary>
    /// Whether to generate a _Process method stub.
    /// Default is false.
    /// </summary>
    public bool GenerateProcess { get; init; } = false;

    /// <summary>
    /// Whether to create parent directories if they don't exist.
    /// Default is true.
    /// </summary>
    public bool CreateParents { get; init; } = true;
}
