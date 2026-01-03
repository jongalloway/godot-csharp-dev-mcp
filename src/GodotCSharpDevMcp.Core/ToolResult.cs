using System.Text.Json.Serialization;

namespace GodotCSharpDevMcp.Core;

/// <summary>
/// Standard envelope for tool results that can represent either success or failure.
/// </summary>
/// <typeparam name="T">The type of the success data.</typeparam>
public sealed class ToolResult<T>
{
    /// <summary>
    /// Indicates whether the operation succeeded.
    /// </summary>
    [JsonPropertyName("success")]
    public required bool Success { get; init; }

    /// <summary>
    /// The data returned on success. Null if the operation failed.
    /// </summary>
    [JsonPropertyName("data")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public T? Data { get; init; }

    /// <summary>
    /// The error details if the operation failed. Null if the operation succeeded.
    /// </summary>
    [JsonPropertyName("error")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public ToolError? Error { get; init; }

    /// <summary>
    /// Creates a successful result with the specified data.
    /// </summary>
    public static ToolResult<T> Ok(T data)
    {
        return new ToolResult<T>
        {
            Success = true,
            Data = data,
            Error = null
        };
    }

    /// <summary>
    /// Creates a failed result with the specified error.
    /// </summary>
    public static ToolResult<T> Fail(ToolError error)
    {
        return new ToolResult<T>
        {
            Success = false,
            Data = default,
            Error = error
        };
    }

    /// <summary>
    /// Creates a failed result from an error code and message.
    /// </summary>
    public static ToolResult<T> Fail(ToolErrorCode code, string message, object? details = null)
    {
        return Fail(ToolError.Create(code, message, details));
    }

    /// <summary>
    /// Creates a failed result from an exception.
    /// </summary>
    public static ToolResult<T> Fail(Exception exception, bool includeStackTrace = false)
    {
        return Fail(ToolError.FromException(exception, includeStackTrace));
    }
}
