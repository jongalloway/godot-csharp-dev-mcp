namespace GodotCSharpDevMcp.Core;

/// <summary>
/// Example demonstrating how to use ToolResult and ToolError in tool implementations.
/// This is a reference implementation showing best practices for error handling.
/// </summary>
public static class ToolResultExamples
{
    /// <summary>
    /// Example: Successful operation returning data
    /// </summary>
    public static ToolResult<string> GetFileContents(string path)
    {
        // In a real implementation, this would read from the filesystem
        if (string.IsNullOrWhiteSpace(path))
        {
            return ToolResult<string>.Fail(
                ToolErrorCode.InvalidInput,
                "Path cannot be empty",
                new { ParameterName = nameof(path) });
        }

        if (path.Contains(".."))
        {
            return ToolResult<string>.Fail(
                ToolErrorCode.PathOutsideWorkspace,
                "Path traversal is not allowed",
                new { RequestedPath = path });
        }

        // Simulate successful read
        return ToolResult<string>.Ok("File contents here");
    }

    /// <summary>
    /// Example: Handling exceptions
    /// </summary>
    public static ToolResult<bool> WriteFile(string path, string content, bool readOnlyMode)
    {
        try
        {
            if (readOnlyMode)
            {
                return ToolResult<bool>.Fail(
                    ToolErrorCode.ReadOnlyMode,
                    "Cannot write file in read-only mode",
                    new { Operation = "write_file", Path = path });
            }

            // Simulate write operation
            // File.WriteAllText(path, content);

            return ToolResult<bool>.Ok(true);
        }
        catch (Exception ex)
        {
            // Convert exception to stable error shape
            // Stack trace inclusion controlled by configuration
            return ToolResult<bool>.Fail(ex, includeStackTrace: false);
        }
    }

    /// <summary>
    /// Example: External tool execution
    /// </summary>
    public static ToolResult<string> RunBuild(string projectPath)
    {
        // Simulate external tool failure
        var exitCode = 1;
        var errorOutput = "MSBuild failed: missing reference";

        if (exitCode != 0)
        {
            return ToolResult<string>.Fail(
                ToolErrorCode.ExternalToolFailed,
                "Build failed",
                new
                {
                    Tool = "MSBuild",
                    ExitCode = exitCode,
                    ErrorOutput = errorOutput,
                    ProjectPath = projectPath
                });
        }

        return ToolResult<string>.Ok("Build succeeded");
    }

    /// <summary>
    /// Example: Resource not found
    /// </summary>
    public static ToolResult<object> GetScene(string sceneName)
    {
        // Simulate scene lookup
        var exists = false;

        if (!exists)
        {
            return ToolResult<object>.Fail(
                ToolErrorCode.NotFound,
                $"Scene '{sceneName}' not found in project",
                new { SceneName = sceneName });
        }

        return ToolResult<object>.Ok(new { Name = sceneName, Path = $"scenes/{sceneName}.tscn" });
    }
}
