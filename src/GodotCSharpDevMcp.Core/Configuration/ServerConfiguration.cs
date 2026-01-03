namespace GodotCSharpDevMcp.Core.Configuration;

/// <summary>
/// Configuration for the MCP server, defining safety boundaries and operational limits.
/// </summary>
public sealed class ServerConfiguration
{
    /// <summary>
    /// Default maximum file size for read/write operations (10 MB).
    /// </summary>
    public const long DefaultMaxFileSizeBytes = 10 * 1024 * 1024;

    /// <summary>
    /// Gets the absolute path to the workspace root directory.
    /// All file operations must be contained within this directory.
    /// </summary>
    public required string WorkspaceRoot { get; init; }

    /// <summary>
    /// Gets a value indicating whether the server is in read-only mode.
    /// When true, all write operations will be rejected.
    /// </summary>
    public bool ReadOnlyMode { get; init; }

    /// <summary>
    /// Gets the maximum file size in bytes for read/write operations.
    /// </summary>
    public long MaxFileSizeBytes { get; init; } = DefaultMaxFileSizeBytes;

    /// <summary>
    /// Gets the optional allowlist of file patterns (glob-style).
    /// If specified, only files matching these patterns can be accessed.
    /// </summary>
    public IReadOnlyList<string>? AllowlistPatterns { get; init; }

    /// <summary>
    /// Gets the optional denylist of file patterns (glob-style).
    /// Files matching these patterns will be rejected even if they match the allowlist.
    /// </summary>
    public IReadOnlyList<string>? DenylistPatterns { get; init; }

    /// <summary>
    /// Validates the configuration and throws if invalid.
    /// </summary>
    /// <exception cref="ArgumentException">Thrown when configuration is invalid.</exception>
    public void Validate()
    {
        if (string.IsNullOrWhiteSpace(WorkspaceRoot))
        {
            throw new ArgumentException("WorkspaceRoot is required and cannot be empty.", nameof(WorkspaceRoot));
        }

        if (!Path.IsPathFullyQualified(WorkspaceRoot))
        {
            throw new ArgumentException($"WorkspaceRoot must be an absolute path. Got: {WorkspaceRoot}", nameof(WorkspaceRoot));
        }

        if (!Directory.Exists(WorkspaceRoot))
        {
            throw new ArgumentException($"WorkspaceRoot directory does not exist: {WorkspaceRoot}", nameof(WorkspaceRoot));
        }

        if (MaxFileSizeBytes <= 0)
        {
            throw new ArgumentException($"MaxFileSizeBytes must be positive. Got: {MaxFileSizeBytes}", nameof(MaxFileSizeBytes));
        }
    }
}
