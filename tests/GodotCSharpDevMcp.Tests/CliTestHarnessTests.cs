using System.Diagnostics;
using System.Text.Json;

namespace GodotCSharpDevMcp.Tests;

/// <summary>
/// Smoke tests for CLI test harness.
/// </summary>
public class CliTestHarnessTests : IDisposable
{
    private readonly string _tempWorkspaceRoot;
    private readonly string _serverProjectPath;

    public CliTestHarnessTests()
    {
        // Create a temporary workspace for testing
        _tempWorkspaceRoot = Path.Combine(Path.GetTempPath(), $"godot-mcp-cli-test-{Guid.NewGuid():N}");
        Directory.CreateDirectory(_tempWorkspaceRoot);

        // Get the server project path
        // The test assembly is in: tests/GodotCSharpDevMcp.Tests/bin/Release/net10.0/
        // We need to go up to repo root and then to src/GodotCSharpDevMcp.Server
        var testAssemblyPath = typeof(CliTestHarnessTests).Assembly.Location;
        var testBinDir = Path.GetDirectoryName(testAssemblyPath)!;
        var repoRoot = Path.GetFullPath(Path.Combine(testBinDir, "..", "..", "..", "..", ".."));
        _serverProjectPath = Path.Combine(repoRoot, "src", "GodotCSharpDevMcp.Server");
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
    public async Task CliHarness_ListProjectFiles_ReturnsValidJson()
    {
        // Arrange
        var testFile = Path.Combine(_tempWorkspaceRoot, "test.cs");
        await File.WriteAllTextAsync(testFile, "// Test file");

        // Act
        var result = await RunCliToolAsync("list_project_files", "{}");

        // Assert
        Assert.NotNull(result);
        var jsonDoc = JsonDocument.Parse(result);
        Assert.True(jsonDoc.RootElement.TryGetProperty("entries", out var entries));
        Assert.True(entries.GetArrayLength() > 0);
    }

    [Fact]
    public async Task CliHarness_ReadFile_ReturnsContent()
    {
        // Arrange
        var testFile = Path.Combine(_tempWorkspaceRoot, "test.txt");
        var content = "Hello from CLI test";
        await File.WriteAllTextAsync(testFile, content);

        // Act
        var result = await RunCliToolAsync("read_file", "{\"path\":\"test.txt\"}");

        // Assert
        Assert.NotNull(result);
        var jsonDoc = JsonDocument.Parse(result);
        Assert.True(jsonDoc.RootElement.TryGetProperty("success", out var success));
        Assert.True(success.GetBoolean());
        Assert.True(jsonDoc.RootElement.TryGetProperty("data", out var data));
        Assert.True(data.TryGetProperty("content", out var resultContent));
        Assert.Equal(content, resultContent.GetString());
    }

    [Fact]
    public async Task CliHarness_WriteAndReadSequence_WorksCorrectly()
    {
        // Arrange
        var fileName = "new-file.txt";
        var content = "CLI harness test content";
        var writeRequest = $"{{\"path\":\"{fileName}\",\"content\":\"{content}\"}}";

        // Act - Write
        var writeResult = await RunCliToolAsync("write_file", writeRequest);

        // Assert - Write
        Assert.NotNull(writeResult);
        var writeDoc = JsonDocument.Parse(writeResult);
        Assert.True(writeDoc.RootElement.TryGetProperty("success", out var writeSuccess));
        Assert.True(writeSuccess.GetBoolean());

        // Act - Read
        var readRequest = $"{{\"path\":\"{fileName}\"}}";
        var readResult = await RunCliToolAsync("read_file", readRequest);

        // Assert - Read
        Assert.NotNull(readResult);
        var readDoc = JsonDocument.Parse(readResult);
        Assert.True(readDoc.RootElement.TryGetProperty("success", out var readSuccess));
        Assert.True(readSuccess.GetBoolean());
        Assert.True(readDoc.RootElement.TryGetProperty("data", out var data));
        Assert.True(data.TryGetProperty("content", out var resultContent));
        Assert.Equal(content, resultContent.GetString());
    }

    [Fact]
    public async Task CliHarness_WithLogFile_WritesOutputToFile()
    {
        // Arrange
        var logFile = Path.Combine(_tempWorkspaceRoot, "test-output.log");
        var testFile = Path.Combine(_tempWorkspaceRoot, "test.txt");
        await File.WriteAllTextAsync(testFile, "test content");

        // Act
        var result = await RunCliToolAsync("read_file", "{\"path\":\"test.txt\"}", logFile);

        // Assert
        Assert.NotNull(result);
        Assert.True(File.Exists(logFile));
        var logContent = await File.ReadAllTextAsync(logFile);
        Assert.Equal(result, logContent);
    }

    [Fact]
    public async Task CliHarness_InvalidToolName_ReturnsError()
    {
        // Act & Assert
        var exception = await Assert.ThrowsAnyAsync<Exception>(async () =>
        {
            await RunCliToolAsync("invalid_tool", "{}");
        });

        // The CLI harness should fail with a non-zero exit code when the tool is not found
        Assert.IsType<InvalidOperationException>(exception);
        Assert.Contains("CLI harness failed", exception.Message);
    }

    [Fact]
    public async Task CliHarness_MalformedToolNameWithConsecutiveUnderscores_HandledGracefully()
    {
        // Arrange - Test that consecutive underscores are filtered out correctly
        var testFile = Path.Combine(_tempWorkspaceRoot, "test.txt");
        await File.WriteAllTextAsync(testFile, "test");

        // Act - Consecutive underscores should be filtered, making this equivalent to list_project_files
        var result = await RunCliToolAsync("list__project__files", "{}");

        // Assert - Should work correctly (underscores filtered out)
        Assert.NotNull(result);
        var jsonDoc = JsonDocument.Parse(result);
        Assert.True(jsonDoc.RootElement.TryGetProperty("entries", out var entries));
        // Should find at least the test.txt file
        Assert.True(entries.GetArrayLength() > 0);
    }

    private async Task<string> RunCliToolAsync(string toolName, string jsonInput, string? logFile = null)
    {
        var args = new List<string>
        {
            "run",
            "--project",
            _serverProjectPath,
            "--configuration",
            "Release",
            "--no-build",
            "--",
            "--test",
            toolName,
            jsonInput
        };

        if (logFile != null)
        {
            args.Add(logFile);
        }

        var startInfo = new ProcessStartInfo
        {
            FileName = "dotnet",
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
            WorkingDirectory = _tempWorkspaceRoot
        };

        // Add arguments without shell escaping
        foreach (var arg in args)
        {
            startInfo.ArgumentList.Add(arg);
        }

        // Set environment variable for workspace root
        startInfo.Environment["GODOT_WORKSPACE_ROOT"] = _tempWorkspaceRoot;

        using var process = new Process { StartInfo = startInfo };
        process.Start();

        var output = await process.StandardOutput.ReadToEndAsync();
        var error = await process.StandardError.ReadToEndAsync();

        await process.WaitForExitAsync();

        if (process.ExitCode != 0)
        {
            throw new InvalidOperationException($"CLI harness failed with exit code {process.ExitCode}. Error: {error}");
        }

        return output.Trim();
    }
}
