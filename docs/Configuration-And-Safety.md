# Configuration & Safety Model

This document describes the configuration and safety mechanisms implemented in the Godot C# Dev MCP Server to ensure deterministic and secure operations.

## Overview

The MCP server implements a robust safety model that prevents operations from escaping the configured workspace and provides clear boundaries for all file and process operations. All operations are validated against a central configuration that defines workspace boundaries, operational modes, and resource limits.

## Configuration Options

### ServerConfiguration

The `ServerConfiguration` class defines all safety boundaries and operational limits:

#### Required Settings

- **`WorkspaceRoot`** (required)
  - Type: `string`
  - Description: Absolute path to the workspace root directory. All file operations must be contained within this directory.
  - Validation: Must be an absolute path to an existing directory.
  - Example: `/home/user/my-godot-project`

#### Optional Settings

- **`ReadOnlyMode`**
  - Type: `bool`
  - Default: `false`
  - Description: When `true`, all write operations are rejected with a `ReadOnlyModeException`.
  - Use case: Safe exploration, code analysis without modification risk.

- **`MaxFileSizeBytes`**
  - Type: `long`
  - Default: `10485760` (10 MB)
  - Description: Maximum file size in bytes for read/write operations.
  - Validation: Must be positive.
  - Use case: Prevent memory exhaustion from large files.

