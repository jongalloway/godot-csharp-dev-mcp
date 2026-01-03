using System.Text.Json.Serialization;

namespace GodotCSharpDevMcp.Core;

/// <summary>
/// Represents a tool execution error with a standardized structure.
/// </summary>
public sealed class ToolError
{
    /// <summary>
    /// The error code identifying the type of failure.
    /// </summary>
    [JsonPropertyName("code")]
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public required ToolErrorCode Code { get; init; }

    /// <summary>
    /// Human-readable error message.
    /// </summary>
    [JsonPropertyName("message")]
    public required string Message { get; init; }

    /// <summary>
    /// Optional structured details providing additional context.
    /// </summary>
    [JsonPropertyName("details")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public object? Details { get; init; }

    /// <summary>
    /// Creates a new ToolError with the specified code and message.
    /// </summary>
    public static ToolError Create(ToolErrorCode code, string message, object? details = null)
    {
        return new ToolError
        {
            Code = code,
            Message = message,
            Details = details
        };
    }

    /// <summary>
    /// Creates a ToolError from an exception.
    /// Converts unknown exceptions to a stable error shape without exposing stack traces.
    /// </summary>
    public static ToolError FromException(Exception exception, bool includeStackTrace = false)
    {
        var stackTrace = exception.StackTrace;
        var details = includeStackTrace && !string.IsNullOrEmpty(stackTrace)
            ? new { StackTrace = stackTrace }
            : null;

        return new ToolError
        {
            Code = ToolErrorCode.InternalError,
            Message = exception.Message,
            Details = details
        };
    }
}
