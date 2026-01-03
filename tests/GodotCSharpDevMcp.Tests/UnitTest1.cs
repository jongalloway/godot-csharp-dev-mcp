namespace GodotCSharpDevMcp.Tests;

/// <summary>
/// Smoke tests to verify basic infrastructure.
/// </summary>
public class SmokeTests
{
    [Fact]
    public void CoreLibrary_CanBeReferenced()
    {
        // Arrange & Act
        var greeting = Core.CorePlaceholder.GetGreeting();

        // Assert
        Assert.NotNull(greeting);
        Assert.NotEmpty(greeting);
        Assert.Contains("Godot", greeting);
    }

    [Fact]
    public void TestInfrastructure_IsWorking()
    {
        // Arrange
        var expected = 42;

        // Act
        var actual = 42;

        // Assert
        Assert.Equal(expected, actual);
    }
}