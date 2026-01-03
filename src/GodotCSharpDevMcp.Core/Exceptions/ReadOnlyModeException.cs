namespace GodotCSharpDevMcp.Core.Exceptions;

/// <summary>
/// Exception thrown when a write operation is attempted while the server is in read-only mode.
/// </summary>
public sealed class ReadOnlyModeException : Exception
{
    /// <summary>
    /// Error code for read-only mode violations.
    /// </summary>
    public const string ErrorCode = "READ_ONLY_MODE";

    /// <summary>
    /// Gets the error code for this exception.
    /// </summary>
    public string Code { get; }

    /// <summary>
    /// Initializes a new instance of the <see cref="ReadOnlyModeException"/> class.
    /// </summary>
    /// <param name="message">The error message.</param>
    public ReadOnlyModeException(string message)
        : base(message)
    {
        Code = ErrorCode;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="ReadOnlyModeException"/> class.
    /// </summary>
    /// <param name="message">The error message.</param>
    /// <param name="innerException">The inner exception.</param>
    public ReadOnlyModeException(string message, Exception innerException)
        : base(message, innerException)
    {
        Code = ErrorCode;
    }
}
