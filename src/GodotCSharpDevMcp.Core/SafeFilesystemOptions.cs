namespace GodotCSharpDevMcp.Core;

/// <summary>
/// Configuration options for the SafeFilesystemService.
/// </summary>
public sealed class SafeFilesystemOptions
{
    /// <summary>
    /// The absolute workspace root path. All file operations are scoped to this directory.
    /// </summary>
    public required string WorkspaceRoot { get; init; }

    /// <summary>
    /// When true, all write operations will fail with an error.
    /// </summary>
    public bool ReadOnly { get; init; }

    /// <summary>
    /// Default directory exclusion patterns (glob-style).
    /// Defaults to .git, bin, obj, and other common build/temporary directories.
    /// Pattern matching is case-insensitive.
    /// </summary>
    public IReadOnlyList<string> DefaultExcludePatterns { get; init; } = new[]
    {
        ".git",
        "**/bin",
        "**/obj",
        ".vs",
        ".vscode",
        "node_modules",
        ".godot"
    };
}
