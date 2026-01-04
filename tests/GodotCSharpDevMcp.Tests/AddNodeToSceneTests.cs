using GodotCSharpDevMcp.Core;
using GodotCSharpDevMcp.Core.Models;
using GodotCSharpDevMcp.Core.Services;

namespace GodotCSharpDevMcp.Tests;

/// <summary>
/// Tests for AddNodeToScene functionality.
/// </summary>
public class AddNodeToSceneTests : IDisposable
{
    private readonly string _testWorkspaceRoot;

    public AddNodeToSceneTests()
    {
        // Create a temporary test workspace
        _testWorkspaceRoot = Path.Combine(Path.GetTempPath(), "godot-mcp-test-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_testWorkspaceRoot);
    }

    public void Dispose()
    {
        // Clean up test workspace
        if (Directory.Exists(_testWorkspaceRoot))
        {
            Directory.Delete(_testWorkspaceRoot, recursive: true);
        }
    }

    [Fact]
    public async Task AddNodeToScene_SimpleNode_AddsSuccessfully()
    {
        // Arrange
        var service = new FileSystemService(_testWorkspaceRoot);
        var scenePath = "test.tscn";
        var absolutePath = Path.Combine(_testWorkspaceRoot, scenePath);

        var initialContent = @"[gd_scene format=3]

[node name=""Root"" type=""Node2D""]
";
        File.WriteAllText(absolutePath, initialContent);

        var request = new AddNodeToSceneRequest
        {
            ScenePath = scenePath,
            ParentNodePath = ".",
            NodeName = "Player",
            NodeType = "CharacterBody2D"
        };

        // Act
        var result = await service.AddNodeToSceneAsync(request, 10 * 1024 * 1024);

        // Assert
        Assert.True(result.Success);
        Assert.NotNull(result.Data);
        Assert.Equal("Player", result.Data.NodeName);
        Assert.Equal("Player", result.Data.NodeFullPath);

        // Verify the file was modified
        var modifiedContent = File.ReadAllText(absolutePath);
        Assert.Contains("[node name=\"Player\" type=\"CharacterBody2D\" parent=\".\"]", modifiedContent);
    }

    [Fact]
    public async Task AddNodeToScene_WithProperties_AddsPropertiesInSortedOrder()
    {
        // Arrange
        var service = new FileSystemService(_testWorkspaceRoot);
        var scenePath = "test.tscn";
        var absolutePath = Path.Combine(_testWorkspaceRoot, scenePath);

        var initialContent = @"[gd_scene format=3]

[node name=""Root"" type=""Node2D""]
";
        File.WriteAllText(absolutePath, initialContent);

        var request = new AddNodeToSceneRequest
        {
            ScenePath = scenePath,
            ParentNodePath = ".",
            NodeName = "Player",
            NodeType = "CharacterBody2D",
            Properties = new Dictionary<string, string>
            {
                { "position", "Vector2(100, 200)" },
                { "scale", "Vector2(1.5, 1.5)" },
                { "rotation", "0.5" }
            }
        };

        // Act
        var result = await service.AddNodeToSceneAsync(request, 10 * 1024 * 1024);

        // Assert
        Assert.True(result.Success);

        // Verify properties are in sorted order
        var modifiedContent = File.ReadAllText(absolutePath);
        var positionIndex = modifiedContent.IndexOf("position =");
        var rotationIndex = modifiedContent.IndexOf("rotation =");
        var scaleIndex = modifiedContent.IndexOf("scale =");

        Assert.True(positionIndex > 0);
        Assert.True(rotationIndex > 0);
        Assert.True(scaleIndex > 0);
        Assert.True(positionIndex < rotationIndex);
        Assert.True(rotationIndex < scaleIndex);
    }

    [Fact]
    public async Task AddNodeToScene_NestedNode_AddsUnderParent()
    {
        // Arrange
        var service = new FileSystemService(_testWorkspaceRoot);
        var scenePath = "test.tscn";
        var absolutePath = Path.Combine(_testWorkspaceRoot, scenePath);

        var initialContent = @"[gd_scene format=3]

[node name=""Root"" type=""Node2D""]

[node name=""Player"" type=""CharacterBody2D"" parent="".""]
";
        File.WriteAllText(absolutePath, initialContent);

        var request = new AddNodeToSceneRequest
        {
            ScenePath = scenePath,
            ParentNodePath = "Player",
            NodeName = "Sprite",
            NodeType = "Sprite2D"
        };

        // Act
        var result = await service.AddNodeToSceneAsync(request, 10 * 1024 * 1024);

        // Assert
        Assert.True(result.Success);
        Assert.NotNull(result.Data);
        Assert.Equal("Sprite", result.Data.NodeName);
        Assert.Equal("Player/Sprite", result.Data.NodeFullPath);

        var modifiedContent = File.ReadAllText(absolutePath);
        Assert.Contains("[node name=\"Sprite\" type=\"Sprite2D\" parent=\"Player\"]", modifiedContent);
    }

    [Fact]
    public async Task AddNodeToScene_ParentNotFound_ReturnsError()
    {
        // Arrange
        var service = new FileSystemService(_testWorkspaceRoot);
        var scenePath = "test.tscn";
        var absolutePath = Path.Combine(_testWorkspaceRoot, scenePath);

        var initialContent = @"[gd_scene format=3]

[node name=""Root"" type=""Node2D""]
";
        File.WriteAllText(absolutePath, initialContent);

        var request = new AddNodeToSceneRequest
        {
            ScenePath = scenePath,
            ParentNodePath = "NonExistent",
            NodeName = "Sprite",
            NodeType = "Sprite2D"
        };

        // Act
        var result = await service.AddNodeToSceneAsync(request, 10 * 1024 * 1024);

        // Assert
        Assert.False(result.Success);
        Assert.NotNull(result.Error);
        Assert.Equal(ToolErrorCode.InvalidInput, result.Error.Code);
        Assert.Contains("not found", result.Error.Message);
    }

    [Fact]
    public async Task AddNodeToScene_DuplicateNode_ReturnsError()
    {
        // Arrange
        var service = new FileSystemService(_testWorkspaceRoot);
        var scenePath = "test.tscn";
        var absolutePath = Path.Combine(_testWorkspaceRoot, scenePath);

        var initialContent = @"[gd_scene format=3]

[node name=""Root"" type=""Node2D""]

[node name=""Player"" type=""CharacterBody2D"" parent="".""]
";
        File.WriteAllText(absolutePath, initialContent);

        var request = new AddNodeToSceneRequest
        {
            ScenePath = scenePath,
            ParentNodePath = ".",
            NodeName = "Player",
            NodeType = "CharacterBody2D"
        };

        // Act
        var result = await service.AddNodeToSceneAsync(request, 10 * 1024 * 1024);

        // Assert
        Assert.False(result.Success);
        Assert.NotNull(result.Error);
        Assert.Equal(ToolErrorCode.InvalidInput, result.Error.Code);
        Assert.Contains("already exists", result.Error.Message);
    }

    [Fact]
    public async Task AddNodeToScene_ReadOnlyMode_ReturnsError()
    {
        // Arrange
        var service = new FileSystemService(_testWorkspaceRoot, isReadOnly: true);
        var scenePath = "test.tscn";
        var absolutePath = Path.Combine(_testWorkspaceRoot, scenePath);

        var initialContent = @"[gd_scene format=3]

[node name=""Root"" type=""Node2D""]
";
        File.WriteAllText(absolutePath, initialContent);

        var request = new AddNodeToSceneRequest
        {
            ScenePath = scenePath,
            ParentNodePath = ".",
            NodeName = "Player",
            NodeType = "CharacterBody2D"
        };

        // Act
        var result = await service.AddNodeToSceneAsync(request, 10 * 1024 * 1024);

        // Assert
        Assert.False(result.Success);
        Assert.NotNull(result.Error);
        Assert.Equal(ToolErrorCode.ReadOnlyMode, result.Error.Code);
    }

    [Fact]
    public async Task AddNodeToScene_FileNotFound_ReturnsError()
    {
        // Arrange
        var service = new FileSystemService(_testWorkspaceRoot);

        var request = new AddNodeToSceneRequest
        {
            ScenePath = "nonexistent.tscn",
            ParentNodePath = ".",
            NodeName = "Player",
            NodeType = "CharacterBody2D"
        };

        // Act
        var result = await service.AddNodeToSceneAsync(request, 10 * 1024 * 1024);

        // Assert
        Assert.False(result.Success);
        Assert.NotNull(result.Error);
        Assert.Equal(ToolErrorCode.NotFound, result.Error.Code);
    }

    [Fact]
    public async Task AddNodeToScene_NonTscnFile_ReturnsError()
    {
        // Arrange
        var service = new FileSystemService(_testWorkspaceRoot);
        var scenePath = "test.txt";
        var absolutePath = Path.Combine(_testWorkspaceRoot, scenePath);
        File.WriteAllText(absolutePath, "not a scene");

        var request = new AddNodeToSceneRequest
        {
            ScenePath = scenePath,
            ParentNodePath = ".",
            NodeName = "Player",
            NodeType = "CharacterBody2D"
        };

        // Act
        var result = await service.AddNodeToSceneAsync(request, 10 * 1024 * 1024);

        // Assert
        Assert.False(result.Success);
        Assert.NotNull(result.Error);
        Assert.Equal(ToolErrorCode.InvalidInput, result.Error.Code);
        Assert.Contains(".tscn", result.Error.Message);
    }

    [Fact]
    public async Task AddNodeToScene_PathOutsideWorkspace_ReturnsError()
    {
        // Arrange
        var service = new FileSystemService(_testWorkspaceRoot);

        var request = new AddNodeToSceneRequest
        {
            ScenePath = "../outside.tscn",
            ParentNodePath = ".",
            NodeName = "Player",
            NodeType = "CharacterBody2D"
        };

        // Act
        var result = await service.AddNodeToSceneAsync(request, 10 * 1024 * 1024);

        // Assert
        Assert.False(result.Success);
        Assert.NotNull(result.Error);
        Assert.Equal(ToolErrorCode.PathOutsideWorkspace, result.Error.Code);
    }

    [Fact]
    public async Task AddNodeToScene_DeterministicOutput_ProducesSameResult()
    {
        // Arrange
        var service1 = new FileSystemService(_testWorkspaceRoot);
        var scenePath = "test.tscn";
        var absolutePath = Path.Combine(_testWorkspaceRoot, scenePath);

        var initialContent = @"[gd_scene format=3]

[node name=""Root"" type=""Node2D""]
";
        File.WriteAllText(absolutePath, initialContent);

        var request = new AddNodeToSceneRequest
        {
            ScenePath = scenePath,
            ParentNodePath = ".",
            NodeName = "Player",
            NodeType = "CharacterBody2D",
            Properties = new Dictionary<string, string>
            {
                { "position", "Vector2(100, 200)" },
                { "scale", "Vector2(1.5, 1.5)" }
            }
        };

        // Act - First run
        var result1 = await service1.AddNodeToSceneAsync(request, 10 * 1024 * 1024);
        var content1 = File.ReadAllText(absolutePath);

        // Reset file
        File.WriteAllText(absolutePath, initialContent);

        // Act - Second run
        var service2 = new FileSystemService(_testWorkspaceRoot);
        var result2 = await service2.AddNodeToSceneAsync(request, 10 * 1024 * 1024);
        var content2 = File.ReadAllText(absolutePath);

        // Assert
        Assert.True(result1.Success);
        Assert.True(result2.Success);
        Assert.Equal(content1, content2); // Deterministic output
    }
}
