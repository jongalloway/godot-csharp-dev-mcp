# add_node_to_scene Tool

## Overview

The `add_node_to_scene` tool adds a node to a Godot `.tscn` scene file deterministically, preserving existing file structure and ordering.

## Key Features

### 🛡️ Safety & Boundaries
- **Workspace Boundary Enforcement**: Never modifies files outside the configured workspace root
- **Read-Only Mode Protection**: Fails with clear error in read-only mode
- **File Validation**: Ensures file exists and has `.tscn` extension
- **Parent Validation**: Validates that parent node exists before adding child
- **Duplicate Detection**: Prevents adding nodes with duplicate paths

### 🎯 Deterministic Output
- **Stable Ordering**: Properties are serialized in sorted order for consistency
- **Preserves Structure**: Does not reorder or modify unrelated parts of the scene
- **Atomic Writes**: Uses temp file + move to prevent corruption
- **Reproducible**: Same input always produces identical output

### 📝 Node Structure

Scene files follow the Godot `.tscn` format:
```
[node name="NodeName" type="NodeType" parent="ParentPath"]
property1 = value1
property2 = value2
```

## Request Parameters

| Parameter | Type | Required | Description |
|-----------|------|----------|-------------|
| `scenePath` | string | Yes | Path to the `.tscn` scene file (relative to workspace root) |
| `parentNodePath` | string | Yes | Parent node path (`.` for root, `Player` for child, `Player/Sprite` for nested) |
| `nodeName` | string | Yes | Name of the new node to add |
| `nodeType` | string | Yes | Type of the new node (e.g., `Node2D`, `CharacterBody2D`, `Sprite2D`) |
| `properties` | object | No | Optional properties as key-value pairs (e.g., `{"position": "Vector2(100, 200)"}`) |

### Parent Node Path Format

The `parentNodePath` parameter uses the following format:
- `.` - Represents the root node (adds as direct child of root)
- `NodeName` - Direct child of root (e.g., `Player`)
- `Parent/Child` - Nested path (e.g., `Player/Sprite`)

### Node Types

Common Godot node types include:
- `Node`, `Node2D`, `Node3D` - Base node types
- `CharacterBody2D`, `CharacterBody3D` - Character controllers
- `Sprite2D`, `Sprite3D` - Sprites
- `CollisionShape2D`, `CollisionShape3D` - Collision shapes
- `Camera2D`, `Camera3D` - Cameras
- `Label`, `Button`, `Panel` - UI elements

