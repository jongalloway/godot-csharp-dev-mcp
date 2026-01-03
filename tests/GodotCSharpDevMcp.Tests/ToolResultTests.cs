using System.Text.Json;
using GodotCSharpDevMcp.Core;

namespace GodotCSharpDevMcp.Tests;

/// <summary>
/// Tests for ToolResult envelope and error handling.
/// </summary>
public class ToolResultTests
{
    private sealed record TestData(int Value);

    [Fact]
    public void ToolResult_Ok_CreatesSuccessResult()
    {
        // Arrange
        var data = new TestData(42);

        // Act
        var result = ToolResult<TestData>.Ok(data);

        // Assert
        Assert.True(result.Success);
        Assert.NotNull(result.Data);
        Assert.Null(result.Error);
        Assert.Equal(42, result.Data.Value);
    }

    [Fact]
    public void ToolResult_Fail_WithErrorCode_CreatesFailureResult()
    {
        // Arrange
        var code = ToolErrorCode.InvalidInput;
        var message = "Invalid parameter value";

        // Act
        var result = ToolResult<object>.Fail(code, message);

        // Assert
        Assert.False(result.Success);
        Assert.Null(result.Data);
        Assert.NotNull(result.Error);
        Assert.Equal(code, result.Error.Code);
        Assert.Equal(message, result.Error.Message);
        Assert.Null(result.Error.Details);
    }

    [Fact]
    public void ToolResult_Fail_WithErrorCodeAndDetails_CreatesFailureResultWithDetails()
    {
        // Arrange
        var code = ToolErrorCode.PathOutsideWorkspace;
        var message = "Path is outside workspace";
        var details = new { Path = "/forbidden/path", Workspace = "/allowed/path" };

        // Act
        var result = ToolResult<object>.Fail(code, message, details);

        // Assert
        Assert.False(result.Success);
        Assert.Null(result.Data);
        Assert.NotNull(result.Error);
        Assert.Equal(code, result.Error.Code);
        Assert.Equal(message, result.Error.Message);
        Assert.NotNull(result.Error.Details);
    }

    [Fact]
    public void ToolResult_Fail_WithToolError_CreatesFailureResult()
    {
        // Arrange
        var error = ToolError.Create(ToolErrorCode.NotFound, "Resource not found");

        // Act
        var result = ToolResult<object>.Fail(error);

        // Assert
        Assert.False(result.Success);
        Assert.Null(result.Data);
        Assert.Equal(error, result.Error);
    }

    [Fact]
    public void ToolResult_Fail_WithException_CreatesFailureResult()
    {
        // Arrange
        var exception = new InvalidOperationException("Test exception");

        // Act
        var result = ToolResult<object>.Fail(exception);

        // Assert
        Assert.False(result.Success);
        Assert.Null(result.Data);
        Assert.NotNull(result.Error);
        Assert.Equal(ToolErrorCode.InternalError, result.Error.Code);
        Assert.Equal("Test exception", result.Error.Message);
        Assert.Null(result.Error.Details);
    }

    [Fact]
    public void ToolResult_Fail_WithExceptionAndStackTrace_IncludesStackTrace()
    {
        // Arrange
        Exception exception;
        try
        {
            throw new InvalidOperationException("Test exception");
        }
        catch (Exception ex)
        {
            exception = ex;
        }

        // Act
        var result = ToolResult<object>.Fail(exception, includeStackTrace: true);

        // Assert
        Assert.False(result.Success);
        Assert.Null(result.Data);
        Assert.NotNull(result.Error);
        Assert.Equal(ToolErrorCode.InternalError, result.Error.Code);
        Assert.Equal("Test exception", result.Error.Message);
        Assert.NotNull(result.Error.Details);
    }

    [Fact]
    public void ToolResult_Ok_Serializes_Correctly()
    {
        // Arrange
        var data = new { Name = "Test", Value = 123 };
        var result = ToolResult<object>.Ok(data);

        // Act
        var json = JsonSerializer.Serialize(result);
        var deserialized = JsonSerializer.Deserialize<JsonDocument>(json);

        // Assert
        Assert.NotNull(deserialized);
        Assert.True(deserialized.RootElement.GetProperty("success").GetBoolean());
        Assert.True(deserialized.RootElement.TryGetProperty("data", out var dataElement));
        Assert.Equal("Test", dataElement.GetProperty("Name").GetString());
        Assert.Equal(123, dataElement.GetProperty("Value").GetInt32());
        Assert.False(deserialized.RootElement.TryGetProperty("error", out _));
    }

