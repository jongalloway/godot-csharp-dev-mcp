#!/bin/bash
# Example smoke test sequence using the CLI test harness
# This demonstrates a typical workflow: list files -> write file -> read file

set -e  # Exit on error

WORKSPACE_ROOT="${GODOT_WORKSPACE_ROOT:-/tmp/godot-cli-demo}"
SERVER_PROJECT="src/GodotCSharpDevMcp.Server"

echo "=== Godot C# Dev MCP Server - CLI Smoke Test ==="
echo "Workspace: $WORKSPACE_ROOT"
echo ""

# Build the project first
echo "Building project..."
dotnet build --configuration Release
echo ""

# Clean and prepare workspace
rm -rf "$WORKSPACE_ROOT"
mkdir -p "$WORKSPACE_ROOT"

echo "1. List empty workspace..."
GODOT_WORKSPACE_ROOT="$WORKSPACE_ROOT" dotnet run --project "$SERVER_PROJECT" --configuration Release --no-build -- \
  --test list_project_files '{}'
echo ""

echo "2. Create a C# script..."
GODOT_WORKSPACE_ROOT="$WORKSPACE_ROOT" dotnet run --project "$SERVER_PROJECT" --configuration Release --no-build -- \
  --test write_file '{"path":"Player.cs","content":"using Godot;\n\npublic partial class Player : Node2D\n{\n    public override void _Ready()\n    {\n        GD.Print(\"Hello from Player!\");\n    }\n}"}'
echo ""

echo "3. List files again (should show Player.cs)..."
GODOT_WORKSPACE_ROOT="$WORKSPACE_ROOT" dotnet run --project "$SERVER_PROJECT" --configuration Release --no-build -- \
  --test list_project_files '{"includePatterns":["**/*.cs"]}'
echo ""

echo "4. Read the script back..."
GODOT_WORKSPACE_ROOT="$WORKSPACE_ROOT" dotnet run --project "$SERVER_PROJECT" --configuration Release --no-build -- \
  --test read_file '{"path":"Player.cs"}'
echo ""

echo "5. Create another script with log recording..."
LOG_FILE="$WORKSPACE_ROOT/test-output.log"
GODOT_WORKSPACE_ROOT="$WORKSPACE_ROOT" dotnet run --project "$SERVER_PROJECT" --configuration Release --no-build -- \
  --test write_file '{"path":"Enemy.cs","content":"using Godot;\n\npublic partial class Enemy : Node2D\n{\n}"}' \
  "$LOG_FILE"
echo ""

echo "6. Verify log file was created..."
if [ -f "$LOG_FILE" ]; then
    echo "✓ Log file exists:"
    cat "$LOG_FILE"
else
    echo "✗ Log file not found!"
    exit 1
fi
echo ""

echo "7. Create a C# script using create_csharp_script tool..."
GODOT_WORKSPACE_ROOT="$WORKSPACE_ROOT" dotnet run --project "$SERVER_PROJECT" --configuration Release --no-build -- \
  --test create_csharp_script '{"path":"scripts/MainCharacter.cs","className":"MainCharacter","baseType":"CharacterBody2D","namespace":"MyGame","generateReady":true,"generateProcess":true}'
echo ""

echo "8. Read the generated script..."
GODOT_WORKSPACE_ROOT="$WORKSPACE_ROOT" dotnet run --project "$SERVER_PROJECT" --configuration Release --no-build -- \
  --test read_file '{"path":"scripts/MainCharacter.cs"}'
echo ""

echo "=== Smoke test completed successfully! ==="
