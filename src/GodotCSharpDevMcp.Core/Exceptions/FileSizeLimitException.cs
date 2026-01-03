namespace GodotCSharpDevMcp.Core.Exceptions;

/// <summary>
/// Exception thrown when a file size limit is exceeded.
/// </summary>
public sealed class FileSizeLimitException : Exception
{
    /// <summary>
    /// Error code for file size limit violations.
    /// </summary>
    public const string ErrorCode = "FILE_SIZE_LIMIT_EXCEEDED";

    /// <summary>
    /// Gets the error code for this exception.
    /// </summary>
    public string Code { get; }

    /// <summary>
    /// Gets the actual file size in bytes.
    /// </summary>
    public long ActualSize { get; }

    /// <summary>
    /// Gets the maximum allowed file size in bytes.
    /// </summary>
    public long MaxSize { get; }

    /// <summary>
    /// Initializes a new instance of the <see cref="FileSizeLimitException"/> class.
    /// </summary>
    /// <param name="message">The error message.</param>
    /// <param name="actualSize">The actual file size in bytes.</param>
    /// <param name="maxSize">The maximum allowed file size in bytes.</param>
    public FileSizeLimitException(string message, long actualSize, long maxSize)
        : base(message)
    {
        Code = ErrorCode;
        ActualSize = actualSize;
        MaxSize = maxSize;
    }
}
