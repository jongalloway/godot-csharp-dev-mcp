using System.Text;
using GodotCSharpDevMcp.Core;
using GodotCSharpDevMcp.Core.Configuration;
using GodotCSharpDevMcp.Core.Models;
using GodotCSharpDevMcp.Core.Services;

namespace GodotCSharpDevMcp.Tests;

/// <summary>
/// Tests for CreateSceneAsync functionality.
/// </summary>
public class CreateSceneTests : IDisposable
{
    private readonly string _tempWorkspaceRoot;
    private readonly IFileSystemService _service;
    private readonly long _maxFileSize = ServerConfiguration.DefaultMaxFileSizeBytes;

    public CreateSceneTests()
    {
        // Create a temporary workspace for testing
        _tempWorkspaceRoot = Path.Combine(Path.GetTempPath(), $"godot-mcp-scene-test-{Guid.NewGuid():N}");
        Directory.CreateDirectory(_tempWorkspaceRoot);

        _service = new FileSystemService(_tempWorkspaceRoot, isReadOnly: false);
    }

    public void Dispose()
    {
        // Clean up the temporary workspace
        if (Directory.Exists(_tempWorkspaceRoot))
        {
            Directory.Delete(_tempWorkspaceRoot, recursive: true);
        }
    }

    [Fact]
    public async Task CreateSceneAsync_WithBasicScene_CreatesValidFile()
    {
        // Arrange
        var request = new CreateSceneRequest
        {
            Path = "test_scene.tscn",
            RootNodeName = "MainScene",
            RootNodeType = "Node2D"
        };

        // Act
        var result = await _service.CreateSceneAsync(request, _maxFileSize);

        // Assert
        Assert.True(result.Success);
        Assert.NotNull(result.Data);
        Assert.Equal(1, result.Data.NodeCount);

        var filePath = Path.Combine(_tempWorkspaceRoot, "test_scene.tscn");
        Assert.True(File.Exists(filePath));

        var content = await File.ReadAllTextAsync(filePath);
        Assert.Contains("[gd_scene load_steps=1 format=3]", content);
        Assert.Contains("[node name=\"MainScene\" type=\"Node2D\"]", content);
    }

    [Fact]
    public async Task CreateSceneAsync_WithChildNodes_CreatesCompleteScene()
    {
        // Arrange
        var request = new CreateSceneRequest
        {
            Path = "scenes/game.tscn",
            RootNodeName = "Game",
            RootNodeType = "Node2D",
            ChildNodes = new List<SceneNode>
            {
                new SceneNode { Name = "Player", Type = "CharacterBody2D", Parent = "." },
                new SceneNode { Name = "Enemy", Type = "CharacterBody2D", Parent = "." }
            }
        };

        // Act
        var result = await _service.CreateSceneAsync(request, _maxFileSize);

        // Assert
        Assert.True(result.Success);
        Assert.NotNull(result.Data);
        Assert.Equal(3, result.Data.NodeCount); // 1 root + 2 children

        var filePath = Path.Combine(_tempWorkspaceRoot, "scenes", "game.tscn");
        Assert.True(File.Exists(filePath));

        var content = await File.ReadAllTextAsync(filePath);
        Assert.Contains("[node name=\"Game\" type=\"Node2D\"]", content);
        Assert.Contains("[node name=\"Player\" type=\"CharacterBody2D\" parent=\".\"]", content);
        Assert.Contains("[node name=\"Enemy\" type=\"CharacterBody2D\" parent=\".\"]", content);
    }

    [Fact]
    public async Task CreateSceneAsync_WithProperties_IncludesProperties()
    {
        // Arrange
        var request = new CreateSceneRequest
        {
            Path = "scene_with_props.tscn",
            RootNodeName = "Root",
            RootNodeType = "Node2D",
            ChildNodes = new List<SceneNode>
            {
                new SceneNode
                {
                    Name = "Sprite",
                    Type = "Sprite2D",
                    Parent = ".",
                    Properties = new Dictionary<string, string>
                    {
                        { "position", "Vector2(100, 100)" },
                        { "scale", "Vector2(2, 2)" }
                    }
                }
            }
        };

        // Act
        var result = await _service.CreateSceneAsync(request, _maxFileSize);

        // Assert
        Assert.True(result.Success);

        var content = await File.ReadAllTextAsync(result.Data!.AbsolutePath);
        Assert.Contains("position = Vector2(100, 100)", content);
        Assert.Contains("scale = Vector2(2, 2)", content);
    }

