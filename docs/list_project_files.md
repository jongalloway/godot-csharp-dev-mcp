# list_project_files Tool

## Overview

The `list_project_files` tool enumerates files and directories in a Godot C# project with precise control over filtering, depth, and output.

## Key Features

### 🛡️ Safety & Boundaries
- **Workspace Boundary Enforcement**: Never lists files outside the configured workspace root
- **Read-Only Mode**: Optional mode that prevents write operations (configured via environment variable)
- **Path Validation**: All paths are validated and normalized to prevent directory traversal attacks

### 🎯 Filtering
- **Glob Patterns**: Use standard glob syntax for include/exclude patterns
  - `**/*.cs` - All C# files recursively
  - `src/**/*.tscn` - Scene files in src directory
  - `*.csproj` - Project files in root only
- **Default Excludes**: Automatically excludes common build and VCS directories:
  - `bin/**` - Build outputs
  - `obj/**` - Intermediate build files
  - `.godot/**` - Godot import cache
  - `.git/**` - Git repository
  - `.vs/**` - Visual Studio files
  - `.vscode/**` - VS Code files

### 📊 Metadata
- **File Size**: Size in bytes for all files
- **Last Modified**: Optional UTC timestamp for change tracking
- **Entry Type**: Clearly distinguishes files from directories

### 🔄 Determinism
- **Stable Sorting**: Alphabetical ordering (case-insensitive) ensures reproducible output
- **Consistent Results**: Same input always produces same output, critical for CI/CD

### ⚡ Performance Controls
- **Max Depth**: Limit directory traversal depth to avoid deep recursion
- **Max Results**: Cap number of results to prevent overwhelming responses
- **Relative Root**: Start listing from a subdirectory to scope results

## Usage Examples

### Example 1: List all C# scripts

**Request:**
```json
{
  "includePatterns": ["**/*.cs"]
}
```

**Response:**
```json
{
  "entries": [
    {
      "relativePath": "src/Player.cs",
      "type": "File",
      "sizeBytes": 1234
    },
    {
      "relativePath": "src/Enemy.cs",
      "type": "File",
      "sizeBytes": 892
    }
  ],
  "totalCount": 2,
  "isTruncated": false
}
```

### Example 2: List scene files with metadata

**Request:**
```json
{
  "includePatterns": ["**/*.tscn", "**/*.tres"],
  "includeModifiedTime": true
}
```

**Response:**
```json
{
  "entries": [
    {
      "relativePath": "Scenes/Main.tscn",
      "type": "File",
      "sizeBytes": 5678,
      "lastModifiedUtc": "2024-01-15T10:30:00Z"
    },
    {
      "relativePath": "Scenes/Player.tscn",
      "type": "File",
      "sizeBytes": 3456,
      "lastModifiedUtc": "2024-01-14T15:20:00Z"
    }
  ],
  "totalCount": 2,
  "isTruncated": false
}
```

### Example 3: List files in specific directory with depth limit

**Request:**
```json
{
  "relativeRoot": "src",
  "maxDepth": 1,
  "maxResults": 10
}
```

**Response:**
```json
{
  "entries": [
    {
      "relativePath": "src/Config.cs",
      "type": "File",
      "sizeBytes": 456
    },
    {
      "relativePath": "src/Utils.cs",
      "type": "File",
      "sizeBytes": 789
    }
  ],
  "totalCount": 25,
  "isTruncated": true
}
```

### Example 4: Exclude test files

**Request:**
```json
{
  "includePatterns": ["**/*.cs"],
  "excludePatterns": ["**/Tests/**", "**/*.Tests.cs"]
}
```

## Configuration

The tool is configured through environment variables:

### `GODOT_WORKSPACE_ROOT`
- **Type**: String (path)
- **Default**: Current working directory
- **Description**: Root directory of the Godot project workspace. All file operations are scoped to this directory.

**Example:**
```bash
export GODOT_WORKSPACE_ROOT="/path/to/my/godot/project"
```

### `GODOT_WORKSPACE_READONLY`
- **Type**: Boolean
- **Default**: `false`
- **Description**: When set to `true`, the service operates in read-only mode, preventing any write operations.

**Example:**
```bash
export GODOT_WORKSPACE_READONLY=true
```

## Implementation Details

### Architecture
- **Service Layer**: `IFileSystemService` provides the core functionality
- **Tool Layer**: `FileSystemTools` exposes the service as an MCP tool
- **Model Layer**: Strongly-typed request/response models ensure type safety

### Technology Stack
- **Microsoft.Extensions.FileSystemGlobbing**: Provides efficient glob pattern matching
- **MCP SDK**: Handles protocol integration
- **.NET 10**: Modern C# features and performance

### Error Handling
- **Invalid paths**: Throws `InvalidOperationException` if path escapes workspace
- **Non-existent directories**: Throws `DirectoryNotFoundException`
- **Null arguments**: Throws `ArgumentNullException`

### Testing
Comprehensive test suite covers:
- ✅ Filtering (include/exclude patterns)
- ✅ Depth limiting
- ✅ Result truncation
- ✅ Sorting stability
- ✅ Metadata inclusion
- ✅ Boundary enforcement
- ✅ Path validation
- ✅ Default excludes

All tests use isolated temporary directories and clean up after themselves.

## Future Enhancements

Potential improvements for future versions:
- Directory entries in output (currently only files)
- File type detection (text vs binary)
- Content-based filtering (search within files)
- Symbolic link handling options
- Caching for large directory trees
- Incremental updates based on file system watchers
