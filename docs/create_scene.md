# `create_scene` Tool

## Overview

The `create_scene` tool generates deterministic Godot 4 scene files (`.tscn`) with stable ordering and formatting. It creates valid text-based scene files that can be opened directly in the Godot editor.

## Purpose

- Create new scene files programmatically
- Generate deterministic, version-control-friendly scene files
- Scaffold basic scene structures with root and child nodes
- Support automated scene generation workflows

## Tool Schema

### Request

```typescript
{
  path: string;                    // Relative path to scene file (must end with .tscn)
  rootNodeName: string;            // Name of the root node
  rootNodeType: string;            // Type of the root node (e.g., "Node2D", "Control", "Node3D")
  childNodes?: Array<{             // Optional child nodes
    name: string;                  // Child node name
    type: string;                  // Child node type (e.g., "Sprite2D", "Label")
    parent: string;                // Parent path (use "." for root node)
    properties?: {                 // Optional node properties
      [key: string]: string;       // Property name -> value (e.g., "position": "Vector2(100, 100)")
    }
  }>
}
```

### Response

```typescript
{
  success: true,
  data: {
    absolutePath: string;          // Full path to created scene file
    relativePath: string;          // Path relative to workspace root
    bytesWritten: number;          // Number of bytes written
    nodeCount: number;             // Total number of nodes (root + children)
  }
}
```

### Error Response

```typescript
{
  success: false,
  error: {
    code: "InvalidInput" | "ReadOnlyMode" | "PathOutsideWorkspace" | "InternalError",
    message: string,
    details?: object
  }
}
```

## Features

- ✅ **Deterministic Output**: Same input always produces identical output
- ✅ **Stable Ordering**: Nodes and properties sorted alphabetically
- ✅ **Godot 4 Format**: Generates valid `.tscn` files using format version 3
- ✅ **Atomic Writes**: Uses temp file + move for corruption-free writes
- ✅ **Read-Only Mode Protection**: Respects server read-only mode
- ✅ **Workspace Boundary Enforcement**: Never writes outside workspace root
- ✅ **Automatic Directory Creation**: Creates parent directories as needed
- ✅ **Size Validation**: Enforces configured max file size limits
- ✅ **Input Validation**: Validates node names and types before generation

## Node Name Rules

Valid node names:
- Cannot contain: `@`, `:`, `/`, `"`, or whitespace characters
- Must not be empty or whitespace-only
- Special characters are automatically escaped in output

Valid node types:
- Must be valid identifiers (alphanumeric + underscore)
- Must start with a letter or underscore
- Examples: `Node2D`, `CharacterBody2D`, `Control`, `Sprite2D`

## Examples

### Example 1: Basic Scene with Root Node Only

**Request:**
```json
{
  "path": "scenes/MainMenu.tscn",
  "rootNodeName": "MainMenu",
  "rootNodeType": "Control"
}
```

**Generated Scene:**
```
[gd_scene load_steps=1 format=3]

[node name="MainMenu" type="Control"]
```

**Response:**
```json
{
  "success": true,
  "data": {
    "absolutePath": "/workspace/scenes/MainMenu.tscn",
    "relativePath": "scenes/MainMenu.tscn",
    "bytesWritten": 65,
    "nodeCount": 1
  }
}
```

### Example 2: Game Scene with Child Nodes

**Request:**
```json
{
  "path": "scenes/Game.tscn",
  "rootNodeName": "Game",
  "rootNodeType": "Node2D",
  "childNodes": [
    {
      "name": "Player",
      "type": "CharacterBody2D",
      "parent": "."
    },
    {
      "name": "Enemy",
      "type": "CharacterBody2D",
      "parent": "."
    }
  ]
}
```

**Generated Scene:**
```
[gd_scene load_steps=1 format=3]

[node name="Game" type="Node2D"]

[node name="Enemy" type="CharacterBody2D" parent="."]

[node name="Player" type="CharacterBody2D" parent="."]
```

**Response:**
```json
{
  "success": true,
  "data": {
    "absolutePath": "/workspace/scenes/Game.tscn",
    "relativePath": "scenes/Game.tscn",
    "bytesWritten": 158,
    "nodeCount": 3
  }
}
```

### Example 3: Scene with Node Properties

**Request:**
```json
{
  "path": "scenes/Player.tscn",
  "rootNodeName": "Player",
  "rootNodeType": "CharacterBody2D",
  "childNodes": [
    {
      "name": "Sprite",
      "type": "Sprite2D",
      "parent": ".",
      "properties": {
        "position": "Vector2(100, 100)",
        "scale": "Vector2(2, 2)",
        "modulate": "Color(1, 0.5, 0.5, 1)"
      }
    },
    {
      "name": "CollisionShape",
      "type": "CollisionShape2D",
      "parent": ".",
      "properties": {
        "position": "Vector2(100, 100)"
      }
    }
  ]
}
```

