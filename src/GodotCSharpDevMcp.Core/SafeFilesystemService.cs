using System.Text;

namespace GodotCSharpDevMcp.Core;

/// <summary>
/// Provides safe filesystem operations with path validation, atomic writes, and deterministic listings.
/// All operations are scoped to a configured workspace root.
/// </summary>
public sealed class SafeFilesystemService
{
    private const int RecursivePatternPrefixLength = 3; // Length of "**/" prefix
    private readonly SafeFilesystemOptions _options;
    private readonly string _normalizedWorkspaceRoot;

    /// <summary>
    /// Initializes a new instance of the SafeFilesystemService.
    /// </summary>
    /// <param name="options">Configuration options for the service.</param>
    /// <exception cref="ArgumentException">Thrown when workspace root is invalid.</exception>
    public SafeFilesystemService(SafeFilesystemOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        
        if (string.IsNullOrWhiteSpace(options.WorkspaceRoot))
        {
            throw new ArgumentException("Workspace root cannot be null or empty.", nameof(options));
        }

        if (!Path.IsPathRooted(options.WorkspaceRoot))
        {
            throw new ArgumentException("Workspace root must be an absolute path.", nameof(options));
        }

        _options = options;
        _normalizedWorkspaceRoot = NormalizePath(options.WorkspaceRoot).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);

