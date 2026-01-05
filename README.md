# Godot C# Dev MCP Server

[![Build and Test](https://github.com/jongalloway/godot-csharp-dev-mcp/actions/workflows/build.yml/badge.svg)](https://github.com/jongalloway/godot-csharp-dev-mcp/actions/workflows/build.yml)

A Model Context Protocol (MCP) server focused on **C#‑based Godot 4 development workflows**.  
This project provides tools for project scaffolding, build/export automation, static analysis, and editor‑level operations — all tailored for C# developers building games with Godot.

This server **does not** provide runtime debugging or scene‑tree inspection.  
For runtime‑focused MCP tooling, see the excellent community project  
**godot4-runtime-mcp**: <https://github.com/minghuiliu/godot4-runtime-mcp>

## 📖 Table of Contents

- [Quick Start](#-quick-start) - Get up and running in minutes
- [Tool Catalog](#-tool-catalog) - Complete list of available tools
- [Examples](#-examples) - Common workflows and usage patterns
- [Configuration](#-configuration) - Environment variables and settings
- [Security & Configuration](#-security--configuration) - Workspace isolation and safety features
- [Solution Layout](#-solution-layout) - Project structure and dependencies

---

## 🚀 Quick Start

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download) or later

### Installation

#### Option 1: Install as a .NET Tool (Recommended)

```bash
# Install globally from NuGet
dotnet tool install --global GodotCSharpDevMcp

# Run the MCP server
godot-csharp-dev-mcp

# Or use the CLI test harness
godot-csharp-dev-mcp --test list_project_files '{}'
```

#### Option 2: Build from Source

```bash
# Clone the repository
git clone https://github.com/jongalloway/godot-csharp-dev-mcp.git
cd godot-csharp-dev-mcp

# Build the project
dotnet build --configuration Release
```

### Running the Server

```bash
# If installed as a tool
godot-csharp-dev-mcp

# If building from source
dotnet run --project src/GodotCSharpDevMcp.Server --configuration Release

# Use the built-in CLI test harness for quick testing
godot-csharp-dev-mcp --test list_project_files '{}'
# OR (from source)
dotnet run --project src/GodotCSharpDevMcp.Server -- --test list_project_files '{}'
```

### Your First Tool Call

Try the `list_project_files` tool to verify the server is working:

```bash
# Using the CLI test harness (if installed as tool)
godot-csharp-dev-mcp --test list_project_files '{}'

# OR (if building from source)
dotnet run --project src/GodotCSharpDevMcp.Server -- --test list_project_files '{}'

# Expected output: JSON list of files in current directory
```

Create a simple C# script:

```bash
# Set workspace directory
export GODOT_WORKSPACE_ROOT=/tmp/my-godot-project
mkdir -p $GODOT_WORKSPACE_ROOT

# Create a player script (if installed as tool)
godot-csharp-dev-mcp --test create_csharp_script \
  '{"path":"Player.cs","className":"Player","baseType":"Node2D","generateReady":true}'

# OR (if building from source)
dotnet run --project src/GodotCSharpDevMcp.Server -- --test create_csharp_script \
  '{"path":"Player.cs","className":"Player","baseType":"Node2D","generateReady":true}'
```

See the [Examples](#-examples) section for complete workflows.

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

### MVP Limitations

The current MVP focuses on file-based workflows. The following features are **deferred to post-MVP**:

- **Hot-reload workflows**: File changes require manual editor refresh
- **Multi-project solutions**: Single Godot project per workspace (no shared libraries/multi-project setups)
- **In-editor integration**: Server runs outside Godot; cannot directly interact with a running editor instance

See [ADR 001: MVP Scope and Architecture](./docs/decisions/001-mvp-scope-and-architecture.md) for detailed rationale and roadmap.

---

## 📦 Status

Early development.  
See the [PRD](./docs/PRD.md) (or issue #1) for the roadmap, architecture, and planned features.

---

## 📋 Configuration

The server is configured using environment variables:

| Variable | Description | Default |
|----------|-------------|---------|
| `GODOT_WORKSPACE_ROOT` | Path to the Godot project workspace | Current directory |
| `GODOT_WORKSPACE_READONLY` | Enable read-only mode (prevents all writes) | `false` |
| `GODOT_MAX_FILE_SIZE_BYTES` | Maximum file size for read/write operations | `10485760` (10 MB) |

**Example:**

```bash
# Set workspace to a specific directory
export GODOT_WORKSPACE_ROOT=/home/user/my-godot-game

# Enable read-only mode for safety
export GODOT_WORKSPACE_READONLY=true

# Increase max file size to 50 MB
export GODOT_MAX_FILE_SIZE_BYTES=52428800
```

**Safety Features:**

- **Workspace Isolation**: All file operations are confined to the configured workspace root
- **Read-Only Mode**: Optional mode that prevents all write operations
- **Path Validation**: Cross-platform path normalization and boundary checking
- **Size Limits**: Configurable limits to prevent memory exhaustion

For detailed information, see [Configuration & Safety Documentation](./docs/Configuration-And-Safety.md).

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
dotnet run --project src/GodotCSharpDevMcp.Server
```

The server implements the [Model Context Protocol](https://modelcontextprotocol.io/) and communicates via JSON-RPC 2.0 over stdio. Clients should:

1. Send an `initialize` request first
2. Call `tools/list` to discover available tools
3. Use `tools/call` to invoke tools

**Example MCP interaction:**

```bash
# Send initialize request
echo '{"jsonrpc":"2.0","id":1,"method":"initialize","params":{"protocolVersion":"2024-11-05","capabilities":{},"clientInfo":{"name":"test-client","version":"1.0"}}}' | \
  dotnet run --project src/GodotCSharpDevMcp.Server 2>/dev/null
```

### CLI Test Harness

For local development and smoke testing without requiring an MCP client, the server includes a built-in CLI test harness.

[Full CLI Test Harness Documentation](./docs/CLI-Test-Harness.md)

```bash
# Basic usage (if installed as tool)
godot-csharp-dev-mcp --test <tool_name> <json_input> [log_file]

# List all project files
godot-csharp-dev-mcp --test list_project_files '{}'

# Read a file
godot-csharp-dev-mcp --test read_file '{"path":"test.txt"}'

# Write a file
godot-csharp-dev-mcp --test write_file '{"path":"new-file.txt","content":"Hello, World!"}'

# Run smoke test
bash scripts/cli-smoke-test.sh
```

> **Note:** If building from source, use `dotnet run --project src/GodotCSharpDevMcp.Server --` instead of `godot-csharp-dev-mcp`.

**Key Features:**
- 🔧 Invoke any tool by name with JSON input
- 📋 Stable, formatted JSON output for easy diffing
- 📝 Optional log file recording for reproducibility
- 🔒 Same safety guarantees as MCP server (workspace isolation, read-only mode)
- ⚡ Perfect for local development and automated smoke testing

---

## 🛠️ Tool Catalog

All tools follow a standardized result format for consistent, machine-readable responses.

### File System Tools

#### `list_project_files`

Enumerate project files with filtering, sorting, and depth control.

**Purpose**: List relevant files in the workspace with glob pattern support.

**Input:**
```typescript
{
  relativeRoot?: string;         // Relative path root (default: workspace root)
  includePatterns?: string[];    // Include glob patterns (e.g., ["**/*.cs"])
  excludePatterns?: string[];    // Additional exclude patterns
  maxDepth?: number;             // Maximum directory depth
  maxResults?: number;           // Maximum number of results
  includeModifiedTime?: boolean; // Include last modified timestamp
}
```

**Output:**
```typescript
{
  entries: Array<{
    relativePath: string;       // Relative path from workspace root
    type: "File" | "Directory"; // Entry type
    sizeBytes?: number;         // File size (null for directories)
    lastModifiedUtc?: string;   // Last modified timestamp (UTC)
  }>;
  totalCount: number;           // Total number of entries found
  isTruncated: boolean;         // Whether results were truncated
}
```

**Example:**
```bash
# List all C# scripts
godot-csharp-dev-mcp --test list_project_files '{"includePatterns":["**/*.cs"]}'
```

[Full documentation](./docs/list_project_files.md)

#### `read_file`

Read file contents as UTF-8 text with range support.

**Purpose**: Read files with support for partial reads (byte ranges, line ranges).

**Input:**
```typescript
{
  path: string;       // Relative path to file
  offset?: number;    // Byte offset for partial read
  length?: number;    // Number of bytes to read
  startLine?: number; // Starting line number (1-based)
  endLine?: number;   // Ending line number (1-based, inclusive)
}
```

**Output:**
```typescript
{
  content: string;      // File content
  bytesRead: number;    // Bytes read
  totalFileSize: number;// Total file size
  isTruncated: boolean; // Whether content was truncated
}
```

**Example:**
```bash
# Read entire file
godot-csharp-dev-mcp --test read_file '{"path":"Player.cs"}'

# Read lines 10-20
godot-csharp-dev-mcp --test read_file '{"path":"Player.cs","startLine":10,"endLine":20}'
```

[Full documentation](./docs/read_file.md)

#### `write_file`

Write UTF-8 text to a file atomically.

**Purpose**: Safely write files with atomic semantics.

**Input:**
```typescript
{
  path: string;                  // Relative path to file
  content: string;               // UTF-8 content to write
  createParentDirectories?: boolean; // Create parent dirs (default: false)
}
```

**Output:**
```typescript
{
  bytesWritten: number;  // Number of bytes written
  absolutePath: string;  // Absolute path to file
}
```

**Example:**
```bash
godot-csharp-dev-mcp --test write_file '{"path":"test.txt","content":"Hello, World!"}'
```

[Full documentation](./docs/write_file.md)

#### `search_project`

Search project files for text or regex patterns.

**Purpose**: Find matches across project files with context.

**Input:**
```typescript
{
  pattern: string;              // Search pattern (literal or regex)
  isRegex?: boolean;           // Use regex mode (default: false)
  caseSensitive?: boolean;     // Case-sensitive matching (default: true)
  includePatterns?: string[];  // File patterns to include
  excludePatterns?: string[];  // File patterns to exclude
  contextLines?: number;       // Lines of context around matches
  maxResults?: number;         // Maximum number of results
}
```

**Output:**
```typescript
{
  matches: Array<{
    relativePath: string;      // File path
    lineNumber: number;        // Line number of match
    lineContent: string;       // Line content
    contextBefore?: string[];  // Lines before match
    contextAfter?: string[];   // Lines after match
  }>;
  totalMatches: number;        // Total matches found
  isTruncated: boolean;        // Whether results were truncated
}
```

**Example:**
```bash
# Search for "Player" in all C# files
godot-csharp-dev-mcp --test search_project '{"pattern":"Player","includePatterns":["**/*.cs"]}'
```

[Full documentation](./docs/search_project.md)

### Godot Scene Tools

#### `create_scene`

Create deterministic Godot 4 scene files (.tscn).

**Purpose**: Generate valid .tscn files with stable ordering.

**Input:**
```typescript
{
  path: string;              // Path to .tscn file
  rootNodeName: string;      // Root node name
  rootNodeType: string;      // Root node type (e.g., "Node2D")
  nodes?: Array<{            // Optional child nodes
    name: string;
    type: string;
    parent: string;
    properties?: {[key: string]: string};
  }>;
}
```

**Output:**
```typescript
{
  absolutePath: string;      // Absolute path to created scene
  bytesWritten: number;      // Bytes written
  nodeCount: number;         // Number of nodes in scene
  message: string;           // Success message
}
```

**Example:**
```bash
godot-csharp-dev-mcp --test create_scene '{"path":"main.tscn","rootNodeName":"Main","rootNodeType":"Node2D"}'
```

[Full documentation](./docs/create_scene.md)

#### `add_node_to_scene`

Add a node to an existing .tscn file deterministically.

**Purpose**: Modify scene files while preserving structure.

**Input:**
```typescript
{
  scenePath: string;              // Path to .tscn file
  parentNodePath: string;         // Parent path ("." for root)
  nodeName: string;               // Name of new node
  nodeType: string;               // Node type (e.g., "Sprite2D")
  properties?: {[key: string]: string}; // Optional properties
}
```

**Output:**
```typescript
{
  scenePath: string;              // Path to modified scene
  nodeName: string;               // Name of added node
  nodeFullPath: string;           // Full path of added node
  message: string;                // Success message
}
```

**Example:**
```bash
# Add player to root
godot-csharp-dev-mcp --test add_node_to_scene \
  '{"scenePath":"main.tscn","parentNodePath":".","nodeName":"Player","nodeType":"CharacterBody2D"}'
```

[Full documentation](./docs/add_node_to_scene.md)

### C# Code Generation Tools

#### `create_csharp_script`

Generate idiomatic Godot 4 C# scripts.

**Purpose**: Create C# scripts with proper Godot structure.

**Input:**
```typescript
{
  path: string;              // Path to .cs file
  className: string;         // Class name
  baseType: string;          // Base type (e.g., "Node2D")
  namespace?: string;        // Optional namespace
  generateReady?: boolean;   // Generate _Ready method
  generateProcess?: boolean; // Generate _Process method
  createParents?: boolean;   // Create parent directories (default: true)
}
```

**Output:**
```typescript
{
  absolutePath: string;      // Absolute path to created script
  bytesWritten: number;      // Bytes written
  className: string;         // Class name
  baseType: string;          // Base type
  message: string;           // Success message
}
```

**Example:**
```bash
# Create player script with methods
godot-csharp-dev-mcp --test create_csharp_script \
  '{"path":"Player.cs","className":"Player","baseType":"CharacterBody2D","generateReady":true,"generateProcess":true}'
```

**Generated output:**
```csharp
using Godot;

public partial class Player : CharacterBody2D
{
	public override void _Ready()
	{
	}

	public override void _Process(double delta)
	{
	}
}
```

---

## 💡 Examples

### Example 1: Scaffold a Basic Scene and Script

This example creates a simple game scene with a player character.

```bash
# Set workspace
export GODOT_WORKSPACE_ROOT=/tmp/my-game
mkdir -p $GODOT_WORKSPACE_ROOT

# 1. Create main scene
godot-csharp-dev-mcp --test create_scene \
  '{"path":"scenes/main.tscn","rootNodeName":"Main","rootNodeType":"Node2D"}'

# 2. Add a player node to the scene
godot-csharp-dev-mcp --test add_node_to_scene \
  '{"scenePath":"scenes/main.tscn","parentNodePath":".","nodeName":"Player","nodeType":"CharacterBody2D"}'

# 3. Create the player script
godot-csharp-dev-mcp --test create_csharp_script \
  '{"path":"scripts/Player.cs","className":"Player","baseType":"CharacterBody2D","namespace":"MyGame","generateReady":true,"generateProcess":true}'

# 4. List all files to verify
godot-csharp-dev-mcp --test list_project_files '{}'
```

> **Note:** If building from source, prefix each command with `dotnet run --project src/GodotCSharpDevMcp.Server --` instead of using `godot-csharp-dev-mcp`.

### Example 2: Search and Modify Code

Find all C# files that mention "Player" and read them.

```bash
# Search for "Player" in all C# files
godot-csharp-dev-mcp --test search_project \
  '{"pattern":"Player","includePatterns":["**/*.cs"],"contextLines":2}'

# Read a specific file
godot-csharp-dev-mcp --test read_file '{"path":"scripts/Player.cs"}'
```

### Example 3: Safe Read-Only Mode

Enable read-only mode to inspect a project without modifications.

```bash
# Enable read-only mode
export GODOT_WORKSPACE_READONLY=true

# List files (works)
godot-csharp-dev-mcp --test list_project_files '{}'

# Try to write (fails with ReadOnlyMode error)
godot-csharp-dev-mcp --test write_file '{"path":"test.txt","content":"Hello"}'
# Returns: {"success":false,"error":{"code":"ReadOnlyMode","message":"..."}}
```

---

## 🔒 Security & Configuration

The server implements a robust safety model to ensure all operations are deterministic and cannot escape the workspace.

**Key Features:**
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

## 🛠 Planned
