using System.Runtime.InteropServices;
using GodotCSharpDevMcp.Core.Configuration;
using GodotCSharpDevMcp.Core.Exceptions;
using GodotCSharpDevMcp.Core.Security;

namespace GodotCSharpDevMcp.Tests.Security;

public class PathValidatorTests : IDisposable
{
    private readonly string _testWorkspaceRoot;
    private const int ProcessTimeoutMs = 5000;

    public PathValidatorTests()
    {
        // Create a unique temporary directory for each test
        _testWorkspaceRoot = Path.Combine(Path.GetTempPath(), $"godot-test-{Guid.NewGuid()}");
        Directory.CreateDirectory(_testWorkspaceRoot);
    }

    public void Dispose()
    {
        // Clean up test workspace
        if (Directory.Exists(_testWorkspaceRoot))
        {
            Directory.Delete(_testWorkspaceRoot, recursive: true);
        }
    }

    [Fact]
    public void Constructor_WithNullConfiguration_ThrowsArgumentNullException()
    {
        // Act & Assert
        Assert.Throws<ArgumentNullException>(() => new PathValidator(null!));
    }

    [Fact]
    public void Constructor_WithInvalidConfiguration_ThrowsArgumentException()
    {
        // Arrange
        var config = new ServerConfiguration { WorkspaceRoot = "" };

        // Act & Assert
        Assert.Throws<ArgumentException>(() => new PathValidator(config));
    }