- **`AllowlistPatterns`**
  - Type: `IReadOnlyList<string>?`
  - Default: `null` (all files allowed)
  - Description: Optional glob patterns that files must match to be accessed.
  - Pattern syntax: Supports `*` (wildcard) and `**` (recursive directory matching)
  - Note: Uses Microsoft.Extensions.FileSystemGlobbing which does not support `?` for single character matching. See [Known Limitations](./Known-Limitations.md#glob-pattern-single-character-wildcard--not-supported) for details and workarounds.
  - Examples:
    - `*.cs` - Only C# files
    - `**/*.tscn` - Scene files in any subdirectory
    - `src/**/*.cs` - C# files under src directory

- **`DenylistPatterns`**
  - Type: `IReadOnlyList<string>?`
  - Default: `null` (no files denied)
  - Description: Optional glob patterns that files must NOT match to be accessed.
  - Note: Denylist takes precedence over allowlist.
  - Examples:
    - `*.secret` - Block files with .secret extension
    - `private/**` - Block entire private directory
    - `**/.git/**` - Block git metadata

## Safety Mechanisms

### Path Validation

The `PathValidator` class provides comprehensive path validation:

1. **Workspace Boundary Enforcement**
   - All paths are normalized and validated against the workspace root
   - Path traversal attempts (e.g., `../../../etc/passwd`) are blocked
   - Both absolute and relative paths are supported (relative paths are resolved against workspace root)

2. **Path Normalization**
   - Paths are normalized to use platform-specific separators
   - On Windows: Case-insensitive comparison
   - On Unix/Linux: Case-sensitive comparison
   - Directory traversal sequences (`..`) are resolved
   - Trailing separators are removed (except for root)

3. **Pattern Matching**
   - Glob patterns are matched against relative paths from workspace root
   - Patterns support standard glob syntax: `*`, `**`
   - Denylist patterns are checked before allowlist patterns
   - Only the normalized relative path from the workspace root is checked for matches

### Error Handling

The server uses structured exceptions with machine-readable error codes:

#### SecurityException
- **Error Code**: `SECURITY_VIOLATION`
- **Thrown when**: Path is outside workspace, matches denylist, doesn't match allowlist, or doesn't exist (when required)
- **Properties**: `Code`, `Message`

#### ReadOnlyModeException
- **Error Code**: `READ_ONLY_MODE`
- **Thrown when**: Write operation attempted in read-only mode
- **Properties**: `Code`, `Message`

#### FileSizeLimitException
- **Error Code**: `FILE_SIZE_LIMIT_EXCEEDED`
- **Thrown when**: File size exceeds configured limit
- **Properties**: `Code`, `Message`, `ActualSize`, `MaxSize`

## Usage Examples

### Basic Configuration

```csharp
var config = new ServerConfiguration
{
    WorkspaceRoot = "/home/user/my-godot-project"
};

// Validate configuration (throws on invalid settings)
config.Validate();

// Create path validator
var validator = new PathValidator(config);
```

### Read-Only Mode

```csharp
var config = new ServerConfiguration
{
    WorkspaceRoot = "/home/user/my-godot-project",
    ReadOnlyMode = true
};

var validator = new PathValidator(config);

// This will throw ReadOnlyModeException
try
{
    var path = validator.ValidateWritePath("some-file.txt");
}
catch (ReadOnlyModeException ex)
{
    Console.WriteLine($"Write denied: {ex.Message}");
    Console.WriteLine($"Error code: {ex.Code}");
}
```

### Path Patterns

```csharp
var config = new ServerConfiguration
{
    WorkspaceRoot = "/home/user/my-godot-project",
    
    // Only allow C# and scene files
    AllowlistPatterns = new[] { "**/*.cs", "**/*.tscn", "**/*.tres" },
    
    // Block secret files and build artifacts
    DenylistPatterns = new[] { "*.secret", "bin/**", "obj/**" }
};

var validator = new PathValidator(config);
```

### File Size Limits

```csharp
var config = new ServerConfiguration
{
    WorkspaceRoot = "/home/user/my-godot-project",
    MaxFileSizeBytes = 5 * 1024 * 1024 // 5 MB
};

var validator = new PathValidator(config);

// Validate file size before reading
var fileInfo = new FileInfo(filePath);
validator.ValidateFileSize(filePath, fileInfo.Length);
```

### Validating Paths

```csharp
var validator = new PathValidator(config);

// Validate read path (doesn't need to exist)
var readPath = validator.ValidatePath("src/MyScript.cs");

// Validate path that must exist
var existingPath = validator.ValidatePath("project.godot", requireExisting: true);

// Validate write path (checks read-only mode)
var writePath = validator.ValidateWritePath("new-file.cs");

// Handle relative paths (resolved against workspace root)
var relativePath = validator.ValidatePath("../outside.txt"); // Throws SecurityException
```

## Best Practices

1. **Always validate configuration on startup**
   ```csharp
   config.Validate(); // Throws on invalid config
   ```

2. **Use relative paths when possible**
   - Relative paths are automatically resolved against workspace root
   - More portable across different environments

3. **Configure allowlist for production**
   - Explicitly define allowed file patterns in production
   - Reduces attack surface

4. **Use denylist for sensitive patterns**
   - Block `.git`, `.env`, `*.secret` files
   - Prevent accidental exposure of credentials

5. **Set appropriate file size limits**
   - Default 10 MB is reasonable for code files
   - Adjust based on your needs (e.g., 50 MB for asset files)

6. **Enable read-only mode for analysis**
   - Use when performing code analysis without modifications
   - Prevents accidental changes

## Security Considerations

### Workspace Isolation

The workspace root acts as a security boundary:
- All file operations are confined to this directory
- Path traversal attacks are mitigated via path normalization (e.g., resolving `.` and `..`)
- **Symlink Protection**: Symbolic links are resolved to their final target, and any path whose resolved target is outside the workspace root is rejected. This prevents attackers from using symlinks (e.g., a `link-to-etc` symlink inside the workspace pointing to `/etc/passwd`) to escape the workspace boundary. On .NET 6+, this uses `FileInfo.LinkTarget` and `DirectoryInfo.LinkTarget` APIs to detect and resolve symlinks before performing file operations.

### Platform Differences

The path validator handles platform-specific behavior:
- **Windows**: Case-insensitive path comparison
- **Unix/Linux**: Case-sensitive path comparison
- **All platforms**: Normalized directory separators

### Defense in Depth

Multiple layers of validation:
1. Configuration validation on startup
2. Path normalization before comparison
3. Workspace boundary checks
4. Pattern matching (denylist, then allowlist)
5. File size validation
6. Read-only mode enforcement

## Testing

The implementation includes comprehensive unit tests covering:
- Configuration validation
- Path normalization (cross-platform)
- Workspace boundary enforcement
- Path traversal prevention
- Pattern matching (wildcards, recursive)
- Read-only mode enforcement
- File size limit validation
- Error code consistency

Run tests with:
```bash
dotnet test ./GodotCSharpDevMcp.slnx
```

## Future Enhancements

Potential future improvements:
- Process execution validation (command allowlisting)
- Network access controls
- Resource usage monitoring
- Audit logging for security events
- Rate limiting for operations
