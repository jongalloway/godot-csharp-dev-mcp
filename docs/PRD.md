# **PRD: Godot C# Dev MCP Server**

## **Overview**
The **Godot C# Dev MCP Server** is a Model Context Protocol (MCP) server designed specifically for **C#‑based Godot 4 development workflows**. Unlike existing MCP servers that focus on runtime debugging or GDScript‑centric tooling, this project provides **editor‑level automation**, **build/export workflows**, **static analysis**, and **project scaffolding** tailored for C# developers using Godot.

This project acknowledges and recommends existing community MCP servers such as **godot4-runtime-mcp**, which focuses on runtime inspection and debugging. This server instead targets the **developer workflow layer**, enabling AI assistants to help with project creation, code generation, build management, and editor automation.

---

## **Goals**
- Provide a **C#‑first** MCP server for Godot developers.
- Enable AI assistants to perform **safe, deterministic, reproducible** development tasks.
- Integrate with Godot’s **C# API**, **MSBuild**, and **Roslyn** for deep project understanding.
- Offer tooling that improves **developer productivity**, **project setup**, and **editor automation**.
- Maintain clear boundaries with runtime‑focused MCP servers.

---

## **Non‑Goals**
- Runtime debugging, scene tree introspection, or log streaming  
  (see: https://github.com/minghuiliu/godot4-runtime-mcp)
- GDScript‑focused tooling
- Replacing or modifying the Godot editor itself
- Providing a full IDE experience

---

## **User Scenarios**

### **1. Project Setup & Scaffolding**
A developer asks their AI assistant to:
- Create a new Godot C# project
- Add scenes, nodes, and scripts
- Generate boilerplate C# code using Roslyn templates

### **2. Build & Export Automation**
The assistant can:
- Run MSBuild for the project
- Trigger Godot exports
- Validate project configuration
- Produce reproducible build logs

### **3. Editor Automation**
The assistant can:
- Open scenes
- Add nodes
- Modify serialized properties
- Generate deterministic scene files

### **4. Static Analysis & Code Insights**
The assistant can:
- Analyze C# scripts using Roslyn
- Suggest refactors
- Detect unused signals, nodes, or scripts
- Generate documentation

---

## **High‑Level Architecture**
- **MCP Server Core**  
  Handles protocol, tool registration, and request routing.

- **Godot Project Layer**  
  Reads/writes project.godot, .csproj files, scene files, and resource files.

- **Roslyn Analysis Layer**  
  Provides semantic analysis, code generation, and refactoring suggestions.

- **Godot Editor Integration Layer**  
  Optional: communicates with the editor via command‑line or editor plugins.

- **Build & Export Layer**  
  Wraps MSBuild, Godot CLI, and export templates.

---

## **MVP Scope**

### **MVP Tools**
- `list_project_files`
- `read_file` / `write_file`
- `create_scene`
- `add_node_to_scene`
- `create_csharp_script`
- `run_build`
- `run_export`
- `analyze_csharp_file` (Roslyn‑powered)
- `search_project` (code + assets)

### **MVP Deliverables**
- Basic MCP server implementation
- CLI for local testing
- README with usage examples
- Clear differentiation from runtime MCP servers

---

## **Roadmap**

### **Phase 1 — Core Infrastructure (Weeks 1–3)**
- MCP server skeleton
- Project file parsing (project.godot, .csproj)
- Basic file read/write tools
- Scene file creation + node insertion
- C# script scaffolding

**Sub‑issues:**
- [ ] Implement MCP server core  
- [ ] Add project file parser  
- [ ] Add scene file writer  
- [ ] Add C# script generator  
- [ ] Add basic file tools  

---

### **Phase 2 — Build & Export Automation (Weeks 3–6)**
- MSBuild integration
- Godot CLI export integration
- Build log parsing
- Export template validation

**Sub‑issues:**
- [ ] Implement MSBuild wrapper  
- [ ] Implement Godot export wrapper  
- [ ] Add build log parser  
- [ ] Add export template validator  

---

### **Phase 3 — Roslyn Analysis & Code Intelligence (Weeks 6–10)**
- Syntax tree parsing
- Semantic model access
- Code fix suggestions
- Script reference graph

**Sub‑issues:**
- [ ] Add Roslyn workspace loader  
- [ ] Add syntax tree analysis tool  
- [ ] Add semantic analysis tool  
- [ ] Add refactor suggestion tool  
- [ ] Add script dependency graph  

---

### **Phase 4 — Editor Automation (Weeks 10–14)**
- Open scenes in editor
- Add nodes via editor
- Modify properties via editor
- Optional: lightweight editor plugin

**Sub‑issues:**
- [ ] Implement editor command interface  
- [ ] Add “open scene” tool  
- [ ] Add “add node via editor” tool  
- [ ] Add “set property via editor” tool  
- [ ] Create optional editor plugin  

---

### **Phase 5 — Advanced Workflow Features (Weeks 14–20)**
- Project templates
- Deterministic scene generation
- Asset pipeline helpers
- CI‑friendly automation

**Sub‑issues:**
- [ ] Add project template system  
- [ ] Add deterministic scene generator  
- [ ] Add asset import pipeline helpers  
- [ ] Add CI automation tools  

---

## **Architecture Decisions**

Key architectural decisions for the MVP have been documented in [ADR 001: MVP Scope and Architecture](./decisions/001-mvp-scope-and-architecture.md).

**Summary of MVP Decisions:**
- **Hosting Model**: Runs outside Godot as a standalone .NET console application
- **Hot-Reload**: Deferred to post-MVP (focus on file-based workflows)
- **Multi-Project Solutions**: Deferred to post-MVP (single-project support only)
- **Read-Only Mode**: Disabled by default, explicit opt-in via `GODOT_WORKSPACE_READONLY=true`

See the ADR for detailed rationale and implications.

---

## **Acknowledgments**
This project acknowledges and recommends existing community MCP servers, including  
**godot4-runtime-mcp** by @minghuiliu, which focuses on runtime inspection and debugging.  
This project instead targets **C#‑based development workflows** such as build automation, editor integration, and static analysis.