    [Fact]
    public void ToolResult_Fail_Serializes_Correctly()
    {
        // Arrange
        var result = ToolResult<object>.Fail(
            ToolErrorCode.ReadOnlyMode,
            "Cannot write in read-only mode",
            new { Operation = "write_file" });

        // Act
        var json = JsonSerializer.Serialize(result);
        var deserialized = JsonSerializer.Deserialize<JsonDocument>(json);

        // Assert
        Assert.NotNull(deserialized);
        Assert.False(deserialized.RootElement.GetProperty("success").GetBoolean());
        Assert.True(deserialized.RootElement.TryGetProperty("error", out var errorElement));
        Assert.Equal("ReadOnlyMode", errorElement.GetProperty("code").GetString());
        Assert.Equal("Cannot write in read-only mode", errorElement.GetProperty("message").GetString());
        Assert.True(errorElement.TryGetProperty("details", out var detailsElement));
        Assert.Equal("write_file", detailsElement.GetProperty("Operation").GetString());
        Assert.False(deserialized.RootElement.TryGetProperty("data", out _));
    }

    [Fact]
    public void ToolError_AllErrorCodes_HaveCorrectFormat()
    {
        // Arrange & Act
        var errorCodes = Enum.GetValues<ToolErrorCode>();

        // Assert
        foreach (var code in errorCodes)
        {
            var error = ToolError.Create(code, $"Test message for {code}");
            Assert.Equal(code, error.Code);
            Assert.NotEmpty(error.Message);

            // Verify serialization produces expected format
            var json = JsonSerializer.Serialize(error);
            var deserialized = JsonSerializer.Deserialize<JsonDocument>(json);
            Assert.NotNull(deserialized);

            // Code should be serialized as string (enum name)
            var codeStr = deserialized.RootElement.GetProperty("code").GetString();
            Assert.Equal(code.ToString(), codeStr);
        }
    }

    [Fact]
    public void ToolError_WithoutDetails_DoesNotSerializeDetails()
    {
        // Arrange
        var error = ToolError.Create(ToolErrorCode.NotFound, "Not found");

        // Act
        var json = JsonSerializer.Serialize(error);
        var deserialized = JsonSerializer.Deserialize<JsonDocument>(json);

        // Assert
        Assert.NotNull(deserialized);
        Assert.False(deserialized.RootElement.TryGetProperty("details", out _));
    }

    [Fact]
    public void ToolError_FromException_WithoutStackTrace_DoesNotIncludeStackTrace()
    {
        // Arrange
        var exception = new InvalidOperationException("Test error");

        // Act
        var error = ToolError.FromException(exception, includeStackTrace: false);
        var json = JsonSerializer.Serialize(error);
        var deserialized = JsonSerializer.Deserialize<JsonDocument>(json);

        // Assert
        Assert.NotNull(deserialized);
        Assert.Equal(ToolErrorCode.InternalError, error.Code);
        Assert.Equal("Test error", error.Message);
        Assert.False(deserialized.RootElement.TryGetProperty("details", out _));
    }

    [Fact]
    public void ToolError_FromException_WithStackTrace_IncludesStackTrace()
    {
        // Arrange
        Exception exception;
        try
        {
            throw new InvalidOperationException("Test error");
        }
        catch (Exception ex)
        {
            exception = ex;
        }

        // Act
        var error = ToolError.FromException(exception, includeStackTrace: true);
        var json = JsonSerializer.Serialize(error);
        var deserialized = JsonSerializer.Deserialize<JsonDocument>(json);

        // Assert
        Assert.NotNull(deserialized);
        Assert.Equal(ToolErrorCode.InternalError, error.Code);
        Assert.Equal("Test error", error.Message);
        Assert.True(deserialized.RootElement.TryGetProperty("details", out var detailsElement));
        Assert.True(detailsElement.TryGetProperty("StackTrace", out _));
    }
}
