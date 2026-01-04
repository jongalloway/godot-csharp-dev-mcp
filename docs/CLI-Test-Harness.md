# CLI Test Harness

The Godot C# Dev MCP Server includes a built-in CLI test harness for local development and smoke testing without requiring an MCP client.

## Prerequisites

Before using the CLI test harness, build the project:

```bash
dotnet build --configuration Release
```

## Usage

```bash
dotnet run --project src/GodotCSharpDevMcp.Server -- --test <tool_name> <json_input> [log_file]
```

### Arguments

- **tool_name**: Name of the tool to invoke (e.g., `list_project_files`, `read_file`, `write_file`)
- **json_input**: JSON input for the tool
- **log_file**: (Optional) Path to write output log for reproducibility

### Environment Variables

The CLI harness uses the same environment variables as the MCP server:

- `GODOT_WORKSPACE_ROOT`: Workspace root path (default: current directory)
- `GODOT_WORKSPACE_READONLY`: Enable read-only mode (default: `false`)
- `GODOT_MAX_FILE_SIZE_BYTES`: Maximum file size in bytes (default: `10485760`)

## Examples

### List All Project Files

```bash
dotnet run --project src/GodotCSharpDevMcp.Server -- --test list_project_files '{}'
```

Output:
```json
{
  "entries": [
    {
      "relativePath": "Player.cs",
      "type": 0,
      "sizeBytes": 147
    }
  ],
  "totalCount": 1,
  "isTruncated": false
}
```

### List Only C# Files

```bash
dotnet run --project src/GodotCSharpDevMcp.Server -- \
  --test list_project_files '{"includePatterns":["**/*.cs"]}'
```

### Read a File

```bash
dotnet run --project src/GodotCSharpDevMcp.Server -- \
  --test read_file '{"path":"Player.cs"}'
```

Output:
```json
{
  "success": true,
  "data": {
    "content": "using Godot;\n\npublic partial class Player : Node2D\n{\n}",
    "bytesRead": 50,
    "totalFileSize": 50,
    "isTruncated": false
  }
}
```

### Write a File

```bash
dotnet run --project src/GodotCSharpDevMcp.Server -- \
  --test write_file '{"path":"Enemy.cs","content":"using Godot;\n\npublic partial class Enemy : Node2D\n{\n}"}'
```

Output:
```json
{
  "success": true,
  "data": {
    "bytesWritten": 50,
    "absolutePath": "/path/to/workspace/Enemy.cs"
  }
}
```

### Save Output to Log File

```bash
dotnet run --project src/GodotCSharpDevMcp.Server -- \
  --test list_project_files '{}' output.log
```

This writes the JSON output to both stdout and `output.log`.

## Smoke Test Script

A complete smoke test sequence is available in `scripts/cli-smoke-test.sh`. The script includes a build step and demonstrates a typical workflow:

```bash
cd /path/to/godot-csharp-dev-mcp
bash scripts/cli-smoke-test.sh
```

This script:
1. Builds the project in Release configuration
2. Lists empty workspace
3. Creates a C# script
4. Lists files again
5. Reads the script back
6. Creates another script with log recording
7. Verifies log file was created

## Available Tools

### list_project_files

List project files with filtering, sorting, and depth control.

**Parameters:**
- `relativeRoot` (optional): Relative path root
- `includePatterns` (optional): Include glob patterns (e.g., `["**/*.cs"]`)
- `excludePatterns` (optional): Additional exclude patterns
- `maxDepth` (optional): Maximum directory depth
- `maxResults` (optional): Maximum number of results
- `includeModifiedTime` (optional): Include last modified timestamp

### read_file

Read file contents as UTF-8 text with optional range support.

**Parameters:**
- `path` (required): Relative path to the file
- `offset` (optional): Byte offset for partial read
- `length` (optional): Number of bytes to read
- `startLine` (optional): Starting line number (1-based)
- `endLine` (optional): Ending line number (1-based, inclusive)

### write_file

Write UTF-8 text to a file atomically.

**Parameters:**
- `path` (required): Relative path to the file
- `content` (required): UTF-8 content to write
- `createParentDirectories` (optional): Create parent directories if needed (default: `false`)

## Features

- ✅ **Stable Output**: JSON output is formatted consistently for easy diffing
- ✅ **Log Recording**: Optional log file recording for reproducibility
- ✅ **Environment Configuration**: Uses same environment variables as MCP server
- ✅ **Error Handling**: Clear error messages with exit codes
- ✅ **Workspace Isolation**: All operations confined to workspace root
- ✅ **Read-Only Mode**: Respects `GODOT_WORKSPACE_READONLY` setting

## Use Cases

### Development

Test tool functionality during development:

```bash
# Test a new feature
GODOT_WORKSPACE_ROOT=/tmp/test-workspace \
  dotnet run --project src/GodotCSharpDevMcp.Server -- \
  --test list_project_files '{"includePatterns":["**/*.cs"]}'
```

### Debugging

Debug tool behavior with specific inputs:

```bash
# Test edge case
dotnet run --project src/GodotCSharpDevMcp.Server -- \
  --test read_file '{"path":"test.cs","startLine":10,"endLine":20}'
```

### Automation

Automate workflows or build reproducible test cases:

```bash
#!/bin/bash
# Create a test scenario
GODOT_WORKSPACE_ROOT=/tmp/test dotnet run --project src/GodotCSharpDevMcp.Server -- \
  --test write_file '{"path":"test.cs","content":"// test"}' > result.log

# Verify result
cat result.log
```

### CI/CD

Run smoke tests in CI pipelines to verify tool functionality.

## Error Handling

When a tool fails, the CLI harness exits with code 1 and prints the error to stderr:

```bash
$ dotnet run --project src/GodotCSharpDevMcp.Server -- \
    --test invalid_tool '{}'
Error: Tool 'invalid_tool' not found. Available tools: list_project_files, read_file, write_file
$ echo $?
1
```

## Implementation Notes

- The CLI harness uses the same service initialization as the MCP server
- Tools are invoked via reflection based on method names
- JSON serialization uses consistent formatting for stable output
- All safety features (workspace boundaries, read-only mode, size limits) are enforced
