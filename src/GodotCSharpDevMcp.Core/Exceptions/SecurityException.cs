namespace GodotCSharpDevMcp.Core.Exceptions;

/// <summary>
/// Exception thrown when a security boundary is violated, such as attempting to access
/// a path outside the configured workspace root.
/// </summary>
public sealed class SecurityException : Exception
{
    /// <summary>
    /// Error code for security violations.
    /// </summary>
    public const string ErrorCode = "SECURITY_VIOLATION";

    /// <summary>
    /// Gets the error code for this exception.
    /// </summary>
    public string Code { get; }

    /// <summary>
    /// Initializes a new instance of the <see cref="SecurityException"/> class.
    /// </summary>
    /// <param name="message">The error message.</param>
    public SecurityException(string message)
        : base(message)
    {
        Code = ErrorCode;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="SecurityException"/> class.
    /// </summary>
    /// <param name="message">The error message.</param>
    /// <param name="innerException">The inner exception.</param>
    public SecurityException(string message, Exception innerException)
        : base(message, innerException)
    {
        Code = ErrorCode;
    }
}
