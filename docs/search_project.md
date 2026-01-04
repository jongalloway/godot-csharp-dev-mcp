# search_project Tool

## Overview

The `search_project` tool searches project files for matching text or regex patterns. It returns stable, sorted results with optional context lines and clearly indicates truncation when limits are hit.

## Features

- **Literal and regex search**: Search using exact text or regular expressions
- **Case sensitivity control**: Option for case-insensitive matching
- **Glob pattern filtering**: Include/exclude files using glob patterns
- **Context lines**: Include surrounding lines for each match
- **Deterministic results**: Stable sorting by path then line number
- **Truncation support**: Limit results with clear indication when truncated
- **Workspace boundary enforcement**: Never searches outside workspace root

## Request Parameters

```typescript
{
  query: string;                  // Required: Query string to search for
  useRegex?: boolean;             // Optional: Use regex mode (default: false)
  ignoreCase?: boolean;           // Optional: Case-insensitive search (default: false)
  includePatterns?: string[];     // Optional: Include glob patterns (e.g., "*.cs", "**/*.tscn")
  excludePatterns?: string[];     // Optional: Exclude glob patterns
  maxResults?: number;            // Optional: Maximum number of results (default: unlimited)
  contextLines?: number;          // Optional: Lines of context before/after match (default: 0)
}
```

### Parameter Details

- **query**: The text to search for. In regex mode, this is interpreted as a regular expression pattern.
- **useRegex**: When `true`, the query is treated as a regex pattern. When `false`, it's a literal string search.
- **ignoreCase**: When `true`, the search is case-insensitive regardless of mode.
- **includePatterns**: Array of glob patterns to filter which files to search. If empty, all files are searched (subject to default excludes).
- **excludePatterns**: Additional patterns to exclude beyond the default excludes (`bin/**`, `obj/**`, `.godot/**`, `.git/**`, `.vs/**`, `.vscode/**`).
- **maxResults**: Limits the number of matches returned. When set, `isTruncated` will be `true` if more matches exist.
- **contextLines**: Number of lines to include before and after each match for context.

## Response Format

```typescript
{
  success: true,
  data: {
    matches: SearchMatch[];      // Array of search matches
    totalMatches: number;        // Total matches found (before truncation)
    isTruncated: boolean;        // Whether results were truncated
  }
}
```

### SearchMatch Object

```typescript
{
  relativePath: string;          // Relative path from workspace root
  lineNumber: number;            // Line number (1-based) where match was found
  columnNumber: number;          // Column number (1-based) where match starts
  line: string;                  // The matched line content
  contextBefore?: string[];      // Lines before the match (if contextLines > 0)
  contextAfter?: string[];       // Lines after the match (if contextLines > 0)
}
```

## Examples

### Basic Literal Search

Search for all occurrences of "Player":

```json
{
  "query": "Player"
}
```

Response:
```json
{
  "success": true,
  "data": {
    "matches": [
      {
        "relativePath": "src/Scripts/Player.cs",
        "lineNumber": 3,
        "columnNumber": 22,
        "line": "public partial class Player : CharacterBody2D"
      },
      {
        "relativePath": "src/Scripts/Player.cs",
        "lineNumber": 7,
        "columnNumber": 19,
        "line": "        GD.Print(\"Player ready\");"
      }
    ],
    "totalMatches": 2,
    "isTruncated": false
  }
}
```

### Case-Insensitive Search

Find all references to "player" regardless of case:

```json
{
  "query": "player",
  "ignoreCase": true
}
```

### Regex Pattern Search

Find all variable declarations matching a pattern:

```json
{
  "query": "private\\s+(float|int)\\s+\\w+\\s*=",
  "useRegex": true
}
```

### Search Only C# Files

Search for "speed" in C# files only:

```json
{
  "query": "speed",
  "includePatterns": ["**/*.cs"]
}
```

### Search with Context Lines

Find matches with 2 lines of context before and after:

```json
{
  "query": "override void",
  "contextLines": 2
}
```

Response:
```json
{
  "success": true,
  "data": {
    "matches": [
      {
        "relativePath": "src/Scripts/Player.cs",
        "lineNumber": 6,
        "columnNumber": 20,
        "line": "    public override void _Ready()",
        "contextBefore": [
          "    private float speed = 300.0f;",
          "    "
        ],
        "contextAfter": [
          "    {",
          "        GD.Print(\"Player ready\");"
        ]
      }
    ],
    "totalMatches": 1,
    "isTruncated": false
  }
}
```

### Limit Results

Find first 10 matches only:

```json
{
  "query": "using",
  "maxResults": 10
}
```

If more than 10 matches exist, `isTruncated` will be `true` and `totalMatches` will show the actual count.

## Error Handling

### Invalid Input Errors

**Empty query:**
```json
{
  "success": false,
  "error": {
    "code": "InvalidInput",
    "message": "Query string cannot be null or empty."
  }
}
```

**Invalid regex pattern:**
```json
{
  "success": false,
  "error": {
    "code": "InvalidInput",
    "message": "Invalid regex pattern: parsing '[invalid(' - Unterminated [] set."
  }
}
```

## Behavior Notes

### File Filtering

- By default, the following directories are excluded from search:
  - `bin/**`
  - `obj/**`
  - `.godot/**`
  - `.git/**`
  - `.vs/**`
  - `.vscode/**`

- Files larger than 10 MB are automatically skipped
- Binary files that cannot be decoded as UTF-8 are silently skipped
- Files that cannot be read (permissions, etc.) are silently skipped

### Result Ordering

Results are **always** sorted for deterministic output:
1. Primary sort: by relative path (case-insensitive alphabetical)
2. Secondary sort: by line number (ascending)

This ensures identical results across multiple runs with the same query.

### Performance Considerations

- Searching large codebases may take time
- Consider using `includePatterns` to limit search scope
- Use `maxResults` to limit result set size
- Large files (>10 MB) are automatically skipped

## CLI Test Harness Examples

```bash
# Basic search
dotnet run --project src/GodotCSharpDevMcp.Server -- --test search_project '{"query":"Player"}'

# Regex search in C# files only
dotnet run --project src/GodotCSharpDevMcp.Server -- --test search_project '{"query":"class\\s+\\w+","useRegex":true,"includePatterns":["**/*.cs"]}'

# Case-insensitive search with context
dotnet run --project src/GodotCSharpDevMcp.Server -- --test search_project '{"query":"godot","ignoreCase":true,"contextLines":1}'
```

## Related Tools

- **list_project_files**: Enumerate files before searching specific ones
- **read_file**: Read full file contents after finding matches
- **write_file**: Modify files after finding matches

## Configuration

The search respects the global workspace configuration:

- `GODOT_WORKSPACE_ROOT`: Search is limited to this directory
- Files outside the workspace root are never searched
- Default exclude patterns cannot be overridden, only extended

## Implementation Notes

The search implementation:
- Uses simple in-memory search (no external dependencies like ripgrep)
- Reads files line-by-line for memory efficiency
- Decodes files as UTF-8 text only
- Returns first match per line only (multiple matches on same line count as one)
- Regex uses .NET regex engine with standard semantics
