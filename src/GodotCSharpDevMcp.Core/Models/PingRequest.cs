using System.Text.Json.Serialization;

namespace GodotCSharpDevMcp.Core.Models;

/// <summary>
/// Request for the ping tool.
/// </summary>
public sealed class PingRequest
{
    /// <summary>
    /// Optional message to echo back in the response.
    /// </summary>
    [JsonPropertyName("message")]
    public string? Message { get; init; }
}
