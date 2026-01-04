using GodotCSharpDevMcp.Core.Models;
using GodotCSharpDevMcp.Core.Services;

namespace GodotCSharpDevMcp.Tests;

/// <summary>
/// Golden file tests for .tscn format validation.
/// </summary>
public class CreateSceneGoldenTests
{
    [Fact]
    public void GenerateScene_MatchesGoldenFile()
    {
        // Arrange
        var writer = new GodotSceneWriter();
        var childNodes = new List<SceneNode>
        {
            new SceneNode
            {
                Name = "Player",
                Type = "CharacterBody2D",
                Parent = ".",
                Properties = new Dictionary<string, string>
                {
                    { "position", "Vector2(100, 100)" },
                    { "speed", "200.0" }
                }
            },
            new SceneNode
            {
                Name = "Enemy",
                Type = "CharacterBody2D",
                Parent = ".",
                Properties = new Dictionary<string, string>
                {
                    { "position", "Vector2(200, 150)" }
                }
            }
        };

        // Act
        var result = writer.GenerateScene("MainScene", "Node2D", childNodes);

        // Assert
        var goldenFilePath = Path.Combine(
            AppContext.BaseDirectory,
            "..", "..", "..", "GoldenFiles", "expected_scene.tscn");
        
        var expectedContent = File.ReadAllText(goldenFilePath);
        
        Assert.Equal(expectedContent, result);
    }

    [Fact]
    public void GenerateScene_MinimalScene_HasCorrectFormat()
    {
        // Arrange
        var writer = new GodotSceneWriter();

        // Act
        var result = writer.GenerateScene("Root", "Node");

        // Assert
        var lines = result.Split(Environment.NewLine, StringSplitOptions.None);
        
        // Check header
        Assert.Equal("[gd_scene load_steps=1 format=3]", lines[0]);
        Assert.Equal("", lines[1]); // Empty line
        Assert.Equal("[node name=\"Root\" type=\"Node\"]", lines[2]);
    }

    [Fact]
    public void GenerateScene_WithMultipleChildren_MaintainsFormat()
    {
        // Arrange
        var writer = new GodotSceneWriter();
        var childNodes = new List<SceneNode>
        {
            new SceneNode { Name = "Child1", Type = "Node2D", Parent = "." },
            new SceneNode { Name = "Child2", Type = "Control", Parent = "." }
        };

        // Act
        var result = writer.GenerateScene("Root", "Node", childNodes);

        // Assert
        var lines = result.Split(Environment.NewLine, StringSplitOptions.None);
        
        // Verify structure
        Assert.Equal("[gd_scene load_steps=1 format=3]", lines[0]);
        Assert.Equal("", lines[1]);
        Assert.Equal("[node name=\"Root\" type=\"Node\"]", lines[2]);
        Assert.Equal("", lines[3]);
        
        // Children should be sorted alphabetically
        Assert.Contains("[node name=\"Child1\" type=\"Node2D\" parent=\".\"]", lines[4]);
        Assert.Equal("", lines[5]);
        Assert.Contains("[node name=\"Child2\" type=\"Control\" parent=\".\"]", lines[6]);
    }
}
