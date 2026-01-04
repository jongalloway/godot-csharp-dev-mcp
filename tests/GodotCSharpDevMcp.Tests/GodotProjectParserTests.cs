using GodotCSharpDevMcp.Core.Parsers;

namespace GodotCSharpDevMcp.Tests;

/// <summary>
/// Tests for GodotProjectParser.
/// </summary>
public class GodotProjectParserTests
{
    private readonly GodotProjectParser _parser = new();

    [Fact]
    public void Parse_WithSampleProject_ExtractsAllFields()
    {
        // Arrange
        var content = File.ReadAllText("Fixtures/sample_project.godot");

        // Act
        var result = _parser.Parse(content);

        // Assert
        Assert.NotNull(result);
        Assert.Equal("My Godot Game", result.ProjectName);
        Assert.Equal("res://Scenes/Main.tscn", result.MainScene);
        Assert.NotNull(result.Features);
        Assert.Equal(3, result.Features.Count);
        Assert.Contains("4.4", result.Features);
        Assert.Contains("C#", result.Features);
        Assert.Contains("Forward+", result.Features);
    }

    [Fact]
    public void Parse_WithMinimalProject_ExtractsProjectName()
    {
        // Arrange
        var content = File.ReadAllText("Fixtures/minimal_project.godot");

        // Act
        var result = _parser.Parse(content);

        // Assert
        Assert.NotNull(result);
        Assert.Equal("Minimal Game", result.ProjectName);
        Assert.Null(result.MainScene);
        Assert.NotNull(result.Features);
        Assert.Empty(result.Features);
    }

    [Fact]
    public void Parse_WithEmptyContent_ReturnsEmptyInfo()
    {
        // Act
        var result = _parser.Parse("");

        // Assert
        Assert.NotNull(result);
        Assert.Null(result.ProjectName);
        Assert.Null(result.MainScene);
        Assert.NotNull(result.Features);
        Assert.Empty(result.Features);
    }

    [Fact]
    public void Parse_WithNullContent_ReturnsEmptyInfo()
    {
        // Act
        var result = _parser.Parse(null!);

        // Assert
        Assert.NotNull(result);
        Assert.Null(result.ProjectName);
        Assert.Null(result.MainScene);
        Assert.NotNull(result.Features);
        Assert.Empty(result.Features);
    }

    [Fact]
    public void Parse_WithMalformedContent_DoesNotCrash()
    {
        // Arrange
        var content = "this is not a valid project.godot file";

        // Act
        var result = _parser.Parse(content);

        // Assert
        Assert.NotNull(result);
        // Should return empty info gracefully
    }

    [Fact]
    public void Parse_WithMissingOptionalFields_HandlesGracefully()
    {
        // Arrange
        var content = @"
config_version=5

[application]

config/name=""Test Game""
";

        // Act
        var result = _parser.Parse(content);

        // Assert
        Assert.NotNull(result);
        Assert.Equal("Test Game", result.ProjectName);
        Assert.Null(result.MainScene);
        Assert.Empty(result.Features);
    }
}
