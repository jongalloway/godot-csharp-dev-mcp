using System.ComponentModel;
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

    public FileSystemTools(IFileSystemService fileSystemService)
    {
        _fileSystemService = fileSystemService ?? throw new ArgumentNullException(nameof(fileSystemService));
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
}