**Generated Scene:**
```
[gd_scene load_steps=1 format=3]

[node name="Player" type="CharacterBody2D"]

[node name="CollisionShape" type="CollisionShape2D" parent="."]
position = Vector2(100, 100)

[node name="Sprite" type="Sprite2D" parent="."]
modulate = Color(1, 0.5, 0.5, 1)
position = Vector2(100, 100)
scale = Vector2(2, 2)
```

**Note:** Properties are sorted alphabetically for deterministic output.

**Response:**
```json
{
  "success": true,
  "data": {
    "absolutePath": "/workspace/scenes/Player.tscn",
    "relativePath": "scenes/Player.tscn",
    "bytesWritten": 285,
    "nodeCount": 3
  }
}
```

### Example 4: Nested Node Hierarchy

**Request:**
```json
{
  "path": "scenes/UI.tscn",
  "rootNodeName": "UI",
  "rootNodeType": "Control",
  "childNodes": [
    {
      "name": "Panel",
      "type": "Panel",
      "parent": "."
    },
    {
      "name": "TitleLabel",
      "type": "Label",
      "parent": "Panel",
      "properties": {
        "text": "\"Game Title\"",
        "horizontal_alignment": "1"
      }
    }
  ]
}
```

**Generated Scene:**
```
[gd_scene load_steps=1 format=3]

[node name="UI" type="Control"]

[node name="Panel" type="Panel" parent="."]

[node name="TitleLabel" type="Label" parent="Panel"]
horizontal_alignment = 1
text = "Game Title"
```

## Error Cases

### Invalid File Extension

**Request:**
```json
{
  "path": "invalid.txt",
  "rootNodeName": "Root",
  "rootNodeType": "Node2D"
}
```

**Response:**
```json
{
  "success": false,
  "error": {
    "code": "InvalidInput",
    "message": "Scene path must end with .tscn extension."
  }
}
```

### Invalid Node Name

**Request:**
```json
{
  "path": "test.tscn",
  "rootNodeName": "Invalid@Name",
  "rootNodeType": "Node2D"
}
```

**Response:**
```json
{
  "success": false,
  "error": {
    "code": "InvalidInput",
    "message": "Invalid root node name: 'Invalid@Name'. Node names cannot contain: @ : / \" or whitespace characters."
  }
}
```

### Read-Only Mode

**Response:**
```json
{
  "success": false,
  "error": {
    "code": "ReadOnlyMode",
    "message": "Server is in read-only mode. Write operations are not allowed."
  }
}
```

### Path Outside Workspace

**Request:**
```json
{
  "path": "../outside/test.tscn",
  "rootNodeName": "Root",
  "rootNodeType": "Node2D"
}
```

**Response:**
```json
{
  "success": false,
  "error": {
    "code": "PathOutsideWorkspace",
    "message": "Path '../outside/test.tscn' resolves to ... which is outside the workspace root ..."
  }
}
```

## Implementation Details

### Deterministic Generation

The tool ensures deterministic output through:

1. **Alphabetical Node Sorting**: Child nodes are sorted by name
2. **Alphabetical Property Sorting**: Node properties are sorted by key
3. **Stable Format**: Always uses the same header and spacing
4. **No Timestamps**: No time-dependent data in output

This means running the tool twice with identical input produces byte-for-byte identical output, making it ideal for version control workflows.

### Format Details

Generated scenes use Godot 4 text scene format (format version 3):

- **Header**: `[gd_scene load_steps=1 format=3]`
- **Minimal load_steps**: Uses `load_steps=1` for scenes without external resources
- **No UID**: Does not generate `uid` attributes (Godot will auto-generate if needed)
- **Standard escaping**: Quotes and backslashes are properly escaped in strings

### Size Limits

The tool respects the configured `MaxFileSizeBytes` limit (default: 10 MB). If the generated scene content exceeds this limit, the tool returns an error without creating the file.

## Use Cases

1. **Scene Scaffolding**: Quickly create basic scene structures
2. **Automated Testing**: Generate test scenes programmatically
3. **Project Templates**: Create reusable scene templates
4. **CI/CD Integration**: Generate scenes as part of build pipelines
5. **Scene Variations**: Programmatically create scene variations

## Limitations

- **Basic Scenes Only**: Generates minimal scenes without external resources
- **No Script Assignment**: Does not attach scripts to nodes (use `write_file` for that)
- **No Resources**: Does not support sub-resources or external resources
- **Simple Properties**: Properties are written as-is without type validation
- **No Scene Inheritance**: Does not support scene inheritance or instancing

For more complex scene manipulation, consider using the Godot editor or creating scenes manually.

## Related Tools

- [`write_file`](./write_file.md) - For writing script files or modifying existing scenes
- [`read_file`](./read_file.md) - For reading existing scene files
- [`list_project_files`](./list_project_files.md) - For discovering existing scenes

## See Also

- [Godot Scene Format Documentation](https://docs.godotengine.org/en/stable/contributing/development/file_formats/tscn.html)
- [Configuration & Safety](./Configuration-And-Safety.md)
