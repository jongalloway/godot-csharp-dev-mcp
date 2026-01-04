using GodotCSharpDevMcp.Core.Models;
using GodotCSharpDevMcp.Core.Services;

namespace GodotCSharpDevMcp.Tests;

/// <summary>
/// Tests for GodotSceneWriter to verify deterministic .tscn generation.
/// </summary>
public class GodotSceneWriterTests
{
    [Fact]
    public void GenerateScene_WithRootNodeOnly_GeneratesValidScene()
    {
        // Arrange
        var writer = new GodotSceneWriter();

        // Act
        var result = writer.GenerateScene("MainScene", "Node2D");

        // Assert
        Assert.Contains("[gd_scene load_steps=1 format=3]", result);
        Assert.Contains("[node name=\"MainScene\" type=\"Node2D\"]", result);
    }

    [Fact]
    public void GenerateScene_WithChildNodes_GeneratesValidScene()
    {
        // Arrange
        var writer = new GodotSceneWriter();
        var childNodes = new List<SceneNode>
        {
            new SceneNode { Name = "Player", Type = "CharacterBody2D", Parent = "." },
            new SceneNode { Name = "Sprite", Type = "Sprite2D", Parent = "Player" }
        };

        // Act
        var result = writer.GenerateScene("Game", "Node2D", childNodes);

        // Assert
        Assert.Contains("[gd_scene load_steps=1 format=3]", result);
        Assert.Contains("[node name=\"Game\" type=\"Node2D\"]", result);
        Assert.Contains("[node name=\"Player\" type=\"CharacterBody2D\" parent=\".\"]", result);
        Assert.Contains("[node name=\"Sprite\" type=\"Sprite2D\" parent=\"Player\"]", result);
    }

    [Fact]
    public void GenerateScene_WithProperties_IncludesProperties()
    {
        // Arrange
        var writer = new GodotSceneWriter();
        var childNodes = new List<SceneNode>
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
        };

        // Act
        var result = writer.GenerateScene("Root", "Node2D", childNodes);

