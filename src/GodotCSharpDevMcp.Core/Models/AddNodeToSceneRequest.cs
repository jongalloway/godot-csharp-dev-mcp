using System.ComponentModel;
using System.Text.Json.Serialization;

namespace GodotCSharpDevMcp.Core.Models;

/// <summary>
/// Request to add a node to a .tscn scene file.
/// </summary>
public sealed class AddNodeToSceneRequest
{
    /// <summary>
    /// Path to the scene file (relative to workspace root).
    /// </summary>
    [JsonPropertyName("scenePath")]
    [Description("Path to the .tscn scene file (relative to workspace root).")]
    public required string ScenePath { get; init; }

    /// <summary>
    /// Parent node path (e.g., "." for root, "Player" for direct child, "Player/Sprite" for nested).
    /// </summary>
    [JsonPropertyName("parentNodePath")]
    [Description("Parent node path (e.g., '.' for root, 'Player' for child, 'Player/Sprite' for nested).")]
    public required string ParentNodePath { get; init; }

    /// <summary>
    /// Name of the new node to add.
    /// </summary>
    [JsonPropertyName("nodeName")]
    [Description("Name of the new node to add.")]
    public required string NodeName { get; init; }

    /// <summary>
    /// Type of the new node (e.g., "Node2D", "CharacterBody2D", "Sprite2D").
    /// </summary>
    [JsonPropertyName("nodeType")]
    [Description("Type of the new node (e.g., 'Node2D', 'CharacterBody2D', 'Sprite2D').")]
    public required string NodeType { get; init; }

    /// <summary>
    /// Optional properties for the node as key-value pairs (e.g., {"position": "Vector2(100, 200)"}).
    /// </summary>
    [JsonPropertyName("properties")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [Description("Optional properties for the node as key-value pairs (e.g., {\"position\": \"Vector2(100, 200)\"}).")]
    public Dictionary<string, string>? Properties { get; init; }
}
