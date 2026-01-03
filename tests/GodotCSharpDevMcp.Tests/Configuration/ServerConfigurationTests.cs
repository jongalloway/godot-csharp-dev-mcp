using GodotCSharpDevMcp.Core.Configuration;

namespace GodotCSharpDevMcp.Tests.Configuration;

public class ServerConfigurationTests
{
    [Fact]
    public void Validate_WithValidConfiguration_DoesNotThrow()
    {
        // Arrange
        var tempDir = Path.GetTempPath();
        var config = new ServerConfiguration
        {
            WorkspaceRoot = tempDir
        };

        // Act & Assert - should not throw
        config.Validate();
    }

    [Fact]
    public void Validate_WithEmptyWorkspaceRoot_ThrowsArgumentException()
    {
        // Arrange
        var config = new ServerConfiguration
        {
            WorkspaceRoot = ""
        };

        // Act & Assert
        var exception = Assert.Throws<ArgumentException>(() => config.Validate());
        Assert.Contains("WorkspaceRoot is required", exception.Message);
    }

    [Fact]
    public void Validate_WithRelativeWorkspaceRoot_ThrowsArgumentException()
    {
        // Arrange
        var config = new ServerConfiguration
        {
            WorkspaceRoot = "relative/path"
        };

        // Act & Assert
        var exception = Assert.Throws<ArgumentException>(() => config.Validate());
        Assert.Contains("must be an absolute path", exception.Message);
    }

    [Fact]
    public void Validate_WithNonExistentWorkspaceRoot_ThrowsArgumentException()
    {
        // Arrange
        var nonExistentPath = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        var config = new ServerConfiguration
        {
            WorkspaceRoot = nonExistentPath
        };

        // Act & Assert
        var exception = Assert.Throws<ArgumentException>(() => config.Validate());
        Assert.Contains("does not exist", exception.Message);
    }

    [Fact]
    public void Validate_WithNegativeMaxFileSize_ThrowsArgumentException()
    {
        // Arrange
        var tempDir = Path.GetTempPath();
        var config = new ServerConfiguration
        {
            WorkspaceRoot = tempDir,
            MaxFileSizeBytes = -1
        };

        // Act & Assert
        var exception = Assert.Throws<ArgumentException>(() => config.Validate());
        Assert.Contains("must be positive", exception.Message);
    }

    [Fact]
    public void DefaultMaxFileSizeBytes_Is10MB()
    {
        // Assert
        Assert.Equal(10 * 1024 * 1024, ServerConfiguration.DefaultMaxFileSizeBytes);
    }

    [Fact]
    public void ReadOnlyMode_DefaultsToFalse()
    {
        // Arrange
        var tempDir = Path.GetTempPath();
        var config = new ServerConfiguration
        {
            WorkspaceRoot = tempDir
        };

        // Assert
        Assert.False(config.ReadOnlyMode);
    }

    [Fact]
    public void MaxFileSizeBytes_DefaultsToDefaultValue()
    {
        // Arrange
        var tempDir = Path.GetTempPath();
        var config = new ServerConfiguration
        {
            WorkspaceRoot = tempDir
        };

        // Assert
        Assert.Equal(ServerConfiguration.DefaultMaxFileSizeBytes, config.MaxFileSizeBytes);
    }
}