        if (!Directory.Exists(_normalizedWorkspaceRoot))
        {
            throw new ArgumentException($"Workspace root does not exist: {options.WorkspaceRoot}", nameof(options));
        }
    }

    /// <summary>
    /// Validates and resolves a path relative to the workspace root.
    /// Accepts "." which resolves to the workspace root itself.
    /// </summary>
    /// <param name="path">The path to validate (absolute or relative). Cannot be null, empty, or whitespace.</param>
    /// <returns>The normalized absolute path.</returns>
    /// <exception cref="InvalidOperationException">Thrown when path is outside workspace root.</exception>
    public string ValidatePath(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        // Convert to absolute path if relative
        string absolutePath = Path.IsPathRooted(path)
            ? path
            : Path.Combine(_normalizedWorkspaceRoot, path);

        string normalized = NormalizePath(absolutePath);

        // Ensure the path is within the workspace root
        if (!IsPathInWorkspace(normalized))
        {
            throw new InvalidOperationException(
                "Path is outside the configured workspace root.");
        }

        return normalized;
    }

    /// <summary>
    /// Reads the entire contents of a file as UTF-8 text.
    /// </summary>
    /// <param name="path">Path to the file (absolute or relative to workspace).</param>
    /// <returns>The file contents as a string.</returns>
    public async Task<string> ReadAllTextAsync(string path, CancellationToken cancellationToken = default)
    {
        var validatedPath = ValidatePath(path);
        return await File.ReadAllTextAsync(validatedPath, Encoding.UTF8, cancellationToken);
    }

    /// <summary>
    /// Writes text to a file atomically using UTF-8 encoding.
    /// Creates a temporary file, writes content, then replaces the target file.
    /// </summary>
    /// <param name="path">Path to the file (absolute or relative to workspace).</param>
    /// <param name="contents">The text to write.</param>
    public async Task WriteAllTextAsync(string path, string contents, CancellationToken cancellationToken = default)
    {
        ThrowIfReadOnly();

        var validatedPath = ValidatePath(path);
        
        // Ensure parent directory exists
        var directory = Path.GetDirectoryName(validatedPath);
        if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
        {
            Directory.CreateDirectory(directory);
        }

        // Atomic write: temp file + replace
        var tempPath = Path.Combine(
            Path.GetDirectoryName(validatedPath) ?? _normalizedWorkspaceRoot,
            $".{Path.GetFileName(validatedPath)}.{Guid.NewGuid():N}.tmp");

        try
        {
            await File.WriteAllTextAsync(tempPath, contents, Encoding.UTF8, cancellationToken);
            File.Move(tempPath, validatedPath, overwrite: true);
        }
        catch
        {
            // Clean up temp file on failure (best-effort, race-safe)
            try
            {
                if (File.Exists(tempPath))
                {
                    File.Delete(tempPath);
                }
            }
            catch (FileNotFoundException)
            {
                // Temp file was already deleted by another process; ignore
            }
            throw;
        }
    }

    /// <summary>
    /// Reads the entire contents of a file as bytes.
    /// </summary>
    /// <param name="path">Path to the file (absolute or relative to workspace).</param>
    /// <returns>The file contents as a byte array.</returns>
    public async Task<byte[]> ReadAllBytesAsync(string path, CancellationToken cancellationToken = default)
    {
        var validatedPath = ValidatePath(path);
        return await File.ReadAllBytesAsync(validatedPath, cancellationToken);
    }

    /// <summary>
    /// Writes bytes to a file atomically.
    /// Creates a temporary file, writes content, then replaces the target file.
    /// </summary>
    /// <param name="path">Path to the file (absolute or relative to workspace).</param>
    /// <param name="contents">The bytes to write.</param>
    public async Task WriteAllBytesAsync(string path, byte[] contents, CancellationToken cancellationToken = default)
    {
        ThrowIfReadOnly();

        var validatedPath = ValidatePath(path);
        
        // Ensure parent directory exists
        var directory = Path.GetDirectoryName(validatedPath);
        if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
        {
            Directory.CreateDirectory(directory);
        }

        // Atomic write: temp file + replace
        var tempPath = Path.Combine(
            Path.GetDirectoryName(validatedPath) ?? _normalizedWorkspaceRoot,
            $".{Path.GetFileName(validatedPath)}.{Guid.NewGuid():N}.tmp");

        try
        {
            await File.WriteAllBytesAsync(tempPath, contents, cancellationToken);
            File.Move(tempPath, validatedPath, overwrite: true);
        }
        catch
        {
            // Clean up temp file on failure (best-effort, race-safe)
            try
            {
                if (File.Exists(tempPath))
                {
                    File.Delete(tempPath);
                }
            }
            catch (FileNotFoundException)
            {
                // Temp file was already deleted by another process; ignore
            }
            throw;
        }
    }

    /// <summary>
    /// Checks if a file exists within the workspace.
    /// </summary>
    /// <param name="path">Path to check (absolute or relative to workspace).</param>
    /// <returns>True if the file exists, false otherwise.</returns>
    public bool FileExists(string path)
    {
        var validatedPath = ValidatePath(path);
        return File.Exists(validatedPath);
    }

    /// <summary>
    /// Checks if a directory exists within the workspace.
    /// </summary>
    /// <param name="path">Path to check (absolute or relative to workspace).</param>
    /// <returns>True if the directory exists, false otherwise.</returns>
    public bool DirectoryExists(string path)
    {
        var validatedPath = ValidatePath(path);
        return Directory.Exists(validatedPath);
    }

    /// <summary>
    /// Deletes a file within the workspace.
    /// </summary>
    /// <param name="path">Path to the file to delete (absolute or relative to workspace).</param>
    public void DeleteFile(string path)
    {
        ThrowIfReadOnly();

        var validatedPath = ValidatePath(path);
        if (File.Exists(validatedPath))
        {
            File.Delete(validatedPath);
        }
    }

    /// <summary>
    /// Lists files in a directory with stable, deterministic ordering.
    /// </summary>
    /// <param name="directoryPath">Path to the directory (absolute or relative to workspace).</param>
    /// <param name="searchPattern">Optional search pattern (default: "*").</param>
    /// <param name="includeExcluded">When false (default), applies default exclusion patterns.</param>
    /// <returns>A sorted list of file paths.</returns>
    public IReadOnlyList<string> ListFiles(
        string directoryPath,
        string searchPattern = "*",
        bool includeExcluded = false)
    {
        var validatedPath = ValidatePath(directoryPath);
        
        if (!Directory.Exists(validatedPath))
        {
            return Array.Empty<string>();
        }

        var files = Directory.GetFiles(validatedPath, searchPattern, SearchOption.TopDirectoryOnly);
        
        // Apply exclusion patterns if needed
        if (!includeExcluded && _options.DefaultExcludePatterns.Count > 0)
        {
            files = files.Where(f => !ShouldExclude(f)).ToArray();
        }

        // Stable, deterministic ordering
        Array.Sort(files, StringComparer.Ordinal);
        
        return files;
    }

    /// <summary>
    /// Lists directories in a directory with stable, deterministic ordering.
    /// </summary>
    /// <param name="directoryPath">Path to the directory (absolute or relative to workspace).</param>
    /// <param name="searchPattern">Optional search pattern (default: "*").</param>
    /// <param name="includeExcluded">When false (default), applies default exclusion patterns.</param>
    /// <returns>A sorted list of directory paths.</returns>
    public IReadOnlyList<string> ListDirectories(
        string directoryPath,
        string searchPattern = "*",
        bool includeExcluded = false)
    {
        var validatedPath = ValidatePath(directoryPath);
        
        if (!Directory.Exists(validatedPath))
        {
            return Array.Empty<string>();
        }

        var directories = Directory.GetDirectories(validatedPath, searchPattern, SearchOption.TopDirectoryOnly);
        
        // Apply exclusion patterns if needed
        if (!includeExcluded && _options.DefaultExcludePatterns.Count > 0)
        {
            directories = directories.Where(d => !ShouldExclude(d)).ToArray();
        }

        // Stable, deterministic ordering
        Array.Sort(directories, StringComparer.Ordinal);
        
        return directories;
    }

    /// <summary>
    /// Recursively lists all files in a directory tree with stable ordering.
    /// </summary>
    /// <param name="directoryPath">Path to the directory (absolute or relative to workspace).</param>
    /// <param name="searchPattern">Optional search pattern (default: "*").</param>
    /// <param name="includeExcluded">When false (default), applies default exclusion patterns.</param>
    /// <returns>A sorted list of file paths.</returns>
    public IReadOnlyList<string> ListFilesRecursive(
        string directoryPath,
        string searchPattern = "*",
        bool includeExcluded = false)
    {
        var validatedPath = ValidatePath(directoryPath);
        
        if (!Directory.Exists(validatedPath))
        {
            return Array.Empty<string>();
        }

        var files = Directory.GetFiles(validatedPath, searchPattern, SearchOption.AllDirectories);
        
        // Apply exclusion patterns if needed
        if (!includeExcluded && _options.DefaultExcludePatterns.Count > 0)
        {
            files = files.Where(f => !ShouldExclude(f)).ToArray();
        }

        // Stable, deterministic ordering
        Array.Sort(files, StringComparer.Ordinal);
        
        return files;
    }

    /// <summary>
    /// Creates a directory within the workspace.
    /// </summary>
    /// <param name="path">Path to the directory (absolute or relative to workspace).</param>
    public void CreateDirectory(string path)
    {
        ThrowIfReadOnly();

        var validatedPath = ValidatePath(path);
        Directory.CreateDirectory(validatedPath);
    }

    /// <summary>
    /// Normalizes a path to use consistent directory separators and resolve relative segments.
    /// </summary>
    private static string NormalizePath(string path)
    {
        // Get full path to resolve .. and . segments
        var fullPath = Path.GetFullPath(path);
        
        // Normalize directory separators
        return fullPath.Replace(Path.AltDirectorySeparatorChar, Path.DirectorySeparatorChar);
    }

    /// <summary>
    /// Checks if a normalized path is within the workspace root.
    /// </summary>
    private bool IsPathInWorkspace(string normalizedPath)
    {
        // Both paths should already be normalized
        // Check if path starts with workspace root
        if (!normalizedPath.StartsWith(_normalizedWorkspaceRoot, StringComparison.Ordinal))
        {
            return false;
        }

        // If lengths are equal, paths must be identical
        if (normalizedPath.Length == _normalizedWorkspaceRoot.Length)
        {
            return normalizedPath.Equals(_normalizedWorkspaceRoot, StringComparison.Ordinal);
        }

        // Path is longer: the next character must be a directory separator.
        // This is security-critical: it prevents a workspace root like "/app" from
        // incorrectly treating "/application/..." as inside the workspace when using StartsWith.
        return normalizedPath[_normalizedWorkspaceRoot.Length] == Path.DirectorySeparatorChar;
    }

    /// <summary>
    /// Checks if a path should be excluded based on default patterns.
    /// Pattern matching is case-insensitive to handle common variations (bin/Bin/BIN, obj/Obj/OBJ).
    /// </summary>
    /// <param name="path">Path to check. Assumed to already be normalized.</param>
    private bool ShouldExclude(string path)
    {
        // Split by directory separator. Path is already normalized, so we only need the primary separator.
        var pathSegments = path.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        
        foreach (var pattern in _options.DefaultExcludePatterns)
        {
            if (pattern.StartsWith("**/"))
            {
                // Recursive pattern: check if any segment matches (case-insensitive)
                var segmentPattern = pattern[RecursivePatternPrefixLength..];
                if (pathSegments.Any(s => s.Equals(segmentPattern, StringComparison.OrdinalIgnoreCase)))
                {
                    return true;
                }
            }
            else
            {
                // Direct pattern: check if any segment matches (case-insensitive)
                if (pathSegments.Any(s => s.Equals(pattern, StringComparison.OrdinalIgnoreCase)))
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>
    /// Throws if the service is configured as read-only.
    /// </summary>
    private void ThrowIfReadOnly()
    {
        if (_options.ReadOnly)
        {
            throw new InvalidOperationException("Filesystem is configured as read-only. Write operations are not allowed.");
        }
    }
}
