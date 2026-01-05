# ADR 001: MVP Scope and Architecture Decisions

## Status
Accepted

## Date
2026-01-04

## Context

The Godot C# Dev MCP Server is in early development. To guide implementation consistently, we need to resolve several open architectural questions from the PRD:

1. **Hosting Model**: Should the server run outside Godot, inside Godot, or both?
2. **Hot-Reload Support**: Should hot-reload workflows be in-scope for MVP?
3. **Multi-Project Solutions**: Should we support multi-project Godot solutions in MVP?
4. **Read-Only Safe Mode**: What should be the default mode, and how should users enable writes?

These decisions directly impact the MVP implementation, testing strategy, and user experience.

## Decision

### 1. Hosting Model: Outside Godot (MVP)

**Decision**: The MVP server runs **outside of Godot** as a standalone .NET console application.

**Rationale**:
- **Simplicity**: Standalone server is easier to build, test, and deploy without Godot editor dependencies
- **Safety**: Running outside the editor provides clear separation between the MCP server and the Godot runtime
- **Flexibility**: Users can run the server independently of whether Godot is running
- **Compatibility**: Works with any Godot version that supports C# without tight coupling to editor APIs
- **Existing Implementation**: The current codebase already implements this model (stdio MCP server + CLI test harness)

**Implications**:
- Tools manipulate files directly (`.tscn`, `.cs`, `project.godot`, etc.) rather than using editor APIs
- Deterministic file generation is critical since we can't rely on the editor for validation
- Future: Consider adding optional in-editor integration as a separate phase (not MVP)

**Trade-offs**:
- ✅ Easier to develop and test
- ✅ Works without Godot installation
- ✅ No version coupling
- ❌ Cannot directly query editor state
- ❌ Cannot trigger editor-specific operations (e.g., reimport assets)

---

### 2. Hot-Reload Support: Deferred (Post-MVP)

**Decision**: Hot-reload workflows are **out of scope** for the MVP.

**Rationale**:
- **MVP Focus**: Core functionality (file operations, code generation, scene creation) provides immediate value without hot-reload
- **Complexity**: Hot-reload requires tight integration with Godot's assembly reload mechanism and editor state
- **Runtime Dependency**: Hot-reload implies the server runs inside Godot or has direct communication with a running Godot instance
- **Orthogonal**: File-based development workflows (create, modify, save) work independently of hot-reload
- **Existing Solutions**: The community's `godot4-runtime-mcp` server focuses on runtime concerns; we focus on editor workflows

**Implications**:
- Users must manually reload scenes/scripts in the editor after modifications
- Tools focus on generating correct, valid files rather than triggering reloads
- Future: Could add hot-reload support if we implement in-editor integration (Phase 4 in roadmap)

**Trade-offs**:
- ✅ Simpler MVP implementation
- ✅ Clear separation from runtime concerns
- ✅ Fewer dependencies on Godot internals
- ❌ Less immediate feedback loop during development
- ❌ Requires manual refresh in editor

---

### 3. Multi-Project Solutions: Deferred (Post-MVP)

**Decision**: Multi-project Godot solutions (e.g., shared libraries, multiple game projects) are **out of scope** for the MVP.

**Rationale**:
- **MVP Focus**: Most Godot C# projects are single-project solutions; supporting this covers the common case
- **Complexity**: Multi-project solutions require:
  - Solution file (`.sln` or `.slnx`) parsing and manipulation
  - Project reference resolution and dependency graph analysis
  - Cross-project Roslyn workspace management
  - Build ordering and coordination
- **Incremental Value**: Single-project support provides immediate value; multi-project is an enhancement
- **Clear Scope**: Focusing on single projects keeps the MVP scope manageable

**Implications**:
- Tools operate on a single Godot C# project (one `project.godot` + one `.csproj`)
- If a workspace contains multiple projects, tools operate on the "main" project (determined by presence of `project.godot`)
- Future: Multi-project support can be added in Phase 3 (Roslyn Analysis) or Phase 5 (Advanced Workflows)

