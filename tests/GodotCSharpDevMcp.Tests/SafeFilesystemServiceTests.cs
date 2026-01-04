using System.Text;
using GodotCSharpDevMcp.Core;

namespace GodotCSharpDevMcp.Tests;

/// <summary>
/// Tests for SafeFilesystemService to verify path validation, atomic writes, and deterministic listings.
/// </summary>
public class SafeFilesystemServiceTests : IDisposable
{
    private readonly string _tempWorkspaceRoot;
    private readonly SafeFilesystemService _service;

    public SafeFilesystemServiceTests()
    {
        // Create a temporary workspace for testing
        _tempWorkspaceRoot = Path.Combine(Path.GetTempPath(), $"godot-mcp-test-{Guid.NewGuid():N}");
        Directory.CreateDirectory(_tempWorkspaceRoot);

        _service = new SafeFilesystemService(new SafeFilesystemOptions
        {
            WorkspaceRoot = _tempWorkspaceRoot,
            ReadOnly = false
        });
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
    public void Constructor_WithNullOptions_ThrowsArgumentNullException()
    {
        // Act & Assert
        Assert.Throws<ArgumentNullException>(() => new SafeFilesystemService(null!));
    }

    [Fact]
    public void Constructor_WithEmptyWorkspaceRoot_ThrowsArgumentException()
    {
        // Arrange
        var options = new SafeFilesystemOptions { WorkspaceRoot = "" };

        // Act & Assert
        Assert.Throws<ArgumentException>(() => new SafeFilesystemService(options));
    }

    [Fact]
    public void Constructor_WithRelativeWorkspaceRoot_ThrowsArgumentException()
    {
        // Arrange
        var options = new SafeFilesystemOptions { WorkspaceRoot = "relative/path" };

        // Act & Assert
        Assert.Throws<ArgumentException>(() => new SafeFilesystemService(options));
    }

    [Fact]
    public void Constructor_WithNonExistentWorkspaceRoot_ThrowsArgumentException()
    {
        // Arrange
        var nonExistentPath = Path.Combine(Path.GetTempPath(), $"nonexistent-{Guid.NewGuid():N}");
        var options = new SafeFilesystemOptions { WorkspaceRoot = nonExistentPath };

        // Act & Assert
        Assert.Throws<ArgumentException>(() => new SafeFilesystemService(options));
    }

    [Fact]
    public void ValidatePath_WithAbsolutePathInsideWorkspace_ReturnsNormalizedPath()
    {
        // Arrange
        var testPath = Path.Combine(_tempWorkspaceRoot, "test.txt");

        // Act
        var result = _service.ValidatePath(testPath);

        // Assert
        Assert.Equal(testPath, result);
    }

    [Fact]
    public void ValidatePath_WithRelativePath_ReturnsAbsolutePath()
    {
        // Arrange
        var relativePath = "subfolder/test.txt";
        var expectedPath = Path.GetFullPath(Path.Combine(_tempWorkspaceRoot, relativePath));

        // Act
        var result = _service.ValidatePath(relativePath);

        // Assert
        Assert.Equal(expectedPath, result);
    }

    [Fact]
    public void ValidatePath_WithPathOutsideWorkspace_ThrowsInvalidOperationException()
    {
        // Arrange
        var outsidePath = Path.GetTempPath();

        // Act & Assert
        Assert.Throws<InvalidOperationException>(() => _service.ValidatePath(outsidePath));
    }

    [Fact]
    public void ValidatePath_WithPathTraversalAttack_ThrowsInvalidOperationException()
    {
        // Arrange
        var maliciousPath = Path.Combine(_tempWorkspaceRoot, "..", "..", "etc", "passwd");

        // Act & Assert
        Assert.Throws<InvalidOperationException>(() => _service.ValidatePath(maliciousPath));
    }

    [Fact]
    public async Task WriteAllTextAsync_CreatesFileWithUtf8Encoding()
    {
        // Arrange
        var testPath = "test-utf8.txt";
        var content = "Hello, 世界! 🎮";

        // Act
        await _service.WriteAllTextAsync(testPath, content);

        // Assert
        var fullPath = _service.ValidatePath(testPath);
        Assert.True(File.Exists(fullPath));
        
        var readContent = await File.ReadAllTextAsync(fullPath, Encoding.UTF8);
        Assert.Equal(content, readContent);
    }

    [Fact]
    public async Task WriteAllTextAsync_AtomicWrite_ReplacesExistingFile()
    {
        // Arrange
        var testPath = "atomic-test.txt";
        var originalContent = "Original content";
        var updatedContent = "Updated content";

        // Act
        await _service.WriteAllTextAsync(testPath, originalContent);
        var originalFileContent = await _service.ReadAllTextAsync(testPath);
        
        await _service.WriteAllTextAsync(testPath, updatedContent);
        var updatedFileContent = await _service.ReadAllTextAsync(testPath);

        // Assert
        Assert.Equal(originalContent, originalFileContent);
        Assert.Equal(updatedContent, updatedFileContent);
    }

    [Fact]
    public async Task WriteAllTextAsync_CreatesParentDirectory()
    {
        // Arrange
        var testPath = Path.Combine("deeply", "nested", "folder", "test.txt");
        var content = "Test content";

        // Act
        await _service.WriteAllTextAsync(testPath, content);

        // Assert
        var fullPath = _service.ValidatePath(testPath);
        Assert.True(File.Exists(fullPath));
    }

    [Fact]
    public async Task WriteAllTextAsync_WithReadOnlyService_ThrowsInvalidOperationException()
    {
        // Arrange
        var readOnlyService = new SafeFilesystemService(new SafeFilesystemOptions
        {
            WorkspaceRoot = _tempWorkspaceRoot,
            ReadOnly = true
        });

        // Act & Assert
        await Assert.ThrowsAsync<InvalidOperationException>(
            async () => await readOnlyService.WriteAllTextAsync("test.txt", "content"));
    }

    [Fact]
    public async Task ReadAllTextAsync_ReadsUtf8Content()
    {
        // Arrange
        var testPath = "read-test.txt";
        var content = "Test content with UTF-8: 你好";
        await _service.WriteAllTextAsync(testPath, content);

        // Act
        var result = await _service.ReadAllTextAsync(testPath);

        // Assert
        Assert.Equal(content, result);
    }

    [Fact]
    public void FileExists_WithExistingFile_ReturnsTrue()
    {
        // Arrange
        var testPath = "exists-test.txt";
        var fullPath = _service.ValidatePath(testPath);
        File.WriteAllText(fullPath, "test");

        // Act
        var result = _service.FileExists(testPath);

        // Assert
        Assert.True(result);
    }

    [Fact]
    public void FileExists_WithNonExistingFile_ReturnsFalse()
    {
        // Act
        var result = _service.FileExists("nonexistent.txt");

        // Assert
        Assert.False(result);
    }

    [Fact]
    public void DirectoryExists_WithExistingDirectory_ReturnsTrue()
    {
        // Arrange
        var testPath = "test-dir";
        var fullPath = _service.ValidatePath(testPath);
        Directory.CreateDirectory(fullPath);

        // Act
        var result = _service.DirectoryExists(testPath);

        // Assert
        Assert.True(result);
    }

    [Fact]
    public void DirectoryExists_WithNonExistingDirectory_ReturnsFalse()
    {
        // Act
        var result = _service.DirectoryExists("nonexistent-dir");

        // Assert
        Assert.False(result);
    }

    [Fact]
    public void DeleteFile_RemovesFile()
    {
        // Arrange
        var testPath = "delete-test.txt";
        var fullPath = _service.ValidatePath(testPath);
        File.WriteAllText(fullPath, "test");

        // Act
        _service.DeleteFile(testPath);

        // Assert
        Assert.False(File.Exists(fullPath));
    }

    [Fact]
    public void DeleteFile_WithReadOnlyService_ThrowsInvalidOperationException()
    {
        // Arrange
        var testPath = "delete-test.txt";
        var fullPath = Path.Combine(_tempWorkspaceRoot, testPath);
        File.WriteAllText(fullPath, "test");

        var readOnlyService = new SafeFilesystemService(new SafeFilesystemOptions
        {
            WorkspaceRoot = _tempWorkspaceRoot,
            ReadOnly = true
        });

        // Act & Assert
        Assert.Throws<InvalidOperationException>(() => readOnlyService.DeleteFile(testPath));
    }

    [Fact]
    public void ListFiles_ReturnsStableSortedList()
    {
        // Arrange
        var filenames = new[] { "zebra.txt", "alpha.txt", "beta.txt", "delta.txt" };
        foreach (var filename in filenames)
        {
            var fullPath = Path.Combine(_tempWorkspaceRoot, filename);
            File.WriteAllText(fullPath, "test");
        }

        // Act
        var result = _service.ListFiles(_tempWorkspaceRoot);

        // Assert
        var expectedOrder = filenames.OrderBy(f => f, StringComparer.Ordinal).Select(f => Path.Combine(_tempWorkspaceRoot, f)).ToList();
        Assert.Equal(expectedOrder, result);
    }

    [Fact]
    public void ListFiles_WithExclusionPatterns_ExcludesMatchingFiles()
    {
        // Arrange
        var binDir = Path.Combine(_tempWorkspaceRoot, "bin");
        Directory.CreateDirectory(binDir);
        File.WriteAllText(Path.Combine(binDir, "test.dll"), "binary");
        File.WriteAllText(Path.Combine(_tempWorkspaceRoot, "source.cs"), "code");

        // Act
        var result = _service.ListFilesRecursive(_tempWorkspaceRoot);

        // Assert
        // Should include source.cs but not the file in bin directory
        Assert.Single(result);
        Assert.Contains("source.cs", result[0]);
    }

    [Fact]
    public void ListFiles_WithIncludeExcluded_IncludesAllFiles()
    {
        // Arrange
        var binDir = Path.Combine(_tempWorkspaceRoot, "bin");
        Directory.CreateDirectory(binDir);
        File.WriteAllText(Path.Combine(binDir, "test.dll"), "binary");
        File.WriteAllText(Path.Combine(_tempWorkspaceRoot, "source.cs"), "code");

        // Act
        var result = _service.ListFilesRecursive(_tempWorkspaceRoot, includeExcluded: true);

        // Assert
        Assert.Equal(2, result.Count);
    }

    [Fact]
    public void ListDirectories_ReturnsStableSortedList()
    {
        // Arrange
        var dirnames = new[] { "zebra", "alpha", "beta", "delta" };
        foreach (var dirname in dirnames)
        {
            var fullPath = Path.Combine(_tempWorkspaceRoot, dirname);
            Directory.CreateDirectory(fullPath);
        }

        // Act
        var result = _service.ListDirectories(_tempWorkspaceRoot);

        // Assert
        var expectedOrder = dirnames.OrderBy(d => d, StringComparer.Ordinal).Select(d => Path.Combine(_tempWorkspaceRoot, d)).ToList();
        Assert.Equal(expectedOrder, result);
    }

    [Fact]
    public void ListDirectories_ExcludesGitDirectory()
    {
        // Arrange
        var gitDir = Path.Combine(_tempWorkspaceRoot, ".git");
        Directory.CreateDirectory(gitDir);
        var normalDir = Path.Combine(_tempWorkspaceRoot, "src");
        Directory.CreateDirectory(normalDir);

        // Act
        var result = _service.ListDirectories(_tempWorkspaceRoot);

        // Assert
        Assert.Single(result);
        Assert.Contains("src", result[0]);
        Assert.DoesNotContain(".git", result[0]);
    }

    [Fact]
    public void ListFilesRecursive_WithSearchPattern_FiltersFiles()
    {
        // Arrange
        var srcDir = Path.Combine(_tempWorkspaceRoot, "src");
        Directory.CreateDirectory(srcDir);
        File.WriteAllText(Path.Combine(srcDir, "test.cs"), "code");
        File.WriteAllText(Path.Combine(srcDir, "test.txt"), "text");

        // Act
        var result = _service.ListFilesRecursive(_tempWorkspaceRoot, "*.cs");

        // Assert
        Assert.Single(result);
        Assert.Contains("test.cs", result[0]);
    }

    [Fact]
    public void CreateDirectory_CreatesDirectory()
    {
        // Arrange
        var dirPath = "new-directory";

        // Act
        _service.CreateDirectory(dirPath);

        // Assert
        var fullPath = _service.ValidatePath(dirPath);
        Assert.True(Directory.Exists(fullPath));
    }

    [Fact]
    public void CreateDirectory_WithReadOnlyService_ThrowsInvalidOperationException()
    {
        // Arrange
        var readOnlyService = new SafeFilesystemService(new SafeFilesystemOptions
        {
            WorkspaceRoot = _tempWorkspaceRoot,
            ReadOnly = true
        });

        // Act & Assert
        Assert.Throws<InvalidOperationException>(() => readOnlyService.CreateDirectory("test-dir"));
    }

    [Fact]
    public async Task WriteAllBytesAsync_WritesAndReadsBytes()
    {
        // Arrange
        var testPath = "binary-test.bin";
        var bytes = new byte[] { 0x48, 0x65, 0x6C, 0x6C, 0x6F }; // "Hello" in ASCII

        // Act
        await _service.WriteAllBytesAsync(testPath, bytes);
        var result = await _service.ReadAllBytesAsync(testPath);

        // Assert
        Assert.Equal(bytes, result);
    }

    [Fact]
    public async Task AtomicWrite_DoesNotLeaveTemporaryFiles()
    {
        // Arrange
        var testPath = "atomic-cleanup-test.txt";
        var content = "Test content";

        // Act
        await _service.WriteAllTextAsync(testPath, content);

        // Assert - verify no .tmp files exist (including hidden dotfiles)
        var directory = Path.GetDirectoryName(_service.ValidatePath(testPath))!;
        var tempFiles = Directory.GetFiles(directory, "*.tmp");
        var hiddenTempFiles = Directory.GetFiles(directory, ".*.tmp");
        Assert.Empty(tempFiles);
        Assert.Empty(hiddenTempFiles);
    }

    [Fact]
    public void ListDirectories_ExcludesCaseInsensitivePatterns()
    {
        // Arrange - create directories with different casings
        var binDir = Path.Combine(_tempWorkspaceRoot, "bin");
        var BinDir = Path.Combine(_tempWorkspaceRoot, "Bin");
        var BINDir = Path.Combine(_tempWorkspaceRoot, "BIN");
        var objDir = Path.Combine(_tempWorkspaceRoot, "obj");
        var ObjDir = Path.Combine(_tempWorkspaceRoot, "Obj");
        var normalDir = Path.Combine(_tempWorkspaceRoot, "src");

        Directory.CreateDirectory(binDir);
        Directory.CreateDirectory(BinDir);
        Directory.CreateDirectory(BINDir);
        Directory.CreateDirectory(objDir);
        Directory.CreateDirectory(ObjDir);
        Directory.CreateDirectory(normalDir);

        // Act
        var result = _service.ListDirectories(_tempWorkspaceRoot);

        // Assert - only "src" should be included, all bin/obj variants should be excluded
        Assert.Single(result);
        Assert.Contains("src", result[0]);
    }

    [Fact]
    public void ListFiles_WithMixedCaseFilenames_ReturnsCaseSensitiveSortedList()
    {
        // Arrange
        // Note: Avoid same-name-different-case entries (e.g., "alpha" vs "ALPHA") because
        // many Windows filesystems are case-insensitive and will not allow both to exist.
        // These names still verify ordinal (case-sensitive) sorting because uppercase
        // characters sort before lowercase in StringComparer.Ordinal.
        var filenames = new[] { "zebra.txt", "alpha.txt", "Beta.txt", "gamma.txt", "Delta.txt" };
        foreach (var filename in filenames)
        {
            var fullPath = Path.Combine(_tempWorkspaceRoot, filename);
            File.WriteAllText(fullPath, "test");
        }

        // Act
        var result = _service.ListFiles(_tempWorkspaceRoot);

        // Assert - verify ordinal (case-sensitive) sorting
        var expectedOrder = filenames.OrderBy(f => f, StringComparer.Ordinal).Select(f => Path.Combine(_tempWorkspaceRoot, f)).ToList();
        Assert.Equal(expectedOrder, result);
    }

    [Fact]
    public void ValidatePath_WithNullPath_ThrowsArgumentException()
    {
        // Act & Assert
        Assert.Throws<ArgumentNullException>(() => _service.ValidatePath(null!));
    }

    [Fact]
    public void ValidatePath_WithWhitespacePath_ThrowsArgumentException()
    {
        // Act & Assert
        Assert.Throws<ArgumentException>(() => _service.ValidatePath("   "));
    }

    [Fact]
    public void ValidatePath_WithEmptyStringPath_ThrowsArgumentException()
    {
        // Act & Assert
        Assert.Throws<ArgumentException>(() => _service.ValidatePath(""));
    }

    [Fact]
    public void ValidatePath_WithDotPath_ResolvesToWorkspaceRoot()
    {
        // Act
        var result = _service.ValidatePath(".");

        // Assert
        Assert.Equal(_tempWorkspaceRoot, result);
    }

    [Fact]
    public void ListDirectories_PatternWithAndWithoutPrefix_BehavesIdentically()
    {
        // Arrange - create custom service with both pattern styles
        var customOptions = new SafeFilesystemOptions
        {
            WorkspaceRoot = _tempWorkspaceRoot,
            DefaultExcludePatterns = new[] { "exclude1", "**/exclude2" }
        };
        var customService = new SafeFilesystemService(customOptions);

        var exclude1Dir = Path.Combine(_tempWorkspaceRoot, "exclude1");
        var exclude2Dir = Path.Combine(_tempWorkspaceRoot, "exclude2");
        var normalDir = Path.Combine(_tempWorkspaceRoot, "include");

        Directory.CreateDirectory(exclude1Dir);
        Directory.CreateDirectory(exclude2Dir);
        Directory.CreateDirectory(normalDir);

        // Act
        var result = customService.ListDirectories(_tempWorkspaceRoot);

        // Assert - both patterns should exclude their respective directories
        Assert.Single(result);
        Assert.Contains("include", result[0]);
    }
}
