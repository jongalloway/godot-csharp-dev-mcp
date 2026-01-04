using System.Text.Json.Serialization;

namespace GodotCSharpDevMcp.Core.Models;

/// <summary>
/// Response from adding a node to a scene file.
/// </summary>
public sealed class AddNodeToSceneResponse
{
    /// <summary>
    /// Path to the modified scene file.
    /// </summary>
    [JsonPropertyName("scenePath")]
    public required string ScenePath { get; init; }

    /// <summary>
    /// Name of the added node.
    /// </summary>
    [JsonPropertyName("nodeName")]
    public required string NodeName { get; init; }

    /// <summary>
    /// Full node path of the added node.
    /// </summary>
    [JsonPropertyName("nodeFullPath")]
    public required string NodeFullPath { get; init; }

    /// <summary>
    /// Message describing the operation result.
    /// </summary>
    [JsonPropertyName("message")]
    public required string Message { get; init; }
}
