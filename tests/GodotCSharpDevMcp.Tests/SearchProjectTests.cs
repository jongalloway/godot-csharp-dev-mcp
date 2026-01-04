using GodotCSharpDevMcp.Core;
using GodotCSharpDevMcp.Core.Models;
using GodotCSharpDevMcp.Core.Services;

namespace GodotCSharpDevMcp.Tests;

/// <summary>
/// Tests for SearchProject functionality.
/// </summary>
public class SearchProjectTests : IDisposable
{
    private readonly string _testWorkspaceRoot;

    public SearchProjectTests()
    {
        // Create a temporary test workspace
        _testWorkspaceRoot = Path.Combine(Path.GetTempPath(), $"godot-mcp-search-test-{Guid.NewGuid():N}");
        Directory.CreateDirectory(_testWorkspaceRoot);

        // Create test directory structure
        CreateTestStructure();
    }

    private void CreateTestStructure()
    {
        // Create directories
        Directory.CreateDirectory(Path.Combine(_testWorkspaceRoot, "src"));
        Directory.CreateDirectory(Path.Combine(_testWorkspaceRoot, "src", "Scripts"));
        Directory.CreateDirectory(Path.Combine(_testWorkspaceRoot, "assets"));

        // Create test files with searchable content
        File.WriteAllText(Path.Combine(_testWorkspaceRoot, "src", "Scripts", "Player.cs"), 
@"using Godot;

public partial class Player : CharacterBody2D
{
    private float speed = 300.0f;
    
    public override void _Ready()
    {
        GD.Print(""Player ready"");
    }
}");

        File.WriteAllText(Path.Combine(_testWorkspaceRoot, "src", "Scripts", "Enemy.cs"),
@"using Godot;

public partial class Enemy : CharacterBody2D
{
    private float speed = 150.0f;
    
    public override void _Process(double delta)
    {
        // Move enemy
        Velocity = Vector2.Left * speed;
        MoveAndSlide();
    }
}");

        File.WriteAllText(Path.Combine(_testWorkspaceRoot, "assets", "README.md"),
@"# Game Assets

This directory contains game assets.
The player character sprite is here.
Enemy sprites are also stored here.
");

        File.WriteAllText(Path.Combine(_testWorkspaceRoot, "project.godot"),
@"config_version=5

[application]
config/name=""TestGame""
run/main_scene=""res://Main.tscn""
");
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
    public async Task SearchProject_LiteralMatch_FindsMatches()
    {
        // Arrange
        var service = new FileSystemService(_testWorkspaceRoot);
        var request = new SearchProjectRequest
        {
            Query = "speed",
            UseRegex = false,
            IgnoreCase = false
        };

        // Act
        var result = await service.SearchProjectAsync(request);

        // Assert
        Assert.True(result.Success);
        Assert.NotNull(result.Data);
        Assert.True(result.Data.Matches.Length >= 2); // Should find in Player.cs and Enemy.cs
        Assert.False(result.Data.IsTruncated);
    }

    [Fact]
    public async Task SearchProject_CaseInsensitive_FindsMatches()
    {
        // Arrange
        var service = new FileSystemService(_testWorkspaceRoot);
        var request = new SearchProjectRequest
        {
            Query = "PLAYER",
            UseRegex = false,
            IgnoreCase = true
        };

        // Act
        var result = await service.SearchProjectAsync(request);

        // Assert
        Assert.True(result.Success);
        Assert.NotNull(result.Data);
        Assert.True(result.Data.Matches.Length > 0);
    }

    [Fact]
    public async Task SearchProject_RegexMatch_FindsMatches()
    {
        // Arrange
        var service = new FileSystemService(_testWorkspaceRoot);
        var request = new SearchProjectRequest
        {
            Query = @"speed\s*=\s*\d+",
            UseRegex = true,
            IgnoreCase = false
        };

        // Act
        var result = await service.SearchProjectAsync(request);

        // Assert
        Assert.True(result.Success);
        Assert.NotNull(result.Data);
        Assert.True(result.Data.Matches.Length >= 2); // Should find speed declarations
    }

    [Fact]
    public async Task SearchProject_WithIncludePatterns_OnlySearchesMatchingFiles()
    {
        // Arrange
        var service = new FileSystemService(_testWorkspaceRoot);
        var request = new SearchProjectRequest
        {
            Query = "player",
            UseRegex = false,
            IgnoreCase = true,
            IncludePatterns = new[] { "**/*.cs" }
        };

        // Act
        var result = await service.SearchProjectAsync(request);

        // Assert
        Assert.True(result.Success);
        Assert.NotNull(result.Data);
        // Should find in .cs files only, not in README.md
        Assert.All(result.Data.Matches, m => Assert.EndsWith(".cs", m.RelativePath));
    }

    [Fact]
    public async Task SearchProject_WithMaxResults_TruncatesResults()
    {
        // Arrange
        var service = new FileSystemService(_testWorkspaceRoot);
        var request = new SearchProjectRequest
        {
            Query = "Godot",
            UseRegex = false,
            IgnoreCase = false,
            MaxResults = 2
        };

        // Act
        var result = await service.SearchProjectAsync(request);

        // Assert
        Assert.True(result.Success);
        Assert.NotNull(result.Data);
        Assert.True(result.Data.Matches.Length <= 2);
        if (result.Data.TotalMatches > 2)
        {
            Assert.True(result.Data.IsTruncated);
        }
    }

    [Fact]
    public async Task SearchProject_WithContextLines_IncludesContext()
    {
        // Arrange
        var service = new FileSystemService(_testWorkspaceRoot);
        var request = new SearchProjectRequest
        {
            Query = "speed = 300",
            UseRegex = false,
            IgnoreCase = false,
            ContextLines = 2
        };

        // Act
        var result = await service.SearchProjectAsync(request);

        // Assert
        Assert.True(result.Success);
        Assert.NotNull(result.Data);
        var match = result.Data.Matches.FirstOrDefault();
        Assert.NotNull(match);
        Assert.NotNull(match.ContextBefore);
        Assert.NotNull(match.ContextAfter);
    }

    [Fact]
    public async Task SearchProject_ResultsAreDeterministic()
    {
        // Arrange
        var service = new FileSystemService(_testWorkspaceRoot);
        var request = new SearchProjectRequest
        {
            Query = "using Godot",
            UseRegex = false,
            IgnoreCase = false
        };

        // Act - run search twice
        var result1 = await service.SearchProjectAsync(request);
        var result2 = await service.SearchProjectAsync(request);

        // Assert - results should be identical
        Assert.True(result1.Success);
        Assert.True(result2.Success);
        Assert.Equal(result1.Data!.Matches.Length, result2.Data!.Matches.Length);
        
        for (int i = 0; i < result1.Data.Matches.Length; i++)
        {
            Assert.Equal(result1.Data.Matches[i].RelativePath, result2.Data.Matches[i].RelativePath);
            Assert.Equal(result1.Data.Matches[i].LineNumber, result2.Data.Matches[i].LineNumber);
            Assert.Equal(result1.Data.Matches[i].ColumnNumber, result2.Data.Matches[i].ColumnNumber);
        }
    }

    [Fact]
    public async Task SearchProject_InvalidRegex_ReturnsError()
    {
        // Arrange
        var service = new FileSystemService(_testWorkspaceRoot);
        var request = new SearchProjectRequest
        {
            Query = "[invalid(regex",
            UseRegex = true,
            IgnoreCase = false
        };

        // Act
        var result = await service.SearchProjectAsync(request);

        // Assert
        Assert.False(result.Success);
        Assert.Equal(ToolErrorCode.InvalidInput, result.Error!.Code);
    }

    [Fact]
    public async Task SearchProject_EmptyQuery_ReturnsError()
    {
        // Arrange
        var service = new FileSystemService(_testWorkspaceRoot);
        var request = new SearchProjectRequest
        {
            Query = "",
            UseRegex = false,
            IgnoreCase = false
        };

        // Act
        var result = await service.SearchProjectAsync(request);

        // Assert
        Assert.False(result.Success);
        Assert.Equal(ToolErrorCode.InvalidInput, result.Error!.Code);
    }

    [Fact]
    public async Task SearchProject_MatchesAreSortedByPathThenLineNumber()
    {
        // Arrange
        var service = new FileSystemService(_testWorkspaceRoot);
        var request = new SearchProjectRequest
        {
            Query = "using",
            UseRegex = false,
            IgnoreCase = true
        };

        // Act
        var result = await service.SearchProjectAsync(request);

        // Assert
        Assert.True(result.Success);
        Assert.NotNull(result.Data);
        
        // Verify sorting
        for (int i = 1; i < result.Data.Matches.Length; i++)
        {
            var prev = result.Data.Matches[i - 1];
            var curr = result.Data.Matches[i];
            
            var pathComparison = string.Compare(prev.RelativePath, curr.RelativePath, StringComparison.OrdinalIgnoreCase);
            Assert.True(pathComparison <= 0);
            
            if (pathComparison == 0)
            {
                // Same file, line numbers should be in order
                Assert.True(prev.LineNumber <= curr.LineNumber);
            }
        }
    }

    [Fact]
    public async Task SearchProject_NegativeMaxResults_ReturnsError()
    {
        // Arrange
        var service = new FileSystemService(_testWorkspaceRoot);
        var request = new SearchProjectRequest
        {
            Query = "test",
            MaxResults = -1
        };

        // Act
        var result = await service.SearchProjectAsync(request);

        // Assert
        Assert.False(result.Success);
        Assert.Equal(ToolErrorCode.InvalidInput, result.Error!.Code);
        Assert.Contains("MaxResults", result.Error.Message);
    }

    [Fact]
    public async Task SearchProject_ZeroMaxResults_ReturnsError()
    {
        // Arrange
        var service = new FileSystemService(_testWorkspaceRoot);
        var request = new SearchProjectRequest
        {
            Query = "test",
            MaxResults = 0
        };

        // Act
        var result = await service.SearchProjectAsync(request);

        // Assert
        Assert.False(result.Success);
        Assert.Equal(ToolErrorCode.InvalidInput, result.Error!.Code);
        Assert.Contains("MaxResults", result.Error.Message);
    }

    [Fact]
    public async Task SearchProject_NegativeContextLines_ReturnsError()
    {
        // Arrange
        var service = new FileSystemService(_testWorkspaceRoot);
        var request = new SearchProjectRequest
        {
            Query = "test",
            ContextLines = -1
        };

        // Act
        var result = await service.SearchProjectAsync(request);

        // Assert
        Assert.False(result.Success);
        Assert.Equal(ToolErrorCode.InvalidInput, result.Error!.Code);
        Assert.Contains("ContextLines", result.Error.Message);
    }
}
