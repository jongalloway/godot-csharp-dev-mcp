namespace GodotCSharpDevMcp.Core.Models;

/// <summary>
/// Request to create a new Godot scene file (.tscn).
/// </summary>
public sealed class CreateSceneRequest
{
    /// <summary>
    /// Relative path to the scene file (e.g., "scenes/MainMenu.tscn").
    /// Must end with .tscn extension.
    /// </summary>
    public required string Path { get; init; }

    /// <summary>
    /// Name of the root node (e.g., "MainMenu", "Player", "GameWorld").
    /// </summary>
    public required string RootNodeName { get; init; }

    /// <summary>
    /// Type of the root node (e.g., "Node", "Node2D", "Node3D", "Control").
    /// </summary>
    public required string RootNodeType { get; init; }

    /// <summary>
    /// Optional list of child nodes to add to the scene.
    /// </summary>
    public List<SceneNode>? ChildNodes { get; init; }
}

/// <summary>
/// Represents a node to be added to a scene.
/// </summary>
public sealed class SceneNode
{
    /// <summary>
    /// Name of the node.
    /// </summary>
    public required string Name { get; init; }

    /// <summary>
    /// Type of the node (e.g., "Sprite2D", "Label", "CollisionShape2D").
    /// </summary>
    public required string Type { get; init; }

    /// <summary>
    /// Parent path (use "." for root node).
    /// </summary>
    public string Parent { get; init; } = ".";

    /// <summary>
    /// Optional properties for the node as a dictionary with property names as keys and values as strings
    /// (e.g., key: "position", value: "Vector2(100, 100)").
    /// </summary>
    public Dictionary<string, string>? Properties { get; init; }
}
