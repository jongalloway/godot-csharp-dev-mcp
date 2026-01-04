# write_file Tool

## Overview

The `write_file` tool writes UTF-8 text to a file atomically with size validation and safety guarantees.

## Key Features

### 🛡️ Safety & Boundaries
- **Workspace Boundary Enforcement**: Never writes files outside the configured workspace root
- **Read-Only Mode Protection**: Fails with `ReadOnlyMode` error when server is in read-only mode
- **Atomic Writes**: Uses temp file + move to prevent corruption on failure
- **Size Limits**: Enforces maximum file size limits to prevent disk exhaustion
- **Parent Directory Creation**: Optionally creates parent directories automatically

### ⚛️ Atomic Write Semantics

The tool uses atomic write semantics to ensure files are never left in a corrupted state:

1. Content is written to a temporary file (`.filename.{guid}.tmp`)
2. If write succeeds, temp file is moved to target location (atomic operation)
3. If write fails, temp file is cleaned up (best-effort)
4. Target file is never partially written

This guarantees that:
- Read operations never see partially-written content
- Failures leave the original file intact (if it existed)
- No race conditions with concurrent readers

### 🔒 Size Enforcement
- **Global Limit**: Server configuration sets maximum file size (default: 10 MB)
- **Pre-Write Validation**: Content size is checked before writing
- **Memory Efficient**: Uses streaming to avoid loading entire content into memory

### 🛠️ Directory Handling
- **Auto-Create**: By default, creates parent directories if they don't exist
- **Explicit Control**: Set `createParents: false` to require directories exist
- **Safe Creation**: Only creates directories within workspace boundaries

## Request Parameters

| Parameter | Type | Required | Default | Description |
|-----------|------|----------|---------|-------------|
| `path` | string | Yes | - | Relative path to the file from workspace root |
| `content` | string | Yes | - | UTF-8 text content to write |
| `createParents` | boolean | No | `true` | Whether to create parent directories if they don't exist |

## Response

```typescript
{
  success: true,
  data: {
    bytesWritten: number;   // Number of bytes written
    absolutePath: string;   // Absolute path to the written file
  }
}
```

## Error Responses

### Read-Only Mode
```json
{
  "success": false,
  "error": {
    "code": "ReadOnlyMode",
    "message": "Server is in read-only mode. Write operations are not allowed."
  }
}
```

### Content Too Large
```json
{
  "success": false,
  "error": {
    "code": "InvalidInput",
    "message": "Content size (15728640 bytes) exceeds maximum allowed size (10485760 bytes).",
    "details": {
      "contentSizeBytes": 15728640,
      "maxSizeBytes": 10485760
    }
  }
}
```

### Path Outside Workspace
```json
{
  "success": false,
  "error": {
    "code": "PathOutsideWorkspace",
    "message": "Path is outside the configured workspace root."
  }
}
```

### Parent Directory Missing
```json
{
  "success": false,
  "error": {
    "code": "InvalidInput",
    "message": "Parent directory does not exist: src/NewFolder"
  }
}
```

## Usage Examples

### Example 1: Create new C# script

**Request:**
```json
{
  "path": "src/NewPlayer.cs",
  "content": "using Godot;\n\npublic partial class NewPlayer : CharacterBody2D\n{\n    public override void _Ready()\n    {\n        // Initialization\n    }\n}\n"
}
```

**Response:**
```json
{
  "success": true,
  "data": {
    "bytesWritten": 125,
    "absolutePath": "/workspace/src/NewPlayer.cs"
  }
}
```

### Example 2: Update existing configuration

**Request:**
```json
{
  "path": "config/settings.json",
  "content": "{\n  \"version\": \"2.0\",\n  \"debug\": false\n}\n"
}
```

**Response:**
```json
{
  "success": true,
  "data": {
    "bytesWritten": 45,
    "absolutePath": "/workspace/config/settings.json"
  }
}
```

### Example 3: Create file in new directory

**Request:**
```json
{
  "path": "generated/output/result.txt",
  "content": "Processing complete.",
  "createParents": true
}
```

**Response:**
```json
{
  "success": true,
  "data": {
    "bytesWritten": 20,
    "absolutePath": "/workspace/generated/output/result.txt"
  }
}
```

