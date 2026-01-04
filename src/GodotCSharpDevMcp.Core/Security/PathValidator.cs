using System.Runtime.InteropServices;
using GodotCSharpDevMcp.Core.Configuration;
using GodotCSharpDevMcp.Core.Exceptions;
using Microsoft.Extensions.FileSystemGlobbing;

namespace GodotCSharpDevMcp.Core.Security;

/// <summary>
/// Validates file paths against security boundaries and configuration rules.
/// </summary>
public sealed class PathValidator
{
    private readonly ServerConfiguration _configuration;
    private readonly string _normalizedWorkspaceRoot;
    private readonly Matcher? _allowlistMatcher;
    private readonly Matcher? _denylistMatcher;

    /// <summary>
    /// Initializes a new instance of the <see cref="PathValidator"/> class.
    /// </summary>
    /// <param name="configuration">The server configuration.</param>
    public PathValidator(ServerConfiguration configuration)
    {
        _configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
        _configuration.Validate();
        _normalizedWorkspaceRoot = NormalizePath(_configuration.WorkspaceRoot);

        // Initialize glob matchers if patterns are provided
        if (_configuration.AllowlistPatterns != null && _configuration.AllowlistPatterns.Count > 0)
        {
            _allowlistMatcher = new Matcher(GetStringComparison());
            _allowlistMatcher.AddIncludePatterns(_configuration.AllowlistPatterns);
        }

        if (_configuration.DenylistPatterns != null && _configuration.DenylistPatterns.Count > 0)
        {
            _denylistMatcher = new Matcher(GetStringComparison());
            _denylistMatcher.AddIncludePatterns(_configuration.DenylistPatterns);
        }
    }

    /// <summary>
    /// Gets the appropriate string comparison mode for the current platform.
    /// </summary>
    private static StringComparison GetStringComparison()
    {
        // Windows is case-insensitive, Unix is case-sensitive
        return RuntimeInformation.IsOSPlatform(OSPlatform.Windows)
            ? StringComparison.OrdinalIgnoreCase
            : StringComparison.Ordinal;
    }

