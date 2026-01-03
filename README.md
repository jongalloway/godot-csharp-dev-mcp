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

## 🔒 Security & Configuration

The server implements a robust **configuration and safety model** to ensure all operations are deterministic and cannot escape the workspace. Key features:

- **Workspace Isolation**: All file operations are confined to a configured workspace root
- **Read-Only Mode**: Optional mode that prevents all write operations
- **File Size Limits**: Configurable limits to prevent memory exhaustion
- **Path Patterns**: Allowlist/denylist support using glob patterns
- **Path Validation**: Cross-platform path normalization and boundary checking

For detailed information, see [Configuration & Safety Documentation](./docs/Configuration-And-Safety.md).

---

## 🛠 Planned
