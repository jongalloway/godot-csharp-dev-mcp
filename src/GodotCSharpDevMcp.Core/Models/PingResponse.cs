using System.Text.Json.Serialization;

namespace GodotCSharpDevMcp.Core.Models;

/// <summary>
/// Response from the ping tool.
/// </summary>
public sealed class PingResponse
{
    /// <summary>
    /// Echo of the input message, or a default message if none provided.
    /// </summary>
    [JsonPropertyName("message")]
    public required string Message { get; init; }

    /// <summary>
    /// Server timestamp in UTC.
    /// </summary>
    [JsonPropertyName("timestamp")]
    public required string Timestamp { get; init; }
}