    [Fact]
    public async Task CreateSceneAsync_CalledTwice_ProducesSameContent()
    {
        // Arrange
        var request = new CreateSceneRequest
        {
            Path = "deterministic.tscn",
            RootNodeName = "Root",
            RootNodeType = "Node2D",
            ChildNodes = new List<SceneNode>
            {
                new SceneNode { Name = "ChildB", Type = "Node2D", Parent = "." },
                new SceneNode { Name = "ChildA", Type = "Node2D", Parent = "." }
            }
        };

        // Act - create first time
        var result1 = await _service.CreateSceneAsync(request, _maxFileSize);
        var content1 = await File.ReadAllTextAsync(result1.Data!.AbsolutePath);

        // Delete the file
        File.Delete(result1.Data.AbsolutePath);

        // Act - create second time
        var result2 = await _service.CreateSceneAsync(request, _maxFileSize);
        var content2 = await File.ReadAllTextAsync(result2.Data!.AbsolutePath);

        // Assert - content should be identical
        Assert.Equal(content1, content2);
    }

    [Fact]
    public async Task CreateSceneAsync_OverwritesExistingFile()
    {
        // Arrange
        var scenePath = "overwrite_test.tscn";
        var filePath = Path.Combine(_tempWorkspaceRoot, scenePath);
        
        // Create initial file with different content
        await File.WriteAllTextAsync(filePath, "old content");

        var request = new CreateSceneRequest
        {
            Path = scenePath,
            RootNodeName = "NewRoot",
            RootNodeType = "Control"
        };

        // Act
        var result = await _service.CreateSceneAsync(request, _maxFileSize);

        // Assert
        Assert.True(result.Success);

        var content = await File.ReadAllTextAsync(filePath);
        Assert.Contains("[node name=\"NewRoot\" type=\"Control\"]", content);
        Assert.DoesNotContain("old content", content);
    }

    [Fact]
    public async Task CreateSceneAsync_WithInvalidExtension_ReturnsError()
    {
        // Arrange
        var request = new CreateSceneRequest
        {
            Path = "invalid.txt",
            RootNodeName = "Root",
            RootNodeType = "Node2D"
        };

        // Act
        var result = await _service.CreateSceneAsync(request, _maxFileSize);

        // Assert
        Assert.False(result.Success);
        Assert.Equal(ToolErrorCode.InvalidInput, result.Error!.Code);
        Assert.Contains(".tscn", result.Error.Message);
    }

    [Fact]
    public async Task CreateSceneAsync_WithInvalidNodeName_ReturnsError()
    {
        // Arrange
        var request = new CreateSceneRequest
        {
            Path = "test.tscn",
            RootNodeName = "Invalid@Name",
            RootNodeType = "Node2D"
        };

        // Act
        var result = await _service.CreateSceneAsync(request, _maxFileSize);

        // Assert
        Assert.False(result.Success);
        Assert.Equal(ToolErrorCode.InvalidInput, result.Error!.Code);
        Assert.Contains("Invalid root node name", result.Error.Message);
    }

    [Fact]
    public async Task CreateSceneAsync_WithInvalidNodeType_ReturnsError()
    {
        // Arrange
        var request = new CreateSceneRequest
        {
            Path = "test.tscn",
            RootNodeName = "Root",
            RootNodeType = "123Invalid"
        };

        // Act
        var result = await _service.CreateSceneAsync(request, _maxFileSize);

        // Assert
        Assert.False(result.Success);
        Assert.Equal(ToolErrorCode.InvalidInput, result.Error!.Code);
        Assert.Contains("Invalid root node type", result.Error.Message);
    }

    [Fact]
    public async Task CreateSceneAsync_WithInvalidChildNodeName_ReturnsError()
    {
        // Arrange
        var request = new CreateSceneRequest
        {
            Path = "test.tscn",
            RootNodeName = "Root",
            RootNodeType = "Node2D",
            ChildNodes = new List<SceneNode>
            {
                new SceneNode { Name = "Invalid:Child", Type = "Node2D", Parent = "." }
            }
        };

        // Act
        var result = await _service.CreateSceneAsync(request, _maxFileSize);

        // Assert
        Assert.False(result.Success);
        Assert.Equal(ToolErrorCode.InvalidInput, result.Error!.Code);
        Assert.Contains("Invalid child node name", result.Error.Message);
    }