        // Assert
        Assert.Contains("position = Vector2(100, 100)", result);
        Assert.Contains("scale = Vector2(2, 2)", result);
    }

    [Fact]
    public void GenerateScene_WithMultipleNodes_SortsByName()
    {
        // Arrange
        var writer = new GodotSceneWriter();
        var childNodes = new List<SceneNode>
        {
            new SceneNode { Name = "Zebra", Type = "Node2D", Parent = "." },
            new SceneNode { Name = "Alpha", Type = "Node2D", Parent = "." },
            new SceneNode { Name = "Middle", Type = "Node2D", Parent = "." }
        };

        // Act
        var result = writer.GenerateScene("Root", "Node2D", childNodes);

        // Assert - nodes should appear in alphabetical order
        var alphaIndex = result.IndexOf("[node name=\"Alpha\"");
        var middleIndex = result.IndexOf("[node name=\"Middle\"");
        var zebraIndex = result.IndexOf("[node name=\"Zebra\"");

        Assert.True(alphaIndex < middleIndex);
        Assert.True(middleIndex < zebraIndex);
    }

    [Fact]
    public void GenerateScene_SameInputTwice_ProducesSameOutput()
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
            new SceneNode { Name = "Sprite", Type = "Sprite2D", Parent = "Player" }
        };

        // Act
        var result1 = writer.GenerateScene("Game", "Node2D", childNodes);
        var result2 = writer.GenerateScene("Game", "Node2D", childNodes);

        // Assert - output should be identical (deterministic)
        Assert.Equal(result1, result2);
    }

    [Fact]
    public void GenerateScene_WithPropertiesSortedDifferently_ProducesSameOutput()
    {
        // Arrange
        var writer = new GodotSceneWriter();
        
        // Create two dictionaries with same properties but different insertion order
        var props1 = new Dictionary<string, string>
        {
            { "z_value", "10" },
            { "position", "Vector2(100, 100)" },
            { "alpha", "0.5" }
        };

        var props2 = new Dictionary<string, string>
        {
            { "alpha", "0.5" },
            { "z_value", "10" },
            { "position", "Vector2(100, 100)" }
        };

        var nodes1 = new List<SceneNode>
        {
            new SceneNode { Name = "Node1", Type = "Node2D", Parent = ".", Properties = props1 }
        };

        var nodes2 = new List<SceneNode>
        {
            new SceneNode { Name = "Node1", Type = "Node2D", Parent = ".", Properties = props2 }
        };

        // Act
        var result1 = writer.GenerateScene("Root", "Node2D", nodes1);
        var result2 = writer.GenerateScene("Root", "Node2D", nodes2);

        // Assert - properties should be in the same (sorted) order regardless of input order
        Assert.Equal(result1, result2);
        
        // Verify properties are sorted alphabetically
        var alphaIndex = result1.IndexOf("alpha =");
        var positionIndex = result1.IndexOf("position =");
        var zIndex = result1.IndexOf("z_value =");
        
        Assert.True(alphaIndex < positionIndex);
        Assert.True(positionIndex < zIndex);
    }

    [Fact]
    public void GenerateScene_WithSpecialCharactersInName_EscapesProperly()
    {
        // Arrange
        var writer = new GodotSceneWriter();
        var childNodes = new List<SceneNode>
        {
            new SceneNode { Name = "Node\\With\"Quotes", Type = "Node2D", Parent = "." }
        };

        // Act
        var result = writer.GenerateScene("Root", "Node2D", childNodes);

        // Assert
        Assert.Contains("Node\\\\With\\\"Quotes", result);
    }

    [Theory]
    [InlineData("ValidName")]
    [InlineData("Valid_Name")]
    [InlineData("Valid123")]
    [InlineData("_ValidName")]
    public void IsValidNodeName_WithValidName_ReturnsTrue(string name)
    {
        // Act & Assert
        Assert.True(GodotSceneWriter.IsValidNodeName(name));
    }

    [Theory]
    [InlineData("Invalid@Name")]
    [InlineData("Invalid:Name")]
    [InlineData("Invalid/Name")]
    [InlineData("Invalid\"Name")]
    [InlineData("Invalid\nName")]
    [InlineData("")]
    [InlineData("   ")]
    public void IsValidNodeName_WithInvalidName_ReturnsFalse(string name)
    {
        // Act & Assert
        Assert.False(GodotSceneWriter.IsValidNodeName(name));
    }

    [Theory]
    [InlineData("Node2D")]
    [InlineData("CharacterBody2D")]
    [InlineData("Control")]
    [InlineData("Sprite2D")]
    [InlineData("Custom_Node_Type")]
    [InlineData("_PrivateType")]
    public void IsValidNodeType_WithValidType_ReturnsTrue(string type)
    {
        // Act & Assert
        Assert.True(GodotSceneWriter.IsValidNodeType(type));
    }

    [Theory]
    [InlineData("123Invalid")]
    [InlineData("Invalid-Type")]
    [InlineData("Invalid Type")]
    [InlineData("")]
    [InlineData("   ")]
    public void IsValidNodeType_WithInvalidType_ReturnsFalse(string type)
    {
        // Act & Assert
        Assert.False(GodotSceneWriter.IsValidNodeType(type));
    }

    [Fact]
    public void GenerateScene_WithNullRootName_ThrowsArgumentException()
    {
        // Arrange
        var writer = new GodotSceneWriter();

        // Act & Assert
        Assert.Throws<ArgumentNullException>(() => writer.GenerateScene(null!, "Node2D"));
    }

    [Fact]
    public void GenerateScene_WithNullRootType_ThrowsArgumentException()
    {
        // Arrange
        var writer = new GodotSceneWriter();

        // Act & Assert
        Assert.Throws<ArgumentNullException>(() => writer.GenerateScene("Root", null!));
    }
}