**Trade-offs**:
- ✅ Simpler implementation and testing
- ✅ Covers majority of use cases
- ✅ Easier to document and explain
- ❌ Cannot handle shared libraries or plugin development workflows
- ❌ Cannot analyze cross-project dependencies

---

### 4. Read-Only Safe Mode: Off by Default, Explicit Opt-In

**Decision**: Read-only mode is **disabled by default**. Users must **explicitly enable** it via environment variable.

**Rationale**:
- **Usability**: Most workflows require write access; defaulting to read-only creates friction
- **Consistency**: MCP tools are typically expected to have write capabilities unless explicitly restricted
- **Explicit Safety**: Users who want read-only mode should consciously choose it
- **Environment-Driven**: Using environment variables allows easy toggling per-session without code changes
- **Existing Implementation**: The current configuration already defaults `ReadOnlyMode = false`

**Configuration**:
```bash
# Default: Read-write mode (write operations allowed)
dotnet run --project src/GodotCSharpDevMcp.Server

# Explicit read-only mode (write operations rejected)
export GODOT_WORKSPACE_READONLY=true
dotnet run --project src/GodotCSharpDevMcp.Server
```

**Safety Features** (applied in both modes):
- **Workspace Isolation**: All operations confined to `GODOT_WORKSPACE_ROOT`
- **Path Validation**: Cross-platform path normalization and boundary checks
- **File Size Limits**: Configurable via `GODOT_MAX_FILE_SIZE_BYTES` (default: 10 MB)
- **Pattern Filtering**: Optional allowlist/denylist patterns for additional restrictions

**Implications**:
- Default experience allows full workflow (read + write)
- Users performing analysis or inspection can easily enable read-only mode
- Documentation should clearly explain when to use read-only mode
- Error messages for write operations in read-only mode must be clear and actionable

**Trade-offs**:
- ✅ Intuitive default for most users
- ✅ Clear opt-in for safety-conscious use cases
- ✅ Matches typical MCP server behavior
- ❌ Requires users to remember to enable read-only if desired
- ✅ All operations still protected by workspace isolation

---

## Consequences

### Positive

1. **Clear MVP Scope**: These decisions create a well-defined, achievable MVP
2. **Incremental Path**: Deferred features (hot-reload, multi-project) can be added later without breaking changes
3. **Safety by Design**: Workspace isolation + explicit read-only opt-in provides robust safety model
4. **Implementation Alignment**: Decisions match the existing codebase implementation
5. **User Clarity**: Clear separation from runtime-focused tools (like `godot4-runtime-mcp`)

### Negative

1. **Feature Limitations**: MVP won't support hot-reload, multi-project, or in-editor integration
2. **Manual Steps Required**: Users must manually refresh Godot editor after file changes
3. **Single Project Only**: Complex multi-project solutions not supported initially

### Neutral

1. **Future Flexibility**: Architecture decisions don't preclude adding deferred features later
2. **Documentation Burden**: Need to clearly document what's in/out of scope and workarounds

---

## Related Documents

- [PRD: Architecture Decisions](../PRD.md#architecture-decisions)
- [Configuration & Safety Documentation](../Configuration-And-Safety.md)
- [README: Tool Catalog](../../README.md#-tool-catalog)

---

## Follow-Up Actions

1. ✅ Update PRD.md to remove "Open Questions" section
2. ✅ Ensure README clearly states MVP scope and limitations
3. Create/update GitHub issues for deferred features:
   - [ ] Issue: Add in-editor integration support (Phase 4)
   - [ ] Issue: Add hot-reload workflows (depends on in-editor integration)
   - [ ] Issue: Add multi-project solution support (Phase 3 or 5)
4. ✅ Document read-only mode usage in README and Configuration-And-Safety.md
5. ✅ Validate that all existing tools align with these decisions

---

## Notes

This ADR codifies decisions that align with the existing implementation and PRD roadmap. The MVP focuses on **file-based workflows** (project scaffolding, code generation, scene creation) that provide immediate value without requiring Godot editor integration or runtime coupling.

Future phases can build on this foundation to add more advanced features while maintaining the core safety and determinism guarantees.
