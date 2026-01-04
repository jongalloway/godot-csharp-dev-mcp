using GodotCSharpDevMcp.Core.Services;
using GodotCSharpDevMcp.Server.Tools;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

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

// Register services
builder.Services.AddSingleton<IFileSystemService>(
    new FileSystemService(workspaceRoot, isReadOnly));

builder.Services.AddMcpServer()
    .WithStdioServerTransport()
    .WithTools<FileSystemTools>();

await builder.Build().RunAsync();
