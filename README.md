# Godot C# Dev MCP Server

[![Build and Test](https://github.com/jongalloway/godot-csharp-dev-mcp/actions/workflows/build.yml/badge.svg)](https://github.com/jongalloway/godot-csharp-dev-mcp/actions/workflows/build.yml)

A Model Context Protocol (MCP) server focused on **C#‑based Godot 4 development workflows**.  
This project provides tools for project scaffolding, build/export automation, static analysis, and editor‑level operations — all tailored for C# developers building games with Godot.

This server **does not** provide runtime debugging or scene‑tree inspection.  
For runtime‑focused MCP tooling, see the excellent community project  
**godot4-runtime-mcp**: <https://github.com/minghuiliu/godot4-runtime-mcp>

---

## 🚀 What This Project Is

A developer‑workflow MCP server designed to help AI assistants:

- Create and scaffold Godot C# projects  
- Generate C# scripts using Roslyn templates  
- Modify scenes and nodes deterministically  
- Run MSBuild and Godot exports  
- Analyze C# code with Roslyn  
- Automate editor‑level tasks  
- Search and inspect project structure  

The goal is to make Godot C# development **faster, safer, and more reproducible**.

---

## 🧭 What This Project Is *Not*

To avoid overlap with existing community work, this project intentionally does **not** include:

- Runtime debugging  
- Scene tree introspection during gameplay  
- Log streaming  
- GDScript‑focused tooling  

Those scenarios are already well‑served by other MCP servers.

---

## 📦 Status

Early development.  
See the [PRD](./docs/PRD.md) (or issue #1) for the roadmap, architecture, and planned features.

---


## 🎯 Godot .NET / C# Compatibility Notes

This repo uses **.NET 10** for the MCP server itself (a standalone tool you run from the command line). That’s generally fine because the server runs **outside** of Godot.

However, anything that must be loaded/executed **by Godot** (for example: the generated Godot game project, or any optional editor plugin code) must target the **.NET runtime that your chosen Godot version supports**.

Practical implications:

- The MCP server can target newer .NET because Godot does not load the server assembly.
- Tools that **scaffold a Godot C# project** should default to a Godot-supported target framework (and optionally a pinned `LangVersion`), not necessarily `net10.0`.
- If/when we add an editor plugin, that plugin (and any shared libraries it loads) should target a Godot-supported framework.

Official references:

- Godot C# docs: <https://docs.godotengine.org/en/stable/tutorials/scripting/c_sharp/index.html#doc-c-sharp>
- Godot feature/support matrix (including scripting): <https://docs.godotengine.org/en/stable/about/list_of_features.html#scripting>

## 🏗️ Solution Layout

The repository uses a standard .NET solution structure:

```
GodotCSharpDevMcp.slnx         # Main solution file
├── src/
│   ├── GodotCSharpDevMcp.Server/   # MCP server host (console app)
│   └── GodotCSharpDevMcp.Core/     # Core library for shared logic
├── tests/
│   └── GodotCSharpDevMcp.Tests/    # Unit tests (xUnit)
└── Directory.Build.props           # Shared build settings
```

### Key Dependencies

- **ModelContextProtocol** (0.5.0-preview.1): MCP SDK for implementing the server protocol
- **Microsoft.Extensions.Hosting** (10.0.1): Host infrastructure for the MCP server
- **xUnit** (2.5.3): Testing framework

All projects target **.NET 10** with nullable reference types enabled, implicit usings, and warnings treated as errors for code quality.

### Building and Testing

```bash
# Restore dependencies
dotnet restore ./GodotCSharpDevMcp.slnx

# Build the solution
dotnet build ./GodotCSharpDevMcp.slnx --configuration Release

# Run tests
dotnet test ./GodotCSharpDevMcp.slnx --configuration Release
```

### Running the Server Locally

The MCP server uses stdio transport to communicate with MCP clients. To run the server:

```bash
# Run the server (it will wait for JSON-RPC messages on stdin)
dotnet run --project src/GodotCSharpDevMcp.Server/GodotCSharpDevMcp.Server.csproj
```

The server implements the [Model Context Protocol](https://modelcontextprotocol.io/) and communicates via JSON-RPC 2.0 over stdio. Clients should:

1. Send an `initialize` request first
2. Call `tools/list` to discover available tools
3. Use `tools/call` to invoke tools

**Example interaction:**

```bash
# Send initialize request
echo '{"jsonrpc":"2.0","id":1,"method":"initialize","params":{"protocolVersion":"2024-11-05","capabilities":{},"clientInfo":{"name":"test-client","version":"1.0"}}}' | \
  dotnet run --project src/GodotCSharpDevMcp.Server/GodotCSharpDevMcp.Server.csproj 2>/dev/null
```

**Available tools:**
- `ping`: Health check tool for smoke testing
- `list_project_files`: Enumerate project files with filtering
- `read_file`: Read file contents with range support
- `write_file`: Write files atomically
- `search_project`: Search project files for text or regex patterns
- `create_scene`: Create deterministic Godot scene files (.tscn)
- `add_node_to_scene`: Add nodes to .tscn scene files deterministically
- `create_csharp_script`: Generate idiomatic Godot 4 C# scripts with optional method stubs

For testing the server manually, you can use any MCP client or send JSON-RPC requests directly via stdin.
### CLI Test Harness

For local development and smoke testing without requiring an MCP client, the server includes a built-in CLI test harness.

[Full CLI Test Harness Documentation](./docs/CLI-Test-Harness.md)

```bash
# Basic usage
dotnet run --project src/GodotCSharpDevMcp.Server -- --test <tool_name> <json_input> [log_file]

# List all project files
dotnet run --project src/GodotCSharpDevMcp.Server -- --test list_project_files '{}'

# Read a file
dotnet run --project src/GodotCSharpDevMcp.Server -- --test read_file '{"path":"test.txt"}'

# Write a file
dotnet run --project src/GodotCSharpDevMcp.Server -- --test write_file '{"path":"new-file.txt","content":"Hello, World!"}'

# Run smoke test
bash scripts/cli-smoke-test.sh
```

**Key Features:**
- 🔧 Invoke any tool by name with JSON input
- 📋 Stable, formatted JSON output for easy diffing
- 📝 Optional log file recording for reproducibility
- 🔒 Same safety guarantees as MCP server (workspace isolation, read-only mode)
- ⚡ Perfect for local development and automated smoke testing

## 🔒 Security & Configuration

The server implements a robust **configuration and safety model** to ensure all operations are deterministic and cannot escape the workspace. Key features:

- **Workspace Isolation**: All file operations are confined to a configured workspace root
- **Read-Only Mode**: Optional mode that prevents all write operations
- **File Size Limits**: Configurable limits to prevent memory exhaustion
- **Path Patterns**: Allowlist/denylist support using glob patterns
- **Path Validation**: Cross-platform path normalization and boundary checking

For detailed information, see [Configuration & Safety Documentation](./docs/Configuration-And-Safety.md).

**Known Limitations**: Glob pattern `?` single-character wildcard is not supported. See [issue #70](https://github.com/jongalloway/godot-csharp-dev-mcp/issues/70) for details and workarounds.

---

## 📋 Tool Result Format

All MCP tools in this server use a standardized result envelope to ensure consistent, machine-readable responses.

### Success Response

When a tool executes successfully, it returns a result with `success: true` and the data:

```json
{
  "success": true,
  "data": {
    // Tool-specific response data
  }
}
```

### Error Response

When a tool fails, it returns a result with `success: false` and an error object:

```json
{
  "success": false,
  "error": {
    "code": "InvalidInput",
    "message": "Human-readable error description",
    "details": {
      // Optional structured details for debugging
    }
  }
}
```

### Error Codes

The server defines standard error codes for common failure scenarios:

| Code | Description |
|------|-------------|
| `InvalidInput` | Invalid input parameters provided to the tool |
| `PathOutsideWorkspace` | Requested path is outside the workspace boundary |
| `ReadOnlyMode` | Operation failed because server is in read-only mode |
| `NotFound` | Requested resource was not found |
| `ExternalToolFailed` | An external tool (MSBuild, Godot CLI, etc.) failed |
| `InternalError` | An unexpected internal error occurred |

### Error Details

The optional `details` field can contain structured information to help diagnose failures:

```json
{
  "success": false,
  "error": {
    "code": "PathOutsideWorkspace",
    "message": "Path is outside workspace boundary",
    "details": {
      "RequestedPath": "/forbidden/path",
      "WorkspaceRoot": "/allowed/workspace"
    }
  }
}
```

**Note:** Stack traces are not included by default. They may be enabled via server configuration for debugging, but production deployments should keep them disabled to avoid leaking sensitive information.

---

## 🛠️ Implemented Tools

### `list_project_files`

Enumerates relevant project files for Godot + C# workflows with filtering, sorting, and depth control.

#### Features
- **Glob pattern support**: Include/exclude files using glob patterns (e.g., `**/*.cs`, `bin/**`)
- **Default excludes**: Automatically excludes `bin/`, `obj/`, `.godot/`, `.git/`, `.vs/`, `.vscode/`
- **Depth limiting**: Control maximum directory depth to traverse
- **Result limiting**: Limit number of results returned
- **Stable sorting**: Deterministic alphabetical ordering for reproducible output
- **Workspace boundary enforcement**: Never lists files outside the workspace root
- **Metadata**: Optional file size and last modified timestamp

[Full documentation](./docs/list_project_files.md)

### `read_file`

Reads file contents as UTF-8 text with support for partial reads, range selection, and size limits.

#### Features
- **Full file reads**: Read entire file content
- **Byte range reads**: Read specific byte ranges (offset + length)
- **Line range reads**: Read specific lines (1-based, inclusive)
- **Size limits**: Enforces maximum file size limits
- **UTF-8 validation**: Clearly detects and reports binary files
- **Workspace boundary enforcement**: Never reads files outside the workspace root
- **Truncation support**: Optional content truncation with clear indication

[Full documentation](./docs/read_file.md)

### `write_file`

Writes UTF-8 text to a file atomically with size validation and safety guarantees.

#### Features
- **Atomic writes**: Uses temp file + move to prevent corruption
- **Read-only mode protection**: Fails with clear error in read-only mode
- **Size validation**: Enforces maximum file size limits
- **Parent directory creation**: Optionally creates parent directories
- **Workspace boundary enforcement**: Never writes files outside the workspace root
- **UTF-8 encoding**: All content written as UTF-8 text

[Full documentation](./docs/write_file.md)

### `search_project`

Searches project files for matching text or regex patterns with deterministic results.

#### Features
- **Literal and regex search**: Search using exact text or regular expressions
- **Case sensitivity control**: Option for case-insensitive matching
- **Glob pattern filtering**: Include/exclude files using glob patterns (e.g., `**/*.cs`, `**/*.tscn`)
- **Context lines**: Include surrounding lines for each match
- **Deterministic results**: Stable sorting by path then line number
- **Result limiting**: Limit number of results with clear truncation indication
- **Workspace boundary enforcement**: Never searches outside the workspace root

[Full documentation](./docs/search_project.md)

#### Parameters

```typescript
{
  relativeRoot?: string;        // Optional relative path root (default: workspace root)
  includePatterns?: string[];   // Include glob patterns (default: all files)
  excludePatterns?: string[];   // Additional exclude patterns
  maxDepth?: number;            // Maximum directory depth (default: unlimited)
  maxResults?: number;          // Maximum number of results (default: unlimited)
  includeModifiedTime?: boolean; // Include last modified timestamp (default: false)
}
```

#### Response

```typescript
{
  entries: Array<{
    relativePath: string;         // Relative path from workspace root
    type: "File" | "Directory";   // Entry type
    sizeBytes?: number;           // File size (null for directories)
    lastModifiedUtc?: string;     // Last modified timestamp (UTC)
  }>;
  totalCount: number;             // Total number of entries found
  isTruncated: boolean;           // Whether results were truncated
}
```

#### Examples

List all C# scripts:
```json
{
  "includePatterns": ["**/*.cs"]
}
```

List scene files with size metadata:
```json
{
  "includePatterns": ["**/*.tscn", "**/*.tres"],
  "includeModifiedTime": true
}
```

List files in `src/` directory only, max depth 2:
```json
{
  "relativeRoot": "src",
  "maxDepth": 2
}
```

### `add_node_to_scene`

Adds a node to a Godot .tscn scene file deterministically while preserving existing file structure.

#### Features
- **Deterministic output**: Properties serialized in sorted order for reproducibility
- **Parent validation**: Ensures parent node exists before adding child
- **Duplicate detection**: Prevents adding nodes with duplicate paths
- **Atomic writes**: Uses temp file + move to prevent corruption
- **Read-only mode protection**: Fails with clear error in read-only mode
- **Workspace boundary enforcement**: Never modifies files outside workspace root
- **Structure preservation**: Does not reorder unrelated parts of the scene

[Full documentation](./docs/add_node_to_scene.md)

#### Parameters

```typescript
{
  scenePath: string;              // Path to .tscn file (relative to workspace root)
  parentNodePath: string;         // Parent path ("." for root, "Player" for child)
  nodeName: string;               // Name of the new node
  nodeType: string;               // Node type (e.g., "CharacterBody2D", "Sprite2D")
  properties?: {[key: string]: string}; // Optional properties (sorted for determinism)
}
```

#### Response

```typescript
{
  scenePath: string;              // Path to modified scene file
  nodeName: string;               // Name of the added node
  nodeFullPath: string;           // Full path of the added node
  message: string;                // Success message
}
```

#### Examples

Add a player character to root:
```json
{
  "scenePath": "scenes/main.tscn",
  "parentNodePath": ".",
  "nodeName": "Player",
  "nodeType": "CharacterBody2D"
}
```

Add a sprite with properties:
```json
{
  "scenePath": "scenes/main.tscn",
  "parentNodePath": "Player",
  "nodeName": "Sprite",
  "nodeType": "Sprite2D",
  "properties": {
    "position": "Vector2(0, 0)",
    "scale": "Vector2(1.5, 1.5)"
  }
}
```

### `create_csharp_script`

Generates idiomatic Godot 4 C# scripts with deterministic formatting and optional method stubs.

#### Features
- **Idiomatic structure**: Generates `using Godot;`, `partial class`, and proper inheritance
- **Optional namespace**: Support for namespaced scripts
- **Method stubs**: Optional `_Ready` and `_Process` method generation
- **Deterministic output**: Same input always produces identical output
- **Input validation**: Validates class names, namespaces, and base types as valid C# identifiers (rejects keywords)
- **Atomic writes**: Uses temp file + move to prevent corruption
- **Read-only mode protection**: Fails with clear error in read-only mode
- **Parent directory creation**: Automatically creates parent directories
- **Workspace boundary enforcement**: Never writes outside the workspace root

#### Parameters

```typescript
{
  path: string;              // Path to .cs file (relative to workspace root, must end with .cs)
  className: string;         // Name of the class (must be valid C# identifier)
  baseType: string;          // Base type to inherit from (e.g., "Node", "Node2D", "CharacterBody2D")
  namespace?: string;        // Optional namespace (must be valid C# identifier)
  generateReady?: boolean;   // Generate _Ready method stub (default: false)
  generateProcess?: boolean; // Generate _Process method stub (default: false)
  createParents?: boolean;   // Create parent directories if needed (default: true)
}
```

#### Response

```typescript
{
  absolutePath: string;      // Absolute path to the created script file
  bytesWritten: number;      // Number of bytes written
  className: string;         // The class name of the generated script
  baseType: string;          // The base type the class inherits from
  message: string;           // Success message
}
```

#### Examples

Basic script without methods:
```json
{
  "path": "Player.cs",
  "className": "Player",
  "baseType": "Node2D"
}
```

Script with namespace and methods:
```json
{
  "path": "scripts/Enemy.cs",
  "className": "Enemy",
  "baseType": "CharacterBody2D",
  "namespace": "MyGame.Entities",
  "generateReady": true,
  "generateProcess": true
}
```

Generated output example:
```csharp
using Godot;

namespace MyGame.Entities;

public partial class Enemy : CharacterBody2D
{
	public override void _Ready()
	{
	}

	public override void _Process(double delta)
	{
	}
}
```

### `create_scene`

Creates deterministic Godot 4 scene files (.tscn) with stable ordering and formatting.

#### Features
- **Deterministic output**: Same input always produces identical output
- **Godot 4 format**: Generates valid `.tscn` files using format version 3
- **Stable ordering**: Nodes and properties sorted alphabetically
- **Atomic writes**: Uses temp file + move to prevent corruption
- **Read-only mode protection**: Fails with clear error in read-only mode
- **Parent directory creation**: Automatically creates parent directories
- **Workspace boundary enforcement**: Never writes outside the workspace root
- **Input validation**: Validates node names and types before generation

[Full documentation](./docs/create_scene.md)

#### Configuration

Environment variables for all tools:
- `GODOT_WORKSPACE_ROOT`: Path to the Godot project workspace (default: current directory)
- `GODOT_WORKSPACE_READONLY`: Set to `true` to enable read-only mode (default: `false`)
- `GODOT_MAX_FILE_SIZE_BYTES`: Maximum file size for read/write operations in bytes (default: 10485760 = 10 MB)

---

## 📊 Project Parsing

The server includes parsers for understanding Godot + C# project structure:

### Project Model

The parsing layer provides a strongly-typed in-memory model of both `project.godot` and `.csproj` files:

**GodotProjectInfo** - Information from `project.godot`:
- `ProjectName`: The project name as configured
- `MainScene`: The main scene path (if set)
- `Features`: Configured features (e.g., "C#", "Forward+", "4.4")

**CSharpProjectInfo** - Information from `.csproj`:
- `TargetFrameworks`: Target framework(s) specified
- `AssemblyName`: Assembly name (if present)
- `RootNamespace`: Root namespace (if present)
- `Nullable`: Nullable reference type setting (if present)
- `LangVersion`: C# language version (if present)

**ProjectModel** - Combined model:
- `GodotProject`: The parsed Godot project information
- `CSharpProject`: The parsed C# project information

### Parsers

**GodotProjectParser** - Parses `project.godot` files (INI-like format):
- Extracts project name, main scene, and features
- Handles missing optional fields gracefully
- Returns empty info on malformed content (does not throw)

**CSharpProjectParser** - Parses `.csproj` files (XML format):
- Extracts target framework(s), assembly name, root namespace, nullable, and language version
- Supports both single and multi-target frameworks
- Returns empty info on malformed XML (does not throw)

**ProjectParser** - Orchestrates both parsers:
- Combines information from both files
- Handles missing files gracefully
- Returns null for missing components

### Usage Example

```csharp
using GodotCSharpDevMcp.Core.Parsers;

var parser = new ProjectParser();
var godotContent = File.ReadAllText("project.godot");
var csprojContent = File.ReadAllText("MyGame.csproj");

var model = parser.Parse(godotContent, csprojContent);

Console.WriteLine($"Project: {model.GodotProject?.ProjectName}");
Console.WriteLine($"Framework: {(model.CSharpProject?.TargetFrameworks?.Count > 0 ? model.CSharpProject.TargetFrameworks[0] : "N/A")}");
```

### Error Handling

All parsers are designed to be resilient:
- Empty or null input returns an empty model
- Malformed content returns an empty model (does not crash)
- Missing optional fields are handled gracefully
- Parse errors do not propagate exceptions

This ensures the server remains stable even with incomplete or invalid project files.

---

## 🛠 Planned