    [Fact]
    public async Task CreateSceneAsync_WithInvalidChildNodeType_ReturnsError()
    {
        // Arrange
        var request = new CreateSceneRequest
        {
            Path = "test.tscn",
            RootNodeName = "Root",
            RootNodeType = "Node2D",
            ChildNodes = new List<SceneNode>
            {
                new SceneNode { Name = "ValidChild", Type = "123Invalid", Parent = "." }
            }
        };

        // Act
        var result = await _service.CreateSceneAsync(request, _maxFileSize);

        // Assert
        Assert.False(result.Success);
        Assert.Equal(ToolErrorCode.InvalidInput, result.Error!.Code);
        Assert.Contains("Invalid child node type", result.Error.Message);
    }

    [Fact]
    public async Task CreateSceneAsync_InReadOnlyMode_ReturnsError()
    {
        // Arrange
        var readOnlyService = new FileSystemService(_tempWorkspaceRoot, isReadOnly: true);
        var request = new CreateSceneRequest
        {
            Path = "test.tscn",
            RootNodeName = "Root",
            RootNodeType = "Node2D"
        };

        // Act
        var result = await readOnlyService.CreateSceneAsync(request, _maxFileSize);

        // Assert
        Assert.False(result.Success);
        Assert.Equal(ToolErrorCode.ReadOnlyMode, result.Error!.Code);
    }

    [Fact]
    public async Task CreateSceneAsync_WithPathOutsideWorkspace_ReturnsError()
    {
        // Arrange
        var request = new CreateSceneRequest
        {
            Path = "../outside/test.tscn",
            RootNodeName = "Root",
            RootNodeType = "Node2D"
        };

        // Act
        var result = await _service.CreateSceneAsync(request, _maxFileSize);

        // Assert
        Assert.False(result.Success);
        Assert.Equal(ToolErrorCode.PathOutsideWorkspace, result.Error!.Code);
    }

    [Fact]
    public async Task CreateSceneAsync_ReturnsCorrectMetadata()
    {
        // Arrange
        var request = new CreateSceneRequest
        {
            Path = "metadata_test.tscn",
            RootNodeName = "Root",
            RootNodeType = "Node3D",
            ChildNodes = new List<SceneNode>
            {
                new SceneNode { Name = "Child1", Type = "Node3D", Parent = "." },
                new SceneNode { Name = "Child2", Type = "Node3D", Parent = "." }
            }
        };

        // Act
        var result = await _service.CreateSceneAsync(request, _maxFileSize);

        // Assert
        Assert.True(result.Success);
        Assert.NotNull(result.Data);
        Assert.Equal(3, result.Data.NodeCount);
        Assert.True(result.Data.BytesWritten > 0);
        Assert.EndsWith("metadata_test.tscn", result.Data.RelativePath);
        Assert.True(File.Exists(result.Data.AbsolutePath));
    }

    [Fact]
    public async Task CreateSceneAsync_CreatesParentDirectories()
    {
        // Arrange
        var request = new CreateSceneRequest
        {
            Path = "deep/nested/path/scene.tscn",
            RootNodeName = "Root",
            RootNodeType = "Node2D"
        };

        // Act
        var result = await _service.CreateSceneAsync(request, _maxFileSize);

        // Assert
        Assert.True(result.Success);
        var filePath = Path.Combine(_tempWorkspaceRoot, "deep", "nested", "path", "scene.tscn");
        Assert.True(File.Exists(filePath));
    }

    [Fact]
    public async Task CreateSceneAsync_WithVeryLargeScene_ReturnsError()
    {
        // Arrange - create a scene with many nodes to exceed size limit
        var childNodes = new List<SceneNode>();
        for (int i = 0; i < 1000; i++)
        {
            childNodes.Add(new SceneNode
            {
                Name = $"VeryLongNodeNameToIncreaseSize{i}",
                Type = "Node2D",
                Parent = ".",
                Properties = new Dictionary<string, string>
                {
                    { "position", $"Vector2({i}, {i})" },
                    { "rotation", $"{i}.0" },
                    { "scale", $"Vector2({i}, {i})" },
                    { "modulate", $"Color({i}, {i}, {i}, 1.0)" },
                    { "z_index", $"{i}" }
                }
            });
        }

        var request = new CreateSceneRequest
        {
            Path = "huge.tscn",
            RootNodeName = "Root",
            RootNodeType = "Node2D",
            ChildNodes = childNodes
        };

        // Use a very small max file size to trigger the error
        var smallMaxSize = 1024L; // 1KB

        // Act
        var result = await _service.CreateSceneAsync(request, smallMaxSize);

        // Assert - should fail due to size limit
        Assert.False(result.Success);
        Assert.Equal(ToolErrorCode.InvalidInput, result.Error!.Code);
        Assert.Contains("exceeds maximum allowed size", result.Error.Message);
    }
}
