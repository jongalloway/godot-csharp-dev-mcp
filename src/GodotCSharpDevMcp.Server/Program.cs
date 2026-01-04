using GodotCSharpDevMcp.Core.Configuration;
using GodotCSharpDevMcp.Core.Services;
using GodotCSharpDevMcp.Server;
using GodotCSharpDevMcp.Server.Tools;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

// Check if running in CLI test mode
if (args.Length > 0 && args[0] == "--test")
{
    var testArgs = args.Skip(1).ToArray();
    var exitCode = await CliTestHarness.RunAsync(testArgs);
    Environment.Exit(exitCode);
}

var builder = Host.CreateApplicationBuilder(args);

builder.Logging.AddConsole(options =>
{
    options.LogToStandardErrorThreshold = LogLevel.Trace;
});

// Get workspace root from environment variable or use current directory
var workspaceRoot = Environment.GetEnvironmentVariable("GODOT_WORKSPACE_ROOT")
    ?? Directory.GetCurrentDirectory();

// Get read-only mode from environment variable
var isReadOnly = bool.TryParse(
    Environment.GetEnvironmentVariable("GODOT_WORKSPACE_READONLY"),
    out var readOnly) && readOnly;

// Get max file size from environment variable or use default
var maxFileSizeBytes = long.TryParse(
    Environment.GetEnvironmentVariable("GODOT_MAX_FILE_SIZE_BYTES"),
    out var maxSize) ? maxSize : ServerConfiguration.DefaultMaxFileSizeBytes;

// Create server configuration
var serverConfiguration = new ServerConfiguration
{
    WorkspaceRoot = workspaceRoot,
    ReadOnlyMode = isReadOnly,
    MaxFileSizeBytes = maxFileSizeBytes
};

// Validate configuration
serverConfiguration.Validate();

// Register services
builder.Services.AddSingleton(serverConfiguration);
builder.Services.AddSingleton<IFileSystemService>(
    new FileSystemService(workspaceRoot, isReadOnly));

builder.Services.AddMcpServer()
    .WithStdioServerTransport()
    .WithTools<CoreTools>()
    .WithTools<FileSystemTools>();

await builder.Build().RunAsync();
