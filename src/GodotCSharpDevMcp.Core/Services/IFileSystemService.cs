using GodotCSharpDevMcp.Core.Models;

namespace GodotCSharpDevMcp.Core.Services;

/// <summary>
/// Service for safe file system operations with workspace boundary enforcement.
/// </summary>
public interface IFileSystemService
{
    /// <summary>
    /// Gets the workspace root directory.
    /// </summary>
    string WorkspaceRoot { get; }

    /// <summary>
    /// Gets whether the service is in read-only mode.
    /// </summary>
    bool IsReadOnly { get; }

    /// <summary>
    /// Lists project files matching the specified criteria.
    /// </summary>
    /// <param name="request">The request parameters.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>List of matching file system entries.</returns>
    Task<ListProjectFilesResponse> ListProjectFilesAsync(
        ListProjectFilesRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Validates that a path is within the workspace root.
    /// </summary>
    /// <param name="path">The path to validate.</param>
    /// <returns>True if the path is within workspace boundaries.</returns>
    bool IsPathWithinWorkspace(string path);

    /// <summary>
    /// Resolves a relative path to an absolute path within the workspace.
    /// </summary>
    /// <param name="relativePath">The relative path.</param>
    /// <returns>The absolute path.</returns>
    /// <exception cref="InvalidOperationException">If the resolved path is outside the workspace.</exception>
    string ResolveWorkspacePath(string relativePath);
}
