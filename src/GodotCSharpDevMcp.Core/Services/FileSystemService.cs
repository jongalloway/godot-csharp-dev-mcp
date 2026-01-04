using System.Text;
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

    public async Task<ToolResult<ReadFileResponse>> ReadFileAsync(
        ReadFileRequest request,
        long maxFileSizeBytes,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        // Validate mutually exclusive options
        bool useByteRange = request.Offset.HasValue || request.Length.HasValue;
        bool useLineRange = request.StartLine.HasValue || request.EndLine.HasValue;

        if (useByteRange && useLineRange)
        {
            return ToolResult<ReadFileResponse>.Fail(
                ToolErrorCode.InvalidInput,
                "Cannot specify both byte range (Offset/Length) and line range (StartLine/EndLine).");
        }

        if (request.Offset.HasValue && request.Offset.Value < 0)
        {
            return ToolResult<ReadFileResponse>.Fail(
                ToolErrorCode.InvalidInput,
                "Offset must be non-negative.");
        }

        if (request.Length.HasValue && request.Length.Value <= 0)
        {
            return ToolResult<ReadFileResponse>.Fail(
                ToolErrorCode.InvalidInput,
                "Length must be positive.");
        }

        if (request.Length.HasValue && !request.Offset.HasValue)
        {
            return ToolResult<ReadFileResponse>.Fail(
                ToolErrorCode.InvalidInput,
                "Length requires Offset to be specified.");
        }

        if (request.StartLine.HasValue && request.StartLine.Value < 1)
        {
            return ToolResult<ReadFileResponse>.Fail(
                ToolErrorCode.InvalidInput,
                "StartLine must be >= 1.");
        }

        if (request.EndLine.HasValue && !request.StartLine.HasValue)
        {
            return ToolResult<ReadFileResponse>.Fail(
                ToolErrorCode.InvalidInput,
                "EndLine requires StartLine to be specified.");
        }

        if (request.EndLine.HasValue && request.StartLine.HasValue && 
            request.EndLine.Value < request.StartLine.Value)
        {
            return ToolResult<ReadFileResponse>.Fail(
                ToolErrorCode.InvalidInput,
                "EndLine must be >= StartLine.");
        }

        try
        {
            var absolutePath = ResolveWorkspacePath(request.Path);

            if (!File.Exists(absolutePath))
            {
                return ToolResult<ReadFileResponse>.Fail(
                    ToolErrorCode.NotFound,
                    $"File not found: {request.Path}");
            }

            var fileInfo = new FileInfo(absolutePath);
            var totalFileSize = fileInfo.Length;

            // Check file size limit
            var effectiveMaxBytes = request.MaxBytes ?? maxFileSizeBytes;
            if (totalFileSize > maxFileSizeBytes)
            {
                return ToolResult<ReadFileResponse>.Fail(
                    ToolErrorCode.InvalidInput,
                    $"File size ({totalFileSize} bytes) exceeds maximum allowed size ({maxFileSizeBytes} bytes).",
                    new { FileSizeBytes = totalFileSize, MaxSizeBytes = maxFileSizeBytes });
            }

            string content;
            long bytesRead;
            bool isTruncated = false;

            if (useByteRange)
            {
                // Byte range read
                var offset = request.Offset!.Value;
                var length = request.Length ?? (totalFileSize - offset);

                if (offset >= totalFileSize)
                {
                    // Offset beyond file size - return empty
                    content = string.Empty;
                    bytesRead = 0;
                }
                else
                {
                    // Adjust length if it would read beyond file end
                    var actualLength = Math.Min(length, totalFileSize - offset);
                    
                    // Apply max bytes limit
                    if (actualLength > effectiveMaxBytes)
                    {
                        actualLength = effectiveMaxBytes;
                        isTruncated = true;
                    }

                    var buffer = new byte[actualLength];
                    using var stream = new FileStream(absolutePath, FileMode.Open, FileAccess.Read, FileShare.Read);
                    stream.Seek(offset, SeekOrigin.Begin);
                    bytesRead = await stream.ReadAsync(buffer, 0, (int)actualLength, cancellationToken);

                    try
                    {
                        content = Encoding.UTF8.GetString(buffer, 0, (int)bytesRead);
                    }
                    catch (DecoderFallbackException)
                    {
                        return ToolResult<ReadFileResponse>.Fail(
                            ToolErrorCode.InvalidInput,
                            "File contains invalid UTF-8 content and cannot be read as text.");
                    }
                }
            }
            else if (useLineRange)
            {
                // Line range read with UTF-8 validation
                var lines = new List<string>();
                var startLine = request.StartLine!.Value;
                var endLine = request.EndLine ?? int.MaxValue;
                var currentLine = 0;
                var currentBytes = 0L;

                // Configure encoding to throw on invalid UTF-8
                var encoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);
                
                try
                {
                    using var reader = new StreamReader(absolutePath, encoding);
                    string? line;

                    while ((line = await reader.ReadLineAsync(cancellationToken)) != null)
                    {
                        currentLine++;

                        if (currentLine < startLine)
                            continue;

                        if (currentLine > endLine)
                            break;

                        // Check size limit
                        var lineBytes = Encoding.UTF8.GetByteCount(line) + Environment.NewLine.Length;
                        if (currentBytes + lineBytes > effectiveMaxBytes)
                        {
                            isTruncated = true;
                            break;
                        }

                        lines.Add(line);
                        currentBytes += lineBytes;
                    }
                }
                catch (DecoderFallbackException)
                {
                    return ToolResult<ReadFileResponse>.Fail(
                        ToolErrorCode.InvalidInput,
                        "File contains invalid UTF-8 content and cannot be read as text.");
                }
                catch (ArgumentException ex) when (ex.InnerException is DecoderFallbackException)
                {
                    // StreamReader may wrap DecoderFallbackException in ArgumentException
                    return ToolResult<ReadFileResponse>.Fail(
                        ToolErrorCode.InvalidInput,
                        "File contains invalid UTF-8 content and cannot be read as text.");
                }

                content = string.Join(Environment.NewLine, lines);
                // Add trailing newline if we successfully read at least one line
                if (lines.Count > 0)
                {
                    content += Environment.NewLine;
                }
                bytesRead = Encoding.UTF8.GetByteCount(content);
            }
            else
            {
                // Full file read
                if (totalFileSize > effectiveMaxBytes)
                {
                    isTruncated = true;
                    var buffer = new byte[effectiveMaxBytes];
                    using var stream = new FileStream(absolutePath, FileMode.Open, FileAccess.Read, FileShare.Read);
                    bytesRead = await stream.ReadAsync(buffer, 0, (int)effectiveMaxBytes, cancellationToken);

                    try
                    {
                        content = Encoding.UTF8.GetString(buffer, 0, (int)bytesRead);
                    }
                    catch (DecoderFallbackException)
                    {
                        return ToolResult<ReadFileResponse>.Fail(
                            ToolErrorCode.InvalidInput,
                            "File contains invalid UTF-8 content and cannot be read as text.");
                    }
                }
                else
                {
                    try
                    {
                        content = await File.ReadAllTextAsync(absolutePath, Encoding.UTF8, cancellationToken);
                        bytesRead = Encoding.UTF8.GetByteCount(content);
                    }
                    catch (DecoderFallbackException)
                    {
                        return ToolResult<ReadFileResponse>.Fail(
                            ToolErrorCode.InvalidInput,
                            "File contains invalid UTF-8 content and cannot be read as text.");
                    }
                }
            }

            return ToolResult<ReadFileResponse>.Ok(new ReadFileResponse
            {
                Content = content,
                BytesRead = bytesRead,
                TotalFileSize = totalFileSize,
                IsTruncated = isTruncated
            });
        }
        catch (InvalidOperationException ex)
        {
            return ToolResult<ReadFileResponse>.Fail(
                ToolErrorCode.PathOutsideWorkspace,
                ex.Message);
        }
        catch (Exception ex)
        {
            return ToolResult<ReadFileResponse>.Fail(
                ToolErrorCode.InternalError,
                $"Failed to read file: {ex.Message}");
        }
    }

    public async Task<ToolResult<WriteFileResponse>> WriteFileAsync(
        WriteFileRequest request,
        long maxFileSizeBytes,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (_isReadOnly)
        {
            return ToolResult<WriteFileResponse>.Fail(
                ToolErrorCode.ReadOnlyMode,
                "Server is in read-only mode. Write operations are not allowed.");
        }

        try
        {
            var absolutePath = ResolveWorkspacePath(request.Path);

            // Validate content size
            var contentBytes = Encoding.UTF8.GetByteCount(request.Content);
            if (contentBytes > maxFileSizeBytes)
            {
                return ToolResult<WriteFileResponse>.Fail(
                    ToolErrorCode.InvalidInput,
                    $"Content size ({contentBytes} bytes) exceeds maximum allowed size ({maxFileSizeBytes} bytes).",
                    new { ContentSizeBytes = contentBytes, MaxSizeBytes = maxFileSizeBytes });
            }

            // Create parent directories if requested
            var directory = Path.GetDirectoryName(absolutePath);
            if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
            {
                if (request.CreateParents)
                {
                    Directory.CreateDirectory(directory);
                }
                else
                {
                    return ToolResult<WriteFileResponse>.Fail(
                        ToolErrorCode.InvalidInput,
                        $"Parent directory does not exist: {directory}");
                }
            }

            // Atomic write using temp file + move
            // Ensure directory is not null for temp file creation
            if (string.IsNullOrEmpty(directory))
            {
                directory = _workspaceRoot;
            }
            
            var tempPath = Path.Combine(
                directory,
                $".{Path.GetFileName(absolutePath)}.{Guid.NewGuid():N}.tmp");

            try
            {
                await File.WriteAllTextAsync(tempPath, request.Content, Encoding.UTF8, cancellationToken);
                File.Move(tempPath, absolutePath, overwrite: true);
            }
            catch
            {
                // Clean up temp file on failure (best-effort, ignore all cleanup errors)
                try
                {
                    if (File.Exists(tempPath))
                    {
                        File.Delete(tempPath);
                    }
                }
                catch
                {
                    // Ignore all cleanup failures - this is best-effort
                }
                throw;
            }

            return ToolResult<WriteFileResponse>.Ok(new WriteFileResponse
            {
                BytesWritten = contentBytes,
                AbsolutePath = absolutePath
            });
        }
        catch (InvalidOperationException ex)
        {
            return ToolResult<WriteFileResponse>.Fail(
                ToolErrorCode.PathOutsideWorkspace,
                ex.Message);
        }
        catch (Exception ex)
        {
            return ToolResult<WriteFileResponse>.Fail(
                ToolErrorCode.InternalError,
                $"Failed to write file: {ex.Message}");
        }
    }

    public async Task<ToolResult<SearchProjectResponse>> SearchProjectAsync(
        SearchProjectRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (string.IsNullOrWhiteSpace(request.Query))
        {
            return ToolResult<SearchProjectResponse>.Fail(
                ToolErrorCode.InvalidInput,
                "Query string cannot be null or empty.");
        }

        if (request.MaxResults is { } maxResults && maxResults <= 0)
        {
            return ToolResult<SearchProjectResponse>.Fail(
                ToolErrorCode.InvalidInput,
                "MaxResults, if provided, must be greater than zero.");
        }

        if (request.ContextLines < 0)
        {
            return ToolResult<SearchProjectResponse>.Fail(
                ToolErrorCode.InvalidInput,
                "ContextLines must be greater than or equal to zero.");
        }

        try
        {
            // First, get the list of files to search
            var listRequest = new ListProjectFilesRequest
            {
                IncludePatterns = request.IncludePatterns,
                ExcludePatterns = request.ExcludePatterns
            };

            var listResponse = await ListProjectFilesAsync(listRequest, cancellationToken);
            
            // Defensive check: ensure entries is not null
            if (listResponse.Entries == null)
            {
                return ToolResult<SearchProjectResponse>.Fail(
                    ToolErrorCode.InternalError,
                    "Failed to enumerate files for search.");
            }
            
            var filesToSearch = listResponse.Entries.Where(e => e.Type == FileSystemEntryType.File).ToList();

            // Prepare search pattern/regex
            System.Text.RegularExpressions.Regex? regex = null;
            if (request.UseRegex)
            {
                try
                {
                    var options = request.IgnoreCase 
                        ? System.Text.RegularExpressions.RegexOptions.IgnoreCase 
                        : System.Text.RegularExpressions.RegexOptions.None;
                    regex = new System.Text.RegularExpressions.Regex(request.Query, options);
                }
                catch (ArgumentException ex)
                {
                    return ToolResult<SearchProjectResponse>.Fail(
                        ToolErrorCode.InvalidInput,
                        $"Invalid regex pattern: {ex.Message}");
                }
            }

            var stringComparison = request.IgnoreCase 
                ? StringComparison.OrdinalIgnoreCase 
                : StringComparison.Ordinal;

            // Search through files
            var allMatches = new List<SearchMatch>();

            foreach (var entry in filesToSearch)
            {
                cancellationToken.ThrowIfCancellationRequested();

                var absolutePath = ResolveWorkspacePath(entry.RelativePath);
                
                // Skip binary files and very large files
                var fileInfo = new FileInfo(absolutePath);
                if (fileInfo.Length > 10 * 1024 * 1024) // Skip files larger than 10 MB
                    continue;

                try
                {
                    var lines = await File.ReadAllLinesAsync(absolutePath, cancellationToken);
                    
                    for (int lineIndex = 0; lineIndex < lines.Length; lineIndex++)
                    {
                        var line = lines[lineIndex];
                        var lineNumber = lineIndex + 1;

                        // Check for match
                        bool hasMatch = false;
                        int columnNumber = 1;

                        if (request.UseRegex)
                        {
                            // regex is guaranteed non-null here because it's only set when UseRegex is true
                            var match = regex!.Match(line);
                            if (match.Success)
                            {
                                hasMatch = true;
                                columnNumber = match.Index + 1;
                            }
                        }
                        else
                        {
                            var index = line.IndexOf(request.Query, stringComparison);
                            if (index >= 0)
                            {
                                hasMatch = true;
                                columnNumber = index + 1;
                            }
                        }

                        if (hasMatch)
                        {
                            // Get context lines if requested
                            string[]? contextBefore = null;
                            string[]? contextAfter = null;

                            if (request.ContextLines > 0)
                            {
                                var beforeStart = Math.Max(0, lineIndex - request.ContextLines);
                                var beforeCount = lineIndex - beforeStart;
                                if (beforeCount > 0)
                                {
                                    contextBefore = lines[beforeStart..lineIndex];
                                }

                                var afterStart = lineIndex + 1;
                                var afterEnd = Math.Min(lines.Length, lineIndex + 1 + request.ContextLines);
                                var afterCount = afterEnd - afterStart;
                                if (afterCount > 0)
                                {
                                    contextAfter = lines[afterStart..afterEnd];
                                }
                            }

                            allMatches.Add(new SearchMatch
                            {
                                RelativePath = entry.RelativePath,
                                LineNumber = lineNumber,
                                ColumnNumber = columnNumber,
                                Line = line,
                                ContextBefore = contextBefore,
                                ContextAfter = contextAfter
                            });
                        }
                    }
                }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
                {
                    // Skip files that can't be read
                    continue;
                }
            }

            // Sort matches by path, then line number for deterministic results
            var sortedMatches = allMatches
                .OrderBy(m => m.RelativePath, StringComparer.OrdinalIgnoreCase)
                .ThenBy(m => m.LineNumber)
                .ToList();

            var totalMatches = sortedMatches.Count;
            var isTruncated = false;

            // Apply max results
            if (request.MaxResults.HasValue && sortedMatches.Count > request.MaxResults.Value)
            {
                sortedMatches = sortedMatches.Take(request.MaxResults.Value).ToList();
                isTruncated = true;
            }

            return ToolResult<SearchProjectResponse>.Ok(new SearchProjectResponse
            {
                Matches = sortedMatches.ToArray(),
                TotalMatches = totalMatches,
                IsTruncated = isTruncated
            });
        }
        catch (Exception ex)
        {
            return ToolResult<SearchProjectResponse>.Fail(
                ToolErrorCode.InternalError,
                $"Search failed: {ex.Message}");
        }
    }

    public async Task<ToolResult<CreateSceneResponse>> CreateSceneAsync(
        CreateSceneRequest request,
        long maxFileSizeBytes,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (_isReadOnly)
        {
            return ToolResult<CreateSceneResponse>.Fail(
                ToolErrorCode.ReadOnlyMode,
                "Server is in read-only mode. Write operations are not allowed.");
        }

        // Validate path ends with .tscn
        if (!request.Path.EndsWith(".tscn", StringComparison.OrdinalIgnoreCase))
        {
            return ToolResult<CreateSceneResponse>.Fail(
                ToolErrorCode.InvalidInput,
                "Scene path must end with .tscn extension.");
        }

        // Validate root node name and type
        if (!GodotSceneWriter.IsValidNodeName(request.RootNodeName))
        {
            return ToolResult<CreateSceneResponse>.Fail(
                ToolErrorCode.InvalidInput,
                $"Invalid root node name: '{request.RootNodeName}'. Node names cannot contain: @ : / \" or whitespace characters.");
        }

        if (!GodotSceneWriter.IsValidNodeType(request.RootNodeType))
        {
            return ToolResult<CreateSceneResponse>.Fail(
                ToolErrorCode.InvalidInput,
                $"Invalid root node type: '{request.RootNodeType}'. Node types must be valid identifiers.");
        }

        // Validate child nodes if any
        if (request.ChildNodes != null)
        {
            foreach (var node in request.ChildNodes)
            {
                if (!GodotSceneWriter.IsValidNodeName(node.Name))
                {
                    return ToolResult<CreateSceneResponse>.Fail(
                        ToolErrorCode.InvalidInput,
                        $"Invalid child node name: '{node.Name}'. Node names cannot contain: @ : / \" or whitespace characters.");
                }

                if (!GodotSceneWriter.IsValidNodeType(node.Type))
                {
                    return ToolResult<CreateSceneResponse>.Fail(
                        ToolErrorCode.InvalidInput,
                        $"Invalid child node type: '{node.Type}'. Node types must be valid identifiers.");
                }
            }
        }

        try
        {
            var absolutePath = ResolveWorkspacePath(request.Path);

            // Generate the scene content
            var sceneWriter = new GodotSceneWriter();
            var sceneContent = sceneWriter.GenerateScene(
                request.RootNodeName,
                request.RootNodeType,
                request.ChildNodes);

            // Validate content size
            var contentBytes = Encoding.UTF8.GetByteCount(sceneContent);
            if (contentBytes > maxFileSizeBytes)
            {
                return ToolResult<CreateSceneResponse>.Fail(
                    ToolErrorCode.InvalidInput,
                    $"Generated scene size ({contentBytes} bytes) exceeds maximum allowed size ({maxFileSizeBytes} bytes).",
                    new { ContentSizeBytes = contentBytes, MaxSizeBytes = maxFileSizeBytes });
            }

            // Create parent directories if needed
            var directory = Path.GetDirectoryName(absolutePath);
            if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
            }

            // Atomic write using temp file + move
            if (string.IsNullOrEmpty(directory))
            {
                directory = _workspaceRoot;
            }

            var tempPath = Path.Combine(
                directory,
                $".{Path.GetFileName(absolutePath)}.{Guid.NewGuid():N}.tmp");

            try
            {
                await File.WriteAllTextAsync(tempPath, sceneContent, Encoding.UTF8, cancellationToken);
                File.Move(tempPath, absolutePath, overwrite: true);
            }
            catch
            {
                // Clean up temp file on failure (best-effort, ignore all cleanup errors)
                try
                {
                    if (File.Exists(tempPath))
                    {
                        File.Delete(tempPath);
                    }
                }
                catch
                {
                    // Ignore all cleanup failures - this is best-effort
                }
                throw;
            }

            // Calculate node count (root + children)
            var nodeCount = 1 + (request.ChildNodes?.Count ?? 0);

            // Get relative path from workspace
            var relativePath = Path.GetRelativePath(_workspaceRoot, absolutePath);

            return ToolResult<CreateSceneResponse>.Ok(new CreateSceneResponse
            {
                AbsolutePath = absolutePath,
                RelativePath = relativePath,
                BytesWritten = contentBytes,
                NodeCount = nodeCount
            });
        }
        catch (InvalidOperationException ex)
        {
            return ToolResult<CreateSceneResponse>.Fail(
                ToolErrorCode.PathOutsideWorkspace,
                ex.Message);
        }
        catch (Exception ex)
        {
            return ToolResult<CreateSceneResponse>.Fail(
                ToolErrorCode.InternalError,
                $"Failed to create scene: {ex.Message}");
        }
    }

    public async Task<ToolResult<AddNodeToSceneResponse>> AddNodeToSceneAsync(
        AddNodeToSceneRequest request,
        long maxFileSizeBytes,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        // Validate input
        if (string.IsNullOrWhiteSpace(request.ScenePath))
        {
            return ToolResult<AddNodeToSceneResponse>.Fail(
                ToolErrorCode.InvalidInput,
                "ScenePath cannot be null or empty.");
        }

        if (string.IsNullOrWhiteSpace(request.ParentNodePath))
        {
            return ToolResult<AddNodeToSceneResponse>.Fail(
                ToolErrorCode.InvalidInput,
                "ParentNodePath cannot be null or empty.");
        }

        if (string.IsNullOrWhiteSpace(request.NodeName))
        {
            return ToolResult<AddNodeToSceneResponse>.Fail(
                ToolErrorCode.InvalidInput,
                "NodeName cannot be null or empty.");
        }

        if (string.IsNullOrWhiteSpace(request.NodeType))
        {
            return ToolResult<AddNodeToSceneResponse>.Fail(
                ToolErrorCode.InvalidInput,
                "NodeType cannot be null or empty.");
        }

        // Check read-only mode
        if (_isReadOnly)
        {
            return ToolResult<AddNodeToSceneResponse>.Fail(
                ToolErrorCode.ReadOnlyMode,
                "Cannot modify scene file in read-only mode.");
        }

        string absolutePath;
        try
        {
            absolutePath = ResolveWorkspacePath(request.ScenePath);
        }
        catch (InvalidOperationException ex)
        {
            return ToolResult<AddNodeToSceneResponse>.Fail(
                ToolErrorCode.PathOutsideWorkspace,
                ex.Message);
        }

        try
        {
            // Check if file exists
            if (!File.Exists(absolutePath))
            {
                return ToolResult<AddNodeToSceneResponse>.Fail(
                    ToolErrorCode.NotFound,
                    $"Scene file not found: {request.ScenePath}");
            }

            // Check if it's a .tscn file
            if (!absolutePath.EndsWith(".tscn", StringComparison.OrdinalIgnoreCase))
            {
                return ToolResult<AddNodeToSceneResponse>.Fail(
                    ToolErrorCode.InvalidInput,
                    "Scene file must have .tscn extension.");
            }

            // Read the existing scene file
            var content = await File.ReadAllTextAsync(absolutePath, cancellationToken);

            // Check size limit
            var contentBytes = Encoding.UTF8.GetByteCount(content);
            if (contentBytes > maxFileSizeBytes)
            {
                return ToolResult<AddNodeToSceneResponse>.Fail(
                    ToolErrorCode.InvalidInput,
                    $"Scene file exceeds maximum size limit of {maxFileSizeBytes} bytes.");
            }

            // Use TscnParser to add the node
            var parser = new Parsers.TscnParser();
            var modifiedContent = parser.AddNode(
                content,
                request.ParentNodePath,
                request.NodeName,
                request.NodeType,
                request.Properties);

            // Check modified content size
            var modifiedBytes = Encoding.UTF8.GetByteCount(modifiedContent);
            if (modifiedBytes > maxFileSizeBytes)
            {
                return ToolResult<AddNodeToSceneResponse>.Fail(
                    ToolErrorCode.InvalidInput,
                    $"Modified scene file would exceed maximum size limit of {maxFileSizeBytes} bytes.");
            }

            // Write the modified content atomically
            var directory = Path.GetDirectoryName(absolutePath);
            if (string.IsNullOrEmpty(directory))
            {
                directory = _workspaceRoot;
            }

            var tempPath = Path.Combine(
                directory,
                $".{Path.GetFileName(absolutePath)}.{Guid.NewGuid():N}.tmp");

            try
            {
                await File.WriteAllTextAsync(tempPath, modifiedContent, Encoding.UTF8, cancellationToken);
                File.Move(tempPath, absolutePath, overwrite: true);
            }
            catch
            {
                // Clean up temp file on failure (best-effort, ignore all cleanup errors)
                try
                {
                    if (File.Exists(tempPath))
                    {
                        File.Delete(tempPath);
                    }
                }
                catch
                {
                    // Ignore all cleanup failures - this is best-effort
                }
                throw;
            }

            // Build the full node path
            var nodeFullPath = request.ParentNodePath == "."
                ? request.NodeName
                : $"{request.ParentNodePath}/{request.NodeName}";

            return ToolResult<AddNodeToSceneResponse>.Ok(new AddNodeToSceneResponse
            {
                ScenePath = request.ScenePath,
                NodeName = request.NodeName,
                NodeFullPath = nodeFullPath,
                Message = $"Successfully added node '{nodeFullPath}' to scene '{request.ScenePath}'."
            });
        }
        catch (InvalidOperationException ex)
        {
            // Covers parser validation errors (e.g., parent not found, duplicates)
            return ToolResult<AddNodeToSceneResponse>.Fail(
                ToolErrorCode.InvalidInput,
                ex.Message);
        }
        catch (Exception ex)
        {
            return ToolResult<AddNodeToSceneResponse>.Fail(
                ToolErrorCode.InternalError,
                $"Failed to add node to scene: {ex.Message}");
        }
    }

    public async Task<ToolResult<CreateCsharpScriptResponse>> CreateCsharpScriptAsync(
        CreateCsharpScriptRequest request,
        long maxFileSizeBytes,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (_isReadOnly)
        {
            return ToolResult<CreateCsharpScriptResponse>.Fail(
                ToolErrorCode.ReadOnlyMode,
                "Server is in read-only mode. Write operations are not allowed.");
        }

        try
        {
            // Validate inputs
            if (string.IsNullOrWhiteSpace(request.Path))
            {
                return ToolResult<CreateCsharpScriptResponse>.Fail(
                    ToolErrorCode.InvalidInput,
                    "Path cannot be null or empty.");
            }

            if (!request.Path.EndsWith(".cs", StringComparison.OrdinalIgnoreCase))
            {
                return ToolResult<CreateCsharpScriptResponse>.Fail(
                    ToolErrorCode.InvalidInput,
                    "Script path must end with .cs extension.");
            }

            if (string.IsNullOrWhiteSpace(request.ClassName))
            {
                return ToolResult<CreateCsharpScriptResponse>.Fail(
                    ToolErrorCode.InvalidInput,
                    "ClassName cannot be null or empty.");
            }

            if (string.IsNullOrWhiteSpace(request.BaseType))
            {
                return ToolResult<CreateCsharpScriptResponse>.Fail(
                    ToolErrorCode.InvalidInput,
                    "BaseType cannot be null or empty.");
            }

            // Validate identifiers (basic check for valid C# identifiers)
            if (!IsValidCSharpIdentifier(request.ClassName))
            {
                return ToolResult<CreateCsharpScriptResponse>.Fail(
                    ToolErrorCode.InvalidInput,
                    $"ClassName '{request.ClassName}' is not a valid C# identifier.");
            }

            if (!IsValidCSharpIdentifier(request.BaseType))
            {
                return ToolResult<CreateCsharpScriptResponse>.Fail(
                    ToolErrorCode.InvalidInput,
                    $"BaseType '{request.BaseType}' is not a valid C# identifier.");
            }

            if (!string.IsNullOrWhiteSpace(request.Namespace) && !IsValidCSharpIdentifier(request.Namespace))
            {
                return ToolResult<CreateCsharpScriptResponse>.Fail(
                    ToolErrorCode.InvalidInput,
                    $"Namespace '{request.Namespace}' is not a valid C# identifier.");
            }

            // Generate the script content
            var scriptContent = GenerateCSharpScript(
                request.ClassName,
                request.BaseType,
                request.Namespace,
                request.GenerateReady,
                request.GenerateProcess);

            // Validate content size
            var contentBytes = Encoding.UTF8.GetByteCount(scriptContent);
            if (contentBytes > maxFileSizeBytes)
            {
                return ToolResult<CreateCsharpScriptResponse>.Fail(
                    ToolErrorCode.InvalidInput,
                    $"Generated script size ({contentBytes} bytes) exceeds maximum allowed size ({maxFileSizeBytes} bytes).",
                    new { ContentSizeBytes = contentBytes, MaxSizeBytes = maxFileSizeBytes });
            }

            // Resolve the absolute path
            var absolutePath = ResolveWorkspacePath(request.Path);

            // Create parent directories if requested
            var directory = Path.GetDirectoryName(absolutePath);
            if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
            {
                if (request.CreateParents)
                {
                    Directory.CreateDirectory(directory);
                }
                else
                {
                    return ToolResult<CreateCsharpScriptResponse>.Fail(
                        ToolErrorCode.InvalidInput,
                        $"Parent directory does not exist: {directory}");
                }
            }

            // Atomic write using temp file + move
            if (string.IsNullOrEmpty(directory))
            {
                directory = _workspaceRoot;
            }

            var tempPath = Path.Combine(
                directory,
                $".{Path.GetFileName(absolutePath)}.{Guid.NewGuid():N}.tmp");

            try
            {
                await File.WriteAllTextAsync(tempPath, scriptContent, Encoding.UTF8, cancellationToken);
                File.Move(tempPath, absolutePath, overwrite: true);
            }
            catch
            {
                // Clean up temp file on failure (best-effort, ignore all cleanup errors)
                try
                {
                    if (File.Exists(tempPath))
                    {
                        File.Delete(tempPath);
                    }
                }
                catch
                {
                    // Ignore all cleanup failures - this is best-effort
                }
                throw;
            }

            return ToolResult<CreateCsharpScriptResponse>.Ok(new CreateCsharpScriptResponse
            {
                AbsolutePath = absolutePath,
                BytesWritten = contentBytes,
                ClassName = request.ClassName,
                BaseType = request.BaseType,
                Message = $"C# script '{request.ClassName}' created successfully at '{request.Path}'."
            });
        }
        catch (InvalidOperationException ex)
        {
            return ToolResult<CreateCsharpScriptResponse>.Fail(
                ToolErrorCode.PathOutsideWorkspace,
                ex.Message);
        }
        catch (Exception ex)
        {
            return ToolResult<CreateCsharpScriptResponse>.Fail(
                ToolErrorCode.InternalError,
                $"Failed to create C# script: {ex.Message}");
        }
    }

    /// <summary>
    /// Generates a C# script with idiomatic Godot 4 structure.
    /// </summary>
    private static string GenerateCSharpScript(
        string className,
        string baseType,
        string? @namespace,
        bool generateReady,
        bool generateProcess)
    {
        var sb = new StringBuilder();

        // Using directive
        sb.AppendLine("using Godot;");
        sb.AppendLine();

        // Namespace (if provided)
        if (!string.IsNullOrWhiteSpace(@namespace))
        {
            sb.AppendLine($"namespace {@namespace};");
            sb.AppendLine();
        }

        // Class declaration (partial class is idiomatic for Godot C#)
        sb.AppendLine($"public partial class {className} : {baseType}");
        sb.AppendLine("{");

        // _Ready method
        if (generateReady)
        {
            sb.AppendLine("\tpublic override void _Ready()");
            sb.AppendLine("\t{");
            sb.AppendLine("\t}");
        }

        // _Process method
        if (generateProcess)
        {
            if (generateReady)
            {
                sb.AppendLine();
            }
            sb.AppendLine("\tpublic override void _Process(double delta)");
            sb.AppendLine("\t{");
            sb.AppendLine("\t}");
        }

        sb.AppendLine("}");

        return sb.ToString();
    }

    /// <summary>
    /// Validates if a string is a valid C# identifier.
    /// Basic validation - checks for valid start character and valid subsequent characters.
    /// Also rejects C# keywords.
    /// </summary>
    private static bool IsValidCSharpIdentifier(string identifier)
    {
        if (string.IsNullOrWhiteSpace(identifier))
            return false;

        // C# keywords that cannot be used as identifiers without @ prefix
        var keywords = new HashSet<string>(StringComparer.Ordinal)
        {
            "abstract", "as", "base", "bool", "break", "byte", "case", "catch", "char", "checked",
            "class", "const", "continue", "decimal", "default", "delegate", "do", "double", "else",
            "enum", "event", "explicit", "extern", "false", "finally", "fixed", "float", "for",
            "foreach", "goto", "if", "implicit", "in", "int", "interface", "internal", "is", "lock",
            "long", "namespace", "new", "null", "object", "operator", "out", "override", "params",
            "private", "protected", "public", "readonly", "ref", "return", "sbyte", "sealed",
            "short", "sizeof", "stackalloc", "static", "string", "struct", "switch", "this", "throw",
            "true", "try", "typeof", "uint", "ulong", "unchecked", "unsafe", "ushort", "using",
            "virtual", "void", "volatile", "while"
        };

        // Allow dots for namespaces
        var parts = identifier.Split('.');
        foreach (var part in parts)
        {
            if (string.IsNullOrWhiteSpace(part))
                return false;

            // Check if part is a C# keyword
            if (keywords.Contains(part))
                return false;

            // Must start with letter or underscore
            if (!char.IsLetter(part[0]) && part[0] != '_')
                return false;

            // Rest must be letters, digits, or underscores
            for (int i = 1; i < part.Length; i++)
            {
                if (!char.IsLetterOrDigit(part[i]) && part[i] != '_')
                    return false;
            }
        }

        return true;
    }
}
