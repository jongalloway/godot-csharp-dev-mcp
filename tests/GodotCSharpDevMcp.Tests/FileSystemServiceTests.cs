using GodotCSharpDevMcp.Core.Models;
using GodotCSharpDevMcp.Core.Services;

namespace GodotCSharpDevMcp.Tests;

/// <summary>
/// Tests for FileSystemService.
/// </summary>
public class FileSystemServiceTests : IDisposable
{
    private readonly string _testWorkspaceRoot;

    public FileSystemServiceTests()
    {
        // Create a temporary test workspace
        _testWorkspaceRoot = Path.Combine(Path.GetTempPath(), "godot-mcp-test-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_testWorkspaceRoot);

        // Create test directory structure
        CreateTestStructure();
    }

    private void CreateTestStructure()
    {
        // Create directories
        Directory.CreateDirectory(Path.Combine(_testWorkspaceRoot, "src"));
        Directory.CreateDirectory(Path.Combine(_testWorkspaceRoot, "src", "Scripts"));
        Directory.CreateDirectory(Path.Combine(_testWorkspaceRoot, "src", "Scenes"));
        Directory.CreateDirectory(Path.Combine(_testWorkspaceRoot, "bin"));
        Directory.CreateDirectory(Path.Combine(_testWorkspaceRoot, "bin", "Debug"));
        Directory.CreateDirectory(Path.Combine(_testWorkspaceRoot, "obj"));
        Directory.CreateDirectory(Path.Combine(_testWorkspaceRoot, ".godot"));
        Directory.CreateDirectory(Path.Combine(_testWorkspaceRoot, ".git"));

        // Create test files
        File.WriteAllText(Path.Combine(_testWorkspaceRoot, "project.godot"), "# Project file");
        File.WriteAllText(Path.Combine(_testWorkspaceRoot, "Game.csproj"), "<Project />");
        File.WriteAllText(Path.Combine(_testWorkspaceRoot, "src", "Scripts", "Player.cs"), "// Player script");
        File.WriteAllText(Path.Combine(_testWorkspaceRoot, "src", "Scripts", "Enemy.cs"), "// Enemy script");
        File.WriteAllText(Path.Combine(_testWorkspaceRoot, "src", "Scenes", "Main.tscn"), "[gd_scene]");
        File.WriteAllText(Path.Combine(_testWorkspaceRoot, "bin", "Debug", "Game.dll"), "binary");
        File.WriteAllText(Path.Combine(_testWorkspaceRoot, "obj", "temp.cache"), "cache");
        File.WriteAllText(Path.Combine(_testWorkspaceRoot, ".godot", "imported.md5"), "hash");
        File.WriteAllText(Path.Combine(_testWorkspaceRoot, ".git", "config"), "git config");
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
    public void Constructor_WithValidWorkspace_Succeeds()
    {
        // Act
        var service = new FileSystemService(_testWorkspaceRoot);

        // Assert
        Assert.Equal(Path.GetFullPath(_testWorkspaceRoot), service.WorkspaceRoot);
        Assert.False(service.IsReadOnly);
    }

    [Fact]
    public void Constructor_WithReadOnlyMode_SetsFlag()
    {
        // Act
        var service = new FileSystemService(_testWorkspaceRoot, isReadOnly: true);

        // Assert
        Assert.True(service.IsReadOnly);
    }

    [Fact]
    public void Constructor_WithNullWorkspace_ThrowsException()
    {
        // Act & Assert
        Assert.Throws<ArgumentException>(() => new FileSystemService(null!));
    }

    [Fact]
    public void Constructor_WithNonExistentWorkspace_ThrowsException()
    {
        // Arrange
        var nonExistent = Path.Combine(Path.GetTempPath(), "nonexistent-" + Guid.NewGuid().ToString("N"));

        // Act & Assert
        Assert.Throws<DirectoryNotFoundException>(() => new FileSystemService(nonExistent));
    }

    [Fact]
    public async Task ListProjectFilesAsync_WithDefaultRequest_ReturnsAllNonExcludedFiles()
    {
        // Arrange
        var service = new FileSystemService(_testWorkspaceRoot);
        var request = new ListProjectFilesRequest();

        // Act
        var response = await service.ListProjectFilesAsync(request);

        // Assert
        Assert.NotNull(response);
        Assert.NotEmpty(response.Entries);
        
        // Should include project files
        Assert.Contains(response.Entries, e => e.RelativePath.Contains("project.godot"));
        Assert.Contains(response.Entries, e => e.RelativePath.Contains("Game.csproj"));
        Assert.Contains(response.Entries, e => e.RelativePath.Contains("Player.cs"));
        
        // Should NOT include default excludes (bin, obj, .godot, .git)
        Assert.DoesNotContain(response.Entries, e => e.RelativePath.Contains("bin/"));
        Assert.DoesNotContain(response.Entries, e => e.RelativePath.Contains("obj/"));
        Assert.DoesNotContain(response.Entries, e => e.RelativePath.Contains(".godot/"));
        Assert.DoesNotContain(response.Entries, e => e.RelativePath.Contains(".git/"));
    }

    [Fact]
    public async Task ListProjectFilesAsync_WithIncludePattern_ReturnsOnlyMatching()
    {
        // Arrange
        var service = new FileSystemService(_testWorkspaceRoot);
        var request = new ListProjectFilesRequest
        {
            IncludePatterns = new[] { "**/*.cs" }
        };

        // Act
        var response = await service.ListProjectFilesAsync(request);

        // Assert
        Assert.NotEmpty(response.Entries);
        Assert.All(response.Entries, entry => Assert.EndsWith(".cs", entry.RelativePath));
    }

    [Fact]
    public async Task ListProjectFilesAsync_WithExcludePattern_ExcludesMatching()
    {
        // Arrange
        var service = new FileSystemService(_testWorkspaceRoot);
        var request = new ListProjectFilesRequest
        {
            ExcludePatterns = new[] { "**/*.csproj" }
        };

        // Act
        var response = await service.ListProjectFilesAsync(request);

        // Assert
        Assert.DoesNotContain(response.Entries, e => e.RelativePath.EndsWith(".csproj"));
    }

    [Fact]
    public async Task ListProjectFilesAsync_WithMaxDepth_LimitsDepth()
    {
        // Arrange
        var service = new FileSystemService(_testWorkspaceRoot);
        var request = new ListProjectFilesRequest
        {
            MaxDepth = 1
        };

        // Act
        var response = await service.ListProjectFilesAsync(request);

        // Assert
        Assert.All(response.Entries, entry =>
        {
            var parts = entry.RelativePath.Split(new[] { '/', '\\' }, StringSplitOptions.RemoveEmptyEntries);
            Assert.True(parts.Length <= 1, $"Path {entry.RelativePath} exceeds max depth of 1");
        });
    }

    [Fact]
    public async Task ListProjectFilesAsync_WithMaxResults_TruncatesOutput()
    {
        // Arrange
        var service = new FileSystemService(_testWorkspaceRoot);
        var request = new ListProjectFilesRequest
        {
            MaxResults = 2
        };

        // Act
        var response = await service.ListProjectFilesAsync(request);

        // Assert
        Assert.Equal(2, response.Entries.Length);
        Assert.True(response.IsTruncated);
        Assert.True(response.TotalCount > 2);
    }

    [Fact]
    public async Task ListProjectFilesAsync_WithIncludeModifiedTime_IncludesTimestamp()
    {
        // Arrange
        var service = new FileSystemService(_testWorkspaceRoot);
        var request = new ListProjectFilesRequest
        {
            IncludeModifiedTime = true
        };

        // Act
        var response = await service.ListProjectFilesAsync(request);

        // Assert
        Assert.All(response.Entries, entry =>
        {
            Assert.NotNull(entry.LastModifiedUtc);
        });
    }

    [Fact]
    public async Task ListProjectFilesAsync_WithoutIncludeModifiedTime_ExcludesTimestamp()
    {
        // Arrange
        var service = new FileSystemService(_testWorkspaceRoot);
        var request = new ListProjectFilesRequest
        {
            IncludeModifiedTime = false
        };

        // Act
        var response = await service.ListProjectFilesAsync(request);

        // Assert
        Assert.All(response.Entries, entry =>
        {
            Assert.Null(entry.LastModifiedUtc);
        });
    }

    [Fact]
    public async Task ListProjectFilesAsync_ReturnsSortedResults()
    {
        // Arrange
        var service = new FileSystemService(_testWorkspaceRoot);
        var request = new ListProjectFilesRequest();

        // Act
        var response = await service.ListProjectFilesAsync(request);

        // Assert
        var paths = response.Entries.Select(e => e.RelativePath).ToArray();
        var sortedPaths = paths.OrderBy(p => p, StringComparer.OrdinalIgnoreCase).ToArray();
        
        // Paths should be in sorted order
        for (int i = 0; i < paths.Length; i++)
        {
            Assert.Equal(sortedPaths[i], paths[i]);
        }
    }

    [Fact]
    public async Task ListProjectFilesAsync_WithRelativeRoot_StartsFromSubdirectory()
    {
        // Arrange
        var service = new FileSystemService(_testWorkspaceRoot);
        var request = new ListProjectFilesRequest
        {
            RelativeRoot = "src/Scripts"
        };

        // Act
        var response = await service.ListProjectFilesAsync(request);

        // Assert
        Assert.NotEmpty(response.Entries);
        Assert.All(response.Entries, entry =>
        {
            // Paths should be relative to workspace root, starting with "src/Scripts/"
            Assert.StartsWith("src/Scripts/", entry.RelativePath);
            Assert.EndsWith(".cs", entry.RelativePath);
        });
    }

    [Fact]
    public async Task ListProjectFilesAsync_IncludesFileSizeMetadata()
    {
        // Arrange
        var service = new FileSystemService(_testWorkspaceRoot);
        var request = new ListProjectFilesRequest();

        // Act
        var response = await service.ListProjectFilesAsync(request);

        // Assert
        Assert.All(response.Entries.Where(e => e.Type == FileSystemEntryType.File), entry =>
        {
            Assert.NotNull(entry.SizeBytes);
            Assert.True(entry.SizeBytes >= 0);
        });
    }

    [Fact]
    public void IsPathWithinWorkspace_WithValidPath_ReturnsTrue()
    {
        // Arrange
        var service = new FileSystemService(_testWorkspaceRoot);
        var testPath = Path.Combine(_testWorkspaceRoot, "test.txt");

        // Act
        var result = service.IsPathWithinWorkspace(testPath);

        // Assert
        Assert.True(result);
    }

    [Fact]
    public void IsPathWithinWorkspace_WithPathOutsideWorkspace_ReturnsFalse()
    {
        // Arrange
        var service = new FileSystemService(_testWorkspaceRoot);
        var outsidePath = Path.Combine(Path.GetTempPath(), "outside.txt");

        // Act
        var result = service.IsPathWithinWorkspace(outsidePath);

        // Assert
        Assert.False(result);
    }

    [Fact]
    public void ResolveWorkspacePath_WithValidRelativePath_ReturnsAbsolutePath()
    {
        // Arrange
        var service = new FileSystemService(_testWorkspaceRoot);
        var relativePath = "src/test.cs";

        // Act
        var result = service.ResolveWorkspacePath(relativePath);

        // Assert
        Assert.StartsWith(_testWorkspaceRoot, result);
        Assert.EndsWith("test.cs", result);
    }

    [Fact]
    public void ResolveWorkspacePath_WithPathEscapingWorkspace_ThrowsException()
    {
        // Arrange
        var service = new FileSystemService(_testWorkspaceRoot);
        var escapingPath = "../../../etc/passwd";

        // Act & Assert
        Assert.Throws<InvalidOperationException>(() => service.ResolveWorkspacePath(escapingPath));
    }

    [Fact]
    public void ResolveWorkspacePath_WithEmptyPath_ReturnsWorkspaceRoot()
    {
        // Arrange
        var service = new FileSystemService(_testWorkspaceRoot);

        // Act
        var result = service.ResolveWorkspacePath("");

        // Assert
        Assert.Equal(Path.GetFullPath(_testWorkspaceRoot), result);
    }

    [Fact]
    public void IsPathWithinWorkspace_WithSimilarPrefixPath_ReturnsFalse()
    {
        // Arrange
        var service = new FileSystemService(_testWorkspaceRoot);
        
        // Create a sibling directory with a similar name
        var siblingPath = _testWorkspaceRoot + "-sibling";
        Directory.CreateDirectory(siblingPath);
        
        try
        {
            var testFile = Path.Combine(siblingPath, "test.txt");
            File.WriteAllText(testFile, "test");

            // Act
            var result = service.IsPathWithinWorkspace(testFile);

            // Assert
            Assert.False(result);
        }
        finally
        {
            // Clean up
            if (Directory.Exists(siblingPath))
            {
                Directory.Delete(siblingPath, recursive: true);
            }
        }
    }
}
