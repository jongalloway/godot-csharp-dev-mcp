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

    /// <summary>
    /// Reads a file with optional range support and size limits.
    /// </summary>
    /// <param name="request">The read file request.</param>
    /// <param name="maxFileSizeBytes">Maximum file size allowed.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The read file response.</returns>
    Task<ToolResult<ReadFileResponse>> ReadFileAsync(
        ReadFileRequest request,
        long maxFileSizeBytes,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Writes a file atomically with size validation.
    /// </summary>
    /// <param name="request">The write file request.</param>
    /// <param name="maxFileSizeBytes">Maximum file size allowed.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The write file response.</returns>
    Task<ToolResult<WriteFileResponse>> WriteFileAsync(
        WriteFileRequest request,
        long maxFileSizeBytes,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Searches project files for matches.
    /// </summary>
    /// <param name="request">The search request.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The search results.</returns>
    Task<ToolResult<SearchProjectResponse>> SearchProjectAsync(
        SearchProjectRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Creates a new Godot scene file (.tscn) with deterministic content.
    /// </summary>
    /// <param name="request">The create scene request.</param>
    /// <param name="maxFileSizeBytes">Maximum file size allowed.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The create scene response.</returns>
    Task<ToolResult<CreateSceneResponse>> CreateSceneAsync(
        CreateSceneRequest request,
        long maxFileSizeBytes,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Adds a node to a .tscn scene file deterministically.
    /// </summary>
    /// <param name="request">The add node request.</param>
    /// <param name="maxFileSizeBytes">Maximum file size allowed.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The add node response.</returns>
    Task<ToolResult<AddNodeToSceneResponse>> AddNodeToSceneAsync(
        AddNodeToSceneRequest request,
        long maxFileSizeBytes,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Creates a new Godot C# script file with idiomatic structure.
    /// </summary>
    /// <param name="request">The create C# script request.</param>
    /// <param name="maxFileSizeBytes">Maximum file size allowed.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The create C# script response.</returns>
    Task<ToolResult<CreateCsharpScriptResponse>> CreateCsharpScriptAsync(
        CreateCsharpScriptRequest request,
        long maxFileSizeBytes,
        CancellationToken cancellationToken = default);
}
