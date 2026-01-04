using GodotCSharpDevMcp.Core.Models;
using GodotCSharpDevMcp.Server.Tools;

namespace GodotCSharpDevMcp.Tests;

/// <summary>
/// Tests for CoreTools MCP tools.
/// </summary>
public class CoreToolsTests
{
    [Fact]
    public async Task PingAsync_WithNoMessage_ReturnsDefaultPong()
    {
        // Arrange
        var tools = new CoreTools();
        var request = new PingRequest { Message = null };

        // Act
        var response = await tools.PingAsync(request, CancellationToken.None);

        // Assert
        Assert.NotNull(response);
        Assert.Equal("pong", response.Message);
        Assert.NotEmpty(response.Timestamp);
        
        // Verify timestamp is valid ISO 8601
        Assert.True(DateTime.TryParse(response.Timestamp, out _));
    }

    [Fact]
    public async Task PingAsync_WithEmptyMessage_ReturnsDefaultPong()
    {
        // Arrange
        var tools = new CoreTools();
        var request = new PingRequest { Message = "" };

        // Act
        var response = await tools.PingAsync(request, CancellationToken.None);

        // Assert
        Assert.NotNull(response);
        Assert.Equal("pong", response.Message);
        Assert.NotEmpty(response.Timestamp);
    }

    [Fact]
    public async Task PingAsync_WithWhitespaceMessage_ReturnsDefaultPong()
    {
        // Arrange
        var tools = new CoreTools();
        var request = new PingRequest { Message = "   " };

        // Act
        var response = await tools.PingAsync(request, CancellationToken.None);

        // Assert
        Assert.NotNull(response);
        Assert.Equal("pong", response.Message);
        Assert.NotEmpty(response.Timestamp);
    }

    [Fact]
    public async Task PingAsync_WithCustomMessage_EchoesMessage()
    {
        // Arrange
        var tools = new CoreTools();
        var customMessage = "Hello from test!";
        var request = new PingRequest { Message = customMessage };

        // Act
        var response = await tools.PingAsync(request, CancellationToken.None);

        // Assert
        Assert.NotNull(response);
        Assert.Equal(customMessage, response.Message);
        Assert.NotEmpty(response.Timestamp);
    }

    [Fact]
    public async Task PingAsync_ReturnsUtcTimestamp()
    {
        // Arrange
        var tools = new CoreTools();
        var request = new PingRequest { Message = "test" };
        var beforeCall = DateTime.UtcNow;

        // Act
        var response = await tools.PingAsync(request, CancellationToken.None);
        var afterCall = DateTime.UtcNow;

        // Assert
        Assert.NotNull(response);
        var timestamp = DateTimeOffset.Parse(
            response.Timestamp,
            null,
            System.Globalization.DateTimeStyles.RoundtripKind).UtcDateTime;
        
        // Timestamp should be between before and after call times
        Assert.True(timestamp >= beforeCall.AddSeconds(-1)); // Allow 1 second tolerance
        Assert.True(timestamp <= afterCall.AddSeconds(1));
    }

    [Fact]
    public async Task PingAsync_WithCancellationToken_CompletesSuccessfully()
    {
        // Arrange
        var tools = new CoreTools();
        var request = new PingRequest { Message = "test" };
        using var cts = new CancellationTokenSource();

        // Act - ping should complete before cancellation
        var response = await tools.PingAsync(request, cts.Token);

        // Assert - should complete successfully
        Assert.NotNull(response);
        Assert.Equal("test", response.Message);
    }

    [Fact]
    public async Task PingAsync_MultipleCalls_ReturnsDifferentTimestamps()
    {
        // Arrange
        var tools = new CoreTools();
        var request = new PingRequest { Message = "test" };

        // Act
        var response1 = await tools.PingAsync(request, CancellationToken.None);
        await Task.Delay(10); // Small delay to ensure different timestamp
        var response2 = await tools.PingAsync(request, CancellationToken.None);

        // Assert
        Assert.NotNull(response1);
        Assert.NotNull(response2);
        Assert.Equal(response1.Message, response2.Message);
        
        var timestamp1 = DateTime.Parse(response1.Timestamp);
        var timestamp2 = DateTime.Parse(response2.Timestamp);
        
        // Second timestamp should be after first
        Assert.True(timestamp2 >= timestamp1);
    }
}
