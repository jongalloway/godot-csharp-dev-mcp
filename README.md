# Godot C# Dev MCP Server

A Model Context Protocol (MCP) server focused on **C#‑based Godot 4 development workflows**.  
This project provides tools for project scaffolding, build/export automation, static analysis, and editor‑level operations — all tailored for C# developers building games with Godot.

This server **does not** provide runtime debugging or scene‑tree inspection.  
For runtime‑focused MCP tooling, see the excellent community project  
**godot4-runtime-mcp**: https://github.com/minghuiliu/godot4-runtime-mcp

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

#### Configuration

The workspace root can be set via environment variable:
- `GODOT_WORKSPACE_ROOT`: Path to the Godot project workspace (default: current directory)
- `GODOT_WORKSPACE_READONLY`: Set to `true` to enable read-only mode (default: `false`)

---

## 🛠 Planned
