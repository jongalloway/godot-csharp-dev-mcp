using System.ComponentModel;
using GodotCSharpDevMcp.Core.Models;
using ModelContextProtocol.Server;

namespace GodotCSharpDevMcp.Server.Tools;

/// <summary>
/// MCP tools for core server operations like health checks and diagnostics.
/// </summary>
public sealed class CoreTools
{
    /// <summary>
    /// Simple ping tool for smoke testing and server health checks.
    /// </summary>
    [McpServerTool]
    [Description("Simple health check tool that echoes a message and returns the server timestamp. " +
                 "Useful for testing server connectivity and basic request/response flow.")]
    public Task<PingResponse> PingAsync(
        PingRequest request,
        CancellationToken cancellationToken = default)
    {
        var response = new PingResponse
        {
            Message = string.IsNullOrWhiteSpace(request.Message) ? "pong" : request.Message,
            Timestamp = DateTime.UtcNow.ToString("O")
        };

        return Task.FromResult(response);
    }
}
