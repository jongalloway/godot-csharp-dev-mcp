using System.Collections.Concurrent;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using GodotCSharpDevMcp.Core.Configuration;
using GodotCSharpDevMcp.Core.Exceptions;

namespace GodotCSharpDevMcp.Core.Security;

/// <summary>
/// Validates file paths against security boundaries and configuration rules.
/// </summary>
public sealed class PathValidator
{
    private static readonly ConcurrentDictionary<string, Regex> _regexCache = new();
    private readonly ServerConfiguration _configuration;
    private readonly string _normalizedWorkspaceRoot;

    /// <summary>
    /// Initializes a new instance of the <see cref="PathValidator"/> class.
    /// </summary>
    /// <param name="configuration">The server configuration.</param>
    public PathValidator(ServerConfiguration configuration)
    {
        _configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
        _configuration.Validate();
        _normalizedWorkspaceRoot = NormalizePath(_configuration.WorkspaceRoot);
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
            throw new SecurityException(
                $"Access denied: Path is outside workspace root. Path: {path}, Workspace: {_configuration.WorkspaceRoot}");
        }

        // Check against denylist patterns (takes precedence)
        if (_configuration.DenylistPatterns != null && MatchesAnyPattern(normalizedPath, _configuration.DenylistPatterns))
        {
            throw new SecurityException($"Access denied: Path matches denylist pattern. Path: {path}");
        }

        // Check against allowlist patterns if configured
        if (_configuration.AllowlistPatterns != null && !MatchesAnyPattern(normalizedPath, _configuration.AllowlistPatterns))
        {
            throw new SecurityException($"Access denied: Path does not match allowlist pattern. Path: {path}");
        }

        // Check if path exists if required
        if (requireExisting && !File.Exists(normalizedPath) && !Directory.Exists(normalizedPath))
        {
            throw new SecurityException($"Path does not exist: {path}");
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
            throw new ReadOnlyModeException(
                $"Write operation denied: Server is in read-only mode. Path: {path}");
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
                $"File size limit exceeded. File: {filePath}, Size: {fileSize} bytes, Max: {_configuration.MaxFileSizeBytes} bytes",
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
        // The path must start with the workspace root
        // We use StartsWith with the appropriate comparison for the platform
        return normalizedPath.StartsWith(_normalizedWorkspaceRoot, StringComparison.Ordinal) &&
               (normalizedPath.Length == _normalizedWorkspaceRoot.Length ||
                normalizedPath[_normalizedWorkspaceRoot.Length] == Path.DirectorySeparatorChar);
    }

    /// <summary>
    /// Checks if a path matches any of the specified glob patterns.
    /// </summary>
    private bool MatchesAnyPattern(string normalizedPath, IReadOnlyList<string> patterns)
    {
        // Get the relative path from workspace root for pattern matching
        string relativePath = GetRelativePath(normalizedPath);

        foreach (var pattern in patterns)
        {
            if (MatchesGlobPattern(relativePath, pattern) || MatchesGlobPattern(normalizedPath, pattern))
            {
                return true;
            }
        }

        return false;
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
    /// Matches a path against a glob-style pattern.
    /// Supports: * (any characters), ** (any directories), ? (single character).
    /// </summary>
    private static bool MatchesGlobPattern(string path, string pattern)
    {
        // Normalize path separators in the pattern
        pattern = pattern.Replace('/', Path.DirectorySeparatorChar).Replace('\\', Path.DirectorySeparatorChar);
        
        // Convert glob pattern to regex
        string regexPattern = "^" + Regex.Escape(pattern)
            .Replace("\\*\\*/", ".*(?:[\\\\/]|$)") // ** matches any directories (with optional trailing separator)
            .Replace("\\*\\*", ".*") // ** at end matches anything
            .Replace("\\*", "[^\\\\/]*") // * matches any characters except directory separators
            .Replace("\\?", ".") // ? matches single character
            + "$";

        // Use cached regex for better performance
        var regex = _regexCache.GetOrAdd(regexPattern, 
            static pattern => new Regex(pattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled));
        
        return regex.IsMatch(path);
    }
}
