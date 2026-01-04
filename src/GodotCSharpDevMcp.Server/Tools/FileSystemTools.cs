using System.ComponentModel;
using GodotCSharpDevMcp.Core;
using GodotCSharpDevMcp.Core.Configuration;
using GodotCSharpDevMcp.Core.Models;
using GodotCSharpDevMcp.Core.Services;
using ModelContextProtocol.Server;

namespace GodotCSharpDevMcp.Server.Tools;

/// <summary>
/// MCP tools for file system operations.
/// </summary>
public sealed class FileSystemTools
{
    private readonly IFileSystemService _fileSystemService;
    private readonly ServerConfiguration _configuration;

    public FileSystemTools(IFileSystemService fileSystemService, ServerConfiguration configuration)
    {
        _fileSystemService = fileSystemService ?? throw new ArgumentNullException(nameof(fileSystemService));
        _configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
    }

    /// <summary>
    /// Lists project files with filtering, sorting, and depth control.
    /// </summary>
    [McpServerTool]
    [Description("Enumerate relevant project files for Godot + C# workflows. " +
                 "Supports glob patterns, depth limiting, and stable sorted output. " +
                 "Never lists outside workspace root.")]
    public async Task<ListProjectFilesResponse> ListProjectFilesAsync(
        ListProjectFilesRequest request,
        CancellationToken cancellationToken = default)
    {
        return await _fileSystemService.ListProjectFilesAsync(request, cancellationToken);
    }

    /// <summary>
    /// Reads a file with optional range support and size limits.
    /// </summary>
    [McpServerTool]
    [Description("Read file contents as UTF-8 text. " +
                 "Supports full file reads, byte ranges (Offset/Length), and line ranges (StartLine/EndLine). " +
                 "Enforces configured size limits and returns clear errors for binary files. " +
                 "Never reads outside workspace root.")]
    public async Task<ToolResult<ReadFileResponse>> ReadFileAsync(
        ReadFileRequest request,
        CancellationToken cancellationToken = default)
    {
        return await _fileSystemService.ReadFileAsync(
            request, 
            _configuration.MaxFileSizeBytes, 
            cancellationToken);
    }

    /// <summary>
    /// Writes a file atomically with size validation.
    /// </summary>
    [McpServerTool]
    [Description("Write UTF-8 text to a file atomically. " +
                 "Uses atomic write semantics (temp file + move) to prevent corruption. " +
                 "Enforces configured size limits and fails in read-only mode with ReadOnlyMode error. " +
                 "Optionally creates parent directories. " +
                 "Never writes outside workspace root.")]
    public async Task<ToolResult<WriteFileResponse>> WriteFileAsync(
        WriteFileRequest request,
        CancellationToken cancellationToken = default)
    {
        return await _fileSystemService.WriteFileAsync(
            request, 
            _configuration.MaxFileSizeBytes, 
            cancellationToken);
    }

    /// <summary>
    /// Searches project files for matches with deterministic results.
    /// </summary>
    [McpServerTool]
    [Description("Search project files for matching text or regex patterns. " +
                 "Supports literal and regex search modes with case sensitivity options. " +
                 "Returns stable sorted results (by path, then line number) with optional context lines. " +
                 "Never searches outside workspace root. " +
                 "Clearly indicates truncation when MaxResults limit is hit.")]
    public async Task<ToolResult<SearchProjectResponse>> SearchProjectAsync(
        SearchProjectRequest request,
        CancellationToken cancellationToken = default)
    {
        return await _fileSystemService.SearchProjectAsync(request, cancellationToken);
    }

    /// <summary>
    /// Creates a new Godot scene file (.tscn) with deterministic content.
    /// </summary>
    [McpServerTool]
    [Description("Create a new Godot scene file (.tscn) with deterministic content. " +
                 "Generates valid Godot 4 scenes with stable ordering and formatting. " +
                 "Supports root node configuration and optional child nodes with properties. " +
                 "Enforces configured size limits and fails in read-only mode with ReadOnlyMode error. " +
                 "Automatically creates parent directories if needed. " +
                 "Never writes outside workspace root.")]
    public async Task<ToolResult<CreateSceneResponse>> CreateSceneAsync(
        CreateSceneRequest request,
        CancellationToken cancellationToken = default)
    {
        return await _fileSystemService.CreateSceneAsync(
            request,
            _configuration.MaxFileSizeBytes,
            cancellationToken);
    }

    /// <summary>
    /// Adds a node to a .tscn scene file deterministically.
    /// </summary>
    [McpServerTool]
    [Description("Add a node to a Godot .tscn scene file with deterministic output. " +
                 "Preserves existing file structure and ordering. " +
                 "Validates parent node exists and prevents duplicate nodes. " +
                 "Properties are serialized in sorted order for consistency. " +
                 "Never modifies files outside workspace root. " +
                 "Fails in read-only mode with ReadOnlyMode error.")]
    public async Task<ToolResult<AddNodeToSceneResponse>> AddNodeToSceneAsync(
        AddNodeToSceneRequest request,
        CancellationToken cancellationToken = default)
    {
        return await _fileSystemService.AddNodeToSceneAsync(
            request,
            _configuration.MaxFileSizeBytes,
            cancellationToken);
    }

    /// <summary>
    /// Creates a new Godot C# script file with idiomatic structure.
    /// </summary>
    [McpServerTool]
    [Description("Create a Godot C# script with idiomatic Godot 4 structure. " +
                 "Generates valid C# code with 'using Godot;', optional namespace, and 'partial class' declaration. " +
                 "Supports optional _Ready and _Process method stubs. " +
                 "Uses deterministic formatting for consistent output. " +
                 "Enforces configured size limits and fails in read-only mode with ReadOnlyMode error. " +
                 "Automatically creates parent directories if needed. " +
                 "Never writes outside workspace root.")]
    public async Task<ToolResult<CreateCsharpScriptResponse>> CreateCsharpScriptAsync(
        CreateCsharpScriptRequest request,
        CancellationToken cancellationToken = default)
    {
        return await _fileSystemService.CreateCsharpScriptAsync(
            request,
            _configuration.MaxFileSizeBytes,
            cancellationToken);
    }
}