### Example 4: Write with parent directory validation

**Request:**
```json
{
  "path": "nonexistent/folder/file.txt",
  "content": "test content",
  "createParents": false
}
```

**Response:**
```json
{
  "success": false,
  "error": {
    "code": "InvalidInput",
    "message": "Parent directory does not exist: nonexistent/folder"
  }
}
```

### Example 5: Write empty file

**Request:**
```json
{
  "path": "temp/empty.txt",
  "content": ""
}
```

**Response:**
```json
{
  "success": true,
  "data": {
    "bytesWritten": 0,
    "absolutePath": "/workspace/temp/empty.txt"
  }
}
```

## Configuration

The tool respects the following environment variables:

### `GODOT_WORKSPACE_ROOT`
- **Type**: String (path)
- **Default**: Current working directory
- **Description**: Root directory of the workspace. All file writes are scoped to this directory.

**Example:**
```bash
export GODOT_WORKSPACE_ROOT="/path/to/my/godot/project"
```

### `GODOT_WORKSPACE_READONLY`
- **Type**: Boolean
- **Default**: `false`
- **Description**: When set to `true`, all write operations fail with `ReadOnlyMode` error.

**Example:**
```bash
export GODOT_WORKSPACE_READONLY=true
```

### `GODOT_MAX_FILE_SIZE_BYTES`
- **Type**: Number
- **Default**: 10485760 (10 MB)
- **Description**: Maximum file size that can be written. Larger content is rejected.

**Example:**
```bash
export GODOT_MAX_FILE_SIZE_BYTES=52428800  # 50 MB
```

## Implementation Details

### Architecture
- **Service Layer**: `IFileSystemService.WriteFileAsync` provides the core functionality
- **Tool Layer**: `FileSystemTools.WriteFileAsync` exposes it as an MCP tool
- **Model Layer**: Strongly-typed `WriteFileRequest` and `WriteFileResponse` ensure type safety

### Atomic Write Implementation

The atomic write process follows these steps:

1. **Validate** path is within workspace
2. **Check** read-only mode
3. **Validate** content size
4. **Create** parent directories (if needed and allowed)
5. **Generate** unique temporary filename (`.{filename}.{guid}.tmp`)
6. **Write** content to temporary file
7. **Move** temporary file to target location (atomic on most filesystems)
8. **Cleanup** temporary file on failure (best-effort)

### Error Handling
- **Path validation**: Validates path is within workspace before writing
- **Read-only check**: Fails immediately if server is in read-only mode
- **Size validation**: Validates content size before attempting write
- **Atomic cleanup**: Removes temp file on failure to prevent clutter
- **Directory creation**: Creates parent directories only if requested

### Testing
Comprehensive test suite covers:
- ✅ Simple file writes with UTF-8 content
- ✅ Empty file writes
- ✅ Overwriting existing files
- ✅ Parent directory creation
- ✅ Read-only mode enforcement
- ✅ Size limit enforcement
- ✅ Path validation and workspace boundaries
- ✅ Atomic write verification (no temp files left)
- ✅ Directory creation control

All tests use isolated temporary directories and clean up after themselves.

## Best Practices

### When to Use createParents

**Use `createParents: true` (default)** when:
- Generating code or scaffolding new project structures
- Writing to paths that may not exist yet
- You want the operation to succeed regardless of directory state

**Use `createParents: false`** when:
- You expect the directory to already exist
- You want validation that the target location is set up correctly
- You want to catch configuration errors early

### Handling Large Content

For files approaching the size limit:
1. Check file size before calling `write_file`
2. Consider splitting large files into smaller chunks
3. Use appropriate `maxBytes` configuration for your use case

### UTF-8 Encoding

All content is written as UTF-8. For binary files:
- Use a different tool or API
- Consider base64 encoding if necessary
- This tool is designed for text files only

### Atomic Write Guarantees

The atomic write guarantee means:
- Readers never see partial content
- Failed writes don't corrupt existing files
- Concurrent reads are safe during writes

However:
- On some filesystems, the move operation may not be fully atomic
- Network filesystems may have weaker guarantees
- Always test on your target platform

## Related Tools

- **read_file**: Read file contents with range support
- **list_project_files**: Enumerate files in the project
