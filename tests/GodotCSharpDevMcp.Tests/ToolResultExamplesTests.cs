using System.Text.Json;
using GodotCSharpDevMcp.Core;

namespace GodotCSharpDevMcp.Tests;

/// <summary>
/// Tests for ToolResultExamples to verify correct usage patterns.
/// </summary>
public class ToolResultExamplesTests
{
    [Fact]
    public void GetFileContents_WithValidPath_ReturnsSuccess()
    {
        // Act
        var result = ToolResultExamples.GetFileContents("/valid/path.txt");

        // Assert
        Assert.True(result.Success);
        Assert.NotNull(result.Data);
        Assert.Null(result.Error);
    }

    [Fact]
    public void GetFileContents_WithEmptyPath_ReturnsInvalidInputError()
    {
        // Act
        var result = ToolResultExamples.GetFileContents("");

        // Assert
        Assert.False(result.Success);
        Assert.Null(result.Data);
        Assert.NotNull(result.Error);
        Assert.Equal(ToolErrorCode.InvalidInput, result.Error.Code);
        Assert.Contains("empty", result.Error.Message);
    }

    [Fact]
    public void GetFileContents_WithPathTraversal_ReturnsPathOutsideWorkspaceError()
    {
        // Act
        var result = ToolResultExamples.GetFileContents("../../../etc/passwd");

        // Assert
        Assert.False(result.Success);
        Assert.Null(result.Data);
        Assert.NotNull(result.Error);
        Assert.Equal(ToolErrorCode.PathOutsideWorkspace, result.Error.Code);
        Assert.Contains("traversal", result.Error.Message);
    }

    [Fact]
    public void WriteFile_InReadOnlyMode_ReturnsReadOnlyModeError()
    {
        // Act
        var result = ToolResultExamples.WriteFile("/path/file.txt", "content", readOnlyMode: true);

        // Assert
        Assert.False(result.Success);
        Assert.NotNull(result.Error);
        Assert.Equal(ToolErrorCode.ReadOnlyMode, result.Error.Code);
        Assert.Contains("read-only", result.Error.Message);
    }

    [Fact]
    public void WriteFile_WithWriteAllowed_ReturnsSuccess()
    {
        // Act
        var result = ToolResultExamples.WriteFile("/path/file.txt", "content", readOnlyMode: false);

        // Assert
        Assert.True(result.Success);
        Assert.Null(result.Error);
    }

    [Fact]
    public void RunBuild_WhenBuildFails_ReturnsExternalToolFailedError()
    {
        // Act
        var result = ToolResultExamples.RunBuild("/project/path");

        // Assert
        Assert.False(result.Success);
        Assert.Null(result.Data);
        Assert.NotNull(result.Error);
        Assert.Equal(ToolErrorCode.ExternalToolFailed, result.Error.Code);
        Assert.Contains("Build failed", result.Error.Message);
    }

    [Fact]
    public void GetScene_WhenSceneNotFound_ReturnsNotFoundError()
    {
        // Act
        var result = ToolResultExamples.GetScene("nonexistent");

        // Assert
        Assert.False(result.Success);
        Assert.Null(result.Data);
        Assert.NotNull(result.Error);
        Assert.Equal(ToolErrorCode.NotFound, result.Error.Code);
        Assert.Contains("not found", result.Error.Message);
    }

    [Fact]
    public void ErrorResults_SerializeCorrectly()
    {
        // Arrange
        var result = ToolResultExamples.GetFileContents("");

        // Act
        var json = JsonSerializer.Serialize(result);
        var deserialized = JsonSerializer.Deserialize<JsonDocument>(json);

        // Assert
        Assert.NotNull(deserialized);
        Assert.False(deserialized.RootElement.GetProperty("success").GetBoolean());
        Assert.True(deserialized.RootElement.TryGetProperty("error", out var errorElement));
        Assert.Equal("InvalidInput", errorElement.GetProperty("code").GetString());
        Assert.True(errorElement.TryGetProperty("message", out _));
        Assert.True(errorElement.TryGetProperty("details", out _));
    }
}