    /// <summary>
    /// Validates that a path is within the workspace root and adheres to all security rules.
    /// </summary>
    /// <param name="path">The path to validate.</param>
    /// <param name="requireExisting">If true, the path must exist.</param>
    /// <returns>The normalized absolute path.</returns>
    /// <exception cref="SecurityException">Thrown when the path violates security boundaries.</exception>
    public string ValidatePath(string path, bool requireExisting = false)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            throw new SecurityException("Path cannot be null or empty.");
        }

        // Convert relative paths to absolute based on workspace root
        string absolutePath = Path.IsPathFullyQualified(path)
            ? path
            : Path.GetFullPath(path, _configuration.WorkspaceRoot);

        // Normalize the path
        string normalizedPath = NormalizePath(absolutePath);

        // Check if path is within workspace root
        if (!IsWithinWorkspace(normalizedPath))
        {
            throw new SecurityException("Access denied: Path is outside workspace root.");
        }

        // Check against denylist patterns (takes precedence)
        if (MatchesAnyPattern(normalizedPath, _denylistMatcher))
        {
            throw new SecurityException("Access denied: Path matches denylist pattern.");
        }

        // Check against allowlist patterns if configured
        if (_allowlistMatcher != null && !MatchesAnyPattern(normalizedPath, _allowlistMatcher))
        {
            throw new SecurityException("Access denied: Path does not match allowlist pattern.");
        }

        // Check if path exists if required
        if (requireExisting && !File.Exists(normalizedPath) && !Directory.Exists(normalizedPath))
        {
            throw new SecurityException("Path does not exist.");
        }

        // Resolve symlinks to prevent workspace escape
        // If the path exists, check if it's a symlink and ensure the target is within workspace
        if (File.Exists(normalizedPath) || Directory.Exists(normalizedPath))
        {
            string resolvedPath = ResolveSymlinks(normalizedPath, maxDepth: 40);
            if (!IsWithinWorkspace(resolvedPath))
            {
                throw new SecurityException("Access denied: Symlink target is outside workspace root.");
            }
            normalizedPath = resolvedPath;
        }

        return normalizedPath;
    }

    /// <summary>
    /// Validates that a write operation is allowed.
    /// </summary>
    /// <param name="path">The path to write to.</param>
    /// <returns>The normalized absolute path.</returns>
    /// <exception cref="ReadOnlyModeException">Thrown when server is in read-only mode.</exception>
    /// <exception cref="SecurityException">Thrown when the path violates security boundaries.</exception>
    public string ValidateWritePath(string path)
    {
        if (_configuration.ReadOnlyMode)
        {
            throw new ReadOnlyModeException("Write operation denied: Server is in read-only mode.");
        }

        return ValidatePath(path, requireExisting: false);
    }

    /// <summary>
    /// Validates that a file size is within limits.
    /// </summary>
    /// <param name="filePath">The file path.</param>
    /// <param name="fileSize">The file size in bytes.</param>
    /// <exception cref="FileSizeLimitException">Thrown when file size exceeds limits.</exception>
    public void ValidateFileSize(string filePath, long fileSize)
    {
        if (fileSize > _configuration.MaxFileSizeBytes)
        {
            throw new FileSizeLimitException(
                $"File size limit exceeded. Size: {fileSize} bytes, Max: {_configuration.MaxFileSizeBytes} bytes",
                fileSize,
                _configuration.MaxFileSizeBytes);
        }
    }

    /// <summary>
    /// Normalizes a path for comparison.
    /// On Windows, this performs case-insensitive normalization.
    /// On Unix-like systems, this is case-sensitive.
    /// </summary>
    private static string NormalizePath(string path)
    {
        // Get full path to resolve any relative components and .. sequences
        string fullPath = Path.GetFullPath(path);

        // Normalize directory separators
        fullPath = fullPath.Replace(Path.AltDirectorySeparatorChar, Path.DirectorySeparatorChar);

        // Remove trailing directory separator (except for root)
        if (fullPath.Length > 1 && fullPath[^1] == Path.DirectorySeparatorChar)
        {
            fullPath = fullPath.TrimEnd(Path.DirectorySeparatorChar);
        }

        // On Windows, normalize to lowercase for case-insensitive comparison
        if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
        {
            fullPath = fullPath.ToLowerInvariant();
        }

        return fullPath;
    }

    /// <summary>
    /// Checks if a path is within the workspace root.
    /// </summary>
    private bool IsWithinWorkspace(string normalizedPath)
    {
        // Paths are normalized by NormalizePath, so we can safely use Ordinal comparison here
        return normalizedPath.StartsWith(_normalizedWorkspaceRoot, StringComparison.Ordinal) &&
               (normalizedPath.Length == _normalizedWorkspaceRoot.Length ||
                normalizedPath[_normalizedWorkspaceRoot.Length] == Path.DirectorySeparatorChar);
    }

    /// <summary>
    /// Checks if a path matches any of the specified glob patterns.
    /// </summary>
    private bool MatchesAnyPattern(string normalizedPath, Matcher? matcher)
    {
        if (matcher == null)
        {
            return false;
        }

        // Get the relative path from workspace root for pattern matching
        string relativePath = GetRelativePath(normalizedPath);
        
        // FileSystemGlobbing expects forward slashes for patterns
        relativePath = relativePath.Replace(Path.DirectorySeparatorChar, '/');

        // Match against patterns
        var result = matcher.Match(relativePath);
        return result.HasMatches;
    }

    /// <summary>
    /// Gets the relative path from the workspace root.
    /// </summary>
    private string GetRelativePath(string normalizedPath)
    {
        if (normalizedPath.StartsWith(_normalizedWorkspaceRoot, StringComparison.Ordinal))
        {
            var relativePath = normalizedPath[_normalizedWorkspaceRoot.Length..];
            // Remove leading directory separator
            if (relativePath.Length > 0 && relativePath[0] == Path.DirectorySeparatorChar)
            {
                relativePath = relativePath[1..];
            }
            return relativePath;
        }
        return normalizedPath;
    }

    /// <summary>
    /// Resolves symbolic links in a path to their final target.
    /// Returns the normalized path of the final target.
    /// Protects against circular symlinks by limiting recursion depth.
    /// </summary>
    /// <param name="path">The path to resolve.</param>
    /// <param name="maxDepth">Maximum symlink resolution depth to prevent infinite recursion (default: 40, similar to Linux MAXSYMLINKS).</param>
    /// <param name="currentDepth">Current recursion depth (used internally).</param>
    /// <returns>The normalized path after resolving all symlinks.</returns>
    private string ResolveSymlinks(string path, int maxDepth = 40, int currentDepth = 0)
    {
        // Prevent infinite recursion from circular symlinks
        if (currentDepth >= maxDepth)
        {
            throw new SecurityException("Unable to verify path safety. Symlink chain exceeds maximum depth (possible circular reference).");
        }

        try
        {
            // Check if it's a file
            if (File.Exists(path))
            {
                var fileInfo = new FileInfo(path);
                // LinkTarget property is available in .NET 6+
                if (fileInfo.LinkTarget != null)
                {
                    // Resolve the link target
                    string target = fileInfo.LinkTarget;
                    // Make it absolute if relative
                    if (!Path.IsPathFullyQualified(target))
                    {
                        target = Path.GetFullPath(target, Path.GetDirectoryName(path) ?? _configuration.WorkspaceRoot);
                    }
                    // Recursively resolve in case of chained symlinks
                    return NormalizePath(ResolveSymlinks(target, maxDepth, currentDepth + 1));
                }
            }
            // Check if it's a directory
            else if (Directory.Exists(path))
            {
                var dirInfo = new DirectoryInfo(path);
                // LinkTarget property is available in .NET 6+
                if (dirInfo.LinkTarget != null)
                {
                    // Resolve the link target
                    string target = dirInfo.LinkTarget;
                    // Make it absolute if relative
                    if (!Path.IsPathFullyQualified(target))
                    {
                        target = Path.GetFullPath(target, Path.GetDirectoryName(path) ?? _configuration.WorkspaceRoot);
                    }
                    // Recursively resolve in case of chained symlinks
                    return NormalizePath(ResolveSymlinks(target, maxDepth, currentDepth + 1));
                }
            }

            // Not a symlink or path doesn't exist yet (which is fine for new files)
            return NormalizePath(path);
        }
        catch (SecurityException)
        {
            // Re-throw security exceptions
            throw;
        }
        catch (Exception ex)
        {
            // If we can't determine symlink status, be conservative and reject
            // Log minimal diagnostic information without exposing sensitive details
            Console.Error.WriteLine($"[PathValidator] ResolveSymlinks failed. Exception type: {ex.GetType().FullName}");
            throw new SecurityException("Unable to verify path safety. The path may contain symbolic links that cannot be resolved.");
        }
    }
}
