# read_file Tool

## Overview

The `read_file` tool reads file contents as UTF-8 text with support for partial reads, range selection, and size limits.

## Key Features

### 🛡️ Safety & Boundaries
- **Workspace Boundary Enforcement**: Never reads files outside the configured workspace root
- **Size Limits**: Enforces maximum file size limits to prevent memory exhaustion
- **UTF-8 Validation**: Clearly detects and reports binary files that cannot be read as text
- **Read-Only Mode**: Safe to use in read-only mode (no write operations)

### 📖 Reading Modes

#### Full File Read
Read the entire file content up to the configured size limit:
```json
{
  "path": "src/Player.cs"
}
```

#### Byte Range Read
Read a specific byte range (offset + length):
```json
{
  "path": "data/large-file.txt",
  "offset": 1000,
  "length": 500
}
```

#### Line Range Read
Read specific lines (1-based, inclusive):
```json
{
  "path": "src/Config.cs",
  "startLine": 10,
  "endLine": 25
}
```

#### Bounded Read with Custom Limit
Read with a custom size limit:
```json
{
  "path": "docs/README.md",
  "maxBytes": 5000
}
```

### 🔒 Size Enforcement
- **Global Limit**: Server configuration sets maximum file size (default: 10 MB)
- **Per-Request Limit**: Optional `maxBytes` parameter overrides global limit (cannot exceed it)
- **Truncation**: If content would exceed limit, response indicates truncation

### ⚡ Performance
- **Streaming**: Large files are read in chunks to minimize memory usage
- **Range Reads**: Only reads requested portion for byte/line ranges
- **Efficient**: Avoids loading entire file into memory when possible

## Request Parameters

| Parameter | Type | Required | Description |
|-----------|------|----------|-------------|
| `path` | string | Yes | Relative path to the file from workspace root |
| `offset` | number | No | Starting byte offset for byte range reads (requires `length`) |
| `length` | number | No | Number of bytes to read from `offset` |
| `startLine` | number | No | Starting line number (1-based) for line range reads |
| `endLine` | number | No | Ending line number (1-based, inclusive) for line range reads |
| `maxBytes` | number | No | Maximum bytes to read (cannot exceed server limit) |

### Validation Rules

- Cannot specify both byte range (`offset`/`length`) and line range (`startLine`/`endLine`)
- `offset` must be non-negative
- `length` must be positive if specified
- `length` requires `offset` to be specified
- `startLine` must be >= 1
- `endLine` must be >= `startLine` if specified
- `endLine` requires `startLine` to be specified

## Response

```typescript
{
  success: true,
  data: {
    content: string;        // UTF-8 text content
    bytesRead: number;      // Number of bytes read
    totalFileSize: number;  // Total file size in bytes
    isTruncated: boolean;   // Whether content was truncated due to size limit
  }
}
```

## Error Responses

### File Not Found
```json
{
  "success": false,
  "error": {
    "code": "NotFound",
    "message": "File not found: src/Missing.cs"
  }
}
```

### File Too Large
```json
{
  "success": false,
  "error": {
    "code": "InvalidInput",
    "message": "File size (15728640 bytes) exceeds maximum allowed size (10485760 bytes).",
    "details": {
      "fileSizeBytes": 15728640,
      "maxSizeBytes": 10485760
    }
  }
}
```

### Binary File
```json
{
  "success": false,
  "error": {
    "code": "InvalidInput",
    "message": "File contains invalid UTF-8 content and cannot be read as text."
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

### Invalid Range
```json
{
  "success": false,
  "error": {
    "code": "InvalidInput",
    "message": "Cannot specify both byte range (Offset/Length) and line range (StartLine/EndLine)."
  }
}
```

## Usage Examples

### Example 1: Read entire C# script

**Request:**
```json
{
  "path": "src/Player.cs"
}
```

**Response:**
```json
{
  "success": true,
  "data": {
    "content": "using Godot;\n\npublic partial class Player : CharacterBody2D\n{\n    // Player implementation\n}\n",
    "bytesRead": 98,
    "totalFileSize": 98,
    "isTruncated": false
  }
}
```

### Example 2: Read specific lines from a config file

**Request:**
```json
{
  "path": "appsettings.json",
  "startLine": 5,
  "endLine": 10
}
```

**Response:**
```json
{
  "success": true,
  "data": {
    "content": "  \"Logging\": {\n    \"LogLevel\": {\n      \"Default\": \"Information\"\n    }\n  },\n  \"AllowedHosts\": \"*\"\n",
    "bytesRead": 108,
    "totalFileSize": 256,
    "isTruncated": false
  }
}
```

### Example 3: Read byte range from large file

**Request:**
```json
{
  "path": "data/log.txt",
  "offset": 0,
  "length": 1000
}
```

**Response:**
```json
{
  "success": true,
  "data": {
    "content": "[2024-01-15 10:30:00] INFO: Application started\n[2024-01-15 10:30:01] DEBUG: Loading configuration...\n...",
    "bytesRead": 1000,
    "totalFileSize": 52428800,
    "isTruncated": false
  }
}
```

### Example 4: Read with size limit and truncation

**Request:**
```json
{
  "path": "docs/CHANGELOG.md",
  "maxBytes": 500
}
```

**Response:**
```json
{
  "success": true,
  "data": {
    "content": "# Changelog\n\n## Version 2.0.0\n\n### Added\n- New feature A\n- New feature B\n\n### Changed\n- Improved performance...",
    "bytesRead": 500,
    "totalFileSize": 15000,
    "isTruncated": true
  }
}
```

## Configuration

The tool respects the following environment variables:

### `GODOT_WORKSPACE_ROOT`
- **Type**: String (path)
- **Default**: Current working directory
- **Description**: Root directory of the workspace. All file reads are scoped to this directory.

**Example:**
```bash
export GODOT_WORKSPACE_ROOT="/path/to/my/godot/project"
```

### `GODOT_MAX_FILE_SIZE_BYTES`
- **Type**: Number
- **Default**: 10485760 (10 MB)
- **Description**: Maximum file size that can be read. Larger files are rejected.

**Example:**
```bash
export GODOT_MAX_FILE_SIZE_BYTES=52428800  # 50 MB
```

## Implementation Details

### Architecture
- **Service Layer**: `IFileSystemService.ReadFileAsync` provides the core functionality
- **Tool Layer**: `FileSystemTools.ReadFileAsync` exposes it as an MCP tool
- **Model Layer**: Strongly-typed `ReadFileRequest` and `ReadFileResponse` ensure type safety

### Error Handling
- **Path validation**: Validates path is within workspace before reading
- **UTF-8 detection**: Catches decoding errors and returns clear error message
- **Size checking**: Validates file size before attempting to read
- **Range validation**: Validates all range parameters before processing

### Testing
Comprehensive test suite covers:
- ✅ Full file reads with UTF-8 content
- ✅ Byte range reads (offset/length)
- ✅ Line range reads (startLine/endLine)
- ✅ Size limit enforcement and truncation
- ✅ Binary file detection
- ✅ Path validation and workspace boundaries
- ✅ Invalid parameter validation
- ✅ File not found scenarios

All tests use isolated temporary directories and clean up after themselves.

## Related Tools

- **write_file**: Write file contents atomically
- **list_project_files**: Enumerate files in the project
