using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using GodotCSharpDevMcp.Core.Configuration;
using GodotCSharpDevMcp.Core.Services;
using GodotCSharpDevMcp.Server.Tools;

namespace GodotCSharpDevMcp.Server;

/// <summary>
/// CLI test harness for local development and smoke testing without requiring an MCP client.
/// </summary>
public static class CliTestHarness
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    /// <summary>
    /// Runs the CLI test harness.
    /// </summary>
    /// <param name="args">Command-line arguments.</param>
    /// <returns>Exit code (0 for success, non-zero for error).</returns>
    public static async Task<int> RunAsync(string[] args)
    {
        try
        {
            // Parse arguments
            if (args.Length < 2)
            {
                PrintUsage();
                return 1;
            }

            var toolName = args[0];
            var jsonInput = args[1];
            string? logFile = args.Length > 2 ? args[2] : null;

            // Initialize services (same as main server)
            var workspaceRoot = Environment.GetEnvironmentVariable("GODOT_WORKSPACE_ROOT")
                ?? Directory.GetCurrentDirectory();

            var isReadOnly = bool.TryParse(
                Environment.GetEnvironmentVariable("GODOT_WORKSPACE_READONLY"),
                out var readOnly) && readOnly;

            var maxFileSizeBytes = long.TryParse(
                Environment.GetEnvironmentVariable("GODOT_MAX_FILE_SIZE_BYTES"),
                out var maxSize) ? maxSize : ServerConfiguration.DefaultMaxFileSizeBytes;

            var serverConfiguration = new ServerConfiguration
            {
                WorkspaceRoot = workspaceRoot,
                ReadOnlyMode = isReadOnly,
                MaxFileSizeBytes = maxFileSizeBytes
            };

            serverConfiguration.Validate();

            var fileSystemService = new FileSystemService(workspaceRoot, isReadOnly);
            var tools = new FileSystemTools(fileSystemService, serverConfiguration);

            // Invoke the tool
            var result = await InvokeToolAsync(tools, toolName, jsonInput);

            // Serialize result
            var output = JsonSerializer.Serialize(result, JsonOptions);

            // Print to stdout
            Console.WriteLine(output);

            // Optionally write to log file
            if (logFile != null)
            {
                // Validate log file path to prevent path traversal attacks
                var logFilePath = ValidateLogFilePath(logFile, workspaceRoot);
                await File.WriteAllTextAsync(logFilePath, output);
            }

            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Error: {ex.Message}");
            return 1;
        }
    }

    private static async Task<object> InvokeToolAsync(FileSystemTools tools, string toolName, string jsonInput)
    {
        // Map CLI tool names to method names (snake_case -> PascalCase)
        var methodName = ConvertToolNameToMethodName(toolName);

        // Find the method (explicitly restrict to public instance methods)
        var method = typeof(FileSystemTools).GetMethod(methodName, System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
        if (method == null)
        {
            throw new InvalidOperationException($"Tool '{toolName}' not found. Available tools: list_project_files, read_file, write_file");
        }

        // Get the request parameter type and validate method signature
        var parameters = method.GetParameters();
        if (parameters.Length != 2 || parameters[1].ParameterType != typeof(CancellationToken))
        {
            throw new InvalidOperationException($"Tool '{toolName}' does not have the expected signature (request, CancellationToken)");
        }

        var requestType = parameters[0].ParameterType;

        // Deserialize JSON input to request object
        var request = JsonSerializer.Deserialize(jsonInput, requestType, JsonOptions);
        if (request == null)
        {
            throw new InvalidOperationException("Failed to deserialize request");
        }

        // Invoke the method
        var resultTask = method.Invoke(tools, new[] { request, CancellationToken.None });
        if (resultTask is Task task)
        {
            await task.ConfigureAwait(false);
            var resultProperty = task.GetType().GetProperty("Result");
            return resultProperty?.GetValue(task) ?? new { };
        }

        return resultTask ?? new { };
    }

    private static string ConvertToolNameToMethodName(string toolName)
    {
        // Convert snake_case to PascalCase + Async suffix
        // list_project_files -> ListProjectFilesAsync
        var parts = toolName.Split('_');
        var pascalCase = string.Concat(parts
            .Where(p => !string.IsNullOrEmpty(p))
            .Select(p => char.ToUpper(p[0]) + p.Substring(1)));
        return pascalCase + "Async";
    }

    /// <summary>
    /// Validates the log file path to prevent path traversal attacks.
    /// Ensures the log file is within the workspace root or is an absolute path outside workspace.
    /// </summary>
    private static string ValidateLogFilePath(string logFile, string workspaceRoot)
    {
        // If the log file path is absolute, use it as-is (user has explicit intent)
        if (Path.IsPathFullyQualified(logFile))
        {
            return Path.GetFullPath(logFile);
        }

        // For relative paths, resolve against workspace root to prevent traversal
        var absoluteLogPath = Path.GetFullPath(logFile, workspaceRoot);
        
        // Normalize paths for comparison
        var normalizedWorkspace = Path.GetFullPath(workspaceRoot).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        var normalizedLog = Path.GetFullPath(absoluteLogPath).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);

        // Ensure the log file is within workspace when using relative paths
        if (!normalizedLog.StartsWith(normalizedWorkspace + Path.DirectorySeparatorChar, StringComparison.Ordinal) &&
            !normalizedLog.Equals(normalizedWorkspace, StringComparison.Ordinal))
        {
            throw new InvalidOperationException($"Log file path '{logFile}' attempts to write outside workspace root. Use an absolute path if this is intentional.");
        }

        return absoluteLogPath;
    }

    private static void PrintUsage()
    {
        Console.WriteLine("Godot C# Dev MCP Server - CLI Test Harness");
        Console.WriteLine();
        Console.WriteLine("Usage:");
        Console.WriteLine("  dotnet run --project src/GodotCSharpDevMcp.Server -- --test <tool_name> <json_input> [log_file]");
        Console.WriteLine();
        Console.WriteLine("Arguments:");
        Console.WriteLine("  tool_name   Name of the tool to invoke (e.g., list_project_files)");
        Console.WriteLine("  json_input  JSON input for the tool (use single quotes to wrap)");
        Console.WriteLine("  log_file    Optional path to write output log");
        Console.WriteLine();
        Console.WriteLine("Examples:");
        Console.WriteLine("  dotnet run -- --test list_project_files '{\"includePatterns\":[\"**/*.cs\"]}'");
        Console.WriteLine("  dotnet run -- --test read_file '{\"path\":\"test.txt\"}'");
        Console.WriteLine();
        Console.WriteLine("Environment Variables:");
        Console.WriteLine("  GODOT_WORKSPACE_ROOT       Workspace root path (default: current directory)");
        Console.WriteLine("  GODOT_WORKSPACE_READONLY   Enable read-only mode (default: false)");
        Console.WriteLine("  GODOT_MAX_FILE_SIZE_BYTES  Maximum file size in bytes (default: 10485760)");
    }
}
