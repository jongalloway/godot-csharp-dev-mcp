# GitHub Copilot Instructions: Godot C# Dev MCP Server

## Project Overview

This project is an MCP (Model Context Protocol) server focused on **C#-based Godot 4 development workflows**.
It targets **editor-level automation**, **safe project/file operations**, **build/export**, and **Roslyn-powered static analysis**.

Non-goals by default: runtime debugging, scene tree inspection, or log streaming.

## Key Technologies (expected)

- **.NET (LTS)**: prefer the current LTS unless a specific feature requires newer
- **MCP SDK**: stdio transport
- **Roslyn**: syntax + semantic analysis
- **Godot 4**: scene/resource formats (`.tscn`, `.tres`) and project config (`project.godot`)

## Safety & Determinism (highest priority)

- All filesystem access must be scoped to a configured **workspace root**.
- Support a **read-only mode**; any write-like tool must fail with a clear error.
- Prefer **deterministic outputs**:
  - stable ordering
  - stable formatting
  - avoid rewriting unrelated file regions (especially `.tscn`)
- Never write outside workspace root. Never run external processes outside workspace root.

## Tooling Conventions

- MCP tool IDs are `snake_case` (e.g., `list_project_files`, `create_scene`).
- C# method names are PascalCase and may differ from tool IDs, but tool IDs must remain stable.
- Centralize:
  - input validation
  - error shaping (consistent error codes)
  - path normalization + boundary checks

## Error Handling

- Return a stable JSON error shape with machine-readable error codes.
- Do not leak secrets or environment-specific absolute paths in responses.
- Log diagnostic details to stderr or structured logs (configurable).

## Testing Requirements

When making changes:
- Run `dotnet test` for unit tests.
- Add golden-file tests for deterministic `.tscn` generation/editing.
- For integration tests that need external tools (Godot/MSBuild), make them **skippable**.

## Documentation Guidelines

- Update existing docs (README and docs/) to reflect new tools and behaviors.
- Avoid creating per-session “summary” documents that will rot.
- Prefer short ADR-style notes when making scope/architecture decisions.

## CI/CD Expectations

- CI should build + test on PRs once projects exist.
- Security scanning (CodeQL) should be enabled.
- Keep workflows resilient while the repo is bootstrapping (skip build/test until .NET projects exist).