For a complete list, see the [Godot documentation](https://docs.godotengine.org/en/stable/classes/index.html).

### Properties Format

Properties are specified as key-value pairs where values are Godot-formatted strings:

```json
{
  "position": "Vector2(100, 200)",
  "rotation": "0.5",
  "scale": "Vector2(1.5, 1.5)",
  "visible": "true",
  "script": "ExtResource(\"1_abc123\")"
}
```

**Important**: Properties are serialized in alphabetical order for deterministic output.

## Response

On success, returns:

```json
{
  "success": true,
  "data": {
    "scenePath": "scenes/main.tscn",
    "nodeName": "Player",
    "nodeFullPath": "Root/Player",
    "message": "Successfully added node 'Root/Player' to scene 'scenes/main.tscn'."
  }
}
```

On failure, returns standard error response with one of:
- `InvalidInput` - Invalid parameters or scene format
- `NotFound` - Scene file not found
- `ReadOnlyMode` - Server is in read-only mode
- `InternalError` - Unexpected error

## Examples

### Add Direct Child to Root

Add a `Player` node as a direct child of the root node:

```json
{
  "scenePath": "scenes/main.tscn",
  "parentNodePath": ".",
  "nodeName": "Player",
  "nodeType": "CharacterBody2D"
}
```

### Add Nested Node

Add a `Sprite` node as a child of `Player`:

```json
{
  "scenePath": "scenes/main.tscn",
  "parentNodePath": "Player",
  "nodeName": "Sprite",
  "nodeType": "Sprite2D"
}
```

### Add Node with Properties

Add a `Camera` with position and zoom properties:

```json
{
  "scenePath": "scenes/main.tscn",
  "parentNodePath": ".",
  "nodeName": "Camera",
  "nodeType": "Camera2D",
  "properties": {
    "position": "Vector2(0, 0)",
    "zoom": "Vector2(2, 2)",
    "enabled": "true"
  }
}
```

### Add Deeply Nested Node

Add a collision shape to a nested character:

```json
{
  "scenePath": "scenes/level.tscn",
  "parentNodePath": "Entities/Player",
  "nodeName": "CollisionShape",
  "nodeType": "CollisionShape2D"
}
```

## Error Scenarios

### Parent Not Found

If the specified parent node doesn't exist:

```json
{
  "success": false,
  "error": {
    "code": "InvalidInput",
    "message": "Parent node 'NonExistent' not found in scene."
  }
}
```

### Duplicate Node

If a node with the same path already exists:

```json
{
  "success": false,
  "error": {
    "code": "InvalidInput",
    "message": "Node 'Player' already exists in scene."
  }
}
```

### Read-Only Mode

If server is in read-only mode:

```json
{
  "success": false,
  "error": {
    "code": "ReadOnlyMode",
    "message": "Cannot modify scene file in read-only mode."
  }
}
```

## Deterministic Guarantees

The tool ensures deterministic output through:

1. **Sorted Properties**: All properties are written in alphabetical order by key
2. **Stable Insertion Point**: Nodes are inserted at consistent locations based on parent hierarchy
3. **Preserved Formatting**: Existing file structure and formatting remain unchanged
4. **Atomic Writes**: Changes are written atomically to prevent partial updates

### Example: Deterministic Property Order

Input properties in any order:
```json
{
  "scale": "Vector2(1.5, 1.5)",
  "position": "Vector2(100, 200)",
  "rotation": "0.5"
}
```

Always written in this order:
```
position = Vector2(100, 200)
rotation = 0.5
scale = Vector2(1.5, 1.5)
```

## Best Practices

### 1. Use Descriptive Node Names
```json
{
  "nodeName": "PlayerCharacter",  // Good
  "nodeName": "Node",             // Avoid
}
```

### 2. Match Godot Conventions
Use PascalCase for node names to match Godot conventions:
```json
{
  "nodeName": "MainCamera",       // Good
  "nodeName": "main_camera"       // Less conventional
}
```

### 3. Validate Parent Paths
Always ensure parent nodes exist before adding children. The tool will validate this but it's better to know the scene structure beforehand.

### 4. Use Type-Appropriate Properties
Ensure property values match what the node type expects:
```json
{
  "nodeType": "Sprite2D",
  "properties": {
    "texture": "ExtResource(\"1_abc\")",  // Appropriate for Sprite2D
    "position": "Vector2(0, 0)"            // Appropriate for Node2D
  }
}
```

### 5. Build Scenes Incrementally
Add nodes from root to leaves for better organization:
```javascript
// 1. Add parent first
add_node_to_scene({ parentNodePath: ".", nodeName: "Player", ... })

// 2. Then add children
add_node_to_scene({ parentNodePath: "Player", nodeName: "Sprite", ... })
add_node_to_scene({ parentNodePath: "Player", nodeName: "CollisionShape", ... })
```

## Integration with Other Tools

### Reading Scene Files
Use `read_file` to examine scene structure before adding nodes:
```json
{
  "path": "scenes/main.tscn"
}
```

### Searching for Nodes
Use `search_project` to find nodes by name or type:
```json
{
  "query": "type=\"CharacterBody2D\"",
  "includePatterns": ["**/*.tscn"]
}
```

### Listing Scene Files
Use `list_project_files` to find all scene files:
```json
{
  "includePatterns": ["**/*.tscn"]
}
```

## Limitations

1. **Node Properties**: The tool adds node sections but does not validate property syntax or values
2. **External Resources**: Properties referencing external resources (e.g., `ExtResource`) must use correct IDs
3. **Complex Nodes**: Some complex node configurations may require manual editing
4. **Script Attachment**: Attaching scripts requires the script file to exist and be referenced correctly

## Configuration

The tool respects global server configuration:

- **Workspace Root**: All paths are relative to the configured workspace
- **Read-Only Mode**: Set via `GODOT_WORKSPACE_READONLY` environment variable
- **Max File Size**: Set via `GODOT_MAX_FILE_SIZE_BYTES` environment variable (default: 10 MB)

## See Also

- [write_file](./write_file.md) - For more general file writing
- [read_file](./read_file.md) - For reading scene files
- [Configuration & Safety](./Configuration-And-Safety.md) - Server configuration details
