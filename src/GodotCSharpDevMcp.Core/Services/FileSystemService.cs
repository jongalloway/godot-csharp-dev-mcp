using GodotCSharpDevMcp.Core.Models;
using Microsoft.Extensions.FileSystemGlobbing;
using Microsoft.Extensions.FileSystemGlobbing.Abstractions;

namespace GodotCSharpDevMcp.Core.Services;

/// <summary>
/// Safe file system service with workspace boundary enforcement.
/// </summary>
public sealed class FileSystemService : IFileSystemService
{
    private readonly string _workspaceRoot;
    private readonly bool _isReadOnly;

    // Default patterns to exclude from listings
    private static readonly string[] DefaultExcludes = new[]
    {
        "bin/**",
        "obj/**",
        ".godot/**",
        ".git/**",
        ".vs/**",
        ".vscode/**"
    };

    public FileSystemService(string workspaceRoot, bool isReadOnly = false)
    {
        if (string.IsNullOrWhiteSpace(workspaceRoot))
            throw new ArgumentException("Workspace root cannot be null or empty.", nameof(workspaceRoot));

        if (!Directory.Exists(workspaceRoot))
            throw new DirectoryNotFoundException($"Workspace root does not exist: {workspaceRoot}");

        _workspaceRoot = Path.GetFullPath(workspaceRoot);
        _isReadOnly = isReadOnly;
    }

    public string WorkspaceRoot => _workspaceRoot;

    public bool IsReadOnly => _isReadOnly;

    public bool IsPathWithinWorkspace(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
            return false;

        try
        {
            var fullPath = Path.GetFullPath(path);
            var relative = Path.GetRelativePath(_workspaceRoot, fullPath);

            if (string.IsNullOrEmpty(relative))
                return true;

            // Outside workspace if the relative path is ".." or starts with ".." + separator
            if (relative.Equals("..", StringComparison.Ordinal))
                return false;

            var parentTraversalPrefix = ".." + Path.DirectorySeparatorChar;
            if (relative.StartsWith(parentTraversalPrefix, StringComparison.Ordinal))
                return false;

            return true;
        }
        catch (ArgumentException)
        {
            return false;
        }
        catch (NotSupportedException)
        {
            return false;
        }
        catch (PathTooLongException)
        {
            return false;
        }
    }

    public string ResolveWorkspacePath(string relativePath)
    {
        if (string.IsNullOrWhiteSpace(relativePath))
            return _workspaceRoot;

        var fullPath = Path.GetFullPath(Path.Combine(_workspaceRoot, relativePath));

        if (!IsPathWithinWorkspace(fullPath))
            throw new InvalidOperationException(
                $"Path '{relativePath}' resolves to '{fullPath}' which is outside the workspace root '{_workspaceRoot}'.");

        return fullPath;
    }

    public Task<ListProjectFilesResponse> ListProjectFilesAsync(
        ListProjectFilesRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        // Resolve the starting directory
        var startPath = string.IsNullOrWhiteSpace(request.RelativeRoot)
            ? _workspaceRoot
            : ResolveWorkspacePath(request.RelativeRoot);

        if (!Directory.Exists(startPath))
            throw new DirectoryNotFoundException($"Directory not found: {request.RelativeRoot ?? "(root)"}");

        // Build the matcher
        var matcher = new Matcher(StringComparison.OrdinalIgnoreCase);

        // Add include patterns (default to all if none specified)
        if (request.IncludePatterns?.Length > 0)
        {
            foreach (var pattern in request.IncludePatterns)
            {
                matcher.AddInclude(pattern);
            }
        }
        else
        {
            matcher.AddInclude("**/*");
        }

        // Add exclude patterns (combine user patterns with defaults)
        var excludePatterns = (request.ExcludePatterns ?? Array.Empty<string>())
            .Concat(DefaultExcludes)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        foreach (var pattern in excludePatterns)
        {
            matcher.AddExclude(pattern);
        }

        // Execute the match
        var directoryInfo = new DirectoryInfo(startPath);
        var result = matcher.Execute(new DirectoryInfoWrapper(directoryInfo));

        // Collect entries with depth filtering
        var entries = new List<FileSystemEntry>();
        var maxDepth = request.MaxDepth ?? int.MaxValue;

        foreach (var file in result.Files)
        {
            cancellationToken.ThrowIfCancellationRequested();

            // Calculate depth
            var pathParts = file.Path.Split(new[] { '/', '\\' }, StringSplitOptions.RemoveEmptyEntries);
            if (pathParts.Length > maxDepth)
                continue;

            var fullPath = Path.Combine(startPath, file.Path);
            var fileInfo = new FileInfo(fullPath);

            if (!fileInfo.Exists)
                continue;

            // Ensure RelativePath is always from the workspace root, not from startPath.
            // When a relative root is specified, prefix file.Path with that root.
            string relativePath;
            if (string.IsNullOrEmpty(request.RelativeRoot))
            {
                relativePath = file.Path;
            }
            else
            {
                var trimmedRoot = request.RelativeRoot.TrimEnd('/', '\\');
                relativePath = string.IsNullOrEmpty(trimmedRoot)
                    ? file.Path
                    : $"{trimmedRoot}/{file.Path.Replace('\\', '/')}";
            }

            entries.Add(new FileSystemEntry
            {
                RelativePath = relativePath.Replace('\\', '/'),
                Type = FileSystemEntryType.File,
                SizeBytes = fileInfo.Length,
                LastModifiedUtc = request.IncludeModifiedTime ? fileInfo.LastWriteTimeUtc : null
            });
        }

        // Sort entries for stable output (alphabetical by relative path)
        var sortedEntries = entries
            .OrderBy(e => e.RelativePath, StringComparer.OrdinalIgnoreCase)
            .ToList();

        var totalCount = sortedEntries.Count;
        var isTruncated = false;

        // Apply max results
        if (request.MaxResults.HasValue && sortedEntries.Count > request.MaxResults.Value)
        {
            sortedEntries = sortedEntries.Take(request.MaxResults.Value).ToList();
            isTruncated = true;
        }

        return Task.FromResult(new ListProjectFilesResponse
        {
            Entries = sortedEntries.ToArray(),
            TotalCount = totalCount,
            IsTruncated = isTruncated
        });
    }
}
