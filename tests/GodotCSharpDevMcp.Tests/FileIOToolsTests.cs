using System.Text;
using GodotCSharpDevMcp.Core;
using GodotCSharpDevMcp.Core.Configuration;
using GodotCSharpDevMcp.Core.Models;
using GodotCSharpDevMcp.Core.Services;

namespace GodotCSharpDevMcp.Tests;

/// <summary>
/// Tests for file read and write operations with size limits and range support.
/// </summary>
public class FileIOToolsTests : IDisposable
{
    private readonly string _tempWorkspaceRoot;
    private readonly IFileSystemService _service;
    private readonly long _maxFileSize = ServerConfiguration.DefaultMaxFileSizeBytes;

    public FileIOToolsTests()
    {
        // Create a temporary workspace for testing
        _tempWorkspaceRoot = Path.Combine(Path.GetTempPath(), $"godot-mcp-fileio-test-{Guid.NewGuid():N}");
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

    #region ReadFileAsync Tests

    [Fact]
    public async Task ReadFileAsync_WithSimpleFile_ReturnsContent()
    {
        // Arrange
        var testPath = "test.txt";
        var content = "Hello, World!";
        await File.WriteAllTextAsync(Path.Combine(_tempWorkspaceRoot, testPath), content);

        var request = new ReadFileRequest { Path = testPath };

        // Act
        var result = await _service.ReadFileAsync(request, _maxFileSize);

        // Assert
        Assert.True(result.Success);
        Assert.NotNull(result.Data);
        Assert.Equal(content, result.Data.Content);
        Assert.Equal(Encoding.UTF8.GetByteCount(content), result.Data.BytesRead);
        Assert.False(result.Data.IsTruncated);
    }

    [Fact]
    public async Task ReadFileAsync_WithNonExistentFile_ReturnsNotFoundError()
    {
        // Arrange
        var request = new ReadFileRequest { Path = "nonexistent.txt" };

        // Act
        var result = await _service.ReadFileAsync(request, _maxFileSize);

        // Assert
        Assert.False(result.Success);
        Assert.Equal(ToolErrorCode.NotFound, result.Error!.Code);
    }

    [Fact]
    public async Task ReadFileAsync_WithUtf8Content_ReadsCorrectly()
    {
        // Arrange
        var testPath = "utf8-test.txt";
        var content = "Hello, 世界! 🎮 Привет!";
        await File.WriteAllTextAsync(Path.Combine(_tempWorkspaceRoot, testPath), content, Encoding.UTF8);

        var request = new ReadFileRequest { Path = testPath };

        // Act
        var result = await _service.ReadFileAsync(request, _maxFileSize);

        // Assert
        Assert.True(result.Success);
        Assert.Equal(content, result.Data!.Content);
    }

    [Fact]
    public async Task ReadFileAsync_WithByteRange_ReturnsPartialContent()
    {
        // Arrange
        var testPath = "byte-range-test.txt";
        var content = "0123456789ABCDEF";
        await File.WriteAllTextAsync(Path.Combine(_tempWorkspaceRoot, testPath), content);

        var request = new ReadFileRequest 
        { 
            Path = testPath,
            Offset = 5,
            Length = 5
        };

        // Act
        var result = await _service.ReadFileAsync(request, _maxFileSize);

        // Assert
        Assert.True(result.Success);
        Assert.Equal("56789", result.Data!.Content);
        Assert.Equal(5, result.Data.BytesRead);
    }

    [Fact]
    public async Task ReadFileAsync_WithOffsetBeyondFileSize_ReturnsEmptyContent()
    {
        // Arrange
        var testPath = "offset-test.txt";
        var content = "Hello";
        await File.WriteAllTextAsync(Path.Combine(_tempWorkspaceRoot, testPath), content);

        var request = new ReadFileRequest 
        { 
            Path = testPath,
            Offset = 100,
            Length = 10
        };

        // Act
        var result = await _service.ReadFileAsync(request, _maxFileSize);

        // Assert
        Assert.True(result.Success);
        Assert.Equal(string.Empty, result.Data!.Content);
        Assert.Equal(0, result.Data.BytesRead);
    }

    [Fact]
    public async Task ReadFileAsync_WithLineRange_ReturnsSpecificLines()
    {
        // Arrange
        var testPath = "line-range-test.txt";
        var lines = new[] { "Line 1", "Line 2", "Line 3", "Line 4", "Line 5" };
        await File.WriteAllTextAsync(
            Path.Combine(_tempWorkspaceRoot, testPath), 
            string.Join(Environment.NewLine, lines));

        var request = new ReadFileRequest 
        { 
            Path = testPath,
            StartLine = 2,
            EndLine = 4
        };

        // Act
        var result = await _service.ReadFileAsync(request, _maxFileSize);

        // Assert
        Assert.True(result.Success);
        var expectedContent = string.Join(Environment.NewLine, lines.Skip(1).Take(3)) + Environment.NewLine;
        Assert.Equal(expectedContent, result.Data!.Content);
    }

    [Fact]
    public async Task ReadFileAsync_WithStartLineOnly_ReadsToEnd()
    {
        // Arrange
        var testPath = "start-line-test.txt";
        var lines = new[] { "Line 1", "Line 2", "Line 3" };
        await File.WriteAllTextAsync(
            Path.Combine(_tempWorkspaceRoot, testPath), 
            string.Join(Environment.NewLine, lines));

        var request = new ReadFileRequest 
        { 
            Path = testPath,
            StartLine = 2
        };

        // Act
        var result = await _service.ReadFileAsync(request, _maxFileSize);

        // Assert
        Assert.True(result.Success);
        var expectedContent = string.Join(Environment.NewLine, lines.Skip(1)) + Environment.NewLine;
        Assert.Equal(expectedContent, result.Data!.Content);
    }

    [Fact]
    public async Task ReadFileAsync_WithBothByteAndLineRange_ReturnsInvalidInputError()
    {
        // Arrange
        var request = new ReadFileRequest 
        { 
            Path = "test.txt",
            Offset = 0,
            Length = 10,
            StartLine = 1,
            EndLine = 5
        };

        // Act
        var result = await _service.ReadFileAsync(request, _maxFileSize);

        // Assert
        Assert.False(result.Success);
        Assert.Equal(ToolErrorCode.InvalidInput, result.Error!.Code);
    }

    [Fact]
    public async Task ReadFileAsync_WithNegativeOffset_ReturnsInvalidInputError()
    {
        // Arrange
        var request = new ReadFileRequest 
        { 
            Path = "test.txt",
            Offset = -1
        };

        // Act
        var result = await _service.ReadFileAsync(request, _maxFileSize);

        // Assert
        Assert.False(result.Success);
        Assert.Equal(ToolErrorCode.InvalidInput, result.Error!.Code);
    }

    [Fact]
    public async Task ReadFileAsync_WithZeroLength_ReturnsInvalidInputError()
    {
        // Arrange
        var request = new ReadFileRequest 
        { 
            Path = "test.txt",
            Offset = 0,
            Length = 0
        };

        // Act
        var result = await _service.ReadFileAsync(request, _maxFileSize);

        // Assert
        Assert.False(result.Success);
        Assert.Equal(ToolErrorCode.InvalidInput, result.Error!.Code);
    }

    [Fact]
    public async Task ReadFileAsync_WithLengthWithoutOffset_ReturnsInvalidInputError()
    {
        // Arrange
        var request = new ReadFileRequest 
        { 
            Path = "test.txt",
            Length = 10
        };

        // Act
        var result = await _service.ReadFileAsync(request, _maxFileSize);

        // Assert
        Assert.False(result.Success);
        Assert.Equal(ToolErrorCode.InvalidInput, result.Error!.Code);
    }

    [Fact]
    public async Task ReadFileAsync_WithEndLineWithoutStartLine_ReturnsInvalidInputError()
    {
        // Arrange
        var request = new ReadFileRequest 
        { 
            Path = "test.txt",
            EndLine = 5
        };

        // Act
        var result = await _service.ReadFileAsync(request, _maxFileSize);

        // Assert
        Assert.False(result.Success);
        Assert.Equal(ToolErrorCode.InvalidInput, result.Error!.Code);
    }

    [Fact]
    public async Task ReadFileAsync_WithEndLineBeforeStartLine_ReturnsInvalidInputError()
    {
        // Arrange
        var request = new ReadFileRequest 
        { 
            Path = "test.txt",
            StartLine = 5,
            EndLine = 2
        };

        // Act
        var result = await _service.ReadFileAsync(request, _maxFileSize);

        // Assert
        Assert.False(result.Success);
        Assert.Equal(ToolErrorCode.InvalidInput, result.Error!.Code);
    }

    [Fact]
    public async Task ReadFileAsync_WithStartLineLessThanOne_ReturnsInvalidInputError()
    {
        // Arrange
        var request = new ReadFileRequest 
        { 
            Path = "test.txt",
            StartLine = 0
        };

        // Act
        var result = await _service.ReadFileAsync(request, _maxFileSize);

        // Assert
        Assert.False(result.Success);
        Assert.Equal(ToolErrorCode.InvalidInput, result.Error!.Code);
    }

    [Fact]
    public async Task ReadFileAsync_WithFileLargerThanMaxSize_ReturnsInvalidInputError()
    {
        // Arrange
        var testPath = "large-file.txt";
        var maxSize = 100L;
        var largeContent = new string('A', 200);
        await File.WriteAllTextAsync(Path.Combine(_tempWorkspaceRoot, testPath), largeContent);

        var request = new ReadFileRequest { Path = testPath };

        // Act
        var result = await _service.ReadFileAsync(request, maxSize);

        // Assert
        Assert.False(result.Success);
        Assert.Equal(ToolErrorCode.InvalidInput, result.Error!.Code);
        Assert.Contains("exceeds maximum allowed size", result.Error.Message);
    }

    [Fact]
    public async Task ReadFileAsync_WithMaxBytesLimit_TruncatesContent()
    {
        // Arrange
        var testPath = "max-bytes-test.txt";
        var content = new string('A', 1000);
        await File.WriteAllTextAsync(Path.Combine(_tempWorkspaceRoot, testPath), content);

        var request = new ReadFileRequest 
        { 
            Path = testPath,
            MaxBytes = 100
        };

        // Act
        var result = await _service.ReadFileAsync(request, _maxFileSize);

        // Assert
        Assert.True(result.Success);
        Assert.Equal(100, result.Data!.BytesRead);
        Assert.True(result.Data.IsTruncated);
    }

    [Fact]
    public async Task ReadFileAsync_WithPathOutsideWorkspace_ReturnsPathOutsideWorkspaceError()
    {
        // Arrange
        var request = new ReadFileRequest { Path = "../outside.txt" };

        // Act
        var result = await _service.ReadFileAsync(request, _maxFileSize);

        // Assert
        Assert.False(result.Success);
        Assert.Equal(ToolErrorCode.PathOutsideWorkspace, result.Error!.Code);
    }

    // Note: Binary file detection for line-range reads is implemented but difficult to test reliably
    // because StreamReader behavior with invalid UTF-8 varies by platform and .NET version.
    // The code uses UTF8Encoding with throwOnInvalidBytes=true, which should throw for invalid UTF-8,
    // but the exception may not always be triggered for all invalid sequences.

    #endregion

    #region WriteFileAsync Tests

    [Fact]
    public async Task WriteFileAsync_WithSimpleContent_WritesFile()
    {
        // Arrange
        var testPath = "write-test.txt";
        var content = "Hello, World!";
        var request = new WriteFileRequest 
        { 
            Path = testPath,
            Content = content
        };

        // Act
        var result = await _service.WriteFileAsync(request, _maxFileSize);

        // Assert
        Assert.True(result.Success);
        Assert.NotNull(result.Data);
        Assert.Equal(Encoding.UTF8.GetByteCount(content), result.Data.BytesWritten);
        
        var writtenContent = await File.ReadAllTextAsync(Path.Combine(_tempWorkspaceRoot, testPath));
        Assert.Equal(content, writtenContent);
    }

    [Fact]
    public async Task WriteFileAsync_WithReadOnlyService_ReturnsReadOnlyModeError()
    {
        // Arrange
        var readOnlyService = new FileSystemService(_tempWorkspaceRoot, isReadOnly: true);
        var request = new WriteFileRequest 
        { 
            Path = "test.txt",
            Content = "content"
        };

        // Act
        var result = await readOnlyService.WriteFileAsync(request, _maxFileSize);

        // Assert
        Assert.False(result.Success);
        Assert.Equal(ToolErrorCode.ReadOnlyMode, result.Error!.Code);
    }

    [Fact]
    public async Task WriteFileAsync_WithEmptyContent_WritesEmptyFile()
    {
        // Arrange
        var testPath = "empty-test.txt";
        var request = new WriteFileRequest 
        { 
            Path = testPath,
            Content = string.Empty
        };

        // Act
        var result = await _service.WriteFileAsync(request, _maxFileSize);

        // Assert
        Assert.True(result.Success);
        Assert.Equal(0, result.Data!.BytesWritten);
        
        var writtenContent = await File.ReadAllTextAsync(Path.Combine(_tempWorkspaceRoot, testPath));
        Assert.Equal(string.Empty, writtenContent);
    }

    [Fact]
    public async Task WriteFileAsync_WithUtf8Content_WritesCorrectly()
    {
        // Arrange
        var testPath = "utf8-write-test.txt";
        var content = "Hello, 世界! 🎮 Привет!";
        var request = new WriteFileRequest 
        { 
            Path = testPath,
            Content = content
        };

        // Act
        var result = await _service.WriteFileAsync(request, _maxFileSize);

        // Assert
        Assert.True(result.Success);
        
        var writtenContent = await File.ReadAllTextAsync(Path.Combine(_tempWorkspaceRoot, testPath), Encoding.UTF8);
        Assert.Equal(content, writtenContent);
    }

    [Fact]
    public async Task WriteFileAsync_WithNestedPath_CreatesParentDirectories()
    {
        // Arrange
        var testPath = "nested/deep/path/test.txt";
        var content = "content";
        var request = new WriteFileRequest 
        { 
            Path = testPath,
            Content = content,
            CreateParents = true
        };

        // Act
        var result = await _service.WriteFileAsync(request, _maxFileSize);

        // Assert
        Assert.True(result.Success);
        
        var fullPath = Path.Combine(_tempWorkspaceRoot, testPath);
        Assert.True(File.Exists(fullPath));
        
        var writtenContent = await File.ReadAllTextAsync(fullPath);
        Assert.Equal(content, writtenContent);
    }

    [Fact]
    public async Task WriteFileAsync_WithNestedPathAndCreateParentsFalse_ReturnsInvalidInputError()
    {
        // Arrange
        var testPath = "nonexistent/path/test.txt";
        var request = new WriteFileRequest 
        { 
            Path = testPath,
            Content = "content",
            CreateParents = false
        };

        // Act
        var result = await _service.WriteFileAsync(request, _maxFileSize);

        // Assert
        Assert.False(result.Success);
        Assert.Equal(ToolErrorCode.InvalidInput, result.Error!.Code);
    }

    [Fact]
    public async Task WriteFileAsync_WithContentExceedingMaxSize_ReturnsInvalidInputError()
    {
        // Arrange
        var maxSize = 100L;
        var largeContent = new string('A', 200);
        var request = new WriteFileRequest 
        { 
            Path = "large.txt",
            Content = largeContent
        };

        // Act
        var result = await _service.WriteFileAsync(request, maxSize);

        // Assert
        Assert.False(result.Success);
        Assert.Equal(ToolErrorCode.InvalidInput, result.Error!.Code);
        Assert.Contains("exceeds maximum allowed size", result.Error.Message);
    }

    [Fact]
    public async Task WriteFileAsync_OverwritesExistingFile()
    {
        // Arrange
        var testPath = "overwrite-test.txt";
        var originalContent = "Original";
        var newContent = "Updated";
        
        await File.WriteAllTextAsync(Path.Combine(_tempWorkspaceRoot, testPath), originalContent);
        
        var request = new WriteFileRequest 
        { 
            Path = testPath,
            Content = newContent
        };

        // Act
        var result = await _service.WriteFileAsync(request, _maxFileSize);

        // Assert
        Assert.True(result.Success);
        
        var writtenContent = await File.ReadAllTextAsync(Path.Combine(_tempWorkspaceRoot, testPath));
        Assert.Equal(newContent, writtenContent);
    }

    [Fact]
    public async Task WriteFileAsync_WithPathOutsideWorkspace_ReturnsPathOutsideWorkspaceError()
    {
        // Arrange
        var request = new WriteFileRequest 
        { 
            Path = "../outside.txt",
            Content = "content"
        };

        // Act
        var result = await _service.WriteFileAsync(request, _maxFileSize);

        // Assert
        Assert.False(result.Success);
        Assert.Equal(ToolErrorCode.PathOutsideWorkspace, result.Error!.Code);
    }

    [Fact]
    public async Task WriteFileAsync_IsAtomic_NoTempFilesLeft()
    {
        // Arrange
        var testPath = "atomic-test.txt";
        var content = "Atomic write test";
        var request = new WriteFileRequest 
        { 
            Path = testPath,
            Content = content
        };

        // Act
        var result = await _service.WriteFileAsync(request, _maxFileSize);

        // Assert
        Assert.True(result.Success);
        
        // Verify no .tmp files exist
        var tempFiles = Directory.GetFiles(_tempWorkspaceRoot, "*.tmp", SearchOption.AllDirectories);
        var hiddenTempFiles = Directory.GetFiles(_tempWorkspaceRoot, ".*.tmp", SearchOption.AllDirectories);
        Assert.Empty(tempFiles);
        Assert.Empty(hiddenTempFiles);
    }

    #endregion
}
