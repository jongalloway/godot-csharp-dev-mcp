using GodotCSharpDevMcp.Core.Parsers;

namespace GodotCSharpDevMcp.Tests;

/// <summary>
/// Tests for CSharpProjectParser.
/// </summary>
public class CSharpProjectParserTests
{
    private readonly CSharpProjectParser _parser = new();

    [Fact]
    public void Parse_WithSampleProject_ExtractsAllFields()
    {
        // Arrange
        var content = File.ReadAllText("Fixtures/sample_game.csproj");

        // Act
        var result = _parser.Parse(content);

        // Assert
        Assert.NotNull(result);
        Assert.NotNull(result.TargetFrameworks);
        Assert.Single(result.TargetFrameworks);
        Assert.Contains("net8.0", result.TargetFrameworks);
        Assert.Equal("MyGodotGame", result.AssemblyName);
        Assert.Equal("MyGodotGame", result.RootNamespace);
        Assert.Equal("enable", result.Nullable);
        Assert.Equal("12.0", result.LangVersion);
    }

    [Fact]
    public void Parse_WithMinimalProject_ExtractsTargetFramework()
    {
        // Arrange
        var content = File.ReadAllText("Fixtures/minimal_project.csproj");

        // Act
        var result = _parser.Parse(content);

        // Assert
        Assert.NotNull(result);
        Assert.NotNull(result.TargetFrameworks);
        Assert.Single(result.TargetFrameworks);
        Assert.Contains("net9.0", result.TargetFrameworks);
        Assert.Null(result.AssemblyName);
        Assert.Null(result.RootNamespace);
        Assert.Null(result.Nullable);
        Assert.Null(result.LangVersion);
    }

    [Fact]
    public void Parse_WithMultiTargetProject_ExtractsAllFrameworks()
    {
        // Arrange
        var content = File.ReadAllText("Fixtures/multitarget_project.csproj");

        // Act
        var result = _parser.Parse(content);

        // Assert
        Assert.NotNull(result);
        Assert.NotNull(result.TargetFrameworks);
        Assert.Equal(2, result.TargetFrameworks.Count);
        Assert.Contains("net8.0", result.TargetFrameworks);
        Assert.Contains("net9.0", result.TargetFrameworks);
        Assert.Equal("MultiTargetLib", result.AssemblyName);
        Assert.Equal("disable", result.Nullable);
        Assert.Null(result.RootNamespace);
        Assert.Null(result.LangVersion);
    }

    [Fact]
    public void Parse_WithEmptyContent_ReturnsEmptyInfo()
    {
        // Act
        var result = _parser.Parse("");

        // Assert
        Assert.NotNull(result);
        Assert.NotNull(result.TargetFrameworks);
        Assert.Empty(result.TargetFrameworks);
        Assert.Null(result.AssemblyName);
        Assert.Null(result.RootNamespace);
        Assert.Null(result.Nullable);
        Assert.Null(result.LangVersion);
    }

    [Fact]
    public void Parse_WithNullContent_ReturnsEmptyInfo()
    {
        // Act
        var result = _parser.Parse(null!);

        // Assert
        Assert.NotNull(result);
        Assert.NotNull(result.TargetFrameworks);
        Assert.Empty(result.TargetFrameworks);
    }

    [Fact]
    public void Parse_WithMalformedXml_DoesNotCrash()
    {
        // Arrange
        var content = "<Project><PropertyGroup><TargetFramework>net8.0"; // Malformed

        // Act
        var result = _parser.Parse(content);

        // Assert
        Assert.NotNull(result);
        // Should return empty info gracefully when parse fails
        Assert.NotNull(result.TargetFrameworks);
    }

    [Fact]
    public void Parse_WithInvalidXml_ReturnsEmptyInfo()
    {
        // Arrange
        var content = "this is not valid XML";

        // Act
        var result = _parser.Parse(content);

        // Assert
        Assert.NotNull(result);
        Assert.Empty(result.TargetFrameworks);
    }

    [Fact]
    public void Parse_WithDuplicateFrameworks_ReturnsDistinctFrameworks()
    {
        // Arrange - multiple PropertyGroups with same TargetFramework
        var content = @"<Project Sdk=""Microsoft.NET.Sdk"">
  <PropertyGroup>
    <TargetFramework>net8.0</TargetFramework>
  </PropertyGroup>
  <PropertyGroup>
    <TargetFramework>net8.0</TargetFramework>
  </PropertyGroup>
</Project>";

        // Act
        var result = _parser.Parse(content);

        // Assert
        Assert.NotNull(result);
        Assert.Single(result.TargetFrameworks);
        Assert.Contains("net8.0", result.TargetFrameworks);
    }
}