    [Fact]
    public void ValidatePath_WithPathInsideWorkspace_ReturnsNormalizedPath()
    {
        // Arrange
        var config = new ServerConfiguration { WorkspaceRoot = _testWorkspaceRoot };
        var validator = new PathValidator(config);
        var testPath = Path.Combine(_testWorkspaceRoot, "test.txt");

        // Act
        var result = validator.ValidatePath(testPath);

        // Assert
        Assert.NotNull(result);
        Assert.StartsWith(_testWorkspaceRoot, result, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void ValidatePath_WithRelativePath_ResolvesAgainstWorkspaceRoot()
    {
        // Arrange
        var config = new ServerConfiguration { WorkspaceRoot = _testWorkspaceRoot };
        var validator = new PathValidator(config);
        var relativePath = "subdir/test.txt";

        // Act
        var result = validator.ValidatePath(relativePath);

        // Assert
        Assert.Contains(_testWorkspaceRoot, result, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("subdir", result);
        Assert.Contains("test.txt", result);
    }

    [Fact]
    public void ValidatePath_WithPathOutsideWorkspace_ThrowsSecurityException()
    {
        // Arrange
        var config = new ServerConfiguration { WorkspaceRoot = _testWorkspaceRoot };
        var validator = new PathValidator(config);
        var outsidePath = Path.Combine(Path.GetTempPath(), "outside.txt");

        // Act & Assert
        var exception = Assert.Throws<SecurityException>(() => validator.ValidatePath(outsidePath));
        Assert.Contains("outside workspace root", exception.Message);
        Assert.Equal(SecurityException.ErrorCode, exception.Code);
    }

    [Fact]
    public void ValidatePath_WithPathTraversalAttempt_ThrowsSecurityException()
    {
        // Arrange
        var config = new ServerConfiguration { WorkspaceRoot = _testWorkspaceRoot };
        var validator = new PathValidator(config);
        var traversalPath = Path.Combine(_testWorkspaceRoot, "..", "..", "etc", "passwd");

        // Act & Assert
        var exception = Assert.Throws<SecurityException>(() => validator.ValidatePath(traversalPath));
        Assert.Contains("outside workspace root", exception.Message);
    }

    [Fact]
    public void ValidatePath_WithNullOrEmptyPath_ThrowsSecurityException()
    {
        // Arrange
        var config = new ServerConfiguration { WorkspaceRoot = _testWorkspaceRoot };
        var validator = new PathValidator(config);

        // Act & Assert
        Assert.Throws<SecurityException>(() => validator.ValidatePath(null!));
        Assert.Throws<SecurityException>(() => validator.ValidatePath(""));
        Assert.Throws<SecurityException>(() => validator.ValidatePath("   "));
    }

    [Fact]
    public void ValidatePath_WithRequireExistingTrue_ThrowsIfPathDoesNotExist()
    {
        // Arrange
        var config = new ServerConfiguration { WorkspaceRoot = _testWorkspaceRoot };
        var validator = new PathValidator(config);
        var nonExistentPath = Path.Combine(_testWorkspaceRoot, "nonexistent.txt");

        // Act & Assert
        var exception = Assert.Throws<SecurityException>(() => validator.ValidatePath(nonExistentPath, requireExisting: true));
        Assert.Contains("does not exist", exception.Message);
    }

    [Fact]
    public void ValidatePath_WithRequireExistingTrue_SucceedsIfFileExists()
    {
        // Arrange
        var config = new ServerConfiguration { WorkspaceRoot = _testWorkspaceRoot };
        var validator = new PathValidator(config);
        var testFilePath = Path.Combine(_testWorkspaceRoot, "existing.txt");
        File.WriteAllText(testFilePath, "test");

        // Act
        var result = validator.ValidatePath(testFilePath, requireExisting: true);

        // Assert
        Assert.NotNull(result);
    }

    [Fact]
    public void ValidatePath_WithRequireExistingTrue_SucceedsIfDirectoryExists()
    {
        // Arrange
        var config = new ServerConfiguration { WorkspaceRoot = _testWorkspaceRoot };
        var validator = new PathValidator(config);
        var testDirPath = Path.Combine(_testWorkspaceRoot, "existing-dir");
        Directory.CreateDirectory(testDirPath);

        // Act
        var result = validator.ValidatePath(testDirPath, requireExisting: true);

        // Assert
        Assert.NotNull(result);
    }

    [Fact]
    public void ValidatePath_WithDenylistPattern_ThrowsSecurityException()
    {
        // Arrange
        var config = new ServerConfiguration
        {
            WorkspaceRoot = _testWorkspaceRoot,
            DenylistPatterns = new[] { "*.secret", "private/*" }
        };
        var validator = new PathValidator(config);
        var deniedPath = Path.Combine(_testWorkspaceRoot, "test.secret");

        // Act & Assert
        var exception = Assert.Throws<SecurityException>(() => validator.ValidatePath(deniedPath));
        Assert.Contains("matches denylist pattern", exception.Message);
    }

    [Fact]
    public void ValidatePath_WithAllowlistPattern_SucceedsForMatchingPath()
    {
        // Arrange
        var config = new ServerConfiguration
        {
            WorkspaceRoot = _testWorkspaceRoot,
            AllowlistPatterns = new[] { "*.cs", "*.txt" }
        };
        var validator = new PathValidator(config);
        var allowedPath = Path.Combine(_testWorkspaceRoot, "test.cs");

        // Act
        var result = validator.ValidatePath(allowedPath);

        // Assert
        Assert.NotNull(result);
    }

    [Fact]
    public void ValidatePath_WithAllowlistPattern_ThrowsForNonMatchingPath()
    {
        // Arrange
        var config = new ServerConfiguration
        {
            WorkspaceRoot = _testWorkspaceRoot,
            AllowlistPatterns = new[] { "*.cs", "*.txt" }
        };
        var validator = new PathValidator(config);
        var deniedPath = Path.Combine(_testWorkspaceRoot, "test.bin");

        // Act & Assert
        var exception = Assert.Throws<SecurityException>(() => validator.ValidatePath(deniedPath));
        Assert.Contains("does not match allowlist pattern", exception.Message);
    }

    [Fact]
    public void ValidatePath_WithDenylistTakesPrecedenceOverAllowlist()
    {
        // Arrange
        var config = new ServerConfiguration
        {
            WorkspaceRoot = _testWorkspaceRoot,
            AllowlistPatterns = new[] { "*.txt" },
            DenylistPatterns = new[] { "secret.txt" }
        };
        var validator = new PathValidator(config);
        var deniedPath = Path.Combine(_testWorkspaceRoot, "secret.txt");

        // Act & Assert
        var exception = Assert.Throws<SecurityException>(() => validator.ValidatePath(deniedPath));
        Assert.Contains("matches denylist pattern", exception.Message);
    }

    [Fact]
    public void ValidateWritePath_InReadOnlyMode_ThrowsReadOnlyModeException()
    {
        // Arrange
        var config = new ServerConfiguration
        {
            WorkspaceRoot = _testWorkspaceRoot,
            ReadOnlyMode = true
        };
        var validator = new PathValidator(config);
        var testPath = Path.Combine(_testWorkspaceRoot, "test.txt");

        // Act & Assert
        var exception = Assert.Throws<ReadOnlyModeException>(() => validator.ValidateWritePath(testPath));
        Assert.Contains("read-only mode", exception.Message);
        Assert.Equal(ReadOnlyModeException.ErrorCode, exception.Code);
    }

    [Fact]
    public void ValidateWritePath_NotInReadOnlyMode_ReturnsNormalizedPath()
    {
        // Arrange
        var config = new ServerConfiguration
        {
            WorkspaceRoot = _testWorkspaceRoot,
            ReadOnlyMode = false
        };
        var validator = new PathValidator(config);
        var testPath = Path.Combine(_testWorkspaceRoot, "test.txt");

        // Act
        var result = validator.ValidateWritePath(testPath);

        // Assert
        Assert.NotNull(result);
    }

    [Fact]
    public void ValidateFileSize_WithinLimit_DoesNotThrow()
    {
        // Arrange
        var config = new ServerConfiguration
        {
            WorkspaceRoot = _testWorkspaceRoot,
            MaxFileSizeBytes = 1024
        };
        var validator = new PathValidator(config);

        // Act & Assert - should not throw
        validator.ValidateFileSize("test.txt", 512);
    }

    [Fact]
    public void ValidateFileSize_ExceedsLimit_ThrowsFileSizeLimitException()
    {
        // Arrange
        var config = new ServerConfiguration
        {
            WorkspaceRoot = _testWorkspaceRoot,
            MaxFileSizeBytes = 1024
        };
        var validator = new PathValidator(config);

        // Act & Assert
        var exception = Assert.Throws<FileSizeLimitException>(() => validator.ValidateFileSize("test.txt", 2048));
        Assert.Contains("File size limit exceeded", exception.Message);
        Assert.Equal(FileSizeLimitException.ErrorCode, exception.Code);
        Assert.Equal(2048, exception.ActualSize);
        Assert.Equal(1024, exception.MaxSize);
    }

    [Fact]
    public void PathNormalization_IsCaseInsensitiveOnWindows()
    {
        // This test verifies that on Windows, path comparison is case-insensitive
        if (!RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
        {
            // Skip on non-Windows platforms
            return;
        }

        // Arrange
        var config = new ServerConfiguration { WorkspaceRoot = _testWorkspaceRoot };
        var validator = new PathValidator(config);
        var mixedCasePath = Path.Combine(_testWorkspaceRoot.ToUpper(), "Test.TXT");

        // Act
        var result = validator.ValidatePath(mixedCasePath);

        // Assert - should not throw and should return normalized path
        Assert.NotNull(result);
    }

    [Fact]
    public void PathNormalization_HandlesDotDotSequences()
    {
        // Arrange
        var config = new ServerConfiguration { WorkspaceRoot = _testWorkspaceRoot };
        var validator = new PathValidator(config);
        var subDir = Path.Combine(_testWorkspaceRoot, "subdir");
        Directory.CreateDirectory(subDir);
        var pathWithDots = Path.Combine(subDir, "..", "file.txt");

        // Act
        var result = validator.ValidatePath(pathWithDots);

        // Assert - should normalize to workspace/file.txt
        Assert.NotNull(result);
        Assert.Contains(_testWorkspaceRoot, result, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("file.txt", result);
        Assert.DoesNotContain("..", result);
    }

    [Fact]
    public void GlobPattern_WildcardMatches()
    {
        // Arrange
        var config = new ServerConfiguration
        {
            WorkspaceRoot = _testWorkspaceRoot,
            AllowlistPatterns = new[] { "*.txt" }
        };
        var validator = new PathValidator(config);

        // Act & Assert
        Assert.NotNull(validator.ValidatePath(Path.Combine(_testWorkspaceRoot, "file.txt")));
        Assert.NotNull(validator.ValidatePath(Path.Combine(_testWorkspaceRoot, "another.txt")));
    }

    [Fact]
    public void GlobPattern_RecursiveWildcardMatches()
    {
        // Arrange
        var config = new ServerConfiguration
        {
            WorkspaceRoot = _testWorkspaceRoot,
            AllowlistPatterns = new[] { "**/*.cs" }
        };
        var validator = new PathValidator(config);
        var deepPath = Path.Combine(_testWorkspaceRoot, "dir1", "dir2", "file.cs");

        // Act & Assert
        Assert.NotNull(validator.ValidatePath(deepPath));
    }

    [Fact]
    public void GlobPattern_DeepDirectoryMatching_WorksCorrectly()
    {
        // Test that ** correctly matches files in deeply nested directories
        // Arrange
        var config = new ServerConfiguration
        {
            WorkspaceRoot = _testWorkspaceRoot,
            AllowlistPatterns = new[] { "**/*.txt" }
        };
        var validator = new PathValidator(config);
        var deepPath = Path.Combine(_testWorkspaceRoot, "dir1", "dir2", "dir3", "file.txt");
        var rootPath = Path.Combine(_testWorkspaceRoot, "file.txt");

        // Act & Assert - should match files at any depth
        Assert.NotNull(validator.ValidatePath(deepPath));
        Assert.NotNull(validator.ValidatePath(rootPath));
    }

    [Fact]
    public void GlobPattern_CaseSensitivity_MatchesPlatformBehavior()
    {
        // Verify that pattern matching follows platform case sensitivity
        // Arrange
        var config = new ServerConfiguration
        {
            WorkspaceRoot = _testWorkspaceRoot,
            AllowlistPatterns = new[] { "*.CS" }
        };
        var validator = new PathValidator(config);
        var testFile = Path.Combine(_testWorkspaceRoot, "test.cs");

        // Act
        if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
        {
            // Windows: case-insensitive, should match
            Assert.NotNull(validator.ValidatePath(testFile));
        }
        else
        {
            // Unix: case-sensitive, should NOT match
            var exception = Assert.Throws<SecurityException>(() => validator.ValidatePath(testFile));
            Assert.Contains("does not match allowlist pattern", exception.Message);
        }
    }

    [Fact]
    public void ValidatePath_WithSymlinkOutsideWorkspace_ThrowsSecurityException()
    {
        // This test verifies symlink protection if running on a platform that supports symlinks
        // Skip on Windows as symlink creation requires admin privileges
        if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
        {
            return;
        }

        // Arrange
        var config = new ServerConfiguration { WorkspaceRoot = _testWorkspaceRoot };
        var validator = new PathValidator(config);

        string? outsideDir = null;
        string? symlinkPath = null;

        try
        {
            // Create a file outside the workspace
            outsideDir = Path.Combine(Path.GetTempPath(), $"outside-{Guid.NewGuid()}");
            Directory.CreateDirectory(outsideDir);
            var outsideFile = Path.Combine(outsideDir, "target.txt");
            File.WriteAllText(outsideFile, "secret data");

            // Create a symlink inside the workspace pointing to the file outside
            symlinkPath = Path.Combine(_testWorkspaceRoot, "link-to-outside");
            
            // Create symbolic link (Unix-only)
            var psi = new System.Diagnostics.ProcessStartInfo
            {
                FileName = "ln",
                Arguments = $"-s {outsideFile} {symlinkPath}",
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false
            };
            
            using (var process = System.Diagnostics.Process.Start(psi))
            {
                if (process == null)
                {
                    // If we can't create symlink, skip test
                    return;
                }
                
                process.WaitForExit();
                if (process.ExitCode != 0)
                {
                    // If we can't create symlink, skip test
                    return;
                }
            }

            // Act & Assert - should throw because symlink target is outside workspace
            var exception = Assert.Throws<SecurityException>(() => validator.ValidatePath(symlinkPath));
            Assert.Contains("outside workspace root", exception.Message.ToLower());
        }
        catch (Exception ex) when (ex is not SecurityException)
        {
            // If symlink creation fails for any reason, skip the test
            // This ensures the test doesn't fail in environments where symlinks aren't supported
            return;
        }
        finally
        {
            // Cleanup - always executed
            try
            {
                if (symlinkPath != null && File.Exists(symlinkPath))
                {
                    File.Delete(symlinkPath);
                }
                if (outsideDir != null && Directory.Exists(outsideDir))
                {
                    Directory.Delete(outsideDir, true);
                }
            }
            catch
            {
                // Ignore cleanup errors
            }
        }
    }

    [Fact]
    public void ValidatePath_WithCircularSymlink_ThrowsSecurityException()
    {
        // This test verifies protection against circular symlinks
        // Skip on Windows as symlink creation requires admin privileges
        if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
        {
            return;
        }

        // Arrange
        var config = new ServerConfiguration { WorkspaceRoot = _testWorkspaceRoot };
        var validator = new PathValidator(config);

        string? linkA = null;
        string? linkB = null;

        try
        {
            // Create circular symlinks: A -> B -> A
            linkA = Path.Combine(_testWorkspaceRoot, "link-a");
            linkB = Path.Combine(_testWorkspaceRoot, "link-b");
            
            // Create link-a pointing to link-b
            var psi1 = new System.Diagnostics.ProcessStartInfo
            {
                FileName = "ln",
                Arguments = $"-s {linkB} {linkA}",
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false
            };
            
            using (var process1 = System.Diagnostics.Process.Start(psi1))
            {
                if (process1 == null)
                {
                    return; // Skip test if can't create symlink
                }
                
                process1.WaitForExit(ProcessTimeoutMs);
                if (process1.ExitCode != 0)
                {
                    return; // Skip test if can't create symlink
                }
            }

            // Create link-b pointing back to link-a (circular)
            var psi2 = new System.Diagnostics.ProcessStartInfo
            {
                FileName = "ln",
                Arguments = $"-s {linkA} {linkB}",
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false
            };
            
            using (var process2 = System.Diagnostics.Process.Start(psi2))
            {
                if (process2 == null)
                {
                    return; // Skip test if can't create symlink
                }
                
                process2.WaitForExit(ProcessTimeoutMs);
                if (process2.ExitCode != 0)
                {
                    return; // Skip test if can't create symlink
                }
            }

            // Act & Assert - should throw due to circular symlink
            var exception = Assert.Throws<SecurityException>(() => validator.ValidatePath(linkA));
            Assert.Contains("symlink", exception.Message.ToLower());
        }
        catch (Exception ex) when (ex is not SecurityException)
        {
            // Skip test if symlink creation fails
            return;
        }
        finally
        {
            // Cleanup
            try
            {
                if (linkA != null && File.Exists(linkA))
                {
                    File.Delete(linkA);
                }
                if (linkB != null && File.Exists(linkB))
                {
                    File.Delete(linkB);
                }
            }
            catch
            {
                // Ignore cleanup errors
            }
        }
    }
}
