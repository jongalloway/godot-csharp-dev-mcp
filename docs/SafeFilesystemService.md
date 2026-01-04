# Safe Filesystem Service

## Overview

The `SafeFilesystemService` provides a safe, deterministic filesystem abstraction for all file operations in the Godot C# Dev MCP Server. It ensures that all filesystem operations are properly scoped, validated, and executed in a consistent manner.

## Safety Guarantees

### Path Validation & Workspace Scoping

- **All paths are validated** against a configured workspace root
- **Path traversal attacks are prevented** (e.g., `../../../etc/passwd`)
- **Relative paths are resolved** to absolute paths within the workspace
- **Paths outside the workspace are rejected** with clear error messages

### Read-Only Mode

The service supports a **read-only mode** that prevents all write operations:
- File writes
- File deletions
- Directory creation

When configured as read-only, any write operation will throw an `InvalidOperationException` with a clear error message.

### Atomic Writes

All write operations are **atomic** where supported by the filesystem:

1. Content is written to a temporary file in the same directory
2. The temporary file is moved to replace the target file atomically
3. If the write fails, the temporary file is cleaned up
4. No partial writes are left on disk

This ensures that:
- Concurrent readers never see partial/corrupted data
- Failed writes don't leave the filesystem in an inconsistent state
- Write operations are all-or-nothing

### UTF-8 Consistency

All text operations use **UTF-8 encoding** consistently:
- `ReadAllTextAsync` reads files as UTF-8
- `WriteAllTextAsync` writes files as UTF-8
- This ensures proper handling of international characters and emojis

## Determinism Guarantees

### Stable Directory Listings

All directory listing operations return **sorted, deterministic results**:

- `ListFiles()` - Returns files sorted by path using ordinal comparison
- `ListDirectories()` - Returns directories sorted by path using ordinal comparison
- `ListFilesRecursive()` - Returns all files in directory tree, sorted

This ensures:
- Consistent ordering across different filesystems and operating systems
- Reproducible results for testing and automation
- Predictable behavior for MCP tools

### Default Exclusion Patterns

The service automatically excludes common temporary and build directories:

- `.git` - Git repository metadata
- `bin/` and `obj/` - .NET build outputs (case-insensitive)
- `.vs/` - Visual Studio temporary files
- `.vscode/` - VS Code workspace files
- `node_modules/` - Node.js dependencies
- `.godot/` - Godot engine cache and temporary files

These exclusions:
- Reduce noise in file listings
- Improve performance by skipping large directories
- Can be overridden with `includeExcluded: true` parameter

## Usage Examples

### Basic Setup

```csharp
var options = new SafeFilesystemOptions
{
    WorkspaceRoot = "/path/to/godot/project",
    ReadOnly = false // Allow write operations
};

var fileService = new SafeFilesystemService(options);
```

### Reading Files

```csharp
// Read text file with UTF-8 encoding
string content = await fileService.ReadAllTextAsync("Scripts/Player.cs");

// Read binary file
byte[] data = await fileService.ReadAllBytesAsync("Assets/icon.png");

// Check if file exists
bool exists = fileService.FileExists("project.godot");
```

### Writing Files

```csharp
// Write text file atomically with UTF-8 encoding
await fileService.WriteAllTextAsync("Scripts/NewScript.cs", csharpCode);

// Write binary file atomically
await fileService.WriteAllBytesAsync("Assets/data.bin", binaryData);

// Create directory
fileService.CreateDirectory("Scenes/Levels");
```

### Listing Files

```csharp
// List files in directory (excludes bin, obj, .git, etc.)
var files = fileService.ListFiles("Scripts");

// List all C# files recursively (sorted, stable order)
var csFiles = fileService.ListFilesRecursive(".", "*.cs");

// List directories (sorted, stable order)
var directories = fileService.ListDirectories(".");

// Include normally-excluded directories
var allFiles = fileService.ListFilesRecursive(".", includeExcluded: true);
```

### Path Validation

```csharp
// Validate and normalize a path
try
{
    string validatedPath = fileService.ValidatePath("Scripts/../Scenes/Main.tscn");
    // validatedPath is now an absolute path within the workspace
}
catch (InvalidOperationException ex)
{
    // Path is outside workspace or invalid
    Console.Error.WriteLine($"Invalid path: {ex.Message}");
}
```

## Configuration

### SafeFilesystemOptions

| Property | Type | Required | Description |
|----------|------|----------|-------------|
| `WorkspaceRoot` | `string` | Yes | Absolute path to workspace root. All operations are scoped to this directory. |
| `ReadOnly` | `bool` | No | When `true`, all write operations will fail. Default: `false` |
| `DefaultExcludePatterns` | `IReadOnlyList<string>` | No | Glob-style patterns for directories to exclude. Has sensible defaults. |

### Custom Exclusion Patterns

```csharp
var options = new SafeFilesystemOptions
{
    WorkspaceRoot = "/path/to/project",
    DefaultExcludePatterns = new[]
    {
        ".git",
        "**/bin",
        "**/obj",
        "custom-temp-dir",
        "**/cache"
    }
};
```

Patterns:
- `pattern` / `**/pattern` - Matches any directory path segment with this name (case-insensitive). The `**/` prefix is optional and does not change the current matching behavior; it is accepted for familiarity with common glob syntax.

**Note**: All pattern matching is case-insensitive to handle common variations (e.g., `bin`, `Bin`, `BIN`).

## Error Handling

The service uses clear, machine-readable error types:

| Error Type | When Thrown | Example |
|------------|-------------|---------|
| `ArgumentNullException` | Options or required parameters are null | Constructor with null options |
| `ArgumentException` | Invalid workspace configuration | Relative path, non-existent directory |
| `InvalidOperationException` | Path outside workspace or read-only violation | Path traversal, write in read-only mode |

All errors include descriptive messages suitable for logging and user feedback.

## Thread Safety

The `SafeFilesystemService` is **thread-safe for reading** operations. However, care should be taken with concurrent write operations to the same file:

- Multiple concurrent reads are safe
- Atomic writes protect individual file integrity
- Application-level coordination may be needed for complex multi-file operations

## Testing

The service includes comprehensive unit tests covering:

- Path validation and normalization
- Workspace boundary enforcement
- Atomic write behavior
- Directory listing ordering
- Exclusion pattern filtering
- UTF-8 encoding consistency
- Read-only mode enforcement

Tests use temporary directories and are fully isolated from each other.

## Integration with MCP Tools

All MCP tools should use `SafeFilesystemService` instead of direct `System.IO` APIs to ensure:

1. **Security**: Paths are validated and scoped
2. **Consistency**: UTF-8 encoding and deterministic listings
3. **Safety**: Atomic writes and read-only mode support
4. **Testability**: Service can be mocked for unit testing

Example integration:

```csharp
public class ListProjectFilesTool
{
    private readonly SafeFilesystemService _fileService;

    public ListProjectFilesTool(SafeFilesystemService fileService)
    {
        _fileService = fileService;
    }

    public async Task<IReadOnlyList<string>> ExecuteAsync(string directory)
    {
        // Automatically validated, sorted, and filtered
        return _fileService.ListFilesRecursive(directory, "*.cs");
    }
}
```

## Future Enhancements

Potential future improvements:

- **Custom glob pattern matching** for more sophisticated filtering
- **File watching/monitoring** capabilities
- **Checksums and integrity verification** for important files
- **Compression support** for large file operations
- **Batch operations** for improved performance
