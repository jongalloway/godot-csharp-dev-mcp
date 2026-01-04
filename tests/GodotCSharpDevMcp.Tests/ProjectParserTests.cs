using GodotCSharpDevMcp.Core.Parsers;

namespace GodotCSharpDevMcp.Tests;

/// <summary>
/// Tests for ProjectParser (orchestrator).
/// </summary>
public class ProjectParserTests
{
    private readonly ProjectParser _parser = new();

    [Fact]
    public void Parse_WithBothFiles_ReturnsCombinedModel()
    {
        // Arrange
        var godotContent = File.ReadAllText("Fixtures/sample_project.godot");
        var csprojContent = File.ReadAllText("Fixtures/sample_game.csproj");

        // Act
        var result = _parser.Parse(godotContent, csprojContent);

        // Assert
        Assert.NotNull(result);
        Assert.NotNull(result.GodotProject);
        Assert.NotNull(result.CSharpProject);
        Assert.Equal("My Godot Game", result.GodotProject.ProjectName);
        Assert.Equal("MyGodotGame", result.CSharpProject.AssemblyName);
    }

    [Fact]
    public void Parse_WithOnlyGodotFile_ReturnsGodotInfoOnly()
    {
        // Arrange
        var godotContent = File.ReadAllText("Fixtures/sample_project.godot");

        // Act
        var result = _parser.Parse(godotContent, null);

        // Assert
        Assert.NotNull(result);
        Assert.NotNull(result.GodotProject);
        Assert.Null(result.CSharpProject);
        Assert.Equal("My Godot Game", result.GodotProject.ProjectName);
    }

    [Fact]
    public void Parse_WithOnlyCsprojFile_ReturnsCSharpInfoOnly()
    {
        // Arrange
        var csprojContent = File.ReadAllText("Fixtures/sample_game.csproj");

        // Act
        var result = _parser.Parse(null, csprojContent);

        // Assert
        Assert.NotNull(result);
        Assert.Null(result.GodotProject);
        Assert.NotNull(result.CSharpProject);
        Assert.Equal("MyGodotGame", result.CSharpProject.AssemblyName);
    }

    [Fact]
    public void Parse_WithNoFiles_ReturnsEmptyModel()
    {
        // Act
        var result = _parser.Parse(null, null);

        // Assert
        Assert.NotNull(result);
        Assert.Null(result.GodotProject);
        Assert.Null(result.CSharpProject);
    }

    [Fact]
    public void Parse_WithEmptyStrings_ReturnsEmptyModel()
    {
        // Act
        var result = _parser.Parse("", "");

        // Assert
        Assert.NotNull(result);
        Assert.Null(result.GodotProject);
        Assert.Null(result.CSharpProject);
    }

    [Fact]
    public void Parse_WithWhitespaceStrings_ReturnsEmptyModel()
    {
        // Act
        var result = _parser.Parse("   ", "  \n  ");

        // Assert
        Assert.NotNull(result);
        Assert.Null(result.GodotProject);
        Assert.Null(result.CSharpProject);
    }
}
