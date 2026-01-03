namespace GodotCSharpDevMcp.Core;

/// <summary>
/// Standard error codes for tool failures.
/// </summary>
public enum ToolErrorCode
{
    /// <summary>
    /// Invalid input parameters provided to the tool.
    /// </summary>
    InvalidInput,

    /// <summary>
    /// Requested path is outside the workspace boundary.
    /// </summary>
    PathOutsideWorkspace,

    /// <summary>
    /// Operation failed because server is in read-only mode.
    /// </summary>
    ReadOnlyMode,

    /// <summary>
    /// Requested resource was not found.
    /// </summary>
    NotFound,

    /// <summary>
    /// An external tool (MSBuild, Godot CLI, etc.) failed.
    /// </summary>
    ExternalToolFailed,

    /// <summary>
    /// An unexpected internal error occurred.
    /// </summary>
    InternalError
}
